using Godot;

/// <summary>
/// Choisit l'animation du garde dans son AnimationTree (GDD p. 12) : la machine à états « Etats »
/// passe du repos à la marche (patrouille), à la course (poursuite) et à « Attraper » (capture),
/// avec des fondus. Reçoit le signal <c>EtatChange</c> du garde, émis chez les deux joueurs.
/// </summary>
public partial class AnimationsGarde : AnimationTree
{
	private static readonly StringName LectureEtats = "parameters/Etats/playback";

	private static readonly StringName AnimationRepos = "Repos";
	private static readonly StringName AnimationMarche = "Marche";
	private static readonly StringName AnimationCourse = "Course";
	private static readonly StringName AnimationAttraper = "Attraper";

	private EtatGarde _etat = EtatGarde.Arret;

	public override void _Ready() => AfficherEtat();

	public void SurEtatChange(EtatGarde nouvelEtat)
	{
		_etat = nouvelEtat;
		// Chez l'adversaire, l'état peut arriver avec l'apparition, avant que l'arbre soit prêt.
		if (IsNodeReady())
			AfficherEtat();
	}

	private void AfficherEtat()
	{
		var lecture = (AnimationNodeStateMachinePlayback)Get(LectureEtats);
		lecture.Travel(NomAnimation(_etat));
	}

	private static StringName NomAnimation(EtatGarde etat) => etat switch
	{
		EtatGarde.Patrouille => AnimationMarche,
		EtatGarde.Poursuite => AnimationCourse,
		EtatGarde.Capture => AnimationAttraper,
		_ => AnimationRepos,
	};
}
