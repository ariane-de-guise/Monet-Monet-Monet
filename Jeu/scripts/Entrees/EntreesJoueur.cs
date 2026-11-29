using Godot;

/// <summary>
/// Lit les actions de l'InputMap pour le joueur local et les expose aux autres composants :
/// les entrées continues (direction, course) par propriétés, les entrées ponctuelles par signaux.
/// Rien n'est transmis pour un joueur distant. Pendant une immobilisation, seule la caméra reste
/// contrôlable : le joueur ne peut ni se déplacer ni agir. Pendant une cinématique
/// (<see cref="GestionnaireJeu"/>), rien n'est transmis, pas même la rotation de la caméra.
/// </summary>
public partial class EntreesJoueur : Node
{
	[Signal] public delegate void SautDemandeEventHandler();
	[Signal] public delegate void InventaireBasculeEventHandler();
	[Signal] public delegate void InteractionDemandeeEventHandler();
	[Signal] public delegate void RetraitOeuvreDemandeEventHandler();
	[Signal] public delegate void SortieDemandeeEventHandler();

	/// <param name="deplacement"> Déplacement de la souris en pixels du viewport (cours 2, Relative). </param>
	[Signal] public delegate void RotationCameraDemandeeEventHandler(Vector2 deplacement);
	[Signal] public delegate void ControleLocalChangeEventHandler(bool controleLocal);

	/// <summary>
	/// Vrai seulement pour le voleur de cet écran, une fois la partie commencée (<see cref="Partie"/>) ; reste faux
	/// pour la copie du voleur de l'adversaire.
	/// </summary>
	[Export]
	public bool ControleLocal
	{
		get => _controleLocal;
		set
		{
			if (_controleLocal == value)
				return;

			_controleLocal = value;
			EmitSignal(SignalName.ControleLocalChange, value);
		}
	}

	/// <summary> Vrai pendant une immobilisation : réservé au joueur. </summary>
	public bool Suspendues { get; set; }

	private bool EstActif => ControleLocal && !Suspendues && GestionnaireJeu.Instance.PermetControle;

	/// <summary> Direction saisie : X vers la droite, Y vers l'arrière (convention de Input.GetVector). </summary>
	public Vector2 Direction => EstActif
		? Input.GetVector(ActionsEntree.DeplacerGauche, ActionsEntree.DeplacerDroite,
			ActionsEntree.DeplacerAvant, ActionsEntree.DeplacerArriere)
		: Vector2.Zero;

	public bool CourseMaintenue => EstActif && Input.IsActionPressed(ActionsEntree.Courir);

	private bool _controleLocal;

	public override void _UnhandledInput(InputEvent evenement)
	{
		if (!ControleLocal || !GestionnaireJeu.Instance.PermetControle)
			return;

		if (evenement is InputEventMouseMotion mouvement)
		{
			if (Input.MouseMode == Input.MouseModeEnum.Captured)
				EmitSignal(SignalName.RotationCameraDemandee, mouvement.Relative);
			return;
		}

		if (Suspendues)
			return;

		if (evenement.IsActionPressed(ActionsEntree.Sauter))
			EmitSignal(SignalName.SautDemande);
		else if (evenement.IsActionPressed(ActionsEntree.BasculerInventaire))
			EmitSignal(SignalName.InventaireBascule);
		else if (evenement.IsActionPressed(ActionsEntree.Interagir))
			EmitSignal(SignalName.InteractionDemandee);
		else if (evenement.IsActionPressed(ActionsEntree.RetirerOeuvre))
			EmitSignal(SignalName.RetraitOeuvreDemande);
		else if (evenement.IsActionPressed(ActionsEntree.ConfirmerSortie))
			EmitSignal(SignalName.SortieDemandee);
	}
}
