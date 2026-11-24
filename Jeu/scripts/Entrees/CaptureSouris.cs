using Godot;

/// <summary>
/// Capture le curseur pendant la partie pour piloter la caméra. L'action
/// « liberer_souris » le rend ; un clic en jeu le capture de nouveau. Pendant que l'inventaire
/// est ouvert, le curseur reste libre pour survoler les œuvres et les clics ne le recapturent pas.
/// </summary>
public partial class CaptureSouris : Node
{
	/// <summary> Nœud où apparaissent les voleurs : on s'y branche à l'inventaire de chacun. </summary>
	[Export] public Node Joueurs { get; set; } = null!;

	private Partie _partie = null!;
	private bool _partieCommencee;
	private bool _inventaireOuvert;

	public override void _Ready()
	{
		Input.MouseMode = Input.MouseModeEnum.Visible;
		_partie = GetNode<Partie>("%Partie");
		_partie.PartieDemarree += SurPartieDemarree;
		_partie.JoueurLocalSorti += SurJeuQuitte;
		_partie.PartieTerminee += SurPartieTerminee;
		Joueurs.ChildEnteredTree += SurJoueurApparu;
	}

	public override void _ExitTree()
	{
		_partie.PartieDemarree -= SurPartieDemarree;
		_partie.JoueurLocalSorti -= SurJeuQuitte;
		_partie.PartieTerminee -= SurPartieTerminee;
		Joueurs.ChildEnteredTree -= SurJoueurApparu;
		Input.MouseMode = Input.MouseModeEnum.Visible;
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

	private void SurPartieDemarree(ParametresDifficulte parametres)
	{
		_partieCommencee = true;
		_inventaireOuvert = false;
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

	// Seul l'inventaire du joueur local peut s'ouvrir : celui d'un joueur distant n'émet jamais ce signal.
	private void SurJoueurApparu(Node noeud)
	{
		if (noeud is Joueur { Inventaire: Inventaire inventaire })
			inventaire.OuvertureChange += SurOuvertureInventaireChange;
	}

	private void SurOuvertureInventaireChange(bool ouvert)
	{
		_inventaireOuvert = ouvert;
		if (_partieCommencee)
			Input.MouseMode = ouvert ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
	}
}
