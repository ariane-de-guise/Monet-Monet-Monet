using Godot;

/// <summary>
/// Capture le curseur pendant la partie pour piloter la caméra. L'action
/// « liberer_souris » le rend ; un clic en jeu le capture de nouveau. Pendant que l'inventaire
/// est ouvert, le curseur reste libre pour survoler les œuvres et les clics ne le recapturent pas.
/// </summary>
public partial class CaptureSouris : Node
{
	private bool _partieCommencee;
	private bool _inventaireOuvert;

	public override void _Ready()
	{
		Input.MouseMode = Input.MouseModeEnum.Visible;
		MenuPrincipal menu = GetParent<MenuPrincipal>();
		menu.PartieDemarree += SurPartieDemarree;
	}

	public override void _ExitTree()
	{
		MenuPrincipal menu = GetParentOrNull<MenuPrincipal>();
		if (menu != null)
			menu.PartieDemarree -= SurPartieDemarree;
	}

	// _Input passe avant _UnhandledInput : le clic de recapture est consommé ici.
	public override void _Input(InputEvent evenement)
	{
		if (!_partieCommencee || _inventaireOuvert)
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

	private void SurPartieDemarree(int niveauDifficulte, bool estHote)
	{
		_partieCommencee = true;
		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	/// <summary> Reçoit le signal <c>OuvertureChange</c> de l'inventaire du joueur local. </summary>
	public void SurOuvertureInventaireChange(bool ouvert)
	{
		_inventaireOuvert = ouvert;
		if (_partieCommencee)
			Input.MouseMode = ouvert ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
	}
}
