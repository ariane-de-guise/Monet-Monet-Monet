using System.Linq;
using Godot;

/// <summary>
/// Clic gauche du voleur (GDD p. 9-12) : pousse le joueur devant soi, sinon prend l'œuvre devant soi.
/// Si un joueur et une œuvre sont tous deux à portée, la poussée a priorité ; une fois l'adversaire
/// étourdi, le clic suivant prend l'œuvre.
/// <para>
/// Le joueur local envoie une demande à l'hôte, qui la valide (GDD p. 10) : distance, immobilisation,
/// disponibilité de l'œuvre et capacité de l'inventaire. Si deux joueurs demandent la même œuvre, le
/// premier reconnu par l'hôte l'obtient, car l'œuvre est retirée avant le traitement de la seconde demande.
/// </para>
/// </summary>
public partial class Interaction : Node
{
	/// <summary> L'hôte a confirmé le vol : l'œuvre est retirée du musée et ajoutée à l'inventaire. </summary>
	[Signal] public delegate void OeuvreVoleeEventHandler(Node oeuvre);

	/// <summary> L'hôte a confirmé que ce voleur a poussé un autre joueur. </summary>
	[Signal] public delegate void JoueurPousseEventHandler(Joueur victime);

	/// <summary> Joueur local seulement : l'hôte a refusé le vol (ex. : « Inventaire plein »). </summary>
	[Signal] public delegate void VolRefuseEventHandler(string message);

	private const string MessageInventairePlein = "Inventaire plein";
	private const string MessageOeuvreIndisponible = "Cette œuvre a déjà été volée";

	/// <summary> GDD p. 9 : un joueur poussé est immobilisé pendant 3 secondes. </summary>
	[Export(PropertyHint.Range, "0,10,0.5,suffix:s")] public double DureePoussee { get; set; } = 3.0;

	/// <summary> Marge ajoutée à la portée par l'hôte, pour l'écart de position dû au réseau. </summary>
	[Export(PropertyHint.Range, "0,3,0.1,suffix:m")] public float ToleranceReseau { get; set; } = 1.0f;

	[ExportGroup("Composants")]
	[Export] public Joueur Joueur { get; set; } = null!;
	[Export] public EntreesJoueur Entrees { get; set; } = null!;

	/// <summary>
	/// Zone devant le voleur qui détecte les joueurs et les œuvres à portée : une capsule verticale,
	/// pour atteindre aussi les tableaux accrochés au mur.
	/// </summary>
	[Export] public Area3D ZonePortee { get; set; } = null!;

	private float _porteeMaximale;

	public override void _Ready()
	{
		Entrees.InteractionDemandee += Interagir;
		_porteeMaximale = CalculerPorteeMaximale();
	}

	public override void _ExitTree() => Entrees.InteractionDemandee -= Interagir;

	// ----- Joueur local -----

	private void Interagir()
	{
		if (!Joueur.EstEnJeu || Joueur.Immobilisation.EstActive) return;

		Joueur? victime = JoueurAPortee();
		if (victime != null)
		{
			RpcId(GestionnaireReseau.IdentifiantHote, MethodName.DemanderPoussee, victime.IdentifiantReseau);
			return;
		}

		Node? oeuvre = OeuvreAPortee();
		if (oeuvre != null)
			RpcId(GestionnaireReseau.IdentifiantHote, MethodName.DemanderVol, oeuvre.GetPath());
	}

	/// <summary> Joueur le plus proche qui peut être poussé : un joueur déjà immobilisé est ignoré. </summary>
	private Joueur? JoueurAPortee()
	{
		Joueur? plusProche = null;
		float distanceMin = float.MaxValue;
		foreach (Node3D corps in ZonePortee.GetOverlappingBodies())
		{
			if (corps is not Joueur autre || autre == Joueur || !autre.EstEnJeu || autre.Immobilisation.EstActive)
				continue;

			float distance = Joueur.GlobalPosition.DistanceSquaredTo(autre.GlobalPosition);
			if (distance < distanceMin)
			{
				distanceMin = distance;
				plusProche = autre;
			}
		}
		return plusProche;
	}

	/// <summary>
	/// Œuvre disponible la plus proche. Elle peut être détectée par un corps physique ou une Area3D
	/// sur la couche « oeuvres » (les StaticBody3D sont détectés grâce au réglage de Jolt
	/// « areas_detect_static_bodies » du projet).
	/// </summary>
	private Node? OeuvreAPortee()
	{
		Node? plusProche = null;
		float distanceMin = float.MaxValue;
		foreach (Node3D detecte in ZonePortee.GetOverlappingBodies().Concat<Node3D>(ZonePortee.GetOverlappingAreas()))
		{
			Node? oeuvre = TrouverOeuvre(detecte);
			if (oeuvre is not IOeuvreVolable { EstDisponible: true }) continue;

			float distance = Joueur.GlobalPosition.DistanceSquaredTo(detecte.GlobalPosition);
			if (distance < distanceMin)
			{
				distanceMin = distance;
				plusProche = oeuvre;
			}
		}
		return plusProche;
	}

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
		if (!Multiplayer.IsServer() || !DemandeVientDuVoleur() || !PeutAgir()) return;

