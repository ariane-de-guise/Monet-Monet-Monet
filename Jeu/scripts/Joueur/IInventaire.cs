/// <summary>
/// Contrat de l'inventaire du joueur (issue #28), utilisé par le clic gauche et la fin de partie.
/// Les vols validés par l'hôte sont ajoutés à la copie de l'inventaire chez les deux joueurs :
/// l'hôte peut ainsi vérifier la capacité et calculer la valeur du butin de chacun. Le retrait
/// d'une œuvre (clic droit) doit aussi être appliqué chez les deux joueurs.
/// </summary>
public interface IInventaire
{
	/// <summary> Faux si l'œuvre est trop lourde pour l'espace restant. </summary>
	bool PeutAjouter(IOeuvreVolable oeuvre);

	void Ajouter(IOeuvreVolable oeuvre);

	/// <summary> Valeur totale des œuvres transportées. </summary>
	int ValeurTotale { get; }
}
