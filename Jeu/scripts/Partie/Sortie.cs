using System.Collections.Generic;
using Godot;

/// <summary>
/// Zone de sortie, qui est aussi le point de départ (GDD p. 5). Un voleur doit l'avoir quittée une
/// fois avant de pouvoir sortir ; il confirme ensuite avec l'action « confirmer_sortie ». Il peut aussi
/// y revenir pour déposer ses œuvres et libérer son inventaire (<see cref="Partie"/>).
/// </summary>
public partial class Sortie : Area3D
{
	[Signal] public delegate void InviteSortieChangeeEventHandler(bool visible);

	/// <summary> Émis quand le voleur local entre dans la zone pendant la partie. </summary>
	[Signal] public delegate void VoleurLocalEntreEventHandler(Joueur voleur);

	[Export] public CollisionShape3D Forme { get; set; } = null!;

	/// <summary> Marge acceptée par l'hôte, dont la copie du voleur a un léger retard. </summary>
	[Export] public float MargeValidation { get; set; } = 0.75f;

	private readonly HashSet<Joueur> _joueursPartis = new();
	private bool _active;

	public override void _Ready()
	{
		BodyEntered += SurCorpsEntre;
		BodyExited += SurCorpsSorti;
	}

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

	public bool PeutSortir(Joueur joueur) =>
		_active && joueur.EstEnJeu && _joueursPartis.Contains(joueur) && Contient(joueur.PositionValidee.Position);

	/// <summary> Vrai si la position est dans la boîte de la zone, agrandie de la marge (calcul dans le repère de la forme). </summary>
	public bool Contient(Vector3 position)
	{
		Vector3 locale = (Forme.GlobalTransform.AffineInverse() * position).Abs();
		Vector3 limite = ((BoxShape3D)Forme.Shape).Size / 2 + Vector3.One * MargeValidation;
		return locale.X <= limite.X && locale.Y <= limite.Y && locale.Z <= limite.Z;
	}

	private void SurCorpsSorti(Node3D corps)
	{
		if (!_active || corps is not Joueur joueur)
			return;

		_joueursPartis.Add(joueur);
		if (joueur.IsMultiplayerAuthority())
			EmitSignal(SignalName.InviteSortieChangee, false);
	}

	private void SurCorpsEntre(Node3D corps)
	{
		if (!_active || corps is not Joueur joueur || !joueur.IsMultiplayerAuthority())
			return;

		EmitSignal(SignalName.VoleurLocalEntre, joueur);
		if (PeutSortir(joueur))
			EmitSignal(SignalName.InviteSortieChangee, true);
	}
}
