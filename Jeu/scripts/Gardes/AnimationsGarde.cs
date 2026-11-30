using Godot;

/// <summary>
/// Choisit l'animation du garde dans son AnimationTree (GDD p. 12) : le nœud Transition « Etat »
/// passe du repos à la marche (patrouille), à la course (poursuite) et à « Attraper » (capture), avec
/// un fondu. Reçoit le signal <c>EtatChange</c> du garde (connexion dans <c>garde.tscn</c>), émis chez les deux joueurs.
/// <para>
/// Un nœud Transition plutôt qu'une machine à états : le garde peut changer d'état pendant un fondu
/// (reprendre sa patrouille puis repérer aussitôt un voleur). Le Transition change tout de suite
/// d'animation, alors qu'une machine à états attend la fin du fondu.
/// </para>
/// </summary>
public partial class AnimationsGarde : AnimationTree
{
	private const string AnimationRepos = "Repos";
	private const string AnimationMarche = "Marche";
	private const string AnimationCourse = "Course";
	private const string AnimationAttraper = "Attraper";

	private static readonly StringName DemandeTransition = "parameters/Etat/transition_request";

	private EtatGarde _etat = EtatGarde.Arret;

	public override void _Ready() => AfficherEtat();

	public void SurEtatChange(EtatGarde nouvelEtat)
	{
		_etat = nouvelEtat;
		// Chez l'adversaire, l'état peut arriver avec l'apparition, avant que l'arbre soit prêt.
		if (IsNodeReady())
			AfficherEtat();
	}

	private void AfficherEtat() => Set(DemandeTransition, NomAnimation(_etat));

	private static string NomAnimation(EtatGarde etat)
	{
		switch (etat)
		{
			case EtatGarde.Patrouille:
				return AnimationMarche;

			case EtatGarde.Poursuite:
				return AnimationCourse;

			case EtatGarde.Capture:
				return AnimationAttraper;

			default:
				return AnimationRepos;
		}
	}
}
