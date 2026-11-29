using Godot;

/// <summary>
/// Musique et sons du déroulement de la partie (cours 6) : musique au départ, son de sortie du voleur local,
/// alarme des dernières secondes, arrêt de la musique à la fin. Il n'écoute que les signaux de <see cref="Partie"/>,
/// émis chez les deux joueurs, et demande chaque son à <see cref="GestionnaireAudio"/>. La musique de fin suit la
/// cinématique de fin (<see cref="ControleurCinematiques"/>).
/// </summary>
public partial class SonsPartie : Node
{
	/// <summary> L'alarme de la minuterie joue en boucle pendant ces dernières secondes de la partie (s). </summary>
	[Export] public int SecondesAlarme { get; set; } = 10;

	[ExportGroup("Composants")]
	[Export] public Partie Partie { get; set; } = null!;

	[ExportGroup("Sons")]
	[Export] public SignalSonore? MusiquePartie { get; set; }
	[Export] public SignalSonore? SonSortie { get; set; }
	[Export] public SignalSonore? AlarmeMinuterie { get; set; }

	public override void _Ready()
	{
		Partie.PartieDemarree += SurPartieDemarree;
		Partie.SecondesRestantesChangees += SurSecondesRestantesChangees;
		Partie.JoueurLocalSorti += SurJoueurLocalSorti;
		Partie.PartieTerminee += SurPartieTerminee;
	}

	/// <summary>
	/// Retour au menu : la scène est rechargée, mais les lecteurs des effets appartiennent à l'autoload et lui
	/// survivent. Ils sont donc arrêtés ici, pour qu'aucun son de la partie ne continue dans le menu.
	/// </summary>
	public override void _ExitTree()
	{
		Partie.PartieDemarree -= SurPartieDemarree;
		Partie.SecondesRestantesChangees -= SurSecondesRestantesChangees;
		Partie.JoueurLocalSorti -= SurJoueurLocalSorti;
		Partie.PartieTerminee -= SurPartieTerminee;
		GestionnaireAudio.Instance.ArreterAlarme();
		GestionnaireAudio.Instance.ArreterEffets();
	}

	private void SurPartieDemarree(ParametresDifficulte parametres) => GestionnaireAudio.Instance.JouerMusique(MusiquePartie);

	/// <summary> Le voleur local sorti du musée n'est plus concerné par la minuterie. </summary>
	private void SurSecondesRestantesChangees(int secondes)
	{
		if (secondes > 0 && secondes <= SecondesAlarme && !Partie.VoleurLocalSorti)
			GestionnaireAudio.Instance.JouerAlarme(AlarmeMinuterie);
	}

	private void SurJoueurLocalSorti(int valeurButin)
	{
		GestionnaireAudio.Instance.ArreterAlarme();
		GestionnaireAudio.Instance.JouerEffet(SonSortie);
	}

	private void SurPartieTerminee(ResultatPartie resultat, bool sorti, int valeurButin, string raison)
	{
		GestionnaireAudio.Instance.ArreterMusique();
		GestionnaireAudio.Instance.ArreterAlarme();
	}
}
