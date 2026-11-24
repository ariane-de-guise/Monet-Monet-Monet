using Godot;

/// <summary>
/// Position du voleur qui ne peut pas avancer plus vite qu'à la course. Le client envoie lui-même sa
/// position : l'hôte valide les actions avec celle-ci pour qu'une téléportation ne serve à rien.
/// </summary>
public partial class PositionValidee : Node
{
	[Export] public Joueur Joueur { get; set; } = null!;

	/// <summary> Marge sur la vitesse de course, pour rattraper un retard du réseau. </summary>
	[Export] public float MargeVitesse { get; set; } = 1.5f;

	public Vector3 Position { get; private set; }

	public override void _Ready() => Position = Joueur.GlobalPosition;

	public override void _PhysicsProcess(double delta)
	{
		Vector3 recue = Joueur.GlobalPosition;
		float distanceMax = Joueur.VitesseCourse * MargeVitesse * (float)delta;
		Vector2 horizontale = new Vector2(Position.X, Position.Z).MoveToward(new Vector2(recue.X, recue.Z), distanceMax);
		// La hauteur suit la position reçue : une chute peut être plus rapide que la course.
		Position = new Vector3(horizontale.X, recue.Y, horizontale.Y);
	}
}
