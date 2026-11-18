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
	private NiveauDifficulte _difficulte;
	private bool _partieCommencee;
	private float _directionBalayage = 1.0f;
	private float _angleAleatoireCible;

	public override void _Ready()
	{
		ZoneDetection.BodyEntered += SurCorpsEntre;
		MinuterieAleatoire.Timeout += ChoisirNouvelAngleAleatoire;

		MenuPrincipal menu = GetParent<MenuPrincipal>();
		menu.PartieDemarree += SurPartieDemarree;
	}

	public override void _ExitTree()
	{
		ZoneDetection.BodyEntered -= SurCorpsEntre;
		MinuterieAleatoire.Timeout -= ChoisirNouvelAngleAleatoire;

		MenuPrincipal menu = GetParentOrNull<MenuPrincipal>();
		if (menu != null)
			menu.PartieDemarree -= SurPartieDemarree;
	}

	public override void _Process(double delta)
	{
		if (!_partieCommencee)
			return;

		float dt = (float)delta;
		if (_difficulte == NiveauDifficulte.Difficile)
			Balayer(dt);
		else if (_difficulte == NiveauDifficulte.Xtreme)
			AllerVersAngleAleatoire(dt);
	}

	private void SurPartieDemarree(int niveauDifficulte, bool estHote)
	{
		_difficulte = (NiveauDifficulte)niveauDifficulte;
		_partieCommencee = true;
		ZoneDetection.Monitoring = true;
		RayonRouge.Show();

		if (_difficulte == NiveauDifficulte.Xtreme)
		{
			_generateurAleatoire.Randomize();
			ChoisirNouvelAngleAleatoire();
		}
	}

	private void SurCorpsEntre(Node3D corps)
	{
		if (corps is Joueur joueur)
			joueur.Immobilisation.Immobiliser(DureeImmobilisation);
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
