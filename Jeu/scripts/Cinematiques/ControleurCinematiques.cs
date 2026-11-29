using System;
using System.Threading.Tasks;
using Godot;

/// <summary>
/// Composant dédié aux cinématiques (cours 6 ; GDD p. 6 et 12). Il ne fait qu'orchestrer : choisir
/// la cinématique selon le déroulement de la partie, passer l'état du jeu en cinématique
/// (<see cref="GestionnaireJeu"/>), la lancer, attendre sa fin, puis rendre le contrôle au joueur.
/// Chaque cinématique est une scène avec sa chronologie (AnimationPlayer) et, au besoin, sa caméra.
/// <list type="bullet">
/// <item>Début de partie : chaque voleur descend du plafond par une corde.</item>
/// <item>Sortie : le voleur remonte au plafond par la corde.</item>
/// <item>Fin de partie : danse sur une étoile si le voleur local est sorti, prison sinon. Un voleur
/// qui gagne sans être sorti (adversaire déconnecté) n'a pas de cinématique.</item>
/// </list>
/// Les cinématiques du voleur local se jouent l'une après l'autre ; celles de l'adversaire
/// (descente, remontée) se jouent aussitôt, sans retirer le contrôle au joueur local.
/// </summary>
public partial class ControleurCinematiques : Node3D
{
	/// <summary>
	/// Le son de la cinématique de fin (victoire, rire ou prison) est terminé, ou aucune cinématique
	/// de fin ne joue : la musique de fin peut commencer.
	/// </summary>
	[Signal] public delegate void SonFinTermineEventHandler();

	[Export] public Partie Partie { get; set; } = null!;

	[ExportGroup("Cinématiques")]
	/// <summary> Instanciée à la position de chaque voleur, orientée comme ce nœud (cadrage de sa caméra). </summary>
	[Export] public PackedScene SceneCorde { get; set; } = null!;
	[Export] public CinematiqueVictoire Victoire { get; set; } = null!;
	[Export] public CinematiqueEchec Echec { get; set; } = null!;

	private Joueur? _voleurLocal;
	private Task _derniereCinematique = Task.CompletedTask;
	private int _cinematiquesEnCours;

	public override void _Ready()
	{
		Partie.VoleurMisEnJeu += SurVoleurMisEnJeu;
		Partie.VoleurSorti += SurVoleurSorti;
		Partie.PartieTerminee += SurPartieTerminee;
		Victoire.SonTermine += SurSonFinTermine;
		Echec.SonTermine += SurSonFinTermine;
	}

	public override void _ExitTree()
	{
		Partie.VoleurMisEnJeu -= SurVoleurMisEnJeu;
		Partie.VoleurSorti -= SurVoleurSorti;
		Partie.PartieTerminee -= SurPartieTerminee;
		Victoire.SonTermine -= SurSonFinTermine;
		Echec.SonTermine -= SurSonFinTermine;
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

	private void SurPartieTerminee(ResultatPartie resultat, bool sorti, int valeurButin, string raison)
	{
		Joueur? voleur = _voleurLocal;
		if (voleur != null && sorti)
		{
			bool gagne = resultat != ResultatPartie.Defaite;
			Enchainer(() => Victoire.Jouer(voleur.CreerDoublure(), voleur.InventaireJoueur?.Butin ?? [], valeurButin, gagne));
		}
		else if (voleur != null && resultat != ResultatPartie.Victoire)
			Enchainer(Echec.Jouer);
		else
			SurSonFinTermine();
	}

	private void SurSonFinTermine() => EmitSignal(SignalName.SonFinTermine);

	private void JouerCorde(Joueur voleur, SensCorde sens)
	{
		var corde = SceneCorde.Instantiate<CinematiqueCorde>();
		AddChild(corde);
		corde.GlobalPosition = voleur.GlobalPosition;

		if (voleur == _voleurLocal)
			Enchainer(() => corde.Jouer(voleur.CreerDoublure(), voleur.Modele, sens, cadrer: true));
		else
			_ = corde.Jouer(voleur.CreerDoublure(), voleur.Modele, sens, cadrer: false);
	}

	/// <summary> Joue une cinématique du voleur local après celles déjà prévues, en état de cinématique. </summary>
	private void Enchainer(Func<Task> cinematique)
	{
		_cinematiquesEnCours++;
		GestionnaireJeu.Instance.Changer(EtatJeu.Cinematique);
		_derniereCinematique = JouerApres(_derniereCinematique, cinematique);
	}

	private async Task JouerApres(Task precedente, Func<Task> cinematique)
	{
		try
		{
			await precedente;
			await cinematique();
		}
		finally
		{
			_cinematiquesEnCours--;
			if (_cinematiquesEnCours == 0)
				GestionnaireJeu.Instance.Changer(EtatJeu.Jeu);
		}
	}
}
