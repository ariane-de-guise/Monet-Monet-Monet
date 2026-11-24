using System.Threading.Tasks;
using Godot;

/// <summary>
/// Cinématique d'échec (GDD p. 6), pour le voleur qui n'a pas atteint la sortie : des lumières bleues
/// et rouges clignotent comme celles d'une voiture de police, puis des barreaux de prison descendent
/// du haut de l'écran avec le texte « Oups :/ ». Le minutage est dans la chronologie.
/// </summary>
public partial class CinematiqueEchec : CanvasLayer
{
	private static readonly StringName AnimationEchec = "echec";

	[ExportGroup("Composants")]
	[Export] public AnimationPlayer Chronologie { get; set; } = null!;

	public override void _Ready() => Hide();

	public async Task Jouer()
	{
		Show();
		Chronologie.Play(AnimationEchec);
		Chronologie.Advance(0.0);
		await ToSignal(Chronologie, AnimationMixer.SignalName.AnimationFinished);
	}
}
