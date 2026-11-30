using System.Collections.Generic;
using Godot;

/// <summary>
/// Autoload qui centralise la connexion ENet (GDD p. 10) : héberger, rejoindre ou quitter une partie.
/// Il ne contient aucune règle de jeu.
/// </summary>
public partial class GestionnaireReseau : Node
{
	public const long IdentifiantHote = 1;

	/// <summary> Adresses de cet ordinateur seul (boucle locale), inutiles à l'adversaire. </summary>
	private const string PrefixeBoucleLocale = "127.";

	/// <summary> Adresses attribuées faute de réseau configuré (lien local), injoignables en général. </summary>
	private const string PrefixeLienLocal = "169.254.";

	[Signal] public delegate void PairConnecteEventHandler(long identifiant);
	[Signal] public delegate void PairDeconnecteEventHandler(long identifiant);
	[Signal] public delegate void ConnexionReussieEventHandler();
	[Signal] public delegate void ConnexionEchoueeEventHandler();
	[Signal] public delegate void HoteDeconnecteEventHandler();

	[Export] public int Port { get; set; } = 7777;

	/// <summary> Une place de plus que l'adversaire attendu, pour pouvoir refuser un joueur de trop. </summary>
	[Export] public int NombreMaxClients { get; set; } = 2;

	public static GestionnaireReseau Instance { get; private set; } = null!;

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
		ENetMultiplayerPeer pair = new();
		Error erreur = pair.CreateServer(Port, NombreMaxClients);
		if (erreur != Error.Ok)
			return erreur;

		Multiplayer.MultiplayerPeer = pair;
		return Error.Ok;
	}

	public Error Rejoindre(string adresse)
	{
		ENetMultiplayerPeer pair = new();
		Error erreur = pair.CreateClient(adresse, Port);
		if (erreur != Error.Ok)
			return erreur;

		Multiplayer.MultiplayerPeer = pair;
		return Error.Ok;
	}

	public void Fermer()
	{
		if (Multiplayer.MultiplayerPeer != null)
			Multiplayer.MultiplayerPeer.Close();
		Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();
	}

	/// <summary> Client : quitte la partie comme si l'hôte s'était déconnecté. </summary>
	public void QuitterSurRefus() => SurHoteDeconnecte();

	/// <summary> Adresses IPv4 de cet ordinateur que l'adversaire peut utiliser pour le rejoindre. </summary>
	public static List<string> AdressesLocales()
	{
		List<string> adresses = new();
		foreach (string adresse in IP.GetLocalAddresses())
		{
			bool ipv4 = adresse.Contains('.');
			if (ipv4 && !adresse.StartsWith(PrefixeBoucleLocale) && !adresse.StartsWith(PrefixeLienLocal))
				adresses.Add(adresse);
		}
		return adresses;
	}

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
