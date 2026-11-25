using Godot;

/// <summary>
/// Région de navigation du musée (GDD p. 9) : fabrique la carte des endroits où les gardes peuvent
/// marcher à partir des collisions du musée, au chargement de la scène. Ainsi, si l'équipe change le
/// plan du musée, les gardes suivent sans rien refaire. Le maillage de navigation lit le groupe du
/// musée ; la carte de navigation prend la finesse (cellules) du maillage.
/// </summary>
public partial class NavigationMusee : NavigationRegion3D
{
	public override void _Ready()
	{
		Rid carte = GetNavigationMap();
		NavigationServer3D.MapSetCellSize(carte, NavigationMesh.CellSize);
		NavigationServer3D.MapSetCellHeight(carte, NavigationMesh.CellHeight);
		BakeNavigationMesh(false);
	}
}
