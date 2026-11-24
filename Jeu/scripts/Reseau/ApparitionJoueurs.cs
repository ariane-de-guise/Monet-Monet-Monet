using System.Collections.Generic;
using System.Linq;
using Godot;
using Godot.Collections;

/// <summary>
/// Fait apparaître les voleurs chez tous les peers. Chaque voleur porte comme nom l'identifiant de
/// son joueur, qui en a l'autorité. La fonction d'apparition choisit son modèle (Clovis ou Agnès)
/// et son point d'apparition selon l'ordre d'arrivée.
/// </summary>
public partial class ApparitionJoueurs : MultiplayerSpawner
{
	[Export] public PackedScene SceneJoueur { get; set; } = null!;
	[Export] public Array<PackedScene> ModelesVoleurs { get; set; } = new();
	[Export] public Node3D PointsApparition { get; set; } = null!;

	public IEnumerable<Joueur> Joueurs =>
		GetNode(SpawnPath).GetChildren().OfType<Joueur>().Where(joueur => !joueur.IsQueuedForDeletion());

	public override void _Ready() => SpawnFunction = Callable.From<Variant, Node>(CreerJoueur);

	public Joueur? TrouverJoueur(long identifiant) =>
		GetNode(SpawnPath).GetNodeOrNull<Joueur>(identifiant.ToString());

	public void FaireApparaitre(long identifiant)
	{
		if (Multiplayer.IsServer() && TrouverJoueur(identifiant) == null)
			Spawn(new Array { identifiant, Joueurs.Count() });
	}

	public void Retirer(long identifiant) => TrouverJoueur(identifiant)?.QueueFree();

	private Node CreerJoueur(Variant donnees)
	{
		long identifiant = donnees.AsGodotArray()[0].AsInt64();
		int ordre = donnees.AsGodotArray()[1].AsInt32();

		var joueur = SceneJoueur.Instantiate<Joueur>();
		joueur.Name = identifiant.ToString();
		joueur.Transform = PointsApparition.GetChild<Node3D>(ordre).GlobalTransform;
		RemplacerModele(joueur, ModelesVoleurs[ordre]);
		// Après le remplacement du modèle : l'autorité ne s'applique qu'aux enfants déjà présents.
		joueur.SetMultiplayerAuthority((int)identifiant);
		return joueur;
	}

	private static void RemplacerModele(Joueur joueur, PackedScene modele)
	{
		var conteneur = joueur.GetNode<Node3D>("Modele");
		Node ancien = conteneur.GetNode("Voleur");
		conteneur.RemoveChild(ancien);
		ancien.Free();

		Node voleur = modele.Instantiate();
		voleur.Name = "Voleur";
		conteneur.AddChild(voleur);
	}
}
