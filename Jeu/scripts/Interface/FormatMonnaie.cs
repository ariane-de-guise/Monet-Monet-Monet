using System.Globalization;

/// <summary> Format unique des montants affichés (inventaire, HUD, fin de partie, classement) : 60 000 $. </summary>
public static class FormatMonnaie
{
	/// <summary> Format français du Canada : espace entre les milliers, symbole après le nombre. </summary>
	private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("fr-CA");

	public static string Formater(int valeur) => $"{valeur.ToString("N0", Culture)} $";
}
