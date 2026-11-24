using Godot;

/// <summary>
/// Affiche l'inventaire ouvert (touche E) : les œuvres volées avec leur poids et leur valeur,
/// l'espace restant et la valeur du butin. Ne modifie l'inventaire que pour la sélection :
/// l'œuvre sous le curseur devient l'œuvre sélectionnée, que le clic droit retire.
/// <para>
/// Les commandes de l'interface ignorent la souris (<c>mouse_filter = Ignore</c>), sauf la zone de
/// défilement (<c>Pass</c>) pour la molette : le clic droit n'est jamais consommé par l'interface et
/// atteint <see cref="EntreesJoueur"/> par l'InputMap.
/// </para>
/// N'est visible que pour le joueur local.
/// </summary>
public partial class InterfaceInventaire : CanvasLayer
{
	private static readonly Color CouleurLigne = new(0.15f, 0.17f, 0.14f, 0.9f);
	private static readonly Color CouleurLigneSelectionnee = new(0.42f, 0.31f, 0.13f, 0.95f);
	private const int MargeLigne = 12;
	private const int TaillePoliceLigne = 26;

	[ExportGroup("Composants")]
	[Export] public Inventaire Inventaire { get; set; } = null!;
	[Export] public EntreesJoueur Entrees { get; set; } = null!;
	[Export] public Control Panneau { get; set; } = null!;
	[Export] public VBoxContainer ListeOeuvres { get; set; } = null!;
	[Export] public Label EtiquetteVide { get; set; } = null!;
	[Export] public Label EtiquetteEspace { get; set; } = null!;
	[Export] public Label EtiquetteValeur { get; set; } = null!;
	[Export] public AvisInventairePlein AvisPlein { get; set; } = null!;

	private StyleBoxFlat _styleLigne = null!;
	private StyleBoxFlat _styleLigneSelectionnee = null!;

	public override void _Ready()
	{
		_styleLigne = CreerStyleLigne(CouleurLigne);
		_styleLigneSelectionnee = CreerStyleLigne(CouleurLigneSelectionnee);

		Inventaire.ContenuChange += ReconstruireListe;
		Inventaire.SelectionChange += SurSelectionChange;
		Inventaire.OuvertureChange += SurOuvertureChange;
		Inventaire.AjoutRefuse += SurAjoutRefuse;
		Entrees.ControleLocalChange += SurControleLocalChange;

		Visible = Entrees.ControleLocal;
		Panneau.Visible = Inventaire.EstOuvert;
		ReconstruireListe();
	}

	public override void _ExitTree()
	{
		Inventaire.ContenuChange -= ReconstruireListe;
		Inventaire.SelectionChange -= SurSelectionChange;
		Inventaire.OuvertureChange -= SurOuvertureChange;
		Inventaire.AjoutRefuse -= SurAjoutRefuse;
		Entrees.ControleLocalChange -= SurControleLocalChange;
	}

	// Le mouvement de la souris n'est pas consommé : il sert seulement à suivre l'œuvre survolée.
	public override void _Input(InputEvent evenement)
	{
		if (!Visible || !Inventaire.EstOuvert || evenement is not InputEventMouseMotion mouvement)
			return;

		Inventaire.Selectionner(IndexLigneSous(mouvement.Position));
	}

	private int IndexLigneSous(Vector2 position)
	{
		// Les lignes défilées hors de la zone visible de la liste ne doivent pas être sélectionnées.
		if (ListeOeuvres.GetParent() is Control zoneVisible && !zoneVisible.GetGlobalRect().HasPoint(position))
			return Inventaire.AucuneSelection;

		for (int i = 0; i < ListeOeuvres.GetChildCount(); i++)
		{
			if (ListeOeuvres.GetChild<Control>(i).GetGlobalRect().HasPoint(position))
				return i;
		}
		return Inventaire.AucuneSelection;
	}

	private void ReconstruireListe()
	{
		foreach (Node ligne in ListeOeuvres.GetChildren())
		{
			ListeOeuvres.RemoveChild(ligne);
			ligne.QueueFree();
		}

		for (int i = 0; i < Inventaire.Oeuvres.Count; i++)
			ListeOeuvres.AddChild(CreerLigne(Inventaire.Oeuvres[i], i == Inventaire.IndexSelectionne));

		EtiquetteVide.Visible = Inventaire.Oeuvres.Count == 0;
		EtiquetteEspace.Text =
			$"Espace restant : {FormaterPoids(Inventaire.EspaceRestant)} / {FormaterPoids(Inventaire.CapaciteMaximale)} lbs";
		EtiquetteValeur.Text = $"Butin : {FormaterValeur(Inventaire.ValeurTotale)}";
	}

	private PanelContainer CreerLigne(DonneesOeuvre oeuvre, bool selectionnee)
	{
		PanelContainer ligne = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
		ligne.AddThemeStyleboxOverride("panel", selectionnee ? _styleLigneSelectionnee : _styleLigne);

		HBoxContainer colonnes = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
		colonnes.AddThemeConstantOverride("separation", 32);
		ligne.AddChild(colonnes);

		Label nom = CreerEtiquetteLigne(oeuvre.Nom);
		nom.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		nom.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
		colonnes.AddChild(nom);
		colonnes.AddChild(CreerEtiquetteLigne($"{FormaterPoids(oeuvre.Poids)} lbs"));
		colonnes.AddChild(CreerEtiquetteLigne(FormaterValeur(oeuvre.Valeur)));
		return ligne;
	}

	private static Label CreerEtiquetteLigne(string texte)
	{
		Label etiquette = new() { Text = texte };
		etiquette.AddThemeFontSizeOverride("font_size", TaillePoliceLigne);
		return etiquette;
	}

	private void SurSelectionChange(int index)
	{
		for (int i = 0; i < ListeOeuvres.GetChildCount(); i++)
		{
			ListeOeuvres.GetChild<PanelContainer>(i)
				.AddThemeStyleboxOverride("panel", i == index ? _styleLigneSelectionnee : _styleLigne);
		}
	}

	private void SurOuvertureChange(bool ouvert) => Panneau.Visible = ouvert;

	private void SurAjoutRefuse(DonneesOeuvre oeuvre) => AvisPlein.Afficher();

	private void SurControleLocalChange(bool controleLocal) => Visible = controleLocal;

	private static StyleBoxFlat CreerStyleLigne(Color couleur)
	{
		StyleBoxFlat style = new() { BgColor = couleur };
		style.SetContentMarginAll(MargeLigne);
		return style;
	}

	private static string FormaterPoids(float poids) => poids.ToString("0.#");

	private static string FormaterValeur(int valeur) => $"{valeur:N0} $";
}
