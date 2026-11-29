using System.Collections.Generic;
using System.Linq;
using Godot;
using Godot.Collections;

/// <summary>
/// Fait apparaître les voleurs (cours 11, MultiplayerSpawner) : le serveur instancie la scène du voleur,
/// la nomme d'après l'identifiant du peer et l'ajoute sous le chemin d'apparition ; le spawner la
/// recrée chez l'autre peer. L'hôte joue Clovis, son adversaire Agnès.
/// <para>
/// L'hôte admet aussi les joueurs qui se connectent : seulement pendant l'attente (<see cref="Partie"/>) et
/// tant qu'il reste une place. Quand tous les voleurs sont là, <see cref="SignalName.SalleComplete"/> lance la partie.
/// </para>
/// </summary>
public partial class ApparitionJoueurs : MultiplayerSpawner
{
	/// <summary> Émis chez l'hôte quand tous les voleurs attendus sont arrivés. </summary>
	[Signal] public delegate void SalleCompleteEventHandler();

	[Export] public int NombreJoueurs { get; set; } = 2;

	/// <summary> Une scène par voleur, dans l'ordre d'arrivée. Elles sont aussi listées dans les scènes instanciables. </summary>
	[Export] public Array<PackedScene> ScenesVoleurs { get; set; } = new();

	[ExportGroup("Composants")]
	[Export] public Partie Partie { get; set; } = null!;

	/// <summary> Un point d'apparition par voleur, dans l'ordre d'arrivée. </summary>
	[Export] public Node3D PointsApparition { get; set; } = null!;

	public IEnumerable<Joueur> Joueurs =>
		GetNode(SpawnPath).GetChildren().OfType<Joueur>().Where(joueur => !joueur.IsQueuedForDeletion());

	public override void _Ready()
	{
		Spawned += SurVoleurRecu;
		GestionnaireReseau.Instance.PairConnecte += SurPairConnecte;
	}

	public override void _ExitTree() => GestionnaireReseau.Instance.PairConnecte -= SurPairConnecte;

	public Joueur? TrouverJoueur(long identifiant) =>
		GetNode(SpawnPath).GetNodeOrNull<Joueur>(identifiant.ToString());

	/// <summary> Serveur seulement : crée le voleur du peer. </summary>
	public void FaireApparaitre(long identifiant)
	{
		if (!Multiplayer.IsServer() || TrouverJoueur(identifiant) != null)
			return;

		int ordre = Joueurs.Count();
		Joueur joueur = ScenesVoleurs[ordre].Instantiate<Joueur>();
		// Le nom donne l'autorité du voleur (Joueur._EnterTree) et doit être le même chez tous les peers.
		joueur.Name = identifiant.ToString();
		joueur.Position = PointApparition(ordre);
		GetNode(SpawnPath).AddChild(joueur, true);
	}

	public void Retirer(long identifiant)
	{
		Joueur? joueur = TrouverJoueur(identifiant);
		if (joueur != null)
			joueur.QueueFree();
	}

	/// <summary> Hôte : un joueur arrive pendant l'attente et prend la place libre ; sinon il est refusé. </summary>
	private void SurPairConnecte(long identifiant)
	{
		if (Partie.Etat != EtatPartie.EnAttente || Joueurs.Count() >= NombreJoueurs)
		{
			RpcId(identifiant, MethodName.RefuserConnexion);
			return;
		}

		FaireApparaitre(identifiant);
		if (Joueurs.Count() == NombreJoueurs)
			EmitSignal(SignalName.SalleComplete);
	}

	/// <summary> Client : la partie est déjà commencée ou complète, il se déconnecte lui-même. </summary>
	[Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void RefuserConnexion() => GestionnaireReseau.Instance.QuitterSurRefus();

	/// <summary>
	/// Client : place le voleur que le spawner vient de recréer. Le synchroniseur n'envoie à l'apparition que
	/// les propriétés dont le serveur a l'autorité ; la position du voleur du client ne lui arriverait donc pas.
	/// </summary>
	private void SurVoleurRecu(Node noeud)
	{
		Joueur voleur = (Joueur)noeud;
		voleur.Position = PointApparition(voleur.GetIndex());
	}

	private Vector3 PointApparition(int ordre) => PointsApparition.GetChild<Node3D>(ordre).GlobalPosition;
}
