using Godot;

/// <summary>
/// Autoload des caméras (cours 6, CameraManager). Le voleur local enregistre sa caméra de jeu ; une
/// cinématique active la sienne. Le retour à la caméra de jeu est une conséquence du retour à l'état
/// <see cref="EtatJeu.Jeu"/> : aucune cinématique ne s'en occupe.
/// </summary>
public partial class GestionnaireCameras : Node
{
	public static GestionnaireCameras Instance { get; private set; } = null!;

	private Camera3D? _cameraJeu;

	public override void _Ready()
	{
		Instance = this;
		GestionnaireJeu.Instance.EtatChange += SurEtatJeuChange;
	}

	public override void _ExitTree() => GestionnaireJeu.Instance.EtatChange -= SurEtatJeuChange;

	public void EnregistrerCameraJeu(Camera3D camera) => _cameraJeu = camera;

	public void Activer(Camera3D camera) => camera.MakeCurrent();

	private void SurEtatJeuChange(EtatJeu etat)
	{
		if (etat == EtatJeu.Jeu && IsInstanceValid(_cameraJeu))
			_cameraJeu!.MakeCurrent();
	}
}
