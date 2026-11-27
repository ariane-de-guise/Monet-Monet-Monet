using System.Collections.Generic;

/// <summary>
/// Inventaire du joueur (#28). Les vols sont ajoutés chez tous les peers : l'hôte peut ainsi vérifier
/// la capacité et calculer le butin. Le retrait et le dépôt doivent aussi être appliqués chez tous les peers.
/// </summary>
public interface IInventaire
{
	bool PeutAjouter(IOeuvreVolable oeuvre);
	void Ajouter(IOeuvreVolable oeuvre);
	/// <summary> Les œuvres déposées dans la zone de sortie ne pèsent plus dans l'inventaire. </summary>
	void Deposer();

	/// <summary> Poids des œuvres transportées, en lbs. </summary>
	int PoidsTotal { get; }

	/// <summary> Valeur du butin : œuvres transportées et œuvres déposées. </summary>
	int ValeurTotale { get; }

	/// <summary> Œuvres transportées. </summary>
	IReadOnlyList<IOeuvreVolable> Oeuvres { get; }

	/// <summary> Œuvres transportées et œuvres déposées (tableau du butin final). </summary>
	IEnumerable<IOeuvreVolable> Butin { get; }
}
