using Godot;

/// <summary>
/// Caméra à la troisième personne (GDD p. 11 ; cours 2, Yaw / Pitch) : ce nœud tourne autour de
/// l'axe Y (lacet) et le pivot vertical autour de l'axe X (tangage, limité). Le SpringArm3D rapproche
/// la caméra du joueur quand un obstacle les sépare ; son masque de collision ne contient que le
/// décor, pour ignorer joueurs et gardes. Seule la caméra du joueur local est active.
/// </summary>
public partial class CameraTroisiemePersonne : Node3D
{
	/// <summary> Rotation par pixel de déplacement de la souris (degrés). </summary>
	[ExportGroup("Contrôle")]
	[Export] public float SensibiliteSouris { get; set; } = 0.1f;

	/// <summary> Inclinaison minimale, négative pour regarder le joueur d'en haut (degrés). </summary>
	[Export] public float InclinaisonMin { get; set; } = -70.0f;

	/// <summary> Inclinaison maximale (degrés). </summary>
	[Export] public float InclinaisonMax { get; set; } = 30.0f;

	[ExportGroup("Composants")]
	[Export] public EntreesJoueur Entrees { get; set; } = null!;
	[Export] public Node3D PivotVertical { get; set; } = null!;
	[Export] public Camera3D Camera { get; set; } = null!;

	public override void _Ready()
	{
		Entrees.RotationCameraDemandee += Pivoter;
		Entrees.ControleLocalChange += ActiverSiLocal;
		ActiverSiLocal(Entrees.ControleLocal);
	}

	public override void _ExitTree()
	{
		Entrees.RotationCameraDemandee -= Pivoter;
		Entrees.ControleLocalChange -= ActiverSiLocal;
	}

	private void Pivoter(Vector2 deplacement)
	{
		RotateY(Mathf.DegToRad(-deplacement.X * SensibiliteSouris));
		PivotVertical.RotateX(Mathf.DegToRad(-deplacement.Y * SensibiliteSouris));
		PivotVertical.RotationDegrees = new Vector3(
			Mathf.Clamp(PivotVertical.RotationDegrees.X, InclinaisonMin, InclinaisonMax),
			PivotVertical.RotationDegrees.Y,
			0.0f);
	}

	/// <summary> La caméra du voleur local devient la caméra de jeu (<see cref="GestionnaireCameras"/>). </summary>
	private void ActiverSiLocal(bool controleLocal)
	{
		if (!controleLocal)
			return;

		GestionnaireCameras.Instance.EnregistrerCameraJeu(Camera);
		GestionnaireCameras.Instance.Activer(Camera);
	}
}
