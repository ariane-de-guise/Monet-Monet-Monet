using Godot;

/// <summary>
/// Affiche brièvement le message d'un vol refusé par l'hôte (signal <c>Interaction.VolRefuse</c>) :
/// « Inventaire plein » (GDD, Comportement en cas d'échec p. 11) ou « Cette œuvre a déjà été volée ».
/// Visible que l'inventaire soit ouvert ou fermé.
/// </summary>
public partial class AvisVol : Label
{
	[Export(PropertyHint.Range, "0.5,10,0.1,suffix:s")] public double DureeAffichage { get; set; } = 2.0;

	[ExportGroup("Composants")]
	[Export] public Timer Minuterie { get; set; } = null!;

	public override void _Ready()
	{
		Hide();
		Minuterie.OneShot = true;
		Minuterie.Timeout += Hide;
	}

	public override void _ExitTree()
	{
		Minuterie.Timeout -= Hide;
	}

	public void Afficher(string message)
	{
		Text = message;
		Show();
		Minuterie.Start(DureeAffichage);
	}
}
