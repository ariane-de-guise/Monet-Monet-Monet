using System.Collections.Generic;

/// <summary>
/// DTO du classement (cours 4, Sauvegarde) : seulement des données simples, transformées en JSON par
/// <see cref="ServiceClassement"/>. La clé est le nom du niveau (<see cref="NiveauDifficulte"/>).
/// </summary>
public class DonneesClassement
{
	public int Version { get; set; } = 1;
	public Dictionary<string, int> MeilleursScores { get; set; } = new();
}
