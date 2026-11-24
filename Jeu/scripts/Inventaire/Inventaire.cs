using System.Collections.Generic;
using Godot;

/// <summary>
/// Inventaire du voleur, limité par le poids des œuvres qu'il contient (GDD, Joueur p. 9).
/// Gère le contenu, l'œuvre sélectionnée et l'ouverture ; l'affichage est confié à
/// <see cref="InterfaceInventaire"/>, qui ne fait qu'écouter les signaux.
/// <list type="bullet">
/// <item>Une œuvre trop lourde pour l'espace restant est refusée et <see cref="SignalName.AjoutRefuse"/>
/// est émis pour afficher « Inventaire plein » (GDD, Comportement en cas d'échec p. 11).</item>
/// <item>Le clic droit (<c>retirer_oeuvre</c>) retire l'œuvre sélectionnée, seulement inventaire ouvert.</item>
/// <item><see cref="SignalName.ContenuChange"/> est émis à chaque ajout ou retrait (HUD, issue #37).</item>
/// </list>
/// </summary>
public partial class Inventaire : Node
{
	/// <summary> Émis après chaque ajout ou retrait. Lire <see cref="Oeuvres"/>, <see cref="PoidsTotal"/>, etc. </summary>
	[Signal] public delegate void ContenuChangeEventHandler();

	[Signal] public delegate void OeuvreAjouteeEventHandler(DonneesOeuvre oeuvre);

	/// <summary> L'œuvre retirée peut être replacée dans le musée par celui qui écoute ce signal. </summary>
	[Signal] public delegate void OeuvreRetireeEventHandler(DonneesOeuvre oeuvre);

	/// <summary> L'œuvre est trop lourde pour l'espace restant : elle n'est pas prise. </summary>
	[Signal] public delegate void AjoutRefuseEventHandler(DonneesOeuvre oeuvre);

	/// <param name="index"> Index dans <see cref="Oeuvres"/>, ou <see cref="AucuneSelection"/>. </param>
	[Signal] public delegate void SelectionChangeEventHandler(int index);

	[Signal] public delegate void OuvertureChangeEventHandler(bool ouvert);

	public const int AucuneSelection = -1;

	/// <summary> Marge qui évite de refuser une œuvre à cause d'une erreur d'arrondi des poids. </summary>
	private const float TolerancePoids = 0.001f;

	[Export(PropertyHint.Range, "1,200,0.5,suffix:lbs")] public float CapaciteMaximale { get; set; } = 50.0f;

	[ExportGroup("Composants")]
	[Export] public EntreesJoueur Entrees { get; set; } = null!;

	private readonly List<DonneesOeuvre> _oeuvres = new();

	public IReadOnlyList<DonneesOeuvre> Oeuvres => _oeuvres;

	public float PoidsTotal
	{
		get
		{
			float total = 0.0f;
			foreach (DonneesOeuvre oeuvre in _oeuvres)
				total += oeuvre.Poids;
			return total;
		}
	}

	public float EspaceRestant => Mathf.Max(0.0f, CapaciteMaximale - PoidsTotal);

	/// <summary> Valeur du butin, pour le HUD et le calcul du score à la sortie (issue #33). </summary>
	public int ValeurTotale
	{
		get
		{
			int total = 0;
			foreach (DonneesOeuvre oeuvre in _oeuvres)
				total += oeuvre.Valeur;
			return total;
		}
	}

	public int IndexSelectionne { get; private set; } = AucuneSelection;

	public DonneesOeuvre? OeuvreSelectionnee =>
		IndexSelectionne == AucuneSelection ? null : _oeuvres[IndexSelectionne];

	public bool EstOuvert { get; private set; }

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

	public bool PeutAjouter(DonneesOeuvre oeuvre) => oeuvre.Poids <= EspaceRestant + TolerancePoids;

	/// <summary> À appeler quand le joueur prend une œuvre (clic gauche, issue #29). </summary>
	/// <returns> Faux si l'œuvre est déjà dans l'inventaire ou trop lourde : elle doit rester en place. </returns>
	public bool Ajouter(DonneesOeuvre oeuvre)
	{
		if (_oeuvres.Contains(oeuvre)) return false;

		if (!PeutAjouter(oeuvre))
		{
			EmitSignal(SignalName.AjoutRefuse, oeuvre);
			return false;
		}

		_oeuvres.Add(oeuvre);
		EmitSignal(SignalName.OeuvreAjoutee, oeuvre);
		EmitSignal(SignalName.ContenuChange);
		return true;
	}

	/// <returns> L'œuvre retirée, ou null si l'index n'est pas valide. </returns>
	public DonneesOeuvre? Retirer(int index)
	{
		if (index < 0 || index >= _oeuvres.Count) return null;

		DonneesOeuvre oeuvre = _oeuvres[index];
		_oeuvres.RemoveAt(index);
		AjusterSelectionApresRetrait(index);

		EmitSignal(SignalName.OeuvreRetiree, oeuvre);
		EmitSignal(SignalName.ContenuChange);
		return oeuvre;
	}

	/// <summary> Vide l'inventaire, par exemple quand le joueur n'atteint pas la sortie (issue #33). </summary>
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

	private void SurRetraitOeuvreDemande()
	{
		if (EstOuvert && IndexSelectionne != AucuneSelection)
			Retirer(IndexSelectionne);
	}

	private void AjusterSelectionApresRetrait(int indexRetire)
	{
		if (IndexSelectionne == AucuneSelection) return;

		// Garde la même œuvre sélectionnée si elle suit l'œuvre retirée ; sinon, la ligne qui prend
		// la place de l'œuvre retirée (ou la dernière) devient la sélection.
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
