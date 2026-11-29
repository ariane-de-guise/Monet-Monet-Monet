using System.Collections.Generic;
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
	[Export] public PackedScene SceneGarde { get; set; } = null!;

	[ExportGroup("Composants")]
	[Export] public Partie Partie { get; set; } = null!;

	/// <summary> Un nœud par parcours ; ses enfants (des Marker3D posés au sol) sont les points de passage, dans l'ordre. </summary>
	[Export] public Array<Node3D> Parcours { get; set; } = new();

	private Node Conteneur => GetNode(SpawnPath);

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

	private void SurPartieDemarree(ParametresDifficulte parametres)
	{
		if (!Multiplayer.IsServer())
			return;

		for (int i = 0; i < parametres.NombreGardes; i++)
			Creer(i, parametres.MultiplicateurVitesseGardes);
	}

	private void Creer(int numero, float multiplicateurVitesse)
	{
		Node3D[] points = PointsDuParcours(Parcours[numero % Parcours.Count]);
		Garde garde = SceneGarde.Instantiate<Garde>();
		garde.Name = $"Garde{numero}";
		// Placé avant l'ajout : la position de départ est envoyée avec l'apparition.
		garde.Position = points[0].GlobalPosition;
		garde.Initialiser(Partie, points, multiplicateurVitesse);
		Conteneur.AddChild(garde, true);
	}

	private void SurPartieTerminee(ResultatPartie resultat, bool sorti, int valeurButin, string raison)
	{
		if (!Multiplayer.IsServer())
			return;

		foreach (Node noeud in Conteneur.GetChildren())
		{
			if (noeud is Garde garde)
				garde.Arreter();
		}
	}

	/// <summary> Points de passage du parcours : ses enfants (Marker3D posés au sol), dans l'ordre. </summary>
	private static Node3D[] PointsDuParcours(Node3D parcours)
	{
		List<Node3D> points = new();
		foreach (Node enfant in parcours.GetChildren())
		{
			if (enfant is Node3D point)
				points.Add(point);
		}

		return points.ToArray();
	}
}
