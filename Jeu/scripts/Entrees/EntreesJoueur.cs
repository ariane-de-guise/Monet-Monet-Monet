using Godot;

/// <summary>
/// Lit les actions de l'InputMap pour le joueur local et les expose aux autres composants :
/// les entrées continues (direction, course) par propriétés, les entrées ponctuelles par signaux.
/// Aucune entrée n'est transmise si le joueur n'est pas contrôlé localement ou si ses entrées sont suspendues.
/// </summary>
public partial class EntreesJoueur : Node
{
	[Signal] public delegate void SautDemandeEventHandler();
	[Signal] public delegate void InventaireBasculeEventHandler();
	[Signal] public delegate void InteractionDemandeeEventHandler();
	[Signal] public delegate void RetraitOeuvreDemandeEventHandler();

	/// <summary> Faux pour la copie d'un joueur distant : réservé à la couche réseau. </summary>
	[Export] public bool ControleLocal { get; set; } = true;

	/// <summary> Vrai pendant une immobilisation : réservé au joueur. </summary>
	public bool Suspendues { get; set; }

	private bool EstActif => ControleLocal && !Suspendues;

	/// <summary> Direction saisie : X vers la droite, Y vers l'arrière (convention de Input.GetVector). </summary>
	public Vector2 Direction => EstActif
		? Input.GetVector(ActionsEntree.DeplacerGauche, ActionsEntree.DeplacerDroite,
			ActionsEntree.DeplacerAvant, ActionsEntree.DeplacerArriere)
		: Vector2.Zero;

	public bool CourseMaintenue => EstActif && Input.IsActionPressed(ActionsEntree.Courir);

	public override void _UnhandledInput(InputEvent evenement)
	{
		if (!EstActif) return;

		if (evenement.IsActionPressed(ActionsEntree.Sauter))
			EmitSignal(SignalName.SautDemande);
		else if (evenement.IsActionPressed(ActionsEntree.BasculerInventaire))
			EmitSignal(SignalName.InventaireBascule);
		else if (evenement.IsActionPressed(ActionsEntree.Interagir))
			EmitSignal(SignalName.InteractionDemandee);
		else if (evenement.IsActionPressed(ActionsEntree.RetirerOeuvre))
			EmitSignal(SignalName.RetraitOeuvreDemande);
	}
}
