using Godot;

/// <summary>
/// Trouve le chemin du garde sur la carte de navigation du musée. Comme dans le cours, le
/// NavigationAgent3D fournit le trajet sans déplacer le corps : ce composant rend la direction
/// horizontale vers le prochain point du trajet, et <see cref="Garde"/> applique la vitesse.
/// <para>
/// L'évitement de l'agent est activé : le garde donne la vitesse qu'il voudrait avoir
/// (<see cref="DemanderVitesse"/>) et reçoit une vitesse corrigée (<see cref="SignalName.VitesseSureCalculee"/>)
/// qui contourne les autres gardes en marche au lieu de les traverser.
/// </para>
/// </summary>
public partial class DeplacementGarde : Node
{
	/// <summary> Vitesse corrigée par l'évitement, à appliquer au corps pendant la même image physique. </summary>
	[Signal] public delegate void VitesseSureCalculeeEventHandler(Vector3 vitesse);

	[Export] public NavigationAgent3D Agent { get; set; } = null!;

	/// <summary> Corps déplacé (le garde), dont la position sert de départ au trajet. </summary>
	[Export] public Node3D Corps { get; set; } = null!;

	[Export(PropertyHint.Range, "0.1,3,0.1,suffix:m")] public float DistancePointAtteint { get; set; } = 0.8f;

	/// <summary> Le chemin est recalculé au plus une fois par intervalle, pour ménager le serveur de navigation. </summary>
	[Export(PropertyHint.Range, "0.05,2,0.05,suffix:s")] public double IntervalleRecalcul { get; set; } = 0.2;

	/// <summary> Distance dont la cible doit bouger pour que le chemin soit recalculé. </summary>
	[Export(PropertyHint.Range, "0.01,2,0.01,suffix:m")] public float DeplacementCibleMinimal { get; set; } = 0.1f;

	/// <summary> Couches d'évitement d'un garde qui marche ; ses voisins l'évitent s'ils ont cette couche dans leur masque. </summary>
	[Export(PropertyHint.Layers3DNavigation)] public uint CouchesEvitement { get; set; } = 1;

	/// <summary> Sous cette fraction de la vitesse voulue, le garde est considéré comme freiné par un autre. </summary>
	[Export(PropertyHint.Range, "0,1,0.05")] public float SeuilFreinage { get; set; } = 0.5f;

	/// <summary>
	/// Écart vers la droite (fraction de la vitesse) ajouté quand le garde est freiné. Deux gardes face
	/// à face se bloqueraient l'un l'autre ; en serrant tous les deux à droite, ils se croisent.
	/// </summary>
	[Export(PropertyHint.Range, "0,2,0.05")] public float EcartDroite { get; set; } = 0.6f;

	private Vector3? _cibleAgent;
	private double _prochainRecalcul;
	private Vector3 _vitesseVoulue;
	private bool _freine;

	public override void _Ready() => Agent.VelocityComputed += SurVitesseCalculee;

	public override void _ExitTree() => Agent.VelocityComputed -= SurVitesseCalculee;

	/// <summary> Vitesse horizontale voulue, à donner à chaque image physique (même nulle, pour s'arrêter). </summary>
	public void DemanderVitesse(Vector3 vitesse)
	{
		// Un garde immobile (pause après une capture, fin de partie) sort de l'évitement : face à un
		// agent qui ne bouge pas, l'évitement peut bloquer celui qui arrive au lieu de le faire passer.
		bool enMouvement = vitesse.LengthSquared() > Mathf.Epsilon;
		Agent.AvoidanceLayers = enMouvement ? CouchesEvitement : 0;
		_vitesseVoulue = vitesse;
		Agent.Velocity = enMouvement && _freine ? vitesse + vitesse.Cross(Vector3.Up) * EcartDroite : vitesse;
	}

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

	private void SurVitesseCalculee(Vector3 vitesse)
	{
		float voulue = _vitesseVoulue.Length();
		_freine = voulue > Mathf.Epsilon && vitesse.Length() < voulue * SeuilFreinage;
		EmitSignal(SignalName.VitesseSureCalculee, vitesse);
	}

	private static float DistanceHorizontale(Vector3 a, Vector3 b) =>
		new Vector2(a.X, a.Z).DistanceTo(new Vector2(b.X, b.Z));
}
