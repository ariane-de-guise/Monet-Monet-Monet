using Godot;

/// <summary>
/// Champ de vision du garde (GDD p. 9) : un voleur est vu s'il est dans le cône de vision (distance et
/// angle) et que rien ne cache la ligne droite entre les yeux du garde et lui. Le nœud se place à la
/// hauteur des yeux, sous le modèle : son avant est celui du garde.
/// </summary>
public partial class VisionGarde : Node3D
{
	[Export(PropertyHint.Range, "1,50,0.5,suffix:m")] public float Distance { get; set; } = 10.0f;

	/// <summary> Angle total du cône, de gauche à droite. </summary>
	[Export(PropertyHint.Range, "10,360,1,suffix:°")] public float AngleVision { get; set; } = 90.0f;

	/// <summary> Couches qui bloquent la vue : le décor. </summary>
	[Export(PropertyHint.Layers3DPhysics)] public uint MasqueObstacles { get; set; } = 1;

	/// <summary> Hauteur, au-dessus des pieds, du point du voleur que le garde regarde. </summary>
	[Export(PropertyHint.Range, "0,2,0.05,suffix:m")] public float HauteurCible { get; set; } = 0.9f;

	public bool Voit(Joueur voleur)
	{
		Vector3 cible = voleur.GlobalPosition + Vector3.Up * HauteurCible;
		Vector3 versCible = cible - GlobalPosition;
		if (versCible.Length() > Distance)
			return false;

		return DansLeCone(versCible) && !ObstacleEntre(cible);
	}

	private bool DansLeCone(Vector3 versCible)
	{
		Vector3 horizontale = new(versCible.X, 0.0f, versCible.Z);
		if (horizontale.LengthSquared() < Mathf.Epsilon)
			return true;

		Vector3 avant = -GlobalBasis.Z;
		avant.Y = 0.0f;
		return Mathf.RadToDeg(avant.AngleTo(horizontale)) <= AngleVision / 2.0f;
	}

	private bool ObstacleEntre(Vector3 cible)
	{
		var requete = PhysicsRayQueryParameters3D.Create(GlobalPosition, cible, MasqueObstacles);
		return GetWorld3D().DirectSpaceState.IntersectRay(requete).Count > 0;
	}
}
