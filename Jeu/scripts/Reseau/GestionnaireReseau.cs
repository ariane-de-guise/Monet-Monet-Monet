using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Connexion réseau de la partie (GDD p. 10) : un joueur héberge la partie avec ENet et l'autre la
/// rejoint en entrant l'adresse IP de l'hôte. Ce nœud ne contient aucune règle de jeu : il gère
/// seulement le pair réseau et traduit les événements de connexion en signaux.
/// </summary>
public partial class GestionnaireReseau : Node
{
	/// <summary> Identifiant réseau de l'hôte, qui agit comme serveur. </summary>
	public const long IdentifiantHote = 1;

	/// <summary> Hôte seulement : un autre joueur vient de se connecter. </summary>
	[Signal] public delegate void PairConnecteEventHandler(long identifiant);

	/// <summary> Hôte seulement : un joueur s'est déconnecté. </summary>
	[Signal] public delegate void PairDeconnecteEventHandler(long identifiant);

	/// <summary> Client seulement : la connexion à l'hôte a réussi. </summary>
	[Signal] public delegate void ConnexionReussieEventHandler();

	/// <summary> Client seulement : l'hôte n'a pas pu être joint. </summary>
	[Signal] public delegate void ConnexionEchoueeEventHandler();

	/// <summary> Client seulement : la connexion avec l'hôte a été perdue. </summary>
	[Signal] public delegate void HoteDeconnecteEventHandler();

	[Export(PropertyHint.Range, "1024,65535,1")] public int Port { get; set; } = 7777;

	/// <summary>
	/// Une partie oppose deux joueurs, donc un seul client. L'hôte accepte une connexion de plus pour
	/// pouvoir refuser aussitôt un joueur de trop (<see cref="Expulser"/>) : sinon ENet l'ignore et il
	/// attend la fin du délai de connexion sans explication.
	/// </summary>
	[Export(PropertyHint.Range, "1,4,1")] public int NombreMaxClients { get; set; } = 2;

	/// <summary> Vrai lorsqu'une partie est hébergée ou rejointe. </summary>
	public bool EstConnecte => Multiplayer.MultiplayerPeer is ENetMultiplayerPeer;

	public override void _Ready()
	{
		Multiplayer.PeerConnected += SurPairConnecte;
		Multiplayer.PeerDisconnected += SurPairDeconnecte;
		Multiplayer.ConnectedToServer += SurConnexionReussie;
		Multiplayer.ConnectionFailed += SurConnexionEchouee;
		Multiplayer.ServerDisconnected += SurHoteDeconnecte;
	}

	public override void _ExitTree()
	{
		Multiplayer.PeerConnected -= SurPairConnecte;
		Multiplayer.PeerDisconnected -= SurPairDeconnecte;
		Multiplayer.ConnectedToServer -= SurConnexionReussie;
		Multiplayer.ConnectionFailed -= SurConnexionEchouee;
		Multiplayer.ServerDisconnected -= SurHoteDeconnecte;
	}

	public Error Heberger()
	{
		ENetMultiplayerPeer pair = new();
		Error resultat = pair.CreateServer(Port, NombreMaxClients);
		if (resultat == Error.Ok)
			Multiplayer.MultiplayerPeer = pair;
		return resultat;
	}

	/// <summary> La réussite de la connexion est annoncée plus tard par <see cref="ConnexionReussie"/>. </summary>
	public Error Rejoindre(string adresse)
	{
		ENetMultiplayerPeer pair = new();
		Error resultat = pair.CreateClient(adresse, Port);
		if (resultat == Error.Ok)
			Multiplayer.MultiplayerPeer = pair;
		return resultat;
	}

	/// <summary>
	/// Hôte : déconnecte un joueur, par exemple arrivé après le départ de la partie. La déconnexion
	/// attend l'image suivante, pour ne pas couper les envois que Godot fait au joueur qui vient d'arriver.
	/// </summary>
	public void Expulser(long identifiant)
	{
		if (Multiplayer.IsServer())
			Callable.From(() => Multiplayer.MultiplayerPeer?.DisconnectPeer((int)identifiant)).CallDeferred();
	}

	/// <summary> Ferme la connexion et revient au mode hors ligne. </summary>
	public void Fermer()
	{
		Multiplayer.MultiplayerPeer?.Close();
		Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();
	}

	/// <summary> Adresses IPv4 locales de cet ordinateur, à communiquer à l'autre joueur. </summary>
	public static IEnumerable<string> AdressesLocales() => IP.GetLocalAddresses()
		.Where(adresse => adresse.Contains('.') && !adresse.StartsWith("127.") && !adresse.StartsWith("169.254."));

	private void SurPairConnecte(long identifiant)
	{
		if (Multiplayer.IsServer())
			EmitSignal(SignalName.PairConnecte, identifiant);
	}

	private void SurPairDeconnecte(long identifiant)
	{
		if (Multiplayer.IsServer())
			EmitSignal(SignalName.PairDeconnecte, identifiant);
	}

	private void SurConnexionReussie() => EmitSignal(SignalName.ConnexionReussie);

	private void SurConnexionEchouee()
	{
		Fermer();
		EmitSignal(SignalName.ConnexionEchouee);
	}

	private void SurHoteDeconnecte()
	{
		Fermer();
		EmitSignal(SignalName.HoteDeconnecte);
	}
}
