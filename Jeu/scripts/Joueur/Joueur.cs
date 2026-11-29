using Godot;

/// <summary>
/// Déplacement du voleur à la troisième personne, relatif à la caméra. Seule l'instance qui a
/// l'autorité réseau calcule le déplacement ; le MultiplayerSynchronizer le transmet aux autres peers.
/// </summary>
public partial class Joueur : CharacterBody3D
{
	[Signal] public delegate void EtatChangeEventHandler(EtatJoueur nouvelEtat);

	[ExportGroup("Vitesses")]
	[Export(PropertyHint.Range, "0,20,0.1,suffix:m/s")] public float VitesseMarche { get; set; } = 3.5f;
	[Export(PropertyHint.Range, "0,20,0.1,suffix:m/s")] public float VitesseCourse { get; set; } = 7.0f;
	[Export(PropertyHint.Range, "0,20,0.1,suffix:m/s")] public float VitesseSaut { get; set; } = 5.0f;
	[Export(PropertyHint.Range, "0,100,0.5,suffix:m/s²")] public float Acceleration { get; set; } = 30.0f;

	/// <summary> À partir de ce poids transporté, le voleur est trop chargé pour courir : il marche. </summary>
	[Export(PropertyHint.Range, "0,200,1,suffix:lbs")] public int PoidsMaximalCourse { get; set; } = 45;

	/// <summary> Plus la valeur est élevée, plus le modèle se tourne vite vers sa direction de déplacement. </summary>
	[Export(PropertyHint.Range, "0,30,0.5")] public float VitesseRotation { get; set; } = 12.0f;

	[ExportGroup("Composants")]
	[Export] public EntreesJoueur Entrees { get; set; } = null!;
	[Export] public Immobilisation Immobilisation { get; set; } = null!;
	[Export] public Node3D Modele { get; set; } = null!;

	[Export] public PositionValidee PositionValidee { get; set; } = null!;

	/// <summary> Doit implémenter <see cref="IInventaire"/> (issue #28). </summary>
	[Export] public Node? Inventaire { get; set; }

	/// <summary> Nœud dont l'orientation définit « l'avant » (la caméra). Sans référence : axes du monde. </summary>
	[Export] public Node3D? ReferenceOrientation { get; set; }

	private const string NomVoleur = "Voleur";
	private static readonly NodePath CheminAnimations = $"{NomVoleur}/{AnimationsVoleur.NomNoeud}";

	public EtatJoueur Etat { get; private set; } = EtatJoueur.AuRepos;

	public long IdentifiantReseau => GetMultiplayerAuthority();

	/// <summary> Faux avant le départ, après la sortie du musée et à la fin de la partie. </summary>
	public bool EstEnJeu { get; set; }

	public AnimationsVoleur Animations { get; private set; } = null!;

	public IInventaire? InventaireJoueur => Inventaire as IInventaire;

	/// <summary> Le voleur porte le nom de l'identifiant de son peer (<see cref="ApparitionJoueurs"/>), qui le contrôle. </summary>
	public override void _EnterTree() => SetMultiplayerAuthority(int.Parse(Name));

	public override void _Ready()
	{
		// Le modèle (Clovis ou Agnès) vient de la scène héritée : joueur_clovis.tscn ou joueur_agnes.tscn.
		Animations = Modele.GetNode<AnimationsVoleur>(CheminAnimations);
		CouchesVisuelles.MasquerSurMiniCarte(Modele);
		EtatChange += Animations.SurEtatChange;

		Entrees.SautDemande += Sauter;
		Immobilisation.Debutee += SurImmobilisationDebutee;
		Immobilisation.Terminee += SurImmobilisationTerminee;
	}

