using Godot;

/// <summary> Minuterie du HUD (GDD p. 10) : minutes et secondes restantes, en rouge sous le seuil d'alerte. </summary>
public partial class AffichageMinuterie : Label
{
	private const int SecondesParMinute = 60;

	/// <summary> GDD p. 10 : la minuterie devient rouge pendant les 30 dernières secondes. </summary>
	[Export(PropertyHint.Range, "0,300,1,suffix:s")] public int SeuilAlerte { get; set; } = 30;

	[Export] public Color CouleurNormale { get; set; } = new(0.94f, 0.91f, 0.81f);
	[Export] public Color CouleurAlerte { get; set; } = new(1.0f, 0.35f, 0.3f);

	public void Afficher(int secondesRestantes)
	{
		Text = $"{secondesRestantes / SecondesParMinute}:{secondesRestantes % SecondesParMinute:00}";
		AddThemeColorOverride("font_color", secondesRestantes <= SeuilAlerte ? CouleurAlerte : CouleurNormale);
	}
}
