using Godot;

/// <summary>
/// Affiche brièvement « Inventaire plein » quand une œuvre est trop lourde pour l'espace restant
/// (GDD, Comportement en cas d'échec p. 11). Visible que l'inventaire soit ouvert ou fermé.
/// </summary>
public partial class AvisInventairePlein : Label
{
	private const string TexteAvis = "Inventaire plein";

	[Export(PropertyHint.Range, "0.5,10,0.1,suffix:s")] public double DureeAffichage { get; set; } = 2.0;

	[ExportGroup("Composants")]
	[Export] public Timer Minuterie { get; set; } = null!;

	public override void _Ready()
	{
		Text = TexteAvis;
		Hide();
		Minuterie.OneShot = true;
		Minuterie.Timeout += Hide;
	}

	public override void _ExitTree()
	{
		Minuterie.Timeout -= Hide;
	}

	/// <summary> Affiche l'avis ; un nouvel appel pendant l'affichage le prolonge. </summary>
	public void Afficher()
	{
		Show();
		Minuterie.Start(DureeAffichage);
	}
}
