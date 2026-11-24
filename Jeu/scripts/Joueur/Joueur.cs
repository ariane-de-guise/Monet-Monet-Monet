using Godot;

/// <summary>
/// Déplacement du voleur à la troisième personne : marcher, courir et sauter dans toutes
/// les directions, relativement à l'orientation de la caméra. Les entrées viennent de
/// <see cref="EntreesJoueur"/> et l'immobilisation de <see cref="Immobilisation"/>.
/// <para>
/// En réseau, chaque joueur a l'autorité sur son propre voleur : seule cette instance calcule le
/// déplacement, que le MultiplayerSynchronizer « SynchroJoueur » transmet à la copie de l'autre joueur.
/// </para>
/// </summary>
public partial class Joueur : CharacterBody3D
{
	[Signal] public delegate void EtatChangeEventHandler(EtatJoueur nouvelEtat);

	[ExportGroup("Vitesses")]
	[Export(PropertyHint.Range, "0,20,0.1,suffix:m/s")] public float VitesseMarche { get; set; } = 3.5f;
	[Export(PropertyHint.Range, "0,20,0.1,suffix:m/s")] public float VitesseCourse { get; set; } = 7.0f;
	[Export(PropertyHint.Range, "0,20,0.1,suffix:m/s")] public float VitesseSaut { get; set; } = 5.0f;
	[Export(PropertyHint.Range, "0,100,0.5,suffix:m/s²")] public float Acceleration { get; set; } = 30.0f;

	/// <summary> Plus la valeur est élevée, plus le modèle se tourne vite vers sa direction de déplacement. </summary>
	[Export(PropertyHint.Range, "0,30,0.5")] public float VitesseRotation { get; set; } = 12.0f;

	[ExportGroup("Composants")]
	[Export] public EntreesJoueur Entrees { get; set; } = null!;
	[Export] public Immobilisation Immobilisation { get; set; } = null!;
	[Export] public Node3D Modele { get; set; } = null!;

	/// <summary> Position qui sert à valider les actions déterminantes (anti-téléportation). </summary>
	[Export] public PositionValidee PositionValidee { get; set; } = null!;

	/// <summary> Inventaire du joueur (issue #28) ; doit implémenter <see cref="IInventaire"/>. </summary>
	[Export] public Node? Inventaire { get; set; }

	/// <summary> Nœud dont l'orientation définit « l'avant » (la caméra). Sans référence : axes du monde. </summary>
	[Export] public Node3D? ReferenceOrientation { get; set; }

	/// <summary> Chemin de l'AnimationTree dans le modèle, le même pour chaque voleur. </summary>
	private static readonly NodePath CheminAnimations = "Voleur/ArbreAnimation";

	public EtatJoueur Etat { get; private set; } = EtatJoueur.AuRepos;

	/// <summary> Identifiant réseau du joueur qui contrôle ce voleur. </summary>
	public long IdentifiantReseau => GetMultiplayerAuthority();

	/// <summary> Faux avant le départ, après la sortie du musée et à la fin de la partie. Modifié par <see cref="Partie"/>. </summary>
	public bool EstEnJeu { get; set; }

	public AnimationsVoleur Animations { get; private set; } = null!;

	public IInventaire? InventaireJoueur => Inventaire as IInventaire;

	public override void _Ready()
	{
		// Le modèle peut être remplacé avant l'entrée dans l'arbre (Clovis ou Agnès) :
		// l'AnimationTree est donc trouvé ici plutôt que par une connexion dans la scène.
		Animations = Modele.GetNode<AnimationsVoleur>(CheminAnimations);
		EtatChange += Animations.SurEtatChange;

		Entrees.SautDemande += Sauter;
		Immobilisation.Debutee += SurImmobilisationDebutee;
		Immobilisation.Terminee += SurImmobilisationTerminee;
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
		float vitesseCible = Entrees.CourseMaintenue ? VitesseCourse : VitesseMarche;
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
		return Entrees.CourseMaintenue ? EtatJoueur.Course : EtatJoueur.Marche;
	}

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

	private void SurImmobilisationDebutee(double duree)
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
