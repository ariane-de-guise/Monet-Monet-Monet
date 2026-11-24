using System.Collections.Generic;
using Godot;

/// <summary>
/// Point d'extraction aux portes d'entrée du musée (GDD p. 5), qui sert aussi de point de départ :
/// les points d'apparition doivent donc se trouver dans la zone. Un voleur doit d'abord quitter la
/// zone avant de pouvoir sortir. De retour dans la zone, il doit encore confirmer sa sortie
/// (action « confirmer_sortie ») pour ne pas quitter le musée par accident ; <see cref="Partie"/>
/// transmet cette demande à l'hôte, qui la valide avec <see cref="PeutSortir"/>. L'hôte vérifie la
/// position validée du voleur (<see cref="PositionValidee"/>) avec une marge, car sa copie du voleur
/// a un léger retard sur la position vue par le joueur.
/// </summary>
public partial class Sortie : Area3D
{
	/// <summary> Le voleur local entre dans la zone en pouvant sortir (vrai), ou la quitte (faux). </summary>
	[Signal] public delegate void InviteSortieChangeeEventHandler(bool visible);

	/// <summary> Boîte qui délimite la zone de sortie. </summary>
	[Export] public CollisionShape3D Forme { get; set; } = null!;

	/// <summary> Distance hors de la boîte encore acceptée par l'hôte, pour le retard du réseau. </summary>
	[Export(PropertyHint.Range, "0,3,0.05,suffix:m")] public float MargeValidation { get; set; } = 0.75f;

	/// <summary> Voleurs qui ont quitté la zone depuis le départ de la partie. </summary>
	private readonly HashSet<Joueur> _joueursPartis = new();
	private bool _active;

	public override void _Ready()
	{
		BodyEntered += SurCorpsEntre;
		BodyExited += SurCorpsSorti;
	}

	public override void _ExitTree()
	{
		BodyEntered -= SurCorpsEntre;
		BodyExited -= SurCorpsSorti;
	}

	/// <summary> Appelée au départ de la partie. </summary>
	public void Activer()
	{
		_active = true;
		_joueursPartis.Clear();
	}

	public void Desactiver()
	{
		_active = false;
		EmitSignal(SignalName.InviteSortieChangee, false);
	}

	/// <summary> Vrai si le voleur est dans la zone, à la marge près, après l'avoir quittée une première fois. </summary>
	public bool PeutSortir(Joueur joueur) =>
		_active && joueur.EstEnJeu && _joueursPartis.Contains(joueur) && Contient(joueur.PositionValidee.Position);

	private bool Contient(Vector3 position)
	{
		if (Forme.Shape is not BoxShape3D boite) return false;

		Vector3 locale = Forme.GlobalTransform.AffineInverse() * position;
		Vector3 limite = boite.Size / 2.0f + Vector3.One * MargeValidation;
		return Mathf.Abs(locale.X) <= limite.X && Mathf.Abs(locale.Y) <= limite.Y && Mathf.Abs(locale.Z) <= limite.Z;
	}

	private void SurCorpsSorti(Node3D corps)
	{
		if (!_active || corps is not Joueur joueur) return;

		_joueursPartis.Add(joueur);
		if (joueur.IsMultiplayerAuthority())
			EmitSignal(SignalName.InviteSortieChangee, false);
	}

	private void SurCorpsEntre(Node3D corps)
	{
		if (!_active || corps is not Joueur joueur) return;

		if (joueur.IsMultiplayerAuthority() && joueur.EstEnJeu && _joueursPartis.Contains(joueur))
			EmitSignal(SignalName.InviteSortieChangee, true);
	}
}
