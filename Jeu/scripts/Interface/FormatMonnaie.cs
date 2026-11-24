/// <summary> Format unique des montants affichés (inventaire, HUD, fin de partie). </summary>
public static class FormatMonnaie
{
	public static string Formater(int valeur) => $"{valeur:N0} $";
}
