using Godot;

/// <summary>
/// Sons positionnels d'un voleur (pas, coup de poing, prise et dépôt d'œuvre, vente du butin à la
/// case verte), entendus par les deux joueurs selon la distance. Il n'écoute que les signaux du
/// voleur et de ses composants, émis chez les deux joueurs, et demande chaque son à
/// <see cref="GestionnaireAudio"/> à la position du voleur (cours 6).
/// </summary>
public partial class SonsVoleur : Node3D
{
	/// <summary> Les pas s'accélèrent pendant la course. </summary>
	[Export(PropertyHint.Range, "0.5,2,0.05")] public float TonPasCourse { get; set; } = 1.4f;

	private const float TonPasMarche = 1.0f;

	[ExportGroup("Composants")]
	[Export] public Joueur Joueur { get; set; } = null!;
	[Export] public Interaction Interaction { get; set; } = null!;
	[Export] public Inventaire Inventaire { get; set; } = null!;

	/// <summary> Son positionnel local (cours 6) : les pas, en boucle, suivent le voleur. </summary>
	[Export] public AudioStreamPlayer3D Pas { get; set; } = null!;

	[ExportGroup("Sons")]
	[Export] public SignalSonore? CoupDePoing { get; set; }
	[Export] public SignalSonore? PriseOeuvre { get; set; }
	[Export] public SignalSonore? DepotOeuvre { get; set; }
	[Export] public SignalSonore? VenteOeuvres { get; set; }

	private AnimationsVoleur? _animations;

	public override void _Ready()
	{
		Interaction.JoueurPousse += SurJoueurPousse;
		Inventaire.OeuvreAjoutee += SurOeuvreAjoutee;
		Inventaire.OeuvreRetiree += SurOeuvreRetiree;
		Inventaire.OeuvresDeposees += SurOeuvresDeposees;
		// Joueur.Animations n'est trouvé que dans le _Ready du joueur, qui suit celui de ses enfants.
		Joueur.Ready += BrancherAnimations;
	}

	public override void _ExitTree()
	{
		Interaction.JoueurPousse -= SurJoueurPousse;
		Inventaire.OeuvreAjoutee -= SurOeuvreAjoutee;
		Inventaire.OeuvreRetiree -= SurOeuvreRetiree;
		Inventaire.OeuvresDeposees -= SurOeuvresDeposees;
		Joueur.Ready -= BrancherAnimations;
		if (_animations != null)
			_animations.EtatAfficheChange -= SurEtatAfficheChange;
	}

	/// <summary> Voleur sorti ou partie terminée (<see cref="Joueur.Figer"/>) : les pas en boucle s'arrêtent. </summary>
	public override void _Notification(int what)
	{
		if (what == NotificationDisabled && Pas != null)
			Pas.Stop();
	}

	private void BrancherAnimations()
	{
		_animations = Joueur.Animations;
		_animations.EtatAfficheChange += SurEtatAfficheChange;
	}

	private void SurEtatAfficheChange(EtatJoueur etat)
	{
		if (etat != EtatJoueur.Marche && etat != EtatJoueur.Course)
		{
			Pas.Stop();
			return;
		}

		Pas.PitchScale = etat == EtatJoueur.Course ? TonPasCourse : TonPasMarche;
		if (!Pas.Playing)
			Pas.Play();
	}

	/// <summary> Émis seulement quand l'hôte a validé le coup : le poing a bien touché. </summary>
	private void SurJoueurPousse(Joueur victime) => Jouer(CoupDePoing);

	private void SurOeuvreAjoutee() => Jouer(PriseOeuvre);

	private void SurOeuvreRetiree() => Jouer(DepotOeuvre);

	/// <summary> Inventaire vidé sur la case verte : le butin est vendu. </summary>
	private void SurOeuvresDeposees() => Jouer(VenteOeuvres);

	private void Jouer(SignalSonore? signal) => GestionnaireAudio.Instance.JouerEffet(signal, GlobalPosition);
}
