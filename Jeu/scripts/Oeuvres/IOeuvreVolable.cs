/// <summary>
/// Contrat d'une œuvre que le clic gauche peut voler (issue #29). Le script des œuvres (issue #27)
/// l'implémente sur le corps physique de l'œuvre (couche de collision « oeuvres ») ou sur un de ses
/// parents. Le vol est validé par l'hôte, puis <see cref="Retirer"/> est appelée chez les deux joueurs.
/// </summary>
public interface IOeuvreVolable
{
	/// <summary> Faux une fois l'œuvre volée. </summary>
	bool EstDisponible { get; }

	int Valeur { get; }

	/// <summary> Poids en livres, comparé à la capacité de l'inventaire. </summary>
	int Poids { get; }

	/// <summary> Fait disparaître l'œuvre du musée. </summary>
	void Retirer();
}
