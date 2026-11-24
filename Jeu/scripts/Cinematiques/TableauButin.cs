using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary> Tableau total final (GDD, annexe 1) : chaque œuvre volée, sa valeur et le total. </summary>
public partial class TableauButin : Control
{
	private const int TaillePoliceLigne = 28;
	private static readonly Color CouleurLigne = new(0.94f, 0.91f, 0.81f);

	[ExportGroup("Composants")]
	[Export] public VBoxContainer Lignes { get; set; } = null!;
	[Export] public Label EtiquetteVide { get; set; } = null!;
	[Export] public Label EtiquetteTotal { get; set; } = null!;

	/// <param name="oeuvres"> Œuvres volées, affichées de la plus précieuse à la moins précieuse. </param>
	/// <param name="total"> Valeur validée par l'hôte à la sortie. </param>
	public void Remplir(IEnumerable<IOeuvreVolable> oeuvres, int total)
	{
		foreach (IOeuvreVolable oeuvre in oeuvres.OrderByDescending(oeuvre => oeuvre.Valeur))
			Lignes.AddChild(CreerLigne(Inventaire.NomOeuvre(oeuvre), FormatMonnaie.Formater(oeuvre.Valeur)));

		EtiquetteVide.Visible = Lignes.GetChildCount() == 0;
		EtiquetteTotal.Text = FormatMonnaie.Formater(total);
	}

	private static HBoxContainer CreerLigne(string nom, string montant)
	{
		HBoxContainer ligne = new() { MouseFilter = MouseFilterEnum.Ignore };
		Label etiquetteNom = CreerEtiquette(nom);
		etiquetteNom.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		etiquetteNom.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
		ligne.AddChild(etiquetteNom);
		ligne.AddChild(CreerEtiquette(montant));
		return ligne;
	}

	private static Label CreerEtiquette(string texte)
	{
		Label etiquette = new() { Text = texte };
		etiquette.AddThemeFontSizeOverride("font_size", TaillePoliceLigne);
		etiquette.AddThemeColorOverride("font_color", CouleurLigne);
		return etiquette;
	}
}
