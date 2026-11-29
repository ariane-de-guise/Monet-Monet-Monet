using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Clic gauche (GDD p. 9) : pousse le joueur à portée, sinon vole l'œuvre à portée. Le joueur local
/// envoie une demande ; l'hôte la valide puis l'applique chez tous les peers. Deux demandes pour la
/// même œuvre : la première reçue retire l'œuvre, la seconde est donc refusée.
/// </summary>
public partial class Interaction : Node
{
	[Signal] public delegate void OeuvreVoleeEventHandler(Node oeuvre);
	[Signal] public delegate void JoueurPousseEventHandler(Joueur victime);
	[Signal] public delegate void VolRefuseEventHandler(string message);

	[Export] public Joueur Joueur { get; set; } = null!;
	[Export] public EntreesJoueur Entrees { get; set; } = null!;
	[Export] public Area3D ZonePortee { get; set; } = null!;

	/// <summary> GDD p. 9 : un joueur poussé est immobilisé 3 secondes. </summary>
	[Export] public double DureePoussee { get; set; } = 3.0;

	/// <summary> Distance horizontale acceptée par l'hôte : la zone de portée, plus une marge pour le réseau. </summary>
	[Export] public float PorteeValidation { get; set; } = 2.5f;

	/// <summary>
	/// Le serveur a l'autorité de ce nœud, même si le voleur appartient à son joueur : seul le serveur peut
	/// diffuser ses décisions (RPC en mode Authority). Appelé après le _EnterTree du joueur, qui donne
	/// l'autorité de tous ses enfants à son peer.
	/// </summary>
	public override void _EnterTree() => SetMultiplayerAuthority((int)GestionnaireReseau.IdentifiantHote);

	public override void _Ready() => Entrees.InteractionDemandee += Interagir;

	private void Interagir()
	{
		if (!Joueur.EstEnJeu || Joueur.Immobilisation.EstActive)
			return;

		Joueur? victime = PlusProche(ZonePortee.GetOverlappingBodies().OfType<Joueur>().Where(PeutEtrePousse));
		if (victime != null)
		{
			RpcId(GestionnaireReseau.IdentifiantHote, MethodName.DemanderPoussee, victime.IdentifiantReseau);
			return;
		}

		Node3D? oeuvre = PlusProche(OeuvresDisponibles());
		if (oeuvre != null)
			RpcId(GestionnaireReseau.IdentifiantHote, MethodName.DemanderVol, oeuvre.GetPath());
	}

	private bool PeutEtrePousse(Joueur autre) => autre != Joueur && autre.EstEnJeu && !autre.Immobilisation.EstActive;

	private IEnumerable<Node3D> OeuvresDisponibles() => ZonePortee.GetOverlappingBodies()
		.Concat<Node3D>(ZonePortee.GetOverlappingAreas())
		.Select(TrouverOeuvre)
		.OfType<Node3D>()
		.Where(noeud => noeud is IOeuvreVolable { EstDisponible: true });

	private T? PlusProche<T>(IEnumerable<T> noeuds) where T : Node3D =>
		noeuds.MinBy(noeud => Joueur.GlobalPosition.DistanceSquaredTo(noeud.GlobalPosition));

	/// <summary> L'œuvre est le corps détecté ou un de ses parents. </summary>
	private static Node? TrouverOeuvre(Node? noeud)
	{
		while (noeud != null && noeud is not IOeuvreVolable)
			noeud = noeud.GetParent();
		return noeud;
	}

	// ----- Validation par l'hôte -----

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void DemanderPoussee(long identifiantVictime)
	{
		if (!DemandeValide())
			return;

		var victime = Joueur.GetParent().GetNodeOrNull<Joueur>(identifiantVictime.ToString());
		if (victime == null || victime == Joueur || !victime.EstEnJeu || !EstAPortee(victime.PositionValidee.Position))
			return;

		// Faux si la victime est déjà immobilisée (GDD p. 11).
		if (victime.Immobilisation.ImmobiliserPourTous(DureePoussee, CauseImmobilisation.Poussee))
			Rpc(MethodName.ConfirmerPoussee, identifiantVictime);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void DemanderVol(NodePath cheminOeuvre)
	{
		if (!DemandeValide() || GetNodeOrNull(cheminOeuvre) is not Node3D noeud || noeud is not IOeuvreVolable oeuvre
			|| !EstAPortee(noeud.GlobalPosition))
			return;

		if (!oeuvre.EstDisponible)
			RpcId(Joueur.IdentifiantReseau, MethodName.AnnoncerRefus, "Cette œuvre a déjà été volée");
		else if (Joueur.InventaireJoueur?.PeutAjouter(oeuvre) == false)
			RpcId(Joueur.IdentifiantReseau, MethodName.AnnoncerRefus, "Inventaire plein");
		else
			Rpc(MethodName.ConfirmerVol, cheminOeuvre);
	}

	/// <summary> Seul l'hôte traite la demande, et seulement si elle vient du joueur qui contrôle ce voleur. </summary>
	private bool DemandeValide()
	{
		if (!Multiplayer.IsServer())
			return false;

		long auteur = Multiplayer.GetRemoteSenderId();
		if (auteur == 0)
			auteur = Multiplayer.GetUniqueId();
		return auteur == Joueur.IdentifiantReseau && Joueur.EstEnJeu && !Joueur.Immobilisation.EstActive;
	}

	private bool EstAPortee(Vector3 cible)
	{
		Vector3 ecart = cible - Joueur.PositionValidee.Position;
		return new Vector2(ecart.X, ecart.Z).Length() <= PorteeValidation;
	}

	// ----- Décisions de l'hôte, appliquées chez tous les peers -----

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void ConfirmerPoussee(long identifiantVictime)
	{
		Joueur.Animations.DonnerCoupDePoing();
		EmitSignal(SignalName.JoueurPousse, Joueur.GetParent().GetNode<Joueur>(identifiantVictime.ToString()));
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void ConfirmerVol(NodePath cheminOeuvre)
	{
		if (GetNodeOrNull(cheminOeuvre) is not IOeuvreVolable oeuvre)
			return;

		oeuvre.Retirer();
		Joueur.InventaireJoueur?.Ajouter(oeuvre);
		EmitSignal(SignalName.OeuvreVolee, (Node)oeuvre);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void AnnoncerRefus(string message) => EmitSignal(SignalName.VolRefuse, message);
}
