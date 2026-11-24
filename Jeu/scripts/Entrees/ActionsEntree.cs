using Godot;

/// <summary>
/// Noms des actions de l'InputMap (Projet > Paramètres du projet > Contrôles).
/// Centralisés ici pour qu'aucune chaîne d'action ne soit répétée dans le code.
/// </summary>
public static class ActionsEntree
{
	public static readonly StringName DeplacerAvant = "deplacer_avant";
	public static readonly StringName DeplacerArriere = "deplacer_arriere";
	public static readonly StringName DeplacerGauche = "deplacer_gauche";
	public static readonly StringName DeplacerDroite = "deplacer_droite";
	public static readonly StringName Sauter = "sauter";
	public static readonly StringName Courir = "courir";
	public static readonly StringName BasculerInventaire = "basculer_inventaire";

	/// <summary> Prendre l'œuvre ou pousser le joueur devant soi, selon ce qui est à portée. </summary>
	public static readonly StringName Interagir = "interagir";

	/// <summary> Retirer l'œuvre sélectionnée lorsque l'inventaire est ouvert. </summary>
	public static readonly StringName RetirerOeuvre = "retirer_oeuvre";

	/// <summary> Confirme la sortie du musée lorsque le voleur se trouve dans la zone de sortie. </summary>
	public static readonly StringName ConfirmerSortie = "confirmer_sortie";

	/// <summary> Rend le curseur de la souris ; un clic dans la fenêtre le capture de nouveau. </summary>
	public static readonly StringName LibererSouris = "liberer_souris";
}
