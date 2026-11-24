using Godot;

/// <summary>
/// Position du voleur qui ne peut pas avancer plus vite qu'à la course. Chaque joueur envoie
/// lui-même la position de son voleur : l'hôte valide donc les actions déterminantes (vol, poussée,
/// sortie) avec cette position plutôt qu'avec la position reçue, pour qu'un client modifié ne puisse
/// pas se téléporter près d'une œuvre ou dans la zone de sortie. La hauteur suit la position reçue,
/// car une chute peut être plus rapide que la course.
/// </summary>
public partial class PositionValidee : Node
{
	[Export] public Joueur Joueur { get; set; } = null!;

	/// <summary>
	/// Multiplie la vitesse de course du voleur. La marge permet de rattraper rapidement l'écart
	/// causé par un ralentissement du réseau.
	/// </summary>
	[Export(PropertyHint.Range, "1,3,0.05")] public float MargeVitesse { get; set; } = 1.5f;

	public Vector3 Position { get; private set; }

	public override void _Ready() => Position = Joueur.GlobalPosition;

	public override void _PhysicsProcess(double delta)
	{
		Vector3 recue = Joueur.GlobalPosition;
		Vector2 horizontale = new Vector2(Position.X, Position.Z).MoveToward(
			new Vector2(recue.X, recue.Z), Joueur.VitesseCourse * MargeVitesse * (float)delta);
		Position = new Vector3(horizontale.X, recue.Y, horizontale.Y);
	}
}
