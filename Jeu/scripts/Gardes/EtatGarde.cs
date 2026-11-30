/// <summary> États de la machine à états du garde de sécurité (GDD p. 9). </summary>
public enum EtatGarde
{
	/// <summary> Avant le départ et après la fin de la partie : reste sur place. </summary>
	Arret,

	/// <summary> Suit son parcours à vitesse de marche. </summary>
	Patrouille,

	/// <summary> Court vers le voleur qu'il a aperçu. </summary>
	Poursuite,

	/// <summary> Vient de capturer un voleur : reste sur place un instant, puis reprend sa patrouille. </summary>
	Capture,
}
