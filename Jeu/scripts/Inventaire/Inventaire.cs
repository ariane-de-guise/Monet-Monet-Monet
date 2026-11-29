using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Inventaire du voleur, limité par le poids des œuvres qu'il contient (GDD, Joueur p. 9).
/// Gère le contenu, l'œuvre sélectionnée et l'ouverture ; l'affichage est confié à
/// <see cref="InterfaceInventaire"/>, qui ne fait qu'écouter les signaux.
/// <list type="bullet">
/// <item>Les vols sont validés par l'hôte dans <see cref="Interaction"/> (avec <see cref="PeutAjouter"/>)
/// puis ajoutés chez tous les peers : chaque copie de l'inventaire a donc le même contenu.</item>
/// <item>Le clic droit (<c>retirer_oeuvre</c>) retire l'œuvre sélectionnée, seulement inventaire ouvert.
/// Comme les autres actions du voleur (<see cref="Interaction"/>), le joueur local envoie une demande ;
/// l'hôte la valide puis applique le retrait chez tous les peers.</item>
/// <item>Dans la zone de sortie, les œuvres transportées sont déposées : elles restent dans le butin
/// (<see cref="ValeurTotale"/>) mais libèrent l'espace de l'inventaire.</item>
/// <item><see cref="SignalName.ContenuChange"/> est émis à chaque ajout, retrait ou dépôt (HUD, issue #37).</item>
/// </list>
/// </summary>
public partial class Inventaire : Node, IInventaire
{
	/// <summary> Émis après chaque ajout ou retrait. Lire <see cref="Oeuvres"/>, <see cref="PoidsTotal"/>, etc. </summary>
	[Signal] public delegate void ContenuChangeEventHandler();

	/// <param name="oeuvre"> Nœud de l'œuvre, qui implémente <see cref="IOeuvreVolable"/>. </param>
	[Signal] public delegate void OeuvreAjouteeEventHandler(Node oeuvre);

	/// <summary> Émis chez tous les peers, une fois l'œuvre replacée dans le musée. </summary>
	[Signal] public delegate void OeuvreRetireeEventHandler(Node oeuvre);

	/// <summary> Émis chez tous les peers quand des œuvres sont mises à l'abri dans la zone de sortie. </summary>
	[Signal] public delegate void OeuvresDeposeesEventHandler();

	/// <param name="index"> Index dans <see cref="Oeuvres"/>, ou <see cref="AucuneSelection"/>. </param>
	[Signal] public delegate void SelectionChangeEventHandler(int index);

	[Signal] public delegate void OuvertureChangeEventHandler(bool ouvert);

	public const int AucuneSelection = -1;

	[Export(PropertyHint.Range, "1,200,1,suffix:lbs")] public int CapaciteMaximale { get; set; } = 50;

	[ExportGroup("Composants")]
	[Export] public Joueur Joueur { get; set; } = null!;
	[Export] public EntreesJoueur Entrees { get; set; } = null!;

	private readonly List<IOeuvreVolable> _oeuvres = new();

	/// <summary> Œuvres mises à l'abri dans la zone de sortie : elles comptent dans le butin, pas dans le poids. </summary>
	private readonly List<IOeuvreVolable> _oeuvresDeposees = new();

	public IReadOnlyList<IOeuvreVolable> Oeuvres => _oeuvres;

	public int PoidsTotal => _oeuvres.Sum(oeuvre => oeuvre.Poids);

	public int EspaceRestant => Mathf.Max(0, CapaciteMaximale - PoidsTotal);

	public IEnumerable<IOeuvreVolable> Butin => _oeuvresDeposees.Concat(_oeuvres);

	public int ValeurTotale => Butin.Sum(oeuvre => oeuvre.Valeur);

	public int IndexSelectionne { get; private set; } = AucuneSelection;

	public IOeuvreVolable? OeuvreSelectionnee =>
		IndexSelectionne == AucuneSelection ? null : _oeuvres[IndexSelectionne];

	public bool EstOuvert { get; private set; }

	/// <summary>
	/// Le serveur a l'autorité de ce nœud, même si le voleur appartient à son joueur : seul le serveur peut
	/// diffuser ses décisions (RPC en mode Authority). Appelé après le _EnterTree du joueur, qui donne
	/// l'autorité de tous ses enfants à son peer.
	/// </summary>
	public override void _EnterTree() => SetMultiplayerAuthority((int)GestionnaireReseau.IdentifiantHote);

	public override void _Ready()
	{
		Entrees.InventaireBascule += Basculer;
		Entrees.RetraitOeuvreDemande += SurRetraitOeuvreDemande;
	}

