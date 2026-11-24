using System.Collections.Generic;

/// <summary>
/// Inventaire du joueur (#28). Les vols sont ajoutés chez tous les peers : l'hôte peut ainsi vérifier
/// la capacité et calculer le butin. Le retrait d'une œuvre doit aussi être appliqué chez tous les peers.
/// </summary>
public interface IInventaire
{
	bool PeutAjouter(IOeuvreVolable oeuvre);
	void Ajouter(IOeuvreVolable oeuvre);
	int ValeurTotale { get; }
	IReadOnlyList<IOeuvreVolable> Oeuvres { get; }
}
