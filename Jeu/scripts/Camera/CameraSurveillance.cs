using Godot;

public partial class CameraSurveillance : Node3D
{
	private const double DureeImmobilisation = 5.0;

	[ExportGroup("Composants")]
	[Export] public Area3D ZoneDetection { get; set; } = null!;
	[Export] public Node3D TeteMobile { get; set; } = null!;
	[Export] public MeshInstance3D RayonRouge { get; set; } = null!;
	[Export] public Timer MinuterieAleatoire { get; set; } = null!;

	[ExportGroup("Mouvement")]
	[Export(PropertyHint.Range, "0,180,1,suffix:°")]
	public float AngleBalayage { get; set; } = 60.0f;
	[Export(PropertyHint.Range, "1,180,1,suffix:°/s")]
	public float VitesseBalayage { get; set; } = 35.0f;

	private readonly RandomNumberGenerator _generateurAleatoire = new();
	private Partie _partie = null!;
	private ModeCameras _mode;
	private bool _partieCommencee;
	private float _directionBalayage = 1.0f;
	private float _angleAleatoireCible;

	public override void _Ready()
	{
		ZoneDetection.BodyEntered += SurCorpsEntre;
		MinuterieAleatoire.Timeout += ChoisirNouvelAngleAleatoire;

		_partie = GetNode<Partie>("%Partie");
		_partie.PartieDemarree += SurPartieDemarree;
	}

	public override void _ExitTree()
	{
		ZoneDetection.BodyEntered -= SurCorpsEntre;
		MinuterieAleatoire.Timeout -= ChoisirNouvelAngleAleatoire;

		_partie.PartieDemarree -= SurPartieDemarree;
	}

	public override void _Process(double delta)
	{
		if (!_partieCommencee)
			return;

		float dt = (float)delta;
		if (_mode == ModeCameras.Balayage)
			Balayer(dt);
		else if (_mode == ModeCameras.Aleatoires)
			AllerVersAngleAleatoire(dt);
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

	private void SurCorpsEntre(Node3D corps)
	{
		// L'hôte valide la détection et l'applique chez les deux joueurs.
		if (corps is Joueur { EstEnJeu: true } joueur && Multiplayer.IsServer())
			joueur.Immobilisation.ImmobiliserPourTous(DureeImmobilisation);
	}

	private void Balayer(float delta)
	{
		float limite = Mathf.DegToRad(AngleBalayage);
		float angle = Mathf.MoveToward(
			TeteMobile.Rotation.Y,
			_directionBalayage * limite,
			Mathf.DegToRad(VitesseBalayage) * delta);
		TeteMobile.Rotation = new Vector3(0.0f, angle, 0.0f);

		if (Mathf.IsEqualApprox(angle, _directionBalayage * limite))
			_directionBalayage *= -1.0f;
	}

	private void AllerVersAngleAleatoire(float delta)
	{
		float angle = Mathf.MoveToward(
			TeteMobile.Rotation.Y,
			_angleAleatoireCible,
			Mathf.DegToRad(VitesseBalayage) * delta);
		TeteMobile.Rotation = new Vector3(0.0f, angle, 0.0f);
	}

	private void ChoisirNouvelAngleAleatoire()
	{
		float limite = Mathf.DegToRad(AngleBalayage);
		_angleAleatoireCible = _generateurAleatoire.RandfRange(-limite, limite);
		MinuterieAleatoire.Start();
	}
}