		Joueur? victime = Joueur.GetParent().GetNodeOrNull<Joueur>(identifiantVictime.ToString());
		if (victime == null || victime == Joueur || !victime.EstEnJeu || !EstAPortee(victime.PositionValidee.Position))
			return;

		// Faux si la victime est déjà immobilisée : elle ne peut pas être poussée de nouveau (GDD p. 11).
		if (victime.Immobilisation.ImmobiliserPourTous(DureePoussee))
			Rpc(MethodName.ConfirmerPoussee, identifiantVictime);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void DemanderVol(NodePath cheminOeuvre)
	{
		if (!Multiplayer.IsServer() || !DemandeVientDuVoleur() || !PeutAgir()) return;

		Node? noeud = GetNodeOrNull(cheminOeuvre);
		if (noeud is not IOeuvreVolable oeuvre || noeud is not Node3D position3D
			|| !EstAPortee(position3D.GlobalPosition))
			return;

		if (!oeuvre.EstDisponible)
			RefuserVol(MessageOeuvreIndisponible);
		else if (Joueur.InventaireJoueur != null && !Joueur.InventaireJoueur.PeutAjouter(oeuvre))
			RefuserVol(MessageInventairePlein);
		else
			Rpc(MethodName.ConfirmerVol, cheminOeuvre);
	}

	/// <summary> Une demande n'est acceptée que du joueur qui contrôle ce voleur. </summary>
	private bool DemandeVientDuVoleur() => Multiplayer.GetRemoteSenderId() == Joueur.IdentifiantReseau;

	private bool PeutAgir() => Joueur.EstEnJeu && !Joueur.Immobilisation.EstActive;

	/// <summary>
	/// Distance horizontale seulement : la hauteur d'un tableau ne doit pas le mettre hors de portée.
	/// Elle est mesurée depuis la position validée, pour qu'une téléportation ne donne pas accès à une cible.
	/// </summary>
	private bool EstAPortee(Vector3 position)
	{
		Vector3 ecart = position - Joueur.PositionValidee.Position;
		return new Vector2(ecart.X, ecart.Z).Length() <= _porteeMaximale + ToleranceReseau;
	}

	private void RefuserVol(string message)
	{
		if (Joueur.IdentifiantReseau == Multiplayer.GetUniqueId())
			AnnoncerRefus(message);
		else
			RpcId(Joueur.IdentifiantReseau, MethodName.AnnoncerRefus, message);
	}

	// ----- Décisions de l'hôte, appliquées chez les deux joueurs -----

	// AnyPeer : l'autorité de ce nœud est le joueur qui contrôle le voleur, pas l'hôte.
	// VientDeLHote() refuse tout appel qui ne vient pas de l'hôte.
	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void ConfirmerPoussee(long identifiantVictime)
	{
		if (!VientDeLHote()) return;

		// Seule l'instance qui a l'autorité sur le voleur déclenche le coup ; il est ensuite répliqué.
		Joueur.Animations.DonnerCoupDePoing();
		Joueur? victime = Joueur.GetParent().GetNodeOrNull<Joueur>(identifiantVictime.ToString());
		if (victime != null)
			EmitSignal(SignalName.JoueurPousse, victime);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void ConfirmerVol(NodePath cheminOeuvre)
	{
		if (!VientDeLHote()) return;

		Node? noeud = GetNodeOrNull(cheminOeuvre);
		if (noeud is not IOeuvreVolable oeuvre) return;

		oeuvre.Retirer();
		Joueur.InventaireJoueur?.Ajouter(oeuvre);
		EmitSignal(SignalName.OeuvreVolee, noeud);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void AnnoncerRefus(string message)
	{
		if (VientDeLHote())
			EmitSignal(SignalName.VolRefuse, message);
	}

	/// <summary> Vrai pour un RPC de l'hôte ou un appel direct (0) fait par l'hôte lui-même. </summary>
	private bool VientDeLHote()
	{
		int expediteur = Multiplayer.GetRemoteSenderId();
		return expediteur == GestionnaireReseau.IdentifiantHote || (expediteur == 0 && Multiplayer.IsServer());
	}

	/// <summary> Distance horizontale entre le voleur et le point le plus éloigné de la zone de portée. </summary>
	private float CalculerPorteeMaximale()
	{
		float portee = 0.0f;
		foreach (Node enfant in ZonePortee.GetChildren())
		{
			if (enfant is not CollisionShape3D forme) continue;

			float rayon = forme.Shape switch
			{
				SphereShape3D sphere => sphere.Radius,
				CapsuleShape3D capsule => capsule.Radius,
				_ => 0.0f,
			};
			Vector3 centre = Joueur.ToLocal(forme.GlobalPosition);
			portee = Mathf.Max(portee, new Vector2(centre.X, centre.Z).Length() + rayon);
		}
		return portee;
	}
}
