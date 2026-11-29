using System.Threading.Tasks;
using Godot;

/// <summary>
/// Composant dédié aux cinématiques (cours 6, CutsceneController ; GDD p. 6 et 12). Il ne fait que
/// choisir la cinématique selon le déroulement de la partie et la lancer ; chaque cinématique est une
/// scène qui passe elle-même l'état du jeu en cinématique, joue sa chronologie, attend sa fin, puis
/// rend le contrôle au joueur.
/// <para>
/// Contrairement au cours, aucune Area3D ne déclenche les cinématiques : elles suivent les décisions
/// de la partie (départ, sortie, fin), connues des deux joueurs par les signaux de <see cref="Partie"/> ;
/// un contrôleur central les reçoit donc et lance la bonne.
/// </para>
/// <list type="bullet">
/// <item>Début de partie : chaque voleur descend du plafond par une corde.</item>
/// <item>Sortie : le voleur remonte au plafond par la corde.</item>
/// <item>Fin de partie : danse sur une étoile si le voleur local est sorti, prison sinon. Un voleur
/// qui gagne sans être sorti (adversaire déconnecté) n'a pas de cinématique : il reste dans le musée,
/// sous l'écran de fin qui annonce sa victoire.</item>
/// </list>
/// La corde de l'adversaire se joue aussitôt, sans retirer le contrôle au joueur local ; la
/// cinématique de fin attend la fin de la corde du voleur local.
/// </summary>
public partial class ControleurCinematiques : Node3D
{
	/// <summary> Instanciée à la position de chaque voleur, orientée comme ce nœud (cadrage de sa caméra). </summary>
	[Export] public PackedScene SceneCorde { get; set; } = null!;

	[ExportGroup("Composants")]
	[Export] public Partie Partie { get; set; } = null!;
	[Export] public CinematiqueVictoire Victoire { get; set; } = null!;
	[Export] public CinematiqueEchec Echec { get; set; } = null!;

	/// <summary>
	/// Lancée après la cinématique de fin, dont la chronologie dure jusqu'à la fin de son son. Le son de
	/// sortie (5 s) est alors fini : la remontée et l'entrée de la danse durent 5,8 s.
	/// </summary>
	[ExportGroup("Sons")]
	[Export] public SignalSonore? MusiqueFin { get; set; }

	private Joueur? _voleurLocal;

	/// <summary> Dernière corde du voleur local (descente ou remontée). </summary>
	private Task _cordeLocale = Task.CompletedTask;

	public override void _Ready()
	{
		Partie.VoleurMisEnJeu += SurVoleurMisEnJeu;
		Partie.VoleurSorti += SurVoleurSorti;
		Partie.PartieTerminee += SurPartieTerminee;
	}

	public override void _ExitTree()
	{
		Partie.VoleurMisEnJeu -= SurVoleurMisEnJeu;
		Partie.VoleurSorti -= SurVoleurSorti;
		Partie.PartieTerminee -= SurPartieTerminee;
		// L'autoload survit au retour au menu, qui recharge la scène.
		GestionnaireJeu.Instance.Changer(EtatJeu.Jeu);
	}

	private void SurVoleurMisEnJeu(Joueur voleur)
	{
		if (voleur.IsMultiplayerAuthority())
			_voleurLocal = voleur;
		JouerCorde(voleur, SensCorde.Descente);
	}

	private void SurVoleurSorti(Joueur voleur) => JouerCorde(voleur, SensCorde.Remontee);

	private void JouerCorde(Joueur voleur, SensCorde sens)
	{
		CinematiqueCorde corde = SceneCorde.Instantiate<CinematiqueCorde>();
		AddChild(corde);
		corde.GlobalPosition = voleur.GlobalPosition;

		bool voleurLocal = voleur == _voleurLocal;
		Task cinematique = corde.Jouer(voleur.CreerDoublure(), voleur.Modele, sens, voleurLocal);
		if (voleurLocal)
			_cordeLocale = cinematique;
	}

	/// <summary>
	/// Après chaque attente, la scène a pu être rechargée (retour au menu) : la suite est alors abandonnée, pour
	/// ne pas lancer la musique de fin dans le menu.
	/// </summary>
	private async void SurPartieTerminee(ResultatPartie resultat, bool sorti, int valeurButin, string raison)
	{
		// Le voleur qui sort au moment où la partie se termine remonte d'abord par la corde.
		await _cordeLocale;
		if (!IsInsideTree())
			return;

		// Les sons du musée (alerte d'un garde, coups…) se taisent : seuls ceux de la cinématique de fin jouent.
		GestionnaireAudio.Instance.ArreterEffets();

		Joueur? voleur = _voleurLocal;
		if (voleur != null && sorti)
		{
			bool gagne = resultat != ResultatPartie.Defaite;
			await Victoire.Jouer(voleur.CreerDoublure(), voleur.Inventaire.Butin, valeurButin, gagne);
		}
		else if (voleur != null && resultat != ResultatPartie.Victoire)
		{
			await Echec.Jouer();
		}

		if (!IsInsideTree())
			return;

		GestionnaireAudio.Instance.JouerMusique(MusiqueFin);
	}
}