	public override void _ExitTree()
	{
		Entrees.InventaireBascule -= Basculer;
		Entrees.RetraitOeuvreDemande -= SurRetraitOeuvreDemande;
	}

	public bool PeutAjouter(IOeuvreVolable oeuvre) => oeuvre.Poids <= EspaceRestant;

	public void Ajouter(IOeuvreVolable oeuvre)
	{
		if (_oeuvres.Contains(oeuvre) || !PeutAjouter(oeuvre))
		{
			GD.PushWarning($"Œuvre {NomOeuvre(oeuvre)} non ajoutée : déjà présente ou trop lourde.");
			return;
		}

		_oeuvres.Add(oeuvre);
		EmitSignal(SignalName.OeuvreAjoutee, (Node)oeuvre);
		EmitSignal(SignalName.ContenuChange);
	}

	/// <summary> Joueur local : demande à l'hôte de retirer l'œuvre à cet index. </summary>
	public void Retirer(int index)
	{
		if (index < 0 || index >= _oeuvres.Count || !Joueur.EstEnJeu || Joueur.Immobilisation.EstActive)
			return;

		RpcId(GestionnaireReseau.IdentifiantHote, MethodName.DemanderRetrait, ((Node)_oeuvres[index]).GetPath());
	}

	/// <summary> Appelé chez tous les peers une fois le dépôt validé par l'hôte (<see cref="Partie"/>). </summary>
	public void Deposer()
	{
		bool aDesOeuvres = _oeuvres.Count > 0;
		_oeuvresDeposees.AddRange(_oeuvres);
		Vider();
		if (aDesOeuvres)
			EmitSignal(SignalName.OeuvresDeposees);
	}

	public void Vider()
	{
		if (_oeuvres.Count == 0) return;

		_oeuvres.Clear();
		ChangerSelection(AucuneSelection);
		EmitSignal(SignalName.ContenuChange);
	}

	/// <param name="index"> Index dans <see cref="Oeuvres"/> ; tout index invalide retire la sélection. </param>
	public void Selectionner(int index)
	{
		ChangerSelection(index >= 0 && index < _oeuvres.Count ? index : AucuneSelection);
	}

	public void Basculer() => ChangerOuverture(!EstOuvert);

	public void Fermer() => ChangerOuverture(false);

	public static string NomOeuvre(IOeuvreVolable oeuvre) => oeuvre.Nom;

	// ----- Validation par l'hôte -----

	/// <param name="cheminOeuvre"> Chemin de l'œuvre, identique chez tous les peers, plutôt qu'un index. </param>
	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void DemanderRetrait(NodePath cheminOeuvre)
	{
		if (!DemandeValide() || IndexOeuvre(cheminOeuvre) == -1)
			return;

		Rpc(MethodName.ConfirmerRetrait, cheminOeuvre);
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

	// ----- Décision de l'hôte, appliquée chez tous les peers -----

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void ConfirmerRetrait(NodePath cheminOeuvre)
	{
		int index = IndexOeuvre(cheminOeuvre);
		if (index == -1) return;

		IOeuvreVolable retiree = _oeuvres[index];
		_oeuvres.RemoveAt(index);
		AjusterSelectionApresRetrait(index);
		retiree.Replacer();

		EmitSignal(SignalName.OeuvreRetiree, (Node)retiree);
		EmitSignal(SignalName.ContenuChange);
	}

	private int IndexOeuvre(NodePath cheminOeuvre) =>
		_oeuvres.FindIndex(oeuvre => ((Node)oeuvre).GetPath() == cheminOeuvre);

	private void SurRetraitOeuvreDemande()
	{
		if (EstOuvert && IndexSelectionne != AucuneSelection)
			Retirer(IndexSelectionne);
	}

	private void AjusterSelectionApresRetrait(int indexRetire)
	{
		if (IndexSelectionne == AucuneSelection) return;

		int nouvelIndex = IndexSelectionne > indexRetire ? IndexSelectionne - 1 : IndexSelectionne;
		ChangerSelection(Mathf.Min(nouvelIndex, _oeuvres.Count - 1), forcer: true);
	}

	private void ChangerSelection(int index, bool forcer = false)
	{
		if (index == IndexSelectionne && !forcer) return;

		IndexSelectionne = index;
		EmitSignal(SignalName.SelectionChange, index);
	}

	private void ChangerOuverture(bool ouvert)
	{
		if (ouvert == EstOuvert) return;

		EstOuvert = ouvert;
		if (!ouvert)
			ChangerSelection(AucuneSelection);
		EmitSignal(SignalName.OuvertureChange, ouvert);
	}
}
