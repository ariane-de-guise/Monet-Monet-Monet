using Godot;

/// <summary>
/// Capture le curseur pendant la partie pour piloter la caméra. L'action
/// « liberer_souris » le rend ; un clic en jeu le capture de nouveau.
/// </summary>
public partial class CaptureSouris : Node
{
	private Partie _partie = null!;
	private bool _partieCommencee;

	public override void _Ready()
	{
		Input.MouseMode = Input.MouseModeEnum.Visible;
		_partie = GetNode<Partie>("%Partie");
		_partie.PartieDemarree += SurPartieDemarree;
		_partie.JoueurLocalSorti += SurJeuQuitte;
		_partie.PartieTerminee += SurPartieTerminee;
	}

	public override void _ExitTree()
	{
		_partie.PartieDemarree -= SurPartieDemarree;
		_partie.JoueurLocalSorti -= SurJeuQuitte;
		_partie.PartieTerminee -= SurPartieTerminee;
		Input.MouseMode = Input.MouseModeEnum.Visible;
	}

	// _Input passe avant _UnhandledInput : le clic de recapture est consommé ici.
	public override void _Input(InputEvent evenement)
	{
		if (!_partieCommencee)
			return;

		bool capturee = Input.MouseMode == Input.MouseModeEnum.Captured;

		if (capturee && evenement.IsActionPressed(ActionsEntree.LibererSouris))
		{
			Input.MouseMode = Input.MouseModeEnum.Visible;
			GetViewport().SetInputAsHandled();
		}
		else if (!capturee && evenement is InputEventMouseButton { Pressed: true })
		{
			Input.MouseMode = Input.MouseModeEnum.Captured;
			GetViewport().SetInputAsHandled();
		}
	}

	private void SurPartieDemarree(ParametresDifficulte parametres)
	{
		_partieCommencee = true;
		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	private void SurPartieTerminee(ResultatPartie resultat, bool sorti, int valeurButin, string raison) =>
		SurJeuQuitte(valeurButin);

	/// <summary> Le curseur est rendu pour les écrans de sortie et de fin de partie. </summary>
	private void SurJeuQuitte(int valeurButin)
	{
		_partieCommencee = false;
		Input.MouseMode = Input.MouseModeEnum.Visible;
	}
}
