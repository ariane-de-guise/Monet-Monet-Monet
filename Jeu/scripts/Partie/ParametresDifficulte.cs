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

	/// <summary> Durée de la partie (s). </summary>
	[Export] public double DureePartie { get; set; } = 180.0;

	[Export] public ModeCameras ModeCameras { get; set; } = ModeCameras.Statiques;

	[Export] public int NombreGardes { get; set; } = 1;

	/// <summary> Multiplie les vitesses de marche et de course des gardes (1 = vitesse normale). </summary>
	[Export] public float MultiplicateurVitesseGardes { get; set; } = 1.0f;
}
