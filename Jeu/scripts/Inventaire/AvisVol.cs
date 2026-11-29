using Godot;

/// <summary>
/// Affiche brièvement le message d'un vol refusé par l'hôte : « Inventaire plein » (GDD, Comportement
/// en cas d'échec p. 11) ou « Cette œuvre a déjà été volée ». Comme le Hud du cours 4, il s'abonne
/// lui-même au signal <c>Interaction.VolRefuse</c>. Visible que l'inventaire soit ouvert ou fermé.
/// </summary>
public partial class AvisVol : Label
{
	/// <summary> En secondes. </summary>
	[Export] public double DureeAffichage { get; set; } = 2.0;

	[ExportGroup("Composants")]
	[Export] public Interaction Interaction { get; set; } = null!;
	[Export] public Timer Minuterie { get; set; } = null!;

	public override void _Ready()
	{
		Hide();
		Minuterie.OneShot = true;
		Minuterie.Timeout += Hide;
		Interaction.VolRefuse += Afficher;
	}

	public override void _ExitTree()
	{
		Minuterie.Timeout -= Hide;
		Interaction.VolRefuse -= Afficher;
	}

	private void Afficher(string message)
	{
		Text = message;
		Show();
		Minuterie.Start(DureeAffichage);
	}
}
