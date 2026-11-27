using Godot;

/// <summary>
/// Cadrage de la mini-carte, vue de dessus : le point au centre, l'angle de rotation de la carte et
/// la hauteur visible en mètres. Valeur immuable, partagée par la caméra qui dessine le musée et par
/// la superposition qui dessine les icônes : les deux utilisent ainsi exactement la même projection.
/// </summary>
/// <param name="Centre">Point du monde affiché au centre de la carte (seules X et Z comptent).</param>
/// <param name="Lacet">Rotation autour de l'axe vertical : le haut de la carte regarde dans cette direction.</param>
/// <param name="Taille">Hauteur de la carte, en mètres.</param>
public readonly record struct VueMiniCarte(Vector3 Centre, float Lacet, float Taille)
{
	/// <summary> Direction du monde qui pointe vers le haut de la carte. </summary>
	public Vector3 Haut => new(-Mathf.Sin(Lacet), 0.0f, -Mathf.Cos(Lacet));

	/// <summary> Direction du monde qui pointe vers la droite de la carte. </summary>
	public Vector3 Droite => new(Mathf.Cos(Lacet), 0.0f, -Mathf.Sin(Lacet));

	/// <summary> Orientation de la caméra orthographique : elle regarde vers le bas, sa tête vers le haut de la carte. </summary>
	public Basis OrientationCamera => new(Droite, Haut, Vector3.Up);

	public static VueMiniCarte Interpoler(VueMiniCarte depart, VueMiniCarte arrivee, float poids) => new(
		depart.Centre.Lerp(arrivee.Centre, poids),
		Mathf.LerpAngle(depart.Lacet, arrivee.Lacet, poids),
		Mathf.Lerp(depart.Taille, arrivee.Taille, poids));

	/// <summary> Lacet qui place devant la direction donnée (dans le plan horizontal) le haut de la carte. </summary>
	public static float LacetVers(Vector3 direction) => Mathf.Atan2(-direction.X, -direction.Z);

	/// <summary> Position, en pixels de la carte, d'un point du monde. </summary>
	public Vector2 Projeter(Vector3 pointMonde, Vector2 tailleCarte)
	{
		float pixelsParMetre = tailleCarte.Y / Taille;
		return tailleCarte / 2.0f + ProjeterDirection(pointMonde - Centre) * pixelsParMetre;
	}

	/// <summary> Direction sur la carte (axe Y vers le bas, comme à l'écran) d'une direction du monde. </summary>
	public Vector2 ProjeterDirection(Vector3 directionMonde) =>
		new(directionMonde.Dot(Droite), -directionMonde.Dot(Haut));
}
