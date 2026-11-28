using Godot;

/// <summary>
/// Gestionnaire audio centralisé : musique de partie et sons globaux, non positionnels. Il écoute
/// les signaux de la partie, des gardes et du voleur local ; aucun système ne le connaît.
/// Les sons positionnels des voleurs sont confiés à <see cref="SonsVoleur"/>.
/// </summary>
public partial class GestionnaireAudio : Node
{
	[Export] public Partie Partie { get; set; } = null!;

	/// <summary> Conteneur où <see cref="ApparitionGardes"/> ajoute les gardes, chez les deux joueurs. </summary>
	[Export] public Node3D Gardes { get; set; } = null!;

	[ExportGroup("Lecteurs")]
	[Export] public AudioStreamPlayer Musique { get; set; } = null!;
	[Export] public AudioStreamPlayer MusiqueMenu { get; set; } = null!;
	[Export] public AudioStreamPlayer MusiqueFin { get; set; } = null!;
	[Export] public AudioStreamPlayer DetectionCamera { get; set; } = null!;
	[Export] public AudioStreamPlayer AlarmeGarde { get; set; } = null!;
	[Export] public AudioStreamPlayer Succes { get; set; } = null!;
	[Export] public AudioStreamPlayer Coup { get; set; } = null!;

	private Immobilisation? _immobilisationLocale;

	public override void _Ready()
	{
		Partie.PartieDemarree += SurPartieDemarree;
		Partie.PartieTerminee += SurPartieTerminee;
		Partie.VoleurMisEnJeu += SurVoleurMisEnJeu;
		// ChildEnteredTree plutôt que MultiplayerSpawner.Spawned, qui n'est émis que chez le client.
		Gardes.ChildEnteredTree += SurGardeAjoute;
		// La musique de fin suit le son de victoire, pour ne pas le couvrir.
		Succes.Finished += LancerMusiqueFin;	// ←

		// La scène s'ouvre sur le menu principal ; le retour au menu la recharge.
		MusiqueMenu.Play();
	}

	public override void _ExitTree()
	{
		Partie.PartieDemarree -= SurPartieDemarree;
		Partie.PartieTerminee -= SurPartieTerminee;
		Partie.VoleurMisEnJeu -= SurVoleurMisEnJeu;
		Succes.Finished -= LancerMusiqueFin;
		Gardes.ChildEnteredTree -= SurGardeAjoute;

		if (_immobilisationLocale != null && IsInstanceValid(_immobilisationLocale))
			_immobilisationLocale.Debutee -= SurImmobilisationLocale;
	}

private void SurPartieDemarree(ParametresDifficulte parametres)
	{
		MusiqueMenu.Stop();
		Musique.Play();
	}
	private void SurPartieTerminee(ResultatPartie resultat, bool sorti, int valeurButin, string raison)
	{
		Musique.Stop();
		if (resultat == ResultatPartie.Victoire)
			Succes.Play();
		else
			LancerMusiqueFin();
	}
	
	private void LancerMusiqueFin() => MusiqueFin.Play();


	/// <summary> Seul le voleur local compte : les sons globaux ne concernent que le joueur de cet écran. </summary>
	private void SurVoleurMisEnJeu(Joueur voleur)
	{
		if (!voleur.IsMultiplayerAuthority() || _immobilisationLocale != null)
			return;

		_immobilisationLocale = voleur.Immobilisation;
		_immobilisationLocale.Debutee += SurImmobilisationLocale;
	}

	private void SurImmobilisationLocale(double duree, CauseImmobilisation cause)
	{
		switch (cause)
		{
			case CauseImmobilisation.Camera:
				DetectionCamera.Play();
				break;
			case CauseImmobilisation.Poussee:
				Coup.Play();
				break;
		}
	}

	private void SurGardeAjoute(Node noeud)
	{
		if (noeud is Garde garde)
			garde.EtatChange += SurEtatGardeChange;
	}

	/// <summary> Le garde se réveille : il commence une poursuite. Plusieurs gardes ne superposent pas l'alarme. </summary>
	private void SurEtatGardeChange(EtatGarde nouvelEtat)
	{
		if (nouvelEtat == EtatGarde.Poursuite && !AlarmeGarde.Playing)
			AlarmeGarde.Play();
	}
}
