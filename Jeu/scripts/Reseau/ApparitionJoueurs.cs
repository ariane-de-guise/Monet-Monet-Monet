using Godot;
using Godot.Collections;

/// <summary>
/// Fait apparaître les voleurs chez les deux joueurs (MultiplayerSpawner). L'hôte appelle
/// <see cref="FaireApparaitre"/> ; le spawner rejoue la même fonction chez le client avec les mêmes
/// données. Chaque voleur porte comme nom l'identifiant réseau de son joueur, qui en a l'autorité :
/// son déplacement et ses animations sont ensuite répliqués par son MultiplayerSynchronizer.
/// </summary>
public partial class ApparitionJoueurs : MultiplayerSpawner
{
	[Export] public PackedScene SceneJoueur { get; set; } = null!;

	/// <summary> Modèle de chaque voleur, dans l'ordre d'arrivée des joueurs (Clovis, puis Agnès). </summary>
	[Export] public Array<PackedScene> ModelesVoleurs { get; set; } = new();

	/// <summary> Ses enfants sont les points d'apparition des voleurs, dans le même ordre. </summary>
	[Export] public Node3D PointsApparition { get; set; } = null!;

	private Node _conteneur = null!;

	public override void _Ready()
	{
		_conteneur = GetNode(SpawnPath);
		SpawnFunction = Callable.From<Variant, Node>(CreerJoueur);
	}

	/// <summary> Hôte seulement. </summary>
	/// <param name="ordre"> Ordre d'arrivée du joueur : choisit son modèle et son point d'apparition. </param>
	public void FaireApparaitre(long identifiant, int ordre)
	{
		if (!Multiplayer.IsServer() || TrouverJoueur(identifiant) != null) return;

		Spawn(new Array { identifiant, ordre });
	}

	/// <summary> Hôte seulement : le spawner retire aussi le voleur chez le client. </summary>
	public void Retirer(long identifiant)
	{
		if (Multiplayer.IsServer())
			TrouverJoueur(identifiant)?.QueueFree();
	}

	public Joueur? TrouverJoueur(long identifiant) =>
		_conteneur.GetNodeOrNull<Joueur>(identifiant.ToString());

	public Joueur? JoueurLocal => TrouverJoueur(Multiplayer.GetUniqueId());

	public Array<Joueur> Joueurs()
	{
		Array<Joueur> joueurs = new();
		foreach (Node enfant in _conteneur.GetChildren())
		{
			if (enfant is Joueur joueur && !joueur.IsQueuedForDeletion())
				joueurs.Add(joueur);
		}
		return joueurs;
	}

	private Node CreerJoueur(Variant donnees)
	{
		Array valeurs = donnees.AsGodotArray();
		long identifiant = valeurs[0].AsInt64();
		int ordre = valeurs[1].AsInt32();

		Joueur joueur = SceneJoueur.Instantiate<Joueur>();
		joueur.Name = identifiant.ToString();
		RemplacerModele(joueur, ordre);

		int nombrePoints = PointsApparition.GetChildCount();
		if (nombrePoints > 0)
		{
			Transform3D point = PointsApparition.GetChild<Node3D>(ordre % nombrePoints).GlobalTransform;
			joueur.Transform = new Transform3D(point.Basis.Orthonormalized(), point.Origin);
		}

		// L'autorité s'applique aussi aux enfants, dont le MultiplayerSynchronizer.
		joueur.SetMultiplayerAuthority((int)identifiant);
		// Les commandes sont activées au départ de la partie, et seulement pour le joueur local.
		joueur.GetNode<EntreesJoueur>("EntreesJoueur").ControleLocal = false;
		return joueur;
	}

	/// <summary> Remplace le voleur de la scène du joueur, avant son entrée dans l'arbre. </summary>
	private void RemplacerModele(Joueur joueur, int ordre)
	{
		if (ModelesVoleurs.Count == 0) return;

		Node3D modele = joueur.GetNode<Node3D>("Modele");
		Node ancien = modele.GetNode("Voleur");
		modele.RemoveChild(ancien);
		ancien.Free();

		Node3D voleur = ModelesVoleurs[ordre % ModelesVoleurs.Count].Instantiate<Node3D>();
		voleur.Name = "Voleur";
		modele.AddChild(voleur);
	}
}
