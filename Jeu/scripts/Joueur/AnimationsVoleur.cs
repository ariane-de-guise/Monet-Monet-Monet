using Godot;

/// <summary>
/// Choisit l'animation du voleur dans son AnimationTree (GDD p. 12) : la machine à états « Etats »
/// gère repos, marche, course, saut et étourdi avec des fondus, et le OneShot « CoupDePoing »
/// joue le coup par-dessus le haut du corps.
/// <para>
/// <see cref="EtatAffiche"/> et <see cref="NumeroCoup"/> sont répliqués par le MultiplayerSynchronizer
/// du joueur : seule l'instance qui a l'autorité réseau les modifie, les copies distantes ne font
/// que les recevoir et affichent ainsi les mêmes animations.
/// </para>
/// </summary>
public partial class AnimationsVoleur : AnimationTree
{	[Signal] public delegate void EtatAfficheChangeEventHandler(EtatJoueur etat);

	/// <summary> Nom de ce nœud dans les scènes de Clovis et d'Agnès. </summary>
	public const string NomNoeud = "ArbreAnimation";

	private static readonly StringName LectureEtats = "parameters/Etats/playback";
	private static readonly StringName DemandeCoupDePoing = "parameters/CoupDePoing/request";

	private static readonly StringName EtatRepos = "Repos";
	private static readonly StringName EtatMarche = "Marche";
	private static readonly StringName EtatCourse = "Course";
	private static readonly StringName EtatSaut = "Saut";
	private static readonly StringName EtatEtourdi = "Etourdi";

	private EtatJoueur _etatAffiche = EtatJoueur.AuRepos;
	private int _numeroCoup;

	/// <summary> État dont l'animation est affichée. Propriété répliquée en réseau. </summary>
	[ExportGroup("Réplication réseau")]
	[Export]
	public EtatJoueur EtatAffiche
	{
		get => _etatAffiche;
		set
		{
			if (_etatAffiche == value) return;
			_etatAffiche = value;
			EmitSignal(SignalName.EtatAfficheChange, Variant.From(value));
			if (IsNodeReady()) AfficherEtat();
		}
	}

	/// <summary> Augmente à chaque coup de poing pour le rejouer chez l'autre joueur. Propriété répliquée. </summary>
	[Export]
	public int NumeroCoup
	{
		get => _numeroCoup;
		set
		{
			if (_numeroCoup == value) return;
			_numeroCoup = value;
			if (IsNodeReady()) Set(DemandeCoupDePoing, (int)AnimationNodeOneShot.OneShotRequest.Fire);
		}
	}

	public override void _Ready() => AfficherEtat();

	/// <summary> Reçoit le signal <c>EtatChange</c> du joueur. </summary>
	public void SurEtatChange(EtatJoueur nouvelEtat)
	{
		if (IsMultiplayerAuthority())
			EtatAffiche = nouvelEtat;
	}

	/// <summary> À appeler quand le voleur pousse l'autre joueur (clic gauche, issue #29). </summary>
	public void DonnerCoupDePoing()
	{
		if (IsMultiplayerAuthority())
			NumeroCoup++;
	}

	private void AfficherEtat()
	{
		var lecture = (AnimationNodeStateMachinePlayback)Get(LectureEtats);
		lecture.Travel(NomEtat(_etatAffiche));
	}

	private static StringName NomEtat(EtatJoueur etat) => etat switch
	{
		EtatJoueur.Marche => EtatMarche,
		EtatJoueur.Course => EtatCourse,
		EtatJoueur.EnLAir => EtatSaut,
		EtatJoueur.Immobilise => EtatEtourdi,
		_ => EtatRepos,
	};
}
