using System.Collections.Generic;
using Godot;

/// <summary>
/// Caméra de surveillance (GDD p. 9) : un voleur dans son cône de détection est immobilisé 5 s.
/// L'hôte vérifie le contenu du cône à chaque image physique, ce qui détecte aussi un voleur resté
/// dans le cône. Après une détection, le voleur a un court délai de grâce pour en sortir, sans quoi
/// il serait immobilisé de nouveau dès sa libération.
/// </summary>
public partial class CameraSurveillance : Node3D
{
	private const double DureeImmobilisation = 5.0;

	/// <summary> Temps laissé au voleur, après son immobilisation, pour quitter le cône. </summary>
	[Export(PropertyHint.Range, "0,10,0.5,suffix:s")] public double DelaiGrace { get; set; } = 2.0;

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

	/// <summary> Hôte : moment (en secondes) avant lequel chaque voleur détecté est ignoré. </summary>
	private readonly Dictionary<Joueur, double> _finsDeGrace = new();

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

	// L'hôte valide les détections et les applique chez les deux joueurs.
	public override void _PhysicsProcess(double delta)
	{
		if (!_partieCommencee || !Multiplayer.IsServer())
			return;

		double maintenant = Time.GetTicksMsec() / 1000.0;
		foreach (Node3D corps in ZoneDetection.GetOverlappingBodies())
		{
			if (corps is not Joueur { EstEnJeu: true } joueur || joueur.Immobilisation.EstActive)
				continue;
			if (_finsDeGrace.TryGetValue(joueur, out double finDeGrace) && maintenant < finDeGrace)
				continue;

			if (joueur.Immobilisation.ImmobiliserPourTous(DureeImmobilisation))
				_finsDeGrace[joueur] = maintenant + DureeImmobilisation + DelaiGrace;
		}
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
