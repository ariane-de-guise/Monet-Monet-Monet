using Godot;

/// <summary>
/// Garde de sécurité (GDD p. 9). Machine à états, comme l'ennemi du cours 3 (enum, switch et
/// <see cref="ChangerEtat"/>) : il patrouille entre les points de son parcours, poursuit en courant le
/// voleur qu'il aperçoit, puis le capture au contact ; s'il le perd de vue pendant 3 s, il reprend sa
/// patrouille. Comme l'AgentController du cours 12, le NavigationAgent3D donne le prochain point du
/// trajet et le garde déplace lui-même son corps avec MoveAndSlide. <see cref="VisionGarde"/> repère
/// le voleur et <see cref="CaptureGarde"/> l'immobilise.
/// <para>
/// Seul l'hôte décide. <see cref="Etat"/> est répliqué par le MultiplayerSynchronizer : chez les deux
/// joueurs, chaque changement émet <see cref="SignalName.EtatChange"/>, qu'écoutent les animations.
/// </para>
/// </summary>
public partial class Garde : CharacterBody3D
{
	[Signal] public delegate void EtatChangeEventHandler(EtatGarde nouvelEtat);

	[ExportGroup("Vitesses")]
	[Export] public float VitesseMarche { get; set; } = 3.5f;
	[Export] public float VitesseCourse { get; set; } = 7.0f;

	[ExportGroup("Comportement")]
	/// <summary> Distance (horizontale) à laquelle un point du parcours est atteint. </summary>
	[Export] public float DistancePointAtteint { get; set; } = 0.8f;

	/// <summary> Temps sans voir le voleur au bout duquel le garde abandonne la poursuite (s). </summary>
	[Export] public double DelaiOubli { get; set; } = 3.0;

	/// <summary> Temps passé sur place après une capture (animation « Attraper »), avant de reprendre la patrouille (s). </summary>
	[Export] public double PauseCapture { get; set; } = 1.5;

	[ExportGroup("Composants")]
	[Export] public Node3D Modele { get; set; } = null!;
	[Export] public NavigationAgent3D Agent { get; set; } = null!;
	[Export] public VisionGarde Vision { get; set; } = null!;
	[Export] public CaptureGarde ZoneCapture { get; set; } = null!;

	[ExportGroup("Sons")]
	/// <summary> Le garde se réveille et commence une poursuite : alerte entendue par les deux joueurs. </summary>
	[Export] public SignalSonore? SonAlerte { get; set; }

	private EtatGarde _etat = EtatGarde.Arret;

	/// <summary> Propriété répliquée : seul l'hôte la modifie, l'adversaire la reçoit. </summary>
	[ExportGroup("Réplication réseau")]
	[Export]
	public EtatGarde Etat
	{
		get => _etat;
		set
		{
			if (_etat == value)
				return;

			_etat = value;
			EmitSignal(SignalName.EtatChange, Variant.From(value));
			if (value == EtatGarde.Poursuite)
				GestionnaireAudio.Instance.JouerEffet(SonAlerte);
		}
	}

	// Hôte seulement.
	private Partie? _partie;
	private Node3D[] _points = new Node3D[0];
	private float _multiplicateurVitesse = 1.0f;
	private int _indexPoint;
	private Joueur? _cible;
	private Vector3 _dernierePositionVue;
	private double _tempsSansVoir;
	private double _tempsPause;

	public override void _Ready() => CouchesVisuelles.MasquerSurMiniCarte(Modele);

	/// <summary> Hôte seulement, avant l'ajout à la scène : donne au garde sa partie, son parcours et sa vitesse. </summary>
	public void Initialiser(Partie partie, Node3D[] points, float multiplicateurVitesse)
	{
		_partie = partie;
		_points = points;
		_multiplicateurVitesse = multiplicateurVitesse;
		Etat = EtatGarde.Patrouille;
	}

	/// <summary> Fin de partie : le garde s'arrête sur place, chez les deux joueurs. </summary>
	public void Arreter() => ChangerEtat(EtatGarde.Arret);

	public override void _PhysicsProcess(double delta)
	{
		// Chez l'adversaire, le garde n'est qu'une copie : sa position arrive par le réseau.
		if (_partie == null || !Multiplayer.IsServer())
			return;

		Vector3 direction = Vector3.Zero;
		switch (Etat)
		{
			case EtatGarde.Patrouille:
				direction = Patrouiller();
				break;

			case EtatGarde.Poursuite:
				direction = Poursuivre(delta);
				break;

			case EtatGarde.Capture:
				Attendre(delta);
				break;

			case EtatGarde.Arret:
				break;
		}

		Avancer(direction, delta);
	}

