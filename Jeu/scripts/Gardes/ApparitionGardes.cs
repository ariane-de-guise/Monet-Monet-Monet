using Godot;
using Godot.Collections;

/// <summary>
/// Fait apparaître les gardes au départ de la partie (GDD p. 7 : nombre et vitesse selon la
/// difficulté). Seul l'hôte les crée : le spawner les répète chez l'adversaire, où ils ne sont que
/// des copies. Le garde numéro i suit le parcours i (en recommençant s'il y a plus de gardes que de
/// parcours) et part de son premier point.
/// </summary>
public partial class ApparitionGardes : MultiplayerSpawner
{
	[Export] public Partie Partie { get; set; } = null!;
	[Export] public PackedScene SceneGarde { get; set; } = null!;

	/// <summary> Un nœud par parcours ; ses enfants Node3D sont les points de passage, dans l'ordre. </summary>
	[Export] public Array<Node3D> Parcours { get; set; } = new();

	public override void _Ready()
	{
		Partie.PartieDemarree += SurPartieDemarree;
		Partie.PartieTerminee += SurPartieTerminee;
	}

	public override void _ExitTree()
	{
		Partie.PartieDemarree -= SurPartieDemarree;
		Partie.PartieTerminee -= SurPartieTerminee;
	}

	private Node Conteneur => GetNode(SpawnPath);

	private void SurPartieDemarree(ParametresDifficulte parametres)
	{
		if (!Multiplayer.IsServer())
			return;

		for (int i = 0; i < parametres.NombreGardes; i++)
			Creer(i, parametres.MultiplicateurVitesseGardes);
	}

	private void Creer(int numero, float multiplicateurVitesse)
	{
		Vector3[] points = PointsDuParcours(Parcours[numero % Parcours.Count]);
		var garde = SceneGarde.Instantiate<Garde>();
		garde.Name = $"Garde{numero}";
		// Placé avant l'ajout : la position de départ est envoyée avec l'apparition.
		garde.Position = points[0];
		garde.Initialiser(Partie, points, multiplicateurVitesse);
		Conteneur.AddChild(garde, true);
	}

	private void SurPartieTerminee(ResultatPartie resultat, bool sorti, int valeurButin, string raison)
	{
		if (!Multiplayer.IsServer())
			return;

		foreach (Node noeud in Conteneur.GetChildren())
			(noeud as Garde)?.Arreter();
	}

	/// <summary>
	/// Points de passage du parcours. Chacun est ramené au point marchable le plus proche, pour qu'un
	/// marqueur mal placé (dans un mur, par exemple) ne bloque pas le garde.
	/// </summary>
	private Vector3[] PointsDuParcours(Node3D parcours)
	{
		Rid carte = GetViewport().World3D.NavigationMap;
		var points = new System.Collections.Generic.List<Vector3>();
		foreach (Node enfant in parcours.GetChildren())
		{
			if (enfant is not Node3D point)
				continue;

			Vector3 marchable = NavigationServer3D.MapGetClosestPoint(carte, point.GlobalPosition);
			points.Add(new Vector3(marchable.X, point.GlobalPosition.Y, marchable.Z));
		}

		return [.. points];
	}
}
