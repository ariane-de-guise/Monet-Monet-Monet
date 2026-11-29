using Godot;

/// <summary>
/// Caméra de surveillance (GDD p. 9) : un voleur dans son cône de détection est immobilisé 5 s.
/// L'hôte vérifie le contenu du cône à chaque image physique, ce qui détecte aussi un voleur resté
/// dans le cône. Après une détection, le voleur a un court délai de grâce pour en sortir, sans quoi
/// il serait immobilisé de nouveau dès sa libération.
/// </summary>
public partial class CameraSurveillance : Node3D
{
	/// <summary> GDD p. 9 : un voleur détecté est immobilisé 5 secondes. </summary>
	[Export] public double DureeImmobilisation { get; set; } = 5.0;

	/// <summary> Temps laissé au voleur (en secondes), après son immobilisation, pour quitter le cône. </summary>
	[Export] public double DelaiGrace { get; set; } = 2.0;

	[ExportGroup("Composants")]
	[Export] public Area3D ZoneDetection { get; set; } = null!;
	[Export] public Node3D TeteMobile { get; set; } = null!;
	[Export] public MeshInstance3D RayonRouge { get; set; } = null!;
	[Export] public Timer MinuterieAleatoire { get; set; } = null!;

	[ExportGroup("Mouvement")]
	/// <summary> Angle maximal, en degrés, de chaque côté de la position de départ. </summary>
	[Export] public float AngleBalayage { get; set; } = 60.0f;
	/// <summary> En degrés par seconde. </summary>
	[Export] public float VitesseBalayage { get; set; } = 35.0f;

	private readonly RandomNumberGenerator _generateurAleatoire = new();
	private Partie _partie = null!;
	private ModeCameras _mode;
	private bool _partieCommencee;
	private float _directionBalayage = 1.0f;
	private float _angleAleatoireCible;

	/// <summary> Hôte : voleurs détectés récemment, ignorés le temps de quitter le cône. </summary>
	private readonly DelaisGrace _delaisGrace = new();

	public override void _Ready()
	{
		MinuterieAleatoire.Timeout += ChoisirNouvelAngleAleatoire;

		_partie = GetNode<Partie>("%Partie");
		_partie.PartieDemarree += SurPartieDemarree;
	}

	public override void _ExitTree()
	{
		MinuterieAleatoire.Timeout -= ChoisirNouvelAngleAleatoire;

		_partie.PartieDemarree -= SurPartieDemarree;
	}

	public override void _Process(double delta)
	{
		if (!_partieCommencee)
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

	private void SurPartieDemarree(ParametresDifficulte parametres)
	{
		_mode = parametres.ModeCameras;
		_partieCommencee = true;
		ZoneDetection.Monitoring = true;
		RayonRouge.Show();

		if (_mode == ModeCameras.Aleatoires)
		{
			// Même graine chez les deux joueurs : les caméras visent les mêmes angles que chez l'hôte,
			// qui valide les détections.
			_generateurAleatoire.Seed = _partie.GraineAleatoire + (ulong)GetIndex();
			ChoisirNouvelAngleAleatoire();
		}
	}

	// L'hôte valide les détections et les applique chez les deux joueurs.
	public override void _PhysicsProcess(double delta)
	{
		if (!_partieCommencee || !Multiplayer.IsServer())
			return;

		foreach (Node3D corps in ZoneDetection.GetOverlappingBodies())
		{
			if (corps is not Joueur { EstEnJeu: true } joueur || joueur.Immobilisation.EstActive)
				continue;
			if (_delaisGrace.EstProtege(joueur))
				continue;

			if (joueur.Immobilisation.ImmobiliserPourTous(DureeImmobilisation, CauseImmobilisation.Camera))
				_delaisGrace.Proteger(joueur, DureeImmobilisation + DelaiGrace);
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