	public void ChangerEtat(EtatGarde nouvelEtat)
	{
		Etat = nouvelEtat;

		switch (nouvelEtat)
		{
			case EtatGarde.Patrouille:
				// Il repart vers le point où il allait avant la poursuite.
				_cible = null;
				break;

			case EtatGarde.Poursuite:
				_tempsSansVoir = 0.0;
				break;

			case EtatGarde.Capture:
				_tempsPause = 0.0;
				break;

			case EtatGarde.Arret:
				break;
		}
	}

	private Vector3 Patrouiller()
	{
		Joueur? voleur = TrouverVoleurVisible();
		if (voleur != null)
		{
			_cible = voleur;
			_dernierePositionVue = voleur.GlobalPosition;
			ChangerEtat(EtatGarde.Poursuite);
			return Vector3.Zero;
		}

		if (TenterCapture())
			return Vector3.Zero;

		// Point atteint : au suivant ; le modulo ramène au premier après le dernier (cours 12).
		if (EstArrive(_points[_indexPoint].GlobalPosition))
			_indexPoint = (_indexPoint + 1) % _points.Length;

		return DirectionVers(_points[_indexPoint].GlobalPosition);
	}

	private Vector3 Poursuivre(double delta)
	{
		if (_cible == null || !ZoneCapture.EstCapturable(_cible))
		{
			ChangerEtat(EtatGarde.Patrouille);
			return Vector3.Zero;
		}

		if (Vision.Voit(_cible))
		{
			_dernierePositionVue = _cible.GlobalPosition;
			_tempsSansVoir = 0.0;
		}
		else
		{
			_tempsSansVoir += delta;
			if (_tempsSansVoir >= DelaiOubli)
			{
				ChangerEtat(EtatGarde.Patrouille);
				return Vector3.Zero;
			}
		}

		if (TenterCapture())
			return Vector3.Zero;

		// Il court vers l'endroit où il a vu le voleur pour la dernière fois.
		return DirectionVers(_dernierePositionVue);
	}

	private void Attendre(double delta)
	{
		_tempsPause += delta;
		if (_tempsPause >= PauseCapture)
			ChangerEtat(EtatGarde.Patrouille);
	}

	private bool TenterCapture()
	{
		if (!ZoneCapture.CapturerVoleurTouche())
			return false;

		ChangerEtat(EtatGarde.Capture);
		return true;
	}

	private Joueur? TrouverVoleurVisible()
	{
		foreach (Joueur voleur in _partie!.Apparition.Joueurs)
		{
			if (ZoneCapture.EstCapturable(voleur) && Vision.Voit(voleur))
				return voleur;
		}

		return null;
	}

	/// <summary> Cours 12 : l'agent calcule le trajet, le garde suit le prochain point, à l'horizontale. </summary>
	private Vector3 DirectionVers(Vector3 destination)
	{
		Agent.TargetPosition = destination;
		Vector3 direction = Agent.GetNextPathPosition() - GlobalPosition;
		direction.Y = 0.0f;
		return direction.Normalized();
	}

	private bool EstArrive(Vector3 destination)
	{
		Vector3 distance = destination - GlobalPosition;
		distance.Y = 0.0f;
		return distance.Length() <= DistancePointAtteint;
	}

	/// <summary> Comme le joueur (cours 2) : gravité, vitesse horizontale, MoveAndSlide, puis le modèle regarde où il va. </summary>
	private void Avancer(Vector3 direction, double delta)
	{
		Vector3 velocity = Velocity;
		if (!IsOnFloor())
			velocity += GetGravity() * (float)delta;

		float vitesse = (Etat == EtatGarde.Poursuite ? VitesseCourse : VitesseMarche) * _multiplicateurVitesse;
		velocity.X = direction.X * vitesse;
		velocity.Z = direction.Z * vitesse;

		Velocity = velocity;
		MoveAndSlide();

		// Le modèle regarde vers -Z, l'avant par convention dans Godot.
		if (direction != Vector3.Zero)
			Modele.LookAt(Modele.GlobalPosition + direction, Vector3.Up);
	}
}
