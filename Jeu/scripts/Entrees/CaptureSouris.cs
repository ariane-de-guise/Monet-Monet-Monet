using Godot;

/// <summary>
/// Capture le curseur pendant que le voleur local est dans le musée, pour piloter la caméra. L'action
/// « liberer_souris » le rend ; un clic en jeu le capture de nouveau. Pendant que l'inventaire
/// est ouvert, le curseur reste libre pour survoler les œuvres et les clics ne le recapturent pas.
/// </summary>
public partial class CaptureSouris : Node
{
	[ExportGroup("Composants")]
	[Export] public Partie Partie { get; set; } = null!;

	private Joueur? _voleurLocal;

	public override void _Ready()
	{
		Input.MouseMode = Input.MouseModeEnum.Visible;
		Partie.VoleurMisEnJeu += SurVoleurMisEnJeu;
		Partie.JoueurLocalSorti += SurJoueurLocalSorti;
		Partie.PartieTerminee += SurPartieTerminee;
	}

	public override void _ExitTree()
	{
		Partie.VoleurMisEnJeu -= SurVoleurMisEnJeu;
		Partie.JoueurLocalSorti -= SurJoueurLocalSorti;
		Partie.PartieTerminee -= SurPartieTerminee;
		if (_voleurLocal != null && IsInstanceValid(_voleurLocal))
			_voleurLocal.Inventaire.OuvertureChange -= SurOuvertureInventaireChange;
		Input.MouseMode = Input.MouseModeEnum.Visible;
	}

	/// <summary> _Input passe avant _UnhandledInput : le clic de recapture est consommé ici. </summary>
	public override void _Input(InputEvent evenement)
	{
		if (_voleurLocal == null || !_voleurLocal.EstEnJeu || _voleurLocal.Inventaire.EstOuvert)
			return;

		bool capturee = Input.MouseMode == Input.MouseModeEnum.Captured;
		if (capturee && evenement.IsActionPressed(ActionsEntree.LibererSouris))
		{
			Input.MouseMode = Input.MouseModeEnum.Visible;
			GetViewport().SetInputAsHandled();
		}
		else if (!capturee && evenement is InputEventMouseButton clic && clic.Pressed)
		{
			Input.MouseMode = Input.MouseModeEnum.Captured;
			GetViewport().SetInputAsHandled();
		}
	}

	private void SurVoleurMisEnJeu(Joueur voleur)
	{
		if (!voleur.IsMultiplayerAuthority())
			return;

		_voleurLocal = voleur;
		voleur.Inventaire.OuvertureChange += SurOuvertureInventaireChange;
		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	/// <summary> Le curseur est rendu pour l'écran de sortie. </summary>
	private void SurJoueurLocalSorti(int valeurButin) => Input.MouseMode = Input.MouseModeEnum.Visible;

	/// <summary> Le curseur est rendu pour l'écran de fin de partie. </summary>
	private void SurPartieTerminee(ResultatPartie resultat, bool sorti, int valeurButin, string raison) =>
		Input.MouseMode = Input.MouseModeEnum.Visible;

	private void SurOuvertureInventaireChange(bool ouvert)
	{
		if (_voleurLocal != null && _voleurLocal.EstEnJeu)
			Input.MouseMode = ouvert ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
	}
}
