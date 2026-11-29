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
	[Export] public Partie Partie { get; set; } = null!;
	[Export] public Classement Classement { get; set; } = null!;

	/// <summary> Le retour au menu recharge la scène : la musique du menu reprend à chaque fois. </summary>
	[Export] private SignalSonore? _musiqueMenu;

	[ExportGroup("Interface")]
	[Export] private Control _vueMenu = null!;
	[Export] private Control _vueClassement = null!;
	[Export] private OptionButton _choixDifficulte = null!;
	[Export] private Button _boutonHeberger = null!;
	[Export] private LineEdit _champAdresse = null!;
	[Export] private Button _boutonRejoindre = null!;
	[Export] private Button _boutonAnnuler = null!;
	[Export] private Button _boutonClassement = null!;
	[Export] private Label _message = null!;
	[Export] private Label _scores = null!;
	[Export] private Button _boutonRetour = null!;

	public override void _Ready()
	{
		foreach (ParametresDifficulte parametres in Partie.Difficultes)
			_choixDifficulte.AddItem(parametres.Nom, (int)parametres.Niveau);
		_choixDifficulte.Select(_choixDifficulte.GetItemIndex((int)NiveauDifficulte.Normal));

		_boutonHeberger.Pressed += HebergerPartie;
		_boutonRejoindre.Pressed += RejoindrePartie;
		_boutonAnnuler.Pressed += Partie.RetournerAuMenu;
		_boutonClassement.Pressed += AfficherClassement;
		_boutonRetour.Pressed += RetourAuMenu;

		GestionnaireReseau.Instance.ConnexionReussie += SurConnexionReussie;
		GestionnaireReseau.Instance.ConnexionEchouee += SurConnexionEchouee;
		GestionnaireReseau.Instance.HoteDeconnecte += SurHoteDeconnecte;
		Partie.PartieDemarree += SurPartieDemarree;
		Classement.MeilleurScoreChange += SurMeilleurScoreChange;
		MettreAJourAffichageClassement();
		GestionnaireAudio.Instance.JouerMusique(_musiqueMenu);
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
			_message.Text = $"Impossible d'héberger la partie : {resultat}.";
			GD.PushWarning(_message.Text);
			return;
		}

		Partie.OuvrirSalle((NiveauDifficulte)_choixDifficulte.GetSelectedId());
		string adresses = string.Join(", ", GestionnaireReseau.AdressesLocales());
		if (adresses.Length == 0)
			adresses = "127.0.0.1";
		AfficherAttente($"En attente d'un adversaire…\nAdresse à lui donner : {adresses}");
	}

	private void RejoindrePartie()
	{
		string adresse = _champAdresse.Text.Trim();
		if (!IPAddress.TryParse(adresse, out _))
		{
			_message.Text = "Entre une adresse IP valide.";
			return;
		}

		Error resultat = GestionnaireReseau.Instance.Rejoindre(adresse);
		if (resultat != Error.Ok)
		{
			_message.Text = $"Impossible de rejoindre la partie : {resultat}.";
			GD.PushWarning(_message.Text);
			return;
		}

		AfficherAttente("Connexion à l'hôte…");
	}

	/// <summary> Pendant l'attente, seul le bouton Annuler reste disponible. </summary>
	private void AfficherAttente(string message)
	{
		_message.Text = message;
		_choixDifficulte.Disabled = true;
		_boutonHeberger.Disabled = true;
		_boutonRejoindre.Disabled = true;
		_champAdresse.Editable = false;
		_boutonAnnuler.Show();
	}

	private void AfficherMenuDisponible(string message)
	{
		Show();
		RetourAuMenu();
		_message.Text = message;
		_choixDifficulte.Disabled = false;
		_boutonHeberger.Disabled = false;
		_boutonRejoindre.Disabled = false;
		_champAdresse.Editable = true;
		_boutonAnnuler.Hide();
	}

	private void SurConnexionReussie()
	{
		Partie.AttendreDepart();
		_message.Text = "Connecté ! La partie commence…";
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
		_vueMenu.Hide();
		_vueClassement.Show();
	}

	private void RetourAuMenu()
	{
		_vueClassement.Hide();
		_vueMenu.Show();
	}

	private void MettreAJourAffichageClassement()
	{
		if (Classement.ErreurChargement != null)
		{
			_scores.Text = $"Classement indisponible : {Classement.ErreurChargement}";
			return;
		}

		string texte = "";
		foreach (ParametresDifficulte parametres in Partie.Difficultes)
			texte += $"{parametres.Nom} : {Classement.MeilleurScore(parametres.Niveau)} $\n";
		_scores.Text = texte.TrimEnd();
	}
}
