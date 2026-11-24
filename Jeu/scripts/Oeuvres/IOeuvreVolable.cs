/// <summary>
/// Œuvre que le clic gauche peut voler (#29). Les œuvres (#27) l'implémentent sur leur corps physique,
/// sur la couche de collision « oeuvres », ou sur un de ses parents.
/// </summary>
public interface IOeuvreVolable
{
	bool EstDisponible { get; }
	int Valeur { get; }

	/// <summary> En livres. </summary>
	int Poids { get; }

	void Retirer();
}
