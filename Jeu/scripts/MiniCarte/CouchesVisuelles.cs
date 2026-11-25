using Godot;

/// <summary>
/// Couches visuelles (render layers) du jeu. La couche 20 regroupe ce que la mini-carte ne doit pas
/// montrer (GDD p. 11) : les voleurs et, à terme, les gardes. Les caméras du jeu la voient comme les
/// autres ; seule la caméra de la mini-carte l'exclut. Le décor et les œuvres restent sur la couche 1.
/// </summary>
public static class CouchesVisuelles
{
	public const int NumeroCoucheMasquee = 20;

	public const uint MasqueCoucheMasquee = 1u << (NumeroCoucheMasquee - 1);

	/// <summary> Retire de la mini-carte tout ce que contient ce nœud (modèle 3D et ses enfants). </summary>
	public static void MasquerSurMiniCarte(Node racine)
	{
		if (racine is VisualInstance3D visuelRacine)
			visuelRacine.Layers = MasqueCoucheMasquee;

		foreach (Node noeud in racine.FindChildren("*", nameof(VisualInstance3D), true, false))
			((VisualInstance3D)noeud).Layers = MasqueCoucheMasquee;
	}
}
