using Godot;

/// <summary>
/// Caméra à la troisième personne (GDD p. 11) : suit le joueur derrière et au-dessus de lui,
/// pivote avec la souris et se rapproche du joueur quand un obstacle les sépare (SpringArm3D),
/// puis reprend sa distance normale. Seule la caméra du joueur local est active.
/// Le nœud est indépendant de la transformation du joueur (top_level) pour un suivi lissé ;
/// le masque de collision du bras ne contient que le décor, pour ignorer joueurs et gardes.
/// </summary>
public partial class CameraTroisiemePersonne : Node3D
{
	[ExportGroup("Composants")]
	[Export] public Node3D Cible { get; set; } = null!;
	[Export] public EntreesJoueur Entrees { get; set; } = null!;
	[Export] public Node3D PivotVertical { get; set; } = null!;
	[Export] public SpringArm3D Bras { get; set; } = null!;
	[Export] public Camera3D Camera { get; set; } = null!;

	[ExportGroup("Cadrage")]
	/// <summary> Hauteur du point visé au-dessus des pieds du joueur. </summary>
	[Export(PropertyHint.Range, "0,3,0.05,suffix:m")] public float HauteurVisee { get; set; } = 1.1f;
	/// <summary> Distance normale entre le point visé et la caméra, sans obstacle. </summary>
	[Export(PropertyHint.Range, "0.5,10,0.1,suffix:m")] public float Distance { get; set; } = 2.8f;
	/// <summary> Inclinaison au départ ; négative pour regarder le joueur d'en haut. </summary>
	[Export(PropertyHint.Range, "-89,89,1,suffix:°")] public float InclinaisonInitiale { get; set; } = -15.0f;
	[Export(PropertyHint.Range, "-89,0,1,suffix:°")] public float InclinaisonMin { get; set; } = -70.0f;
	[Export(PropertyHint.Range, "0,89,1,suffix:°")] public float InclinaisonMax { get; set; } = 30.0f;

	[ExportGroup("Contrôle")]
	[Export(PropertyHint.Range, "0.01,1,0.01,suffix:°/px")] public float SensibiliteSouris { get; set; } = 0.15f;
	/// <summary> Plus la valeur est élevée, plus la caméra rattrape vite le joueur. </summary>
	[Export(PropertyHint.Range, "1,50,0.5")] public float VitesseSuivi { get; set; } = 15.0f;

	public override void _Ready()
	{
		TopLevel = true;
		// Placée derrière le joueur selon son orientation d'apparition.
		GlobalPosition = PositionVisee();
		GlobalRotation = new Vector3(0.0f, Cible.GlobalRotation.Y, 0.0f);
		PivotVertical.RotationDegrees = new Vector3(InclinaisonInitiale, 0.0f, 0.0f);
		Bras.SpringLength = Distance;

		Entrees.RotationCameraDemandee += Pivoter;
		Entrees.ControleLocalChange += ActiverSiLocal;
		ActiverSiLocal(Entrees.ControleLocal);
	}

	// Même cadence que le déplacement du joueur, pour éviter les saccades.
	public override void _PhysicsProcess(double delta)
	{
		float ponderation = 1.0f - Mathf.Exp(-VitesseSuivi * (float)delta);
		GlobalPosition = GlobalPosition.Lerp(PositionVisee(), ponderation);
	}

	private Vector3 PositionVisee() => Cible.GlobalPosition + Vector3.Up * HauteurVisee;

	private void Pivoter(Vector2 deplacement)
	{
		RotateY(Mathf.DegToRad(-deplacement.X * SensibiliteSouris));

		float inclinaison = PivotVertical.RotationDegrees.X - deplacement.Y * SensibiliteSouris;
		PivotVertical.RotationDegrees = new Vector3(
			Mathf.Clamp(inclinaison, InclinaisonMin, InclinaisonMax), 0.0f, 0.0f);
	}

	private void ActiverSiLocal(bool controleLocal) => Camera.Current = controleLocal;
}
