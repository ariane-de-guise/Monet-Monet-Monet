using Godot;

/// <summary>
/// Invite à confirmer la sortie, affichée tant que le voleur local peut sortir : il est revenu dans la zone de
/// sortie (<see cref="Sortie"/>), qui la cache aussi dès qu'il en sort, qu'il est sorti ou que la partie est finie.
/// </summary>
public partial class InviteSortie : CanvasLayer
{
	[ExportGroup("Composants")]
	[Export] public Sortie Sortie { get; set; } = null!;
	[Export] public Control Racine { get; set; } = null!;
	[Export] public Label Texte { get; set; } = null!;

	public override void _Ready()
	{
		Racine.Hide();
		Texte.Text = $"Appuie sur {NomTouche(ActionsEntree.ConfirmerSortie)} pour t'échapper avec ton butin";
		Sortie.InviteSortieChangee += SurInviteSortieChangee;
	}

	public override void _ExitTree() => Sortie.InviteSortieChangee -= SurInviteSortieChangee;

	private void SurInviteSortieChangee(bool visible) => Racine.Visible = visible;

	/// <summary> Nom de la première touche du clavier associée à l'action dans l'InputMap. </summary>
	private static string NomTouche(StringName action)
	{
		foreach (InputEvent evenement in InputMap.ActionGetEvents(action))
		{
			if (evenement is InputEventKey touche)
				return touche.AsTextPhysicalKeycode();
		}
		return action;
	}
}
