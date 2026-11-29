using System.Collections.Generic;
using System.Net;
using Godot;

/// <summary>
/// Menu principal (GDD p. 10) : choix de la difficulté, héberger ou rejoindre une partie, classement.
/// L'interface est faite dans la scène <c>menu_principal.tscn</c> ; ce script ne fait que réagir aux boutons
/// et aux signaux. La connexion est confiée à <see cref="GestionnaireReseau"/> et le déroulement à
/// <see cref="Partie"/> ; le menu se cache au départ de la partie.
/// </summary>
public partial class MenuPrincipal : CanvasLayer
{
	/// <summary> Adresse de cet ordinateur seul, affichée quand aucune adresse du réseau local n'est trouvée. </summary>
	private const string AdresseBoucleLocale = "127.0.0.1";

	/// <summary> Le retour au menu recharge la scène : la musique du menu reprend à chaque fois. </summary>
	[Export] public SignalSonore? MusiqueMenu { get; set; }

	[ExportGroup("Composants")]
	[Export] public Partie Partie { get; set; } = null!;
	[Export] public Classement Classement { get; set; } = null!;
	[Export] public Control VueMenu { get; set; } = null!;
	[Export] public Control VueClassement { get; set; } = null!;
	[Export] public OptionButton ChoixDifficulte { get; set; } = null!;
	[Export] public Button BoutonHeberger { get; set; } = null!;
	[Export] public LineEdit ChampAdresse { get; set; } = null!;
	[Export] public Button BoutonRejoindre { get; set; } = null!;
	[Export] public Button BoutonAnnuler { get; set; } = null!;
	[Export] public Button BoutonClassement { get; set; } = null!;
	[Export] public Label Message { get; set; } = null!;
	[Export] public Label Scores { get; set; } = null!;
	[Export] public Button BoutonRetour { get; set; } = null!;

	public override void _Ready()
	{
		foreach (ParametresDifficulte parametres in Partie.Difficultes)
			ChoixDifficulte.AddItem(parametres.Nom, (int)parametres.Niveau);
		ChoixDifficulte.Select(ChoixDifficulte.GetItemIndex((int)NiveauDifficulte.Normal));

		BoutonHeberger.Pressed += HebergerPartie;
		BoutonRejoindre.Pressed += RejoindrePartie;
		BoutonAnnuler.Pressed += Partie.RetournerAuMenu;
		BoutonClassement.Pressed += AfficherClassement;
		BoutonRetour.Pressed += AfficherVueMenu;

		GestionnaireReseau.Instance.ConnexionReussie += SurConnexionReussie;
		GestionnaireReseau.Instance.ConnexionEchouee += SurConnexionEchouee;
		GestionnaireReseau.Instance.HoteDeconnecte += SurHoteDeconnecte;
		Partie.PartieDemarree += SurPartieDemarree;
		Classement.MeilleurScoreChange += SurMeilleurScoreChange;
		MettreAJourAffichageClassement();
		GestionnaireAudio.Instance.JouerMusique(MusiqueMenu);
	}

	public override void _ExitTree()
	{
		GestionnaireReseau.Instance.ConnexionReussie -= SurConnexionReussie;
		GestionnaireReseau.Instance.ConnexionEchouee -= SurConnexionEchouee;
		GestionnaireReseau.Instance.HoteDeconnecte -= SurHoteDeconnecte;
		Partie.PartieDemarree -= SurPartieDemarree;
		Classement.MeilleurScoreChange -= SurMeilleurScoreChange;
	}

	private void HebergerPartie()
	{
		Error resultat = GestionnaireReseau.Instance.Heberger();
		if (resultat != Error.Ok)
		{
			Message.Text = $"Impossible d'héberger la partie : {resultat}.";
			GD.PushWarning(Message.Text);
			return;
		}

		Partie.OuvrirSalle((NiveauDifficulte)ChoixDifficulte.GetSelectedId());
		string adresses = string.Join(", ", GestionnaireReseau.AdressesLocales());
		if (adresses.Length == 0)
			adresses = AdresseBoucleLocale;
		AfficherAttente($"En attente d'un adversaire…\nAdresse à lui donner : {adresses}");
	}

	private void RejoindrePartie()
	{
		string adresse = ChampAdresse.Text.Trim();
		if (!IPAddress.TryParse(adresse, out _))
		{
			Message.Text = "Entre une adresse IP valide.";
			return;
		}

		Error resultat = GestionnaireReseau.Instance.Rejoindre(adresse);
		if (resultat != Error.Ok)
		{
			Message.Text = $"Impossible de rejoindre la partie : {resultat}.";
			GD.PushWarning(Message.Text);
			return;
		}

		AfficherAttente("Connexion à l'hôte…");
	}

	/// <summary> Pendant l'attente, seul le bouton Annuler reste disponible. </summary>
	private void AfficherAttente(string message)
	{
		Message.Text = message;
		ChoixDifficulte.Disabled = true;
		BoutonHeberger.Disabled = true;
		BoutonRejoindre.Disabled = true;
		ChampAdresse.Editable = false;
		BoutonAnnuler.Show();
	}

	private void AfficherMenuDisponible(string message)
	{
		Show();
		AfficherVueMenu();
		Message.Text = message;
		ChoixDifficulte.Disabled = false;
		BoutonHeberger.Disabled = false;
		BoutonRejoindre.Disabled = false;
		ChampAdresse.Editable = true;
		BoutonAnnuler.Hide();
	}

	private void SurConnexionReussie()
	{
		Partie.AttendreDepart();
		Message.Text = "Connecté ! La partie commence…";
	}

	private void SurConnexionEchouee() =>
		AfficherMenuDisponible("La connexion a échoué. Vérifie l'adresse IP et réessaie.");

	/// <summary>
	/// Avant le départ seulement (pendant la partie, c'est l'écran de fin qui l'annonce) : l'hôte a annulé,
	/// ou il refuse ce joueur parce que la partie est complète.
	/// </summary>
	private void SurHoteDeconnecte()
	{
		if (Partie.Etat == EtatPartie.AuMenu || Partie.Etat == EtatPartie.EnAttente)
			AfficherMenuDisponible("L'hôte a fermé la connexion : la partie est peut-être déjà commencée.");
	}

	private void SurPartieDemarree(ParametresDifficulte parametres) => Hide();

	private void SurMeilleurScoreChange(NiveauDifficulte niveau, int score) => MettreAJourAffichageClassement();

	private void AfficherClassement()
	{
		MettreAJourAffichageClassement();
		VueMenu.Hide();
		VueClassement.Show();
	}

	private void AfficherVueMenu()
	{
		VueClassement.Hide();
		VueMenu.Show();
	}

	private void MettreAJourAffichageClassement()
	{
		if (Classement.ErreurChargement != null)
		{
			Scores.Text = $"Classement indisponible : {Classement.ErreurChargement}";
			return;
		}

		List<string> lignes = new();
		foreach (ParametresDifficulte parametres in Partie.Difficultes)
			lignes.Add($"{parametres.Nom} : {FormatMonnaie.Formater(Classement.MeilleurScore(parametres.Niveau))}");
		Scores.Text = string.Join("\n", lignes);
	}
}
