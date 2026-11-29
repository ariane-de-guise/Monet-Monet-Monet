using System.Threading.Tasks;
using Godot;

/// <summary>
/// Cinématique d'échec (GDD p. 6), pour le voleur qui n'a pas atteint la sortie : des lumières bleues
/// et rouges clignotent comme celles d'une voiture de police, puis des barreaux de prison descendent
/// du haut de l'écran avec le texte « Oups :/ ». Le minutage, son compris, est dans la chronologie,
/// qui dure jusqu'à la fin du son de la prison.
/// </summary>
public partial class CinematiqueEchec : CanvasLayer
{
	private static readonly StringName AnimationEchec = "echec";

	[ExportGroup("Composants")]
	[Export] public AnimationPlayer Chronologie { get; set; } = null!;

	[ExportGroup("Sons")]
	/// <summary> Prison qui tombe, puis rire. </summary>
	[Export] public SignalSonore? SonPrison { get; set; }

	public override void _Ready() => Hide();

	public async Task Jouer()
	{
		GestionnaireJeu.Instance.Changer(EtatJeu.Cinematique);
		Show();
		Chronologie.Play(AnimationEchec);
		Chronologie.Advance(0.0);
		await ToSignal(Chronologie, AnimationMixer.SignalName.AnimationFinished);
		GestionnaireJeu.Instance.Changer(EtatJeu.Jeu);
	}

	/// <summary> Appelée par la chronologie quand les barreaux commencent à tomber. </summary>
	public void JouerSon() => GestionnaireAudio.Instance.JouerEffet(SonPrison);
}
