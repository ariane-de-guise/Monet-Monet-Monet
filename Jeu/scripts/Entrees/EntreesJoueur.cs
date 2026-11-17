using Godot;

/// <summary>
/// Lit les actions de l'InputMap pour le joueur local et les expose aux autres composants :
/// les entrées continues (direction, course) par propriétés, les entrées ponctuelles par signaux.
/// Lorsqu'il est désactivé, plus aucune entrée n'est transmise (joueur immobilisé, joueur distant).
/// </summary>
public partial class EntreesJoueur : Node
{
	[Signal] public delegate void SautDemandeEventHandler();
	[Signal] public delegate void InventaireBasculeEventHandler();
	[Signal] public delegate void InteractionDemandeeEventHandler();
	[Signal] public delegate void RetraitOeuvreDemandeEventHandler();

	[Export] public bool Actif { get; set; } = true;

	/// <summary> Direction saisie : X vers la droite, Y vers l'arrière (convention de Input.GetVector). </summary>
	public Vector2 Direction => Actif
		? Input.GetVector(ActionsEntree.DeplacerGauche, ActionsEntree.DeplacerDroite,
			ActionsEntree.DeplacerAvant, ActionsEntree.DeplacerArriere)
		: Vector2.Zero;

	public bool CourseMaintenue => Actif && Input.IsActionPressed(ActionsEntree.Courir);

	public override void _UnhandledInput(InputEvent evenement)
	{
		if (!Actif) return;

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
