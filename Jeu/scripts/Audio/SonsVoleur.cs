using Godot;

/// <summary>
/// Sons d'un voleur (cours 6). Il n'écoute que les signaux du voleur et de ses composants, émis chez les deux
/// joueurs, et demande chaque son à <see cref="GestionnaireAudio"/> :
/// <list type="bullet">
/// <item>pas, coup de poing, prise et dépôt d'œuvre, vente du butin à la case verte : sons positionnels, à la
/// position du voleur, entendus par les deux joueurs selon la distance ;</item>
/// <item>détection par une caméra et coup reçu : sons non positionnels, que seul le joueur de ce voleur entend.</item>
/// </list>
/// </summary>
public partial class SonsVoleur : Node3D
{
	private const float TonPasMarche = 1.0f;

	/// <summary> Les pas s'accélèrent pendant la course (1 = ton normal). </summary>
	[Export] public float TonPasCourse { get; set; } = 1.4f;

	[ExportGroup("Composants")]
	[Export] public Joueur Joueur { get; set; } = null!;
	[Export] public Interaction Interaction { get; set; } = null!;
	[Export] public Inventaire Inventaire { get; set; } = null!;
	[Export] public Immobilisation Immobilisation { get; set; } = null!;

	/// <summary> Son positionnel local (cours 6) : les pas, en boucle, suivent le voleur. </summary>
	[Export] public AudioStreamPlayer3D Pas { get; set; } = null!;

	[ExportGroup("Sons")]
	[Export] public SignalSonore? CoupDePoing { get; set; }
	[Export] public SignalSonore? PriseOeuvre { get; set; }
	[Export] public SignalSonore? DepotOeuvre { get; set; }
	[Export] public SignalSonore? VenteOeuvres { get; set; }
	[Export] public SignalSonore? DetectionCamera { get; set; }
	[Export] public SignalSonore? CoupRecu { get; set; }

	private AnimationsVoleur? _animations;

	public override void _Ready()
	{
		Interaction.JoueurPousse += SurJoueurPousse;
		Inventaire.OeuvreAjoutee += SurOeuvreAjoutee;
		Inventaire.OeuvreRetiree += SurOeuvreRetiree;
		Inventaire.OeuvresDeposees += SurOeuvresDeposees;
		Immobilisation.Debutee += SurImmobilisationDebutee;
		// Joueur.Animations n'est trouvé que dans le _Ready du joueur, qui suit celui de ses enfants.
		Joueur.Ready += BrancherAnimations;
	}

	public override void _ExitTree()
	{
		Interaction.JoueurPousse -= SurJoueurPousse;
		Inventaire.OeuvreAjoutee -= SurOeuvreAjoutee;
		Inventaire.OeuvreRetiree -= SurOeuvreRetiree;
		Inventaire.OeuvresDeposees -= SurOeuvresDeposees;
		Immobilisation.Debutee -= SurImmobilisationDebutee;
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
	private void SurJoueurPousse(Joueur victime) => JouerIci(CoupDePoing);

	private void SurOeuvreAjoutee() => JouerIci(PriseOeuvre);

	private void SurOeuvreRetiree() => JouerIci(DepotOeuvre);

	/// <summary> Inventaire vidé sur la case verte : le butin est vendu. </summary>
	private void SurOeuvresDeposees() => JouerIci(VenteOeuvres);

	/// <summary> Seul le joueur de cet écran entend sa propre immobilisation (son non positionnel). </summary>
	private void SurImmobilisationDebutee(double duree, CauseImmobilisation cause)
	{
		if (!Joueur.IsMultiplayerAuthority())
			return;

		switch (cause)
		{
			case CauseImmobilisation.Camera:
				GestionnaireAudio.Instance.JouerEffet(DetectionCamera);
				break;

			case CauseImmobilisation.Poussee:
				GestionnaireAudio.Instance.JouerEffet(CoupRecu);
				break;

			case CauseImmobilisation.Garde:
				// L'alerte du garde (SonsGarde) a déjà prévenu le joueur.
				break;
		}
	}

	/// <summary> Son positionnel, à la position du voleur. </summary>
	private void JouerIci(SignalSonore? signal) => GestionnaireAudio.Instance.JouerEffet(signal, GlobalPosition);
}
