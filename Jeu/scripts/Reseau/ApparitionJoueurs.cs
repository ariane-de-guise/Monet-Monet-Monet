using System.Collections.Generic;
using System.Linq;
using Godot;
using Godot.Collections;

/// <summary>
/// Fait apparaître les voleurs (cours 11, MultiplayerSpawner) : le serveur instancie la scène du voleur,
/// la nomme d'après l'identifiant du peer et l'ajoute sous le chemin d'apparition ; le spawner la
/// recrée chez l'autre peer. L'hôte joue Clovis, son adversaire Agnès.
/// </summary>
public partial class ApparitionJoueurs : MultiplayerSpawner
{
	/// <summary> Une scène par voleur, dans l'ordre d'arrivée. Elles sont aussi listées dans les scènes instanciables. </summary>
	[Export] public Array<PackedScene> ScenesVoleurs { get; set; } = new();

	/// <summary> Un point d'apparition par voleur, dans l'ordre d'arrivée. </summary>
	[Export] public Node3D PointsApparition { get; set; } = null!;

	public override void _Ready() => Spawned += SurVoleurRecu;

	public IEnumerable<Joueur> Joueurs =>
		GetNode(SpawnPath).GetChildren().OfType<Joueur>().Where(joueur => !joueur.IsQueuedForDeletion());

	public Joueur? TrouverJoueur(long identifiant) =>
		GetNode(SpawnPath).GetNodeOrNull<Joueur>(identifiant.ToString());

	/// <summary> Serveur seulement : crée le voleur du peer. </summary>
	public void FaireApparaitre(long identifiant)
	{
		if (!Multiplayer.IsServer() || TrouverJoueur(identifiant) != null)
			return;

		int ordre = Joueurs.Count();
		var joueur = ScenesVoleurs[ordre].Instantiate<Joueur>();
		// Le nom donne l'autorité du voleur (Joueur._EnterTree) et doit être le même chez tous les peers.
		joueur.Name = identifiant.ToString();
		joueur.Position = PointApparition(ordre);
		GetNode(SpawnPath).AddChild(joueur, true);
	}

	/// <summary>
	/// Client : place le voleur que le spawner vient de recréer. Le synchroniseur n'envoie à l'apparition que
	/// les propriétés dont le serveur a l'autorité ; la position du voleur du client ne lui arriverait donc pas.
	/// </summary>
	private void SurVoleurRecu(Node voleur) => ((Joueur)voleur).Position = PointApparition(voleur.GetIndex());

	private Vector3 PointApparition(int ordre) => PointsApparition.GetChild<Node3D>(ordre).GlobalPosition;

	public void Retirer(long identifiant) => TrouverJoueur(identifiant)?.QueueFree();
}
