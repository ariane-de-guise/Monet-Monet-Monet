using Godot;

/// <summary>
/// Écran de sortie du musée et de fin de partie (GDD p. 6 et 8), en attendant les cinématiques (#39).
/// </summary>
public partial class EcranFin : CanvasLayer
{
	[Export] public Partie Partie { get; set; } = null!;
	[Export] public Control Racine { get; set; } = null!;
	[Export] public Label Titre { get; set; } = null!;
	[Export] public Label Details { get; set; } = null!;
	[Export] public Button BoutonMenu { get; set; } = null!;

	[Export] public Color CouleurVictoire { get; set; } = new(0.91f, 0.75f, 0.39f);
	[Export] public Color CouleurDefaite { get; set; } = new(0.85f, 0.25f, 0.2f);
	[Export] public Color CouleurEgalite { get; set; } = new(0.94f, 0.91f, 0.81f);

	public override void _Ready()
	{
		Racine.Hide();
		Partie.JoueurLocalSorti += SurJoueurLocalSorti;
		Partie.PartieTerminee += SurPartieTerminee;
		BoutonMenu.Pressed += Partie.RetournerAuMenu;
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
		string details = $"{raison}\n{butin}";
		switch (resultat)
		{
			case ResultatPartie.Victoire:
				Afficher("VICTOIRE", CouleurVictoire, details);
				break;
			case ResultatPartie.Defaite:
				Afficher("OUPS :/", CouleurDefaite, details);
				break;
			case ResultatPartie.Egalite:
				Afficher("ÉGALITÉ", CouleurEgalite, details);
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
