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
		Sortie.InviteSortieChangee += SurInviteSortieChangee;
		Partie.JoueurLocalSorti += SurJoueurLocalSorti;
	}

	public override void _ExitTree()
	{
		Sortie.InviteSortieChangee -= SurInviteSortieChangee;
		Partie.JoueurLocalSorti -= SurJoueurLocalSorti;
	}

	private void SurInviteSortieChangee(bool visible) => Racine.Visible = visible;

	private void SurJoueurLocalSorti(int valeurButin) => Racine.Hide();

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
