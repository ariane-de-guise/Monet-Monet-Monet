using Godot;

/// <summary>
/// Déplacement du voleur à la troisième personne, relatif à la caméra (cours 2, CharacterBody3D).
/// Seule l'instance qui a l'autorité réseau calcule le déplacement ; le MultiplayerSynchronizer le
/// transmet aux autres peers.
/// </summary>
public partial class Joueur : CharacterBody3D
{
	/// <summary> Modèle de Clovis ou d'Agnès sous <see cref="Modele"/>, venu de joueur_clovis.tscn ou joueur_agnes.tscn. </summary>
	private const string NomVoleur = "Voleur";
	private const string CheminAnimations = NomVoleur + "/" + AnimationsVoleur.NomNoeud;

	[Signal] public delegate void EtatChangeEventHandler(EtatJoueur nouvelEtat);

	/// <summary> Vitesse de marche (m/s). </summary>
	[ExportGroup("Vitesses")]
	[Export] public float VitesseMarche { get; set; } = 3.5f;

	/// <summary> Vitesse de course (m/s). </summary>
	[Export] public float VitesseCourse { get; set; } = 7.0f;

	/// <summary> Vitesse verticale donnée par le saut (m/s). </summary>
	[Export] public float VitesseSaut { get; set; } = 5.0f;

	/// <summary> À partir de ce poids transporté (lbs), le voleur est trop chargé pour courir : il marche. </summary>
	[Export] public int PoidsMaximalCourse { get; set; } = 45;

	[ExportGroup("Composants")]
	[Export] public EntreesJoueur Entrees { get; set; } = null!;
	[Export] public Immobilisation Immobilisation { get; set; } = null!;
	[Export] public Interaction Interaction { get; set; } = null!;
	[Export] public Inventaire Inventaire { get; set; } = null!;
	[Export] public PositionValidee PositionValidee { get; set; } = null!;

	/// <summary> Modèle du voleur, tourné vers sa direction de déplacement. </summary>
	[Export] public Node3D Modele { get; set; } = null!;

	/// <summary> Nœud dont l'orientation définit « l'avant » : la caméra. </summary>
	[Export] public Node3D ReferenceOrientation { get; set; } = null!;

	public EtatJoueur Etat { get; private set; } = EtatJoueur.Repos;

	public long IdentifiantReseau => GetMultiplayerAuthority();

	/// <summary> Faux avant le départ, après la sortie du musée et à la fin de la partie. </summary>
	public bool EstEnJeu { get; private set; }

	public AnimationsVoleur Animations { get; private set; } = null!;

	/// <summary>
	/// Le voleur porte le nom de l'identifiant de son peer (<see cref="ApparitionJoueurs"/>), qui le contrôle : ce
	/// peer a l'autorité du voleur et de ses enfants (cours 11). Sauf <see cref="Immobilisation"/>,
	/// <see cref="Interaction"/> et <see cref="Inventaire"/> : ils diffusent les décisions de l'hôte par des RPC en
	/// mode Authority, que seule l'autorité du nœud peut envoyer. L'hôte garde donc leur autorité.
	/// </summary>
	public override void _EnterTree()
	{
		SetMultiplayerAuthority(int.Parse(Name));
		Immobilisation.SetMultiplayerAuthority((int)GestionnaireReseau.IdentifiantHote);
		Interaction.SetMultiplayerAuthority((int)GestionnaireReseau.IdentifiantHote);
		Inventaire.SetMultiplayerAuthority((int)GestionnaireReseau.IdentifiantHote);
	}

	public override void _Ready()
	{
		Animations = Modele.GetNode<AnimationsVoleur>(CheminAnimations);
		CouchesVisuelles.MasquerSurMiniCarte(Modele.GetNode(NomVoleur));
		EtatChange += Animations.SurEtatChange;

		Entrees.SautDemande += Sauter;
		Immobilisation.Debutee += SurImmobilisationDebutee;
		Immobilisation.Terminee += SurImmobilisationTerminee;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!IsMultiplayerAuthority())
			return;

		Vector3 vitesse = Velocity;
		if (!IsOnFloor())
			vitesse += GetGravity() * (float)delta;

		Vector3 direction = CalculerDirection();
		float allure = PeutCourir() ? VitesseCourse : VitesseMarche;
		vitesse.X = direction.X * allure;
		vitesse.Z = direction.Z * allure;

		Velocity = vitesse;
		MoveAndSlide();

		// Le modèle regarde vers -Z, l'avant par convention dans Godot.
		if (direction != Vector3.Zero)
			Modele.LookAt(Modele.GlobalPosition + direction, Vector3.Up);

		if (Etat != EtatJoueur.Etourdi)
			ChangerEtat(DeterminerEtat(direction));
	}

	/// <summary>
	/// Hôte seulement : vrai si une demande reçue par RPC vient du peer qui contrôle ce voleur et que celui-ci peut
	/// agir (en jeu, pas immobilisé). <paramref name="auteur"/> est l'expéditeur de la RPC (cours 11,
	/// GetRemoteSenderId).
	/// </summary>
	public bool AccepteDemandeDe(long auteur) =>
		Multiplayer.IsServer() && auteur == IdentifiantReseau && EstEnJeu && !Immobilisation.EstActive;

	/// <summary>
	/// Copie du voleur affiché (Clovis ou Agnès), sans physique ni réseau, que les cinématiques
	/// animent à sa place. Son autorité est locale : ses animations se pilotent comme celles du joueur.
	/// </summary>
	public Node3D CreerDoublure()
	{
		Node3D doublure = (Node3D)Modele.GetNode(NomVoleur).Duplicate();
		doublure.SetMultiplayerAuthority(Multiplayer.GetUniqueId());
		return doublure;
	}

	/// <summary> Départ de la partie (<see cref="Partie"/>) : le voleur peut agir. </summary>
	public void EntrerEnJeu() => EstEnJeu = true;

	/// <summary> Le voleur sorti disparaît : il n'est plus visible ni détectable. </summary>
	public void QuitterMusee()
	{
		Hide();
		CollisionLayer = 0;
		CollisionMask = 0;
		Figer();
	}

	/// <summary> Sortie du musée ou fin de la partie : le voleur ne bouge plus et son inventaire se ferme. </summary>
	public void Figer()
	{
		EstEnJeu = false;
		Inventaire.Fermer();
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
		if (!IsOnFloor())
			return EtatJoueur.Saut;
		if (direction == Vector3.Zero)
			return EtatJoueur.Repos;
		return PeutCourir() ? EtatJoueur.Course : EtatJoueur.Marche;
	}

	private void ChangerEtat(EtatJoueur nouvelEtat)
	{
		if (nouvelEtat == Etat)
			return;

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
