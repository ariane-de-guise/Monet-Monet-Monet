using Godot;

/// <summary>
/// Capture le curseur pour piloter la caméra. L'action « liberer_souris » le rend ;
/// un clic dans la fenêtre le capture de nouveau sans déclencher d'action de jeu.
/// </summary>
public partial class CaptureSouris : Node
{
	public override void _Ready() => Input.MouseMode = Input.MouseModeEnum.Captured;

	// _Input passe avant _UnhandledInput : le clic de recapture est consommé ici.
	public override void _Input(InputEvent evenement)
	{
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
}
