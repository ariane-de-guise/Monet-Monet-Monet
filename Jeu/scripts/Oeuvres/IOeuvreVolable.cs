/// <summary>
/// Œuvre que le clic gauche peut voler (#29). Implémentée par <see cref="Oeuvre"/> (#27), sur la couche
/// de collision « oeuvres ».
/// </summary>
public interface IOeuvreVolable
{
	string Nom { get; }
	bool EstDisponible { get; }
	int Valeur { get; }

	/// <summary> En livres. </summary>
	int Poids { get; }

	/// <summary> Volée : l'œuvre quitte le musée. </summary>
	void Retirer();

	/// <summary> Retirée de l'inventaire : l'œuvre revient à sa place dans le musée. </summary>
	void Replacer();
}
