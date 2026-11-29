using Godot;

/// <summary>
/// Déplacement du voleur à la troisième personne, relatif à la caméra (cours 2, CharacterBody3D).
/// Seule l'instance qui a l'autorité réseau calcule le déplacement ; le MultiplayerSynchronizer le
/// transmet aux autres peers.
/// </summary>
public partial class Joueur : CharacterBody3D
{
	[Signal] public delegate void EtatChangeEventHandler(EtatJoueur nouvelEtat);

	[ExportGroup("Vitesses")]
	[Export] public float VitesseMarche { get; set; } = 3.5f;
	[Export] public float VitesseCourse { get; set; } = 7.0f;
	[Export] public float VitesseSaut { get; set; } = 5.0f;

	/// <summary> À partir de ce poids transporté (lbs), le voleur est trop chargé pour courir : il marche. </summary>
	[Export] public int PoidsMaximalCourse { get; set; } = 45;

	[ExportGroup("Composants")]
	[Export] public EntreesJoueur Entrees { get; set; } = null!;
	[Export] public Immobilisation Immobilisation { get; set; } = null!;
	[Export] public Inventaire Inventaire { get; set; } = null!;
	[Export] public PositionValidee PositionValidee { get; set; } = null!;

	/// <summary> Modèle du voleur, tourné vers sa direction de déplacement. </summary>
	[Export] public Node3D Modele { get; set; } = null!;

	/// <summary> Nœud dont l'orientation définit « l'avant » : la caméra. </summary>
	[Export] public Node3D ReferenceOrientation { get; set; } = null!;

	public EtatJoueur Etat { get; private set; } = EtatJoueur.Repos;

	public long IdentifiantReseau => GetMultiplayerAuthority();

	/// <summary> Faux avant le départ, après la sortie du musée et à la fin de la partie. </summary>
	public bool EstEnJeu { get; set; }

	public AnimationsVoleur Animations { get; private set; } = null!;

	/// <summary> Le voleur porte le nom de l'identifiant de son peer (<see cref="ApparitionJoueurs"/>), qui le contrôle. </summary>
	public override void _EnterTree() => SetMultiplayerAuthority(int.Parse(Name));

	public override void _Ready()
	{
		// Le modèle (Clovis ou Agnès) vient de la scène héritée : joueur_clovis.tscn ou joueur_agnes.tscn.
		Animations = Modele.GetNode<AnimationsVoleur>("Voleur/ArbreAnimation");
		CouchesVisuelles.MasquerSurMiniCarte(Modele.GetNode("Voleur"));
		EtatChange += Animations.SurEtatChange;

		Entrees.SautDemande += Sauter;
		Immobilisation.Debutee += SurImmobilisationDebutee;
		Immobilisation.Terminee += SurImmobilisationTerminee;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!IsMultiplayerAuthority()) return;

		Vector3 velocity = Velocity;
		if (!IsOnFloor())
			velocity += GetGravity() * (float)delta;

		Vector3 direction = CalculerDirection();
		float vitesse = PeutCourir() ? VitesseCourse : VitesseMarche;
		velocity.X = direction.X * vitesse;
		velocity.Z = direction.Z * vitesse;

		Velocity = velocity;
		MoveAndSlide();

		// Le modèle regarde vers -Z, l'avant par convention dans Godot.
		if (direction != Vector3.Zero)
			Modele.LookAt(Modele.GlobalPosition + direction, Vector3.Up);

		if (Etat != EtatJoueur.Etourdi)
			ChangerEtat(DeterminerEtat(direction));
	}

	/// <summary>
	/// Copie du voleur affiché (Clovis ou Agnès), sans physique ni réseau, que les cinématiques
	/// animent à sa place. Son autorité est locale : ses animations se pilotent comme celles du joueur.
	/// </summary>
	public Node3D CreerDoublure()
	{
		var doublure = (Node3D)Modele.GetNode("Voleur").Duplicate();
		doublure.SetMultiplayerAuthority(Multiplayer.GetUniqueId());
		return doublure;
	}

	/// <summary> Le voleur sorti disparaît : il n'est plus visible ni détectable. </summary>
	public void QuitterMusee()
	{
		Hide();
		CollisionLayer = 0;
		CollisionMask = 0;
		Figer();
	}

	public void Figer()
	{
		EstEnJeu = false;
		ProcessMode = ProcessModeEnum.Disabled;
	}

	/// <summary> Direction saisie, tournée selon la caméra et ramenée à l'horizontale. </summary>
	private Vector3 CalculerDirection()
	{
		Vector2 saisie = Entrees.Direction;
		Vector3 direction = ReferenceOrientation.GlobalBasis * new Vector3(saisie.X, 0.0f, saisie.Y);
		direction.Y = 0.0f;
		return direction.Normalized();
	}

	/// <summary> Le joueur demande la course et n'est pas trop chargé. </summary>
	private bool PeutCourir() => Entrees.CourseMaintenue && Inventaire.PoidsTotal < PoidsMaximalCourse;

	private EtatJoueur DeterminerEtat(Vector3 direction)
	{
		if (!IsOnFloor()) return EtatJoueur.Saut;
		if (direction == Vector3.Zero) return EtatJoueur.Repos;
		return PeutCourir() ? EtatJoueur.Course : EtatJoueur.Marche;
	}

	private void ChangerEtat(EtatJoueur nouvelEtat)
	{
		if (nouvelEtat == Etat) return;

		Etat = nouvelEtat;
		EmitSignal(SignalName.EtatChange, Variant.From(nouvelEtat));
	}

	private void Sauter()
	{
		if (IsOnFloor())
			Velocity = new Vector3(Velocity.X, VitesseSaut, Velocity.Z);
	}

	private void SurImmobilisationDebutee(double duree, CauseImmobilisation cause)
	{
		// Sans saisie, la direction est nulle : le voleur s'arrête.
		Entrees.Suspendues = true;
		ChangerEtat(EtatJoueur.Etourdi);
	}

	private void SurImmobilisationTerminee()
	{
		Entrees.Suspendues = false;
		ChangerEtat(DeterminerEtat(Vector3.Zero));
	}
}
