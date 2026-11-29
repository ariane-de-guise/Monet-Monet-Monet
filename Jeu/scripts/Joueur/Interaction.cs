using Godot;

/// <summary>
/// Clic gauche (GDD p. 9) : pousse le joueur à portée, sinon vole l'œuvre à portée. Le joueur local
/// envoie une demande ; l'hôte la valide puis l'applique chez tous les peers. Deux demandes pour la
/// même œuvre : la première reçue retire l'œuvre, la seconde est donc refusée.
/// </summary>
public partial class Interaction : Node
{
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

		Joueur? victime = VictimeLaPlusProche();
		if (victime != null)
		{
			RpcId(GestionnaireReseau.IdentifiantHote, MethodName.DemanderPoussee, victime.IdentifiantReseau);
			return;
		}

		Oeuvre? oeuvre = OeuvreLaPlusProche();
		if (oeuvre != null)
			RpcId(GestionnaireReseau.IdentifiantHote, MethodName.DemanderVol, oeuvre.GetPath());
	}

	/// <summary> L'autre voleur à portée, s'il peut être poussé. </summary>
	private Joueur? VictimeLaPlusProche()
	{
		Joueur? plusProche = null;
		foreach (Node3D corps in ZonePortee.GetOverlappingBodies())
		{
			if (corps is Joueur autre && autre != Joueur && autre.EstEnJeu && !autre.Immobilisation.EstActive
				&& EstPlusProche(autre, plusProche))
				plusProche = autre;
		}
		return plusProche;
	}

	/// <summary> Les œuvres sont des Area3D sur la couche « oeuvres », que la zone de portée détecte. </summary>
	private Oeuvre? OeuvreLaPlusProche()
	{
		Oeuvre? plusProche = null;
		foreach (Area3D zone in ZonePortee.GetOverlappingAreas())
		{
			if (zone is Oeuvre oeuvre && oeuvre.EstDisponible && EstPlusProche(oeuvre, plusProche))
				plusProche = oeuvre;
		}
		return plusProche;
	}

	private bool EstPlusProche(Node3D candidat, Node3D? plusProche) =>
		plusProche == null
		|| Joueur.GlobalPosition.DistanceTo(candidat.GlobalPosition) < Joueur.GlobalPosition.DistanceTo(plusProche.GlobalPosition);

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
		var oeuvre = GetNodeOrNull<Oeuvre>(cheminOeuvre);
		if (!DemandeValide() || oeuvre == null || !EstAPortee(oeuvre.GlobalPosition))
			return;

		if (!oeuvre.EstDisponible)
			RpcId(Joueur.IdentifiantReseau, MethodName.AnnoncerRefus, "Cette œuvre a déjà été volée");
		else if (!Joueur.Inventaire.PeutAjouter(oeuvre))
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

	/// <summary> Exécuté chez tous les peers : chacun joue le coup de poing de ce voleur. </summary>
	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void ConfirmerPoussee(long identifiantVictime)
	{
		Joueur.Animations.DonnerCoupDePoing();
		EmitSignal(SignalName.JoueurPousse, Joueur.GetParent().GetNode<Joueur>(identifiantVictime.ToString()));
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void ConfirmerVol(NodePath cheminOeuvre)
	{
		var oeuvre = GetNodeOrNull<Oeuvre>(cheminOeuvre);
		if (oeuvre == null)
			return;

		oeuvre.Retirer();
		Joueur.Inventaire.Ajouter(oeuvre);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void AnnoncerRefus(string message) => EmitSignal(SignalName.VolRefuse, message);
}
