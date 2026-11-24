using Godot;

/// <summary>
/// HUD de la partie (GDD p. 10) : minuterie, valeur du butin, espace restant dans l'inventaire,
/// indicateur d'immobilisation et emplacement de la mini-carte (#38). Il se lie au seul voleur
/// local, qui ne voit donc que ses propres informations ; chaque valeur est mise à jour par le
/// signal du système qui la possède.
/// <para>
/// Visible seulement tant que le voleur local est dans le musée, hors des cinématiques
/// (<see cref="GestionnaireJeu"/>).
/// </para>
/// </summary>
public partial class InterfacePartie : CanvasLayer
{
	[Export] public Partie Partie { get; set; } = null!;

	[ExportGroup("Composants")]
	[Export] public Control Racine { get; set; } = null!;
	[Export] public AffichageMinuterie Minuterie { get; set; } = null!;
	[Export] public Label EtiquetteButin { get; set; } = null!;
	[Export] public Label EtiquetteEspace { get; set; } = null!;
	[Export] public ProgressBar BarreEspace { get; set; } = null!;
	[Export] public IndicateurImmobilisation IndicateurImmobilisation { get; set; } = null!;

	private Joueur? _voleur;
	private Inventaire? _inventaire;

	public override void _Ready()
	{
		Partie.VoleurMisEnJeu += SurVoleurMisEnJeu;
		Partie.SecondesRestantesChangees += Minuterie.Afficher;
		Partie.JoueurLocalSorti += SurJoueurLocalSorti;
		Partie.PartieTerminee += SurPartieTerminee;
		GestionnaireJeu.Instance.EtatChange += SurEtatJeuChange;
		MettreAJourVisibilite();
	}

	public override void _ExitTree()
	{
		Partie.VoleurMisEnJeu -= SurVoleurMisEnJeu;
		Partie.SecondesRestantesChangees -= Minuterie.Afficher;
		Partie.JoueurLocalSorti -= SurJoueurLocalSorti;
		Partie.PartieTerminee -= SurPartieTerminee;
		GestionnaireJeu.Instance.EtatChange -= SurEtatJeuChange;
		if (_inventaire != null && IsInstanceValid(_inventaire))
			_inventaire.ContenuChange -= AfficherInventaire;
	}

	private void SurVoleurMisEnJeu(Joueur voleur)
	{
		if (!voleur.IsMultiplayerAuthority() || voleur.Inventaire is not Inventaire inventaire)
			return;

		_voleur = voleur;
		_inventaire = inventaire;
		inventaire.ContenuChange += AfficherInventaire;
		IndicateurImmobilisation.Lier(voleur.Immobilisation);
		AfficherInventaire();
		MettreAJourVisibilite();
	}

	private void AfficherInventaire()
	{
		EtiquetteButin.Text = FormatMonnaie.Formater(_inventaire!.ValeurTotale);
		EtiquetteEspace.Text = $"{_inventaire.EspaceRestant}/{_inventaire.CapaciteMaximale} lbs";
		BarreEspace.MaxValue = _inventaire.CapaciteMaximale;
		BarreEspace.Value = _inventaire.EspaceRestant;
	}

	private void SurJoueurLocalSorti(int valeurButin) => MettreAJourVisibilite();

	private void SurPartieTerminee(ResultatPartie resultat, bool sorti, int valeurButin, string raison) =>
		MettreAJourVisibilite();

	private void SurEtatJeuChange(EtatJeu etat) => MettreAJourVisibilite();

	private void MettreAJourVisibilite() =>
		Racine.Visible = _voleur is { EstEnJeu: true } && GestionnaireJeu.Instance.PermetControle;
}
