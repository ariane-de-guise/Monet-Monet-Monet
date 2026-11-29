using Godot;

/// <summary>
/// Bandeau de sortie du musée et de fin de partie (GDD p. 6 et 8) : résultat, butin et retour au menu.
/// Il ne s'affiche jamais par-dessus une cinématique (<see cref="GestionnaireJeu"/>) : il attend la
/// fin de la remontée par la corde, puis celle de la danse ou de la prison.
/// </summary>
public partial class EcranFin : CanvasLayer
{
	[Export] public Color CouleurVictoire { get; set; } = new(0.91f, 0.75f, 0.39f);
	[Export] public Color CouleurDefaite { get; set; } = new(0.85f, 0.25f, 0.2f);
	[Export] public Color CouleurEgalite { get; set; } = CouleursInterface.Texte;

	[ExportGroup("Composants")]
	[Export] public Partie Partie { get; set; } = null!;
	[Export] public Control Racine { get; set; } = null!;
	[Export] public Label Titre { get; set; } = null!;
	[Export] public Label Details { get; set; } = null!;
	[Export] public Button BoutonMenu { get; set; } = null!;

	public override void _Ready()
	{
		Racine.Hide();
		Partie.JoueurLocalSorti += SurJoueurLocalSorti;
		Partie.PartieTerminee += SurPartieTerminee;
		GestionnaireJeu.Instance.EtatChange += SurEtatJeuChange;
		BoutonMenu.Pressed += Partie.RetournerAuMenu;
	}

	public override void _ExitTree()
	{
		Partie.JoueurLocalSorti -= SurJoueurLocalSorti;
		Partie.PartieTerminee -= SurPartieTerminee;
		GestionnaireJeu.Instance.EtatChange -= SurEtatJeuChange;
	}

	private void SurJoueurLocalSorti(int valeurButin)
	{
		Afficher("TU T'ES ÉCHAPPÉ !", CouleurVictoire,
			$"Butin à l'abri : {FormatMonnaie.Formater(valeurButin)}\nLa partie continue pour ton adversaire jusqu'à la fin de la minuterie…");
		BoutonMenu.Hide();
	}

	/// <summary>
	/// Un voleur sorti voit son butin. Un voleur resté dans le musée a perdu ses œuvres (GDD p. 6), sauf s'il gagne
	/// parce que l'adversaire s'est déconnecté : la raison suffit alors.
	/// </summary>
	private void SurPartieTerminee(ResultatPartie resultat, bool sorti, int valeurButin, string raison)
	{
		string details = raison;
		if (sorti)
			details = $"{raison}\nButin : {FormatMonnaie.Formater(valeurButin)}";
		else if (resultat != ResultatPartie.Victoire)
			details = $"{raison}\nAucun butin mis à l'abri : tes œuvres sont perdues.";

		switch (resultat)
		{
			case ResultatPartie.Victoire:
				Afficher("VICTOIRE", CouleurVictoire, details);
				break;

			case ResultatPartie.Defaite:
				Afficher("DÉFAITE", CouleurDefaite, details);
				break;

			case ResultatPartie.Egalite:
				Afficher("ÉGALITÉ", CouleurEgalite, details);
				break;
		}
		BoutonMenu.Show();
	}

	private void SurEtatJeuChange(EtatJeu etat) => MettreAJourVisibilite();

	private void Afficher(string titre, Color couleur, string details)
	{
		Titre.Text = titre;
		Titre.AddThemeColorOverride("font_color", couleur);
		Details.Text = details;
		MettreAJourVisibilite();
	}

	/// <summary> Visible après la sortie du voleur local ou la fin de la partie, hors des cinématiques. </summary>
	private void MettreAJourVisibilite()
	{
		bool message = Partie.Etat == EtatPartie.Terminee || Partie.VoleurLocalSorti;
		Racine.Visible = message && GestionnaireJeu.Instance.PermetControle;
	}
}
