/// <summary> États de la partie, gérés par <see cref="Partie"/>. </summary>
public enum EtatPartie
{
	/// <summary> Menu principal, aucune connexion. </summary>
	AuMenu,
	/// <summary> L'hôte attend son adversaire, ou le client attend le départ. </summary>
	EnAttente,
	EnCours,
	Terminee,
}
