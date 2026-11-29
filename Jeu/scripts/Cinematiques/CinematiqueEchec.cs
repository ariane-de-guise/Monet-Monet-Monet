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

	/// <summary> Le son de la prison est terminé ; il dépasse la fin de la chronologie. </summary>
	[Signal] public delegate void SonTermineEventHandler();

	[ExportGroup("Composants")]
	[Export] public AnimationPlayer Chronologie { get; set; } = null!;

	/// <summary> Prison qui tombe, puis rire ; lancé par la chronologie quand les barreaux tombent. </summary>
	[Export] public AudioStreamPlayer Son { get; set; } = null!;

	public override void _Ready()
	{
		Hide();
		Son.Finished += SurSonTermine;
	}

	public override void _ExitTree() => Son.Finished -= SurSonTermine;

	private void SurSonTermine() => EmitSignal(SignalName.SonTermine);

	public async Task Jouer()
	{
		Show();
		Chronologie.Play(AnimationEchec);
		Chronologie.Advance(0.0);
		await ToSignal(Chronologie, AnimationMixer.SignalName.AnimationFinished);
	}
}
