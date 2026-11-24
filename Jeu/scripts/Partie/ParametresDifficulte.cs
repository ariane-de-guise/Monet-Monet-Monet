using Godot;

/// <summary>
/// Paramètres d'un niveau de difficulté (GDD p. 7) : durée de la partie, comportement des caméras,
/// nombre et vitesse des gardes. Une ressource par niveau, dans <c>ressources/difficultes/</c>.
/// </summary>
[GlobalClass]
public partial class ParametresDifficulte : Resource
{
	[Export] public NiveauDifficulte Niveau { get; set; } = NiveauDifficulte.Normal;

	/// <summary> Nom affiché dans le menu principal. </summary>
	[Export] public string Nom { get; set; } = "";

	[Export(PropertyHint.Range, "10,900,1,suffix:s")] public double DureePartie { get; set; } = 180.0;

	[Export] public ModeCameras ModeCameras { get; set; } = ModeCameras.Statiques;

	[Export(PropertyHint.Range, "0,10,1")] public int NombreGardes { get; set; } = 1;

	/// <summary> Multiplie les vitesses de marche et de course des gardes (1 = vitesse normale). </summary>
	[Export(PropertyHint.Range, "0.1,3,0.05")] public float MultiplicateurVitesseGardes { get; set; } = 1.0f;
}
