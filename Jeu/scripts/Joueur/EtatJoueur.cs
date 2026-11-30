/// <summary>
/// États de déplacement du joueur. Chaque nom est aussi celui d'un état de la machine à états
/// « Etats » de son AnimationTree (<see cref="AnimationsVoleur"/>).
/// </summary>
public enum EtatJoueur
{
	Repos,
	Marche,
	Course,
	Saut,
	Etourdi,
}
