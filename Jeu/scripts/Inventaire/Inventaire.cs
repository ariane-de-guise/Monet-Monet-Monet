using System.Collections.Generic;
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
public partial class Inventaire : Node
{
	/// <summary> Émis après chaque ajout, retrait ou dépôt. Lire <see cref="Oeuvres"/>, <see cref="PoidsTotal"/>, etc. </summary>
	[Signal] public delegate void ContenuChangeEventHandler();

	[Signal] public delegate void OeuvreAjouteeEventHandler();

	/// <summary> Émis chez tous les peers, une fois l'œuvre replacée dans le musée. </summary>
	[Signal] public delegate void OeuvreRetireeEventHandler();

	/// <summary> Émis chez tous les peers quand des œuvres sont mises à l'abri dans la zone de sortie. </summary>
	[Signal] public delegate void OeuvresDeposeesEventHandler();

	/// <param name="index"> Index dans <see cref="Oeuvres"/>, ou <see cref="AucuneSelection"/>. </param>
	[Signal] public delegate void SelectionChangeEventHandler(int index);

	[Signal] public delegate void OuvertureChangeEventHandler(bool ouvert);

	public const int AucuneSelection = -1;

	/// <summary> En livres (lbs). </summary>
	[Export] public int CapaciteMaximale { get; set; } = 50;

	[ExportGroup("Composants")]
	[Export] public Joueur Joueur { get; set; } = null!;
	[Export] public EntreesJoueur Entrees { get; set; } = null!;

	private readonly List<Oeuvre> _oeuvres = new();

	/// <summary> Œuvres mises à l'abri dans la zone de sortie : elles comptent dans le butin, pas dans le poids. </summary>
	private readonly List<Oeuvre> _oeuvresDeposees = new();

	/// <summary> Œuvres transportées. </summary>
	public IReadOnlyList<Oeuvre> Oeuvres => _oeuvres;

	public int IndexSelectionne { get; private set; } = AucuneSelection;

	public bool EstOuvert { get; private set; }

	/// <summary> Poids des œuvres transportées, en lbs. </summary>
	public int PoidsTotal
	{
		get
		{
			int poids = 0;
			foreach (Oeuvre oeuvre in _oeuvres)
				poids += oeuvre.Poids;
			return poids;
		}
	}

	public int EspaceRestant => Mathf.Max(0, CapaciteMaximale - PoidsTotal);

	/// <summary> Œuvres déposées et œuvres transportées (tableau du butin final). </summary>
	public List<Oeuvre> Butin
	{
		get
		{
			List<Oeuvre> butin = new(_oeuvresDeposees);
			butin.AddRange(_oeuvres);
			return butin;
		}
	}

	/// <summary> Valeur du butin : œuvres déposées et œuvres transportées. </summary>
	public int ValeurTotale
	{
		get
		{
			int valeur = 0;
			foreach (Oeuvre oeuvre in Butin)
				valeur += oeuvre.Valeur;
			return valeur;
		}
	}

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

	public bool PeutAjouter(Oeuvre oeuvre) => oeuvre.Poids <= EspaceRestant;

	/// <summary> Appelé chez tous les peers une fois le vol validé par l'hôte (<see cref="Interaction"/>). </summary>
	public void Ajouter(Oeuvre oeuvre)
	{
		if (_oeuvres.Contains(oeuvre) || !PeutAjouter(oeuvre))
		{
			GD.PushWarning($"Œuvre {oeuvre.Nom} non ajoutée : déjà présente ou trop lourde.");
			return;
		}

		_oeuvres.Add(oeuvre);
		EmitSignal(SignalName.OeuvreAjoutee);
		EmitSignal(SignalName.ContenuChange);
	}

	/// <summary> Appelé chez tous les peers une fois le dépôt validé par l'hôte (<see cref="Partie"/>). </summary>
	public void Deposer()
	{
		if (_oeuvres.Count == 0) return;

		_oeuvresDeposees.AddRange(_oeuvres);
		_oeuvres.Clear();
		ChangerSelection(AucuneSelection);
		EmitSignal(SignalName.OeuvresDeposees);
		EmitSignal(SignalName.ContenuChange);
	}

	/// <param name="index"> Index dans <see cref="Oeuvres"/> ; tout index invalide retire la sélection. </param>
	public void Selectionner(int index)
	{
		ChangerSelection(index >= 0 && index < _oeuvres.Count ? index : AucuneSelection);
	}

	public void Basculer() => ChangerOuverture(!EstOuvert);

	/// <summary> Joueur local : clic droit, inventaire ouvert, sur l'œuvre sélectionnée. </summary>
	private void SurRetraitOeuvreDemande()
	{
		if (!EstOuvert || IndexSelectionne == AucuneSelection || !Joueur.EstEnJeu || Joueur.Immobilisation.EstActive)
			return;

		RpcId(GestionnaireReseau.IdentifiantHote, MethodName.DemanderRetrait, _oeuvres[IndexSelectionne].GetPath());
	}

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

		Oeuvre retiree = _oeuvres[index];
		_oeuvres.RemoveAt(index);
		retiree.Replacer();
		AjusterSelectionApresRetrait(index);

		EmitSignal(SignalName.OeuvreRetiree);
		// L'interface reconstruit la liste et surligne la ligne de IndexSelectionne.
		EmitSignal(SignalName.ContenuChange);
	}

	/// <returns> L'index de l'œuvre dans <see cref="Oeuvres"/>, ou -1 si elle n'y est pas. </returns>
	private int IndexOeuvre(NodePath cheminOeuvre)
	{
		for (int i = 0; i < _oeuvres.Count; i++)
		{
			if (_oeuvres[i].GetPath() == cheminOeuvre)
				return i;
		}
		return -1;
	}

	/// <summary> La sélection suit l'œuvre qu'elle désignait, ou passe à la dernière ligne. </summary>
	private void AjusterSelectionApresRetrait(int indexRetire)
	{
		if (IndexSelectionne == AucuneSelection) return;

		int nouvelIndex = IndexSelectionne > indexRetire ? IndexSelectionne - 1 : IndexSelectionne;
		ChangerSelection(Mathf.Min(nouvelIndex, _oeuvres.Count - 1));
	}

	private void ChangerSelection(int index)
	{
		if (index == IndexSelectionne) return;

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
