using Godot;

/// <summary>
/// Écran affiché quand le joueur local sort du musée, puis à la fin de la partie (GDD p. 6 et 8) :
/// résultat, cause de la fin et valeur du butin. Il sera remplacé ou précédé par les cinématiques
/// (issue #39), qui peuvent écouter les mêmes signaux de <see cref="Partie"/>.
/// </summary>
public partial class EcranFin : CanvasLayer
{
	[Export] public Partie Partie { get; set; } = null!;

	[ExportGroup("Composants")]
	[Export] public Control Racine { get; set; } = null!;
	[Export] public Label Titre { get; set; } = null!;
	[Export] public Label Details { get; set; } = null!;
	[Export] public Button BoutonMenu { get; set; } = null!;

	[ExportGroup("Couleurs")]
	[Export] public Color CouleurVictoire { get; set; } = new(0.91f, 0.75f, 0.39f);
	[Export] public Color CouleurDefaite { get; set; } = new(0.85f, 0.25f, 0.2f);
	[Export] public Color CouleurNeutre { get; set; } = new(0.94f, 0.91f, 0.81f);

	public override void _Ready()
	{
		Racine.Hide();
		Partie.JoueurLocalSorti += SurJoueurLocalSorti;
		Partie.PartieTerminee += SurPartieTerminee;
		BoutonMenu.Pressed += Partie.RetournerAuMenu;
	}

	public override void _ExitTree()
	{
		Partie.JoueurLocalSorti -= SurJoueurLocalSorti;
		Partie.PartieTerminee -= SurPartieTerminee;
		BoutonMenu.Pressed -= Partie.RetournerAuMenu;
	}

	private void SurJoueurLocalSorti(int valeurButin)
	{
		Afficher("TU T'ES ÉCHAPPÉ !", CouleurVictoire,
			$"Butin à l'abri : {valeurButin} $\nLa partie continue pour ton adversaire jusqu'à la fin de la minuterie…");
		BoutonMenu.Hide();
	}

	private void SurPartieTerminee(ResultatPartie resultat, bool sorti, int valeurButin, string raison)
	{
		string butin = sorti ? $"Butin : {valeurButin} $" : "Aucun butin mis à l'abri : tes œuvres sont perdues.";
		switch (resultat)
		{
			case ResultatPartie.Victoire:
				Afficher("VICTOIRE", CouleurVictoire, $"{raison}\n{butin}");
				break;
			case ResultatPartie.Defaite:
				Afficher("OUPS :/", CouleurDefaite, $"{raison}\n{butin}");
				break;
			default:
				Afficher("ÉGALITÉ", CouleurNeutre, $"{raison}\n{butin}");
				break;
		}
		BoutonMenu.Show();
	}

	private void Afficher(string titre, Color couleur, string details)
	{
		Titre.Text = titre;
		Titre.AddThemeColorOverride("font_color", couleur);
		Details.Text = details;
		Racine.Show();
	}
}
