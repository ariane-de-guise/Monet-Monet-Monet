using Godot;

/// <summary>
/// Trouve le chemin du garde sur la carte de navigation du musée. Comme dans le cours, le
/// NavigationAgent3D fournit le trajet sans déplacer le corps : ce composant rend la direction
/// horizontale vers le prochain point du trajet, et <see cref="Garde"/> applique la vitesse.
/// </summary>
public partial class DeplacementGarde : Node
{
	[Export] public NavigationAgent3D Agent { get; set; } = null!;

	/// <summary> Corps déplacé (le garde), dont la position sert de départ au trajet. </summary>
	[Export] public Node3D Corps { get; set; } = null!;

	[Export(PropertyHint.Range, "0.1,3,0.1,suffix:m")] public float DistancePointAtteint { get; set; } = 0.8f;

	/// <summary> Le chemin est recalculé au plus une fois par intervalle, pour ménager le serveur de navigation. </summary>
	[Export(PropertyHint.Range, "0.05,2,0.05,suffix:s")] public double IntervalleRecalcul { get; set; } = 0.2;

	/// <summary> Distance dont la cible doit bouger pour que le chemin soit recalculé. </summary>
	[Export(PropertyHint.Range, "0.01,2,0.01,suffix:m")] public float DeplacementCibleMinimal { get; set; } = 0.1f;

	private Vector3? _cibleAgent;
	private double _prochainRecalcul;

	/// <returns> Direction unitaire et horizontale, ou zéro si le garde est déjà sur le point du trajet. </returns>
	public Vector3 DirectionVers(Vector3 cible)
	{
		MettreAJourCibleAgent(cible);
		Vector3 direction = Agent.GetNextPathPosition() - Corps.GlobalPosition;
		direction.Y = 0.0f;
		return direction.LengthSquared() < Mathf.Epsilon ? Vector3.Zero : direction.Normalized();
	}

	/// <summary> À appeler quand le garde change de cible (nouvel état) : le chemin se calcule tout de suite. </summary>
	public void RecalculerAuProchainAppel() => _prochainRecalcul = 0.0;

	public bool EstArrive(Vector3 point) => DistanceHorizontale(Corps.GlobalPosition, point) < DistancePointAtteint;

	public float DistanceVers(Vector3 point) => DistanceHorizontale(Corps.GlobalPosition, point);

	private void MettreAJourCibleAgent(Vector3 cible)
	{
		double maintenant = Time.GetTicksMsec() / 1000.0;
		bool cibleChangee = _cibleAgent is not { } ancienne || DistanceHorizontale(ancienne, cible) > DeplacementCibleMinimal;
		if (!cibleChangee || maintenant < _prochainRecalcul)
			return;

		_cibleAgent = cible;
		Agent.TargetPosition = cible;
		_prochainRecalcul = maintenant + IntervalleRecalcul;
	}

	private static float DistanceHorizontale(Vector3 a, Vector3 b) =>
		new Vector2(a.X, a.Z).DistanceTo(new Vector2(b.X, b.Z));
}
