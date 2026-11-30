/// <summary>
/// État de contrôle du jeu local (cours 6, patron État) : le joueur joue, ou une cinématique a la main.
/// Distinct de <see cref="EtatPartie"/>, qui décrit le déroulement de la partie, commun aux deux peers.
/// </summary>
public enum EtatJeu
{
	Jeu,
	Cinematique,
}