	/// <summary>
	/// Copie du voleur affiché (Clovis ou Agnès), sans physique ni réseau, que les cinématiques
	/// animent à sa place. Son autorité est locale : ses animations se pilotent comme celles du joueur.
	/// </summary>
	public Node3D CreerDoublure()
	{
		var doublure = (Node3D)Modele.GetNode(NomVoleur).Duplicate();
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

	public override void _PhysicsProcess(double delta)
	{
		if (!IsMultiplayerAuthority()) return;

		float dt = (float)delta;
		Vector3 direction = CalculerDirection();

		AppliquerGravite(dt);
		AppliquerDeplacementHorizontal(direction, dt);
		MoveAndSlide();
		OrienterModele(direction, dt);

		if (Etat != EtatJoueur.Immobilise)
			ChangerEtat(DeterminerEtatMobile(direction));
	}

	private Vector3 CalculerDirection()
	{
		Vector2 saisie = Entrees.Direction;
		if (saisie == Vector2.Zero) return Vector3.Zero;

		Basis orientation = ReferenceOrientation?.GlobalBasis ?? Basis.Identity;
		Vector3 direction = orientation * new Vector3(saisie.X, 0.0f, saisie.Y);
		direction.Y = 0.0f;

		// Conserve l'intensité de la saisie (manette) tout en ignorant l'inclinaison de la caméra.
		return direction.Normalized() * saisie.Length();
	}

	private void AppliquerGravite(float dt)
	{
		if (!IsOnFloor())
			Velocity += GetGravity() * dt;
	}

	private void AppliquerDeplacementHorizontal(Vector3 direction, float dt)
	{
		float vitesseCible = Court ? VitesseCourse : VitesseMarche;
		Vector3 horizontale = new Vector3(Velocity.X, 0.0f, Velocity.Z)
			.MoveToward(direction * vitesseCible, Acceleration * dt);

		Velocity = new Vector3(horizontale.X, Velocity.Y, horizontale.Z);
	}

	private void OrienterModele(Vector3 direction, float dt)
	{
		if (direction == Vector3.Zero) return;

		// Le modèle regarde vers -Z, l'avant par convention dans Godot. La direction est exprimée
		// dans le monde : la rotation globale reste juste même si le joueur apparaît déjà tourné.
		float angleCible = Mathf.Atan2(-direction.X, -direction.Z);
		float ponderation = 1.0f - Mathf.Exp(-VitesseRotation * dt);
		Vector3 rotation = Modele.GlobalRotation;
		rotation.Y = Mathf.LerpAngle(rotation.Y, angleCible, ponderation);
		Modele.GlobalRotation = rotation;
	}

	private EtatJoueur DeterminerEtatMobile(Vector3 direction)
	{
		if (!IsOnFloor()) return EtatJoueur.EnLAir;
		if (direction == Vector3.Zero) return EtatJoueur.AuRepos;
		return Court ? EtatJoueur.Course : EtatJoueur.Marche;
	}

	/// <summary> Vrai si le joueur demande la course et n'est pas trop chargé. </summary>
	private bool Court => Entrees.CourseMaintenue && !EstTropCharge;

	private bool EstTropCharge => (InventaireJoueur?.PoidsTotal ?? 0) >= PoidsMaximalCourse;

	private void ChangerEtat(EtatJoueur nouvelEtat)
	{
		if (nouvelEtat == Etat) return;

		Etat = nouvelEtat;
		EmitSignal(SignalName.EtatChange, Variant.From(nouvelEtat));
	}

	private void Sauter()
	{
		if (!IsOnFloor()) return;

		Velocity = new Vector3(Velocity.X, VitesseSaut, Velocity.Z);
	}

	private void SurImmobilisationDebutee(double duree, CauseImmobilisation cause)
	{
		Entrees.Suspendues = true;
		Velocity = new Vector3(0.0f, Velocity.Y, 0.0f);
		ChangerEtat(EtatJoueur.Immobilise);
	}

	private void SurImmobilisationTerminee()
	{
		Entrees.Suspendues = false;
		ChangerEtat(DeterminerEtatMobile(Vector3.Zero));
	}
}
