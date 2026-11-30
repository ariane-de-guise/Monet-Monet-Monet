using Godot;

/// <summary>
/// Couches visuelles (render layers) de la mini-carte, comme au cours 13 (Culling Mask) :
/// <list type="bullet">
/// <item>couche 2 : les marqueurs (flèche du joueur, œuvres, sortie, caméras de surveillance), vus
/// seulement par la caméra de la mini-carte ;</item>
/// <item>couche 3 : ce qui n'apparaît que sur la carte agrandie, après la sortie (l'adversaire, les
/// étiquettes) ;</item>
/// <item>couche 20 : ce que la carte ne montre pas (GDD p. 12) : les voleurs, les gardes et le plafond.</item>
/// </list>
/// Les caméras du jeu excluent les couches 2 et 3 ; la caméra de la mini-carte exclut la couche 20.
/// </summary>
public static class CouchesVisuelles
{
	public const int CoucheMarqueurs = 2;
	public const int CoucheCarteAgrandie = 3;
	public const int CoucheCacheeSurCarte = 20;

	/// <summary> Retire de la mini-carte tout ce que contient ce nœud (modèle 3D et ses enfants). </summary>
	public static void MasquerSurMiniCarte(Node racine)
	{
		if (racine is VisualInstance3D visuelRacine)
			MasquerVisuel(visuelRacine);

		foreach (Node noeud in racine.FindChildren("*", "VisualInstance3D", true, false))
			MasquerVisuel((VisualInstance3D)noeud);
	}

	public static void MasquerVisuel(VisualInstance3D visuel)
	{
		visuel.Layers = 0;
		visuel.SetLayerMaskValue(CoucheCacheeSurCarte, true);
	}
}
