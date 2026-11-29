using System.Collections.Generic;
using Godot;

/// <summary>
/// Zone de sortie, qui est aussi le point de départ (GDD p. 5). Un voleur doit l'avoir quittée une
/// fois avant de pouvoir sortir ; il confirme ensuite avec l'action « confirmer_sortie ». Il peut aussi
/// y revenir pour déposer ses œuvres et libérer son inventaire (<see cref="Partie"/>).
/// <para>
/// La zone est réévaluée à chaque image physique, tant que la partie est en cours, et non seulement quand un
/// corps y entre : la position validée d'un voleur (<see cref="PositionValidee"/>), qui suit son corps avec un
/// léger retard, peut y arriver un peu après lui.
/// </para>
/// </summary>
public partial class Sortie : Area3D
{
	[Signal] public delegate void InviteSortieChangeeEventHandler(bool visible);

	/// <summary> Hôte seulement : un voleur en jeu, qui transporte des œuvres, est dans la zone. </summary>
	[Signal] public delegate void DepotPossibleEventHandler(Joueur voleur);

	/// <summary> Marge acceptée par l'hôte, dont la copie du voleur a un léger retard (m). </summary>
	[Export] public float MargeValidation { get; set; } = 0.75f;

	[ExportGroup("Composants")]
	[Export] public Partie Partie { get; set; } = null!;
	[Export] public CollisionShape3D Forme { get; set; } = null!;

	private readonly HashSet<Joueur> _joueursPartis = new();
	private bool _inviteVisible;

	public override void _Ready()
	{
		BodyExited += SurCorpsSorti;
		Partie.PartieDemarree += SurPartieDemarree;
	}

	public override void _ExitTree() => Partie.PartieDemarree -= SurPartieDemarree;

	/// <summary> L'hôte signale chaque voleur qui peut déposer ses œuvres ; chaque joueur affiche l'invite de son voleur. </summary>
	public override void _PhysicsProcess(double delta)
	{
		bool invite = false;
		if (Partie.Etat == EtatPartie.EnCours)
		{
			foreach (Node3D corps in GetOverlappingBodies())
			{
				if (corps is not Joueur joueur)
					continue;

				if (Multiplayer.IsServer() && PeutDeposer(joueur))
					EmitSignal(SignalName.DepotPossible, joueur);
				if (joueur.IsMultiplayerAuthority() && PeutSortir(joueur))
					invite = true;
			}
		}

		if (invite != _inviteVisible)
		{
			_inviteVisible = invite;
			EmitSignal(SignalName.InviteSortieChangee, invite);
		}
	}

	public bool PeutSortir(Joueur joueur) =>
		Partie.Etat == EtatPartie.EnCours
		&& joueur.EstEnJeu
		&& !joueur.Immobilisation.EstActive
		&& _joueursPartis.Contains(joueur)
		&& Contient(joueur.PositionValidee.Position);

	/// <summary> Vrai si la position est dans la boîte de la zone, agrandie de la marge (calcul dans le repère de la forme). </summary>
	public bool Contient(Vector3 position)
	{
		Vector3 locale = (Forme.GlobalTransform.AffineInverse() * position).Abs();
		Vector3 limite = ((BoxShape3D)Forme.Shape).Size / 2 + Vector3.One * MargeValidation;
		return locale.X <= limite.X && locale.Y <= limite.Y && locale.Z <= limite.Z;
	}

	private bool PeutDeposer(Joueur joueur) =>
		joueur.EstEnJeu && joueur.Inventaire.Oeuvres.Count > 0 && Contient(joueur.PositionValidee.Position);

	private void SurPartieDemarree(ParametresDifficulte parametres) => _joueursPartis.Clear();

	private void SurCorpsSorti(Node3D corps)
	{
		if (Partie.Etat == EtatPartie.EnCours && corps is Joueur joueur)
			_joueursPartis.Add(joueur);
	}
}
