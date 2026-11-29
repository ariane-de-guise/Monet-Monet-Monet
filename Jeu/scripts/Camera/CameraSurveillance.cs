using Godot;

/// <summary>
/// Caméra de surveillance (GDD p. 9) : un voleur dans son cône de détection est immobilisé 5 s.
/// L'hôte vérifie le contenu du cône à chaque image physique, ce qui détecte aussi un voleur resté
/// dans le cône. Après une détection, le voleur a un court délai de grâce pour en sortir, sans quoi
/// il serait immobilisé de nouveau dès sa libération.
/// </summary>
public partial class CameraSurveillance : Node3D
{
	/// <summary> GDD p. 9 : un voleur détecté est immobilisé 5 secondes (s). </summary>
	[Export] public double DureeImmobilisation { get; set; } = 5.0;

	/// <summary> Temps laissé au voleur, après son immobilisation, pour quitter le cône (s). </summary>
	[Export] public double DelaiGrace { get; set; } = 2.0;

	/// <summary> Angle maximal de chaque côté de la position de départ (degrés). </summary>
	[ExportGroup("Mouvement")]
	[Export] public float AngleBalayage { get; set; } = 60.0f;

	/// <summary> Vitesse de rotation de la tête (degrés/s). </summary>
	[Export] public float VitesseBalayage { get; set; } = 35.0f;

	[ExportGroup("Composants")]
	[Export] public Partie Partie { get; set; } = null!;
	[Export] public Area3D ZoneDetection { get; set; } = null!;
	[Export] public Node3D TeteMobile { get; set; } = null!;
	[Export] public MeshInstance3D RayonRouge { get; set; } = null!;
	[Export] public Timer MinuterieAleatoire { get; set; } = null!;

	private readonly RandomNumberGenerator _generateurAleatoire = new();

	/// <summary> Hôte : voleurs détectés récemment, ignorés le temps de quitter le cône. </summary>
	private readonly DelaisGrace _delaisGrace = new();
	private ModeCameras _mode;
	private float _directionBalayage = 1.0f;
	private float _angleAleatoireCible;

	public override void _Ready()
	{
		MinuterieAleatoire.Timeout += ChoisirNouvelAngleAleatoire;
		Partie.PartieDemarree += SurPartieDemarree;
	}

	public override void _ExitTree() => Partie.PartieDemarree -= SurPartieDemarree;

	public override void _Process(double delta)
	{
		if (Partie.Etat != EtatPartie.EnCours)
			return;

		// Comme le pattern State du cours 3 : un comportement par mode.
		switch (_mode)
		{
			case ModeCameras.Statiques:
				break;

			case ModeCameras.Balayage:
				// Arrivée au bout du balayage : la caméra repart dans l'autre sens.
				if (TournerVers(_directionBalayage * AngleBalayage, (float)delta))
					_directionBalayage *= -1.0f;
				break;

			case ModeCameras.Aleatoires:
				TournerVers(_angleAleatoireCible, (float)delta);
				break;
		}
	}

	/// <summary> L'hôte valide les détections et les applique chez les deux joueurs. </summary>
	public override void _PhysicsProcess(double delta)
	{
		if (Partie.Etat != EtatPartie.EnCours || !Multiplayer.IsServer())
			return;

		foreach (Node3D corps in ZoneDetection.GetOverlappingBodies())
		{
			if (corps is not Joueur joueur || !joueur.EstEnJeu || joueur.Immobilisation.EstActive)
				continue;
			if (_delaisGrace.EstProtege(joueur))
				continue;

			if (joueur.Immobilisation.ImmobiliserPourTous(DureeImmobilisation, CauseImmobilisation.Camera))
				_delaisGrace.Proteger(joueur, DureeImmobilisation + DelaiGrace);
		}
	}

	private void SurPartieDemarree(ParametresDifficulte parametres)
	{
		_mode = parametres.ModeCameras;
		ZoneDetection.Monitoring = true;
		RayonRouge.Show();

		if (_mode == ModeCameras.Aleatoires)
		{
			// Même graine chez les deux joueurs : les caméras visent les mêmes angles que chez l'hôte,
			// qui valide les détections.
			_generateurAleatoire.Seed = Partie.GraineAleatoire + (ulong)GetIndex();
			ChoisirNouvelAngleAleatoire();
		}
	}

	/// <summary> Tourne la tête vers l'angle visé (en degrés) ; retourne vrai une fois l'angle atteint. </summary>
	private bool TournerVers(float angleCible, float delta)
	{
		float angle = Mathf.MoveToward(TeteMobile.RotationDegrees.Y, angleCible, VitesseBalayage * delta);
		TeteMobile.RotationDegrees = new Vector3(0.0f, angle, 0.0f);
		return Mathf.IsEqualApprox(angle, angleCible);
	}

	private void ChoisirNouvelAngleAleatoire()
	{
		_angleAleatoireCible = _generateurAleatoire.RandfRange(-AngleBalayage, AngleBalayage);
		MinuterieAleatoire.Start();
	}
}
