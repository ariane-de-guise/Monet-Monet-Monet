using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Autoload qui centralise la connexion ENet (GDD p. 10) : héberger, rejoindre ou quitter une partie.
/// Il ne contient aucune règle de jeu.
/// </summary>
public partial class GestionnaireReseau : Node
{
	public const long IdentifiantHote = 1;

	public static GestionnaireReseau Instance { get; private set; } = null!;

	[Signal] public delegate void PairConnecteEventHandler(long identifiant);
	[Signal] public delegate void PairDeconnecteEventHandler(long identifiant);
	[Signal] public delegate void ConnexionReussieEventHandler();
	[Signal] public delegate void ConnexionEchoueeEventHandler();
	[Signal] public delegate void HoteDeconnecteEventHandler();

	[Export] public int Port { get; set; } = 7777;

	/// <summary> Une place de plus que l'adversaire attendu, pour pouvoir refuser un joueur de trop. </summary>
	[Export] public int NombreMaxClients { get; set; } = 2;

	public override void _Ready()
	{
		Instance = this;
		Multiplayer.PeerConnected += SurPairConnecte;
		Multiplayer.PeerDisconnected += SurPairDeconnecte;
		Multiplayer.ConnectedToServer += SurConnexionReussie;
		Multiplayer.ConnectionFailed += SurConnexionEchouee;
		Multiplayer.ServerDisconnected += SurHoteDeconnecte;
	}

	public Error Heberger()
	{
		var pair = new ENetMultiplayerPeer();
		Error erreur = pair.CreateServer(Port, NombreMaxClients);
		if (erreur != Error.Ok)
			return erreur;

		Multiplayer.MultiplayerPeer = pair;
		return Error.Ok;
	}

	public Error Rejoindre(string adresse)
	{
		var pair = new ENetMultiplayerPeer();
		Error erreur = pair.CreateClient(adresse, Port);
		if (erreur != Error.Ok)
			return erreur;

		Multiplayer.MultiplayerPeer = pair;
		return Error.Ok;
	}

	public void Fermer()
	{
		Multiplayer.MultiplayerPeer?.Close();
		Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();
	}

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

	/// <summary> Client : quitte la partie comme si l'hôte s'était déconnecté. </summary>
	public void QuitterSurRefus() => SurHoteDeconnecte();

	private void SurHoteDeconnecte()
	{
		Fermer();
		EmitSignal(SignalName.HoteDeconnecte);
	}
}
