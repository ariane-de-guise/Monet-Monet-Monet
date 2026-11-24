using System.Linq;
using Godot;

/// <summary> Invite à confirmer la sortie, affichée quand le voleur local revient dans la zone de sortie. </summary>
public partial class InviteSortie : CanvasLayer
{
	[Export] public Sortie Sortie { get; set; } = null!;
	[Export] public Partie Partie { get; set; } = null!;
	[Export] public Control Racine { get; set; } = null!;
	[Export] public Label Texte { get; set; } = null!;

	public override void _Ready()
	{
		Racine.Hide();
		Texte.Text = $"Appuie sur {NomTouche(ActionsEntree.ConfirmerSortie)} pour t'échapper avec ton butin";
		Sortie.InviteSortieChangee += visible => Racine.Visible = visible;
		Partie.JoueurLocalSorti += _ => Racine.Hide();
	}

	private static string NomTouche(StringName action) =>
		InputMap.ActionGetEvents(action).OfType<InputEventKey>().First().AsTextPhysicalKeycode();
}
