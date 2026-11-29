using Godot;

/// <summary>
/// Cours 11, diapo 7 : le client calcule la position de son voleur, mais le serveur doit la valider.
/// Cette position suit celle reçue sans jamais aller plus vite que la course ; l'hôte s'en sert pour
/// vérifier la portée d'un vol, d'une poussée ou d'un dépôt, et une téléportation ne sert donc à rien.
/// </summary>
public partial class PositionValidee : Node
{
	/// <summary> Marge sur la vitesse de course, pour rattraper un retard du réseau (1 = vitesse de course). </summary>
	[Export] public float MargeVitesse { get; set; } = 1.5f;

	[ExportGroup("Composants")]
	[Export] public Joueur Joueur { get; set; } = null!;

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
