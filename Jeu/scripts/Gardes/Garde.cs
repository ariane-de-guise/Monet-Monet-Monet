using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Garde de sécurité (GDD p. 9). Machine à états : il patrouille entre des points de passage, poursuit
/// en courant le voleur qu'il aperçoit, puis le capture au contact. Un voleur capturé est immobilisé
/// 5 s et garde son inventaire ; le garde reprend sa patrouille et ne peut pas le recapturer avant
/// un délai. S'il perd le voleur de vue pendant 3 s, il retourne à sa patrouille.
/// <para>
/// Seul l'hôte décide : il déplace le garde (NavigationAgent3D sur la région du musée) et valide les
/// captures. Chez l'adversaire, le garde n'est qu'une copie que le MultiplayerSynchronizer déplace.
/// </para>
/// </summary>
public partial class Garde : CharacterBody3D
{
	[Signal] public delegate void EtatChangeEventHandler(EtatGarde nouvelEtat);

	[ExportGroup("Vitesses")]
	[Export(PropertyHint.Range, "0,20,0.1,suffix:m/s")] public float VitesseMarche { get; set; } = 3.5f;
	[Export(PropertyHint.Range, "0,20,0.1,suffix:m/s")] public float VitesseCourse { get; set; } = 7.0f;
	[Export(PropertyHint.Range, "0,30,0.5")] public float VitesseRotation { get; set; } = 10.0f;

	[ExportGroup("Comportement")]
	/// <summary> Temps sans voir le voleur au bout duquel le garde abandonne la poursuite. </summary>
	[Export(PropertyHint.Range, "0,10,0.5,suffix:s")] public double DelaiOubli { get; set; } = 3.0;
	[Export(PropertyHint.Range, "0,10,0.5,suffix:s")] public double DureeImmobilisation { get; set; } = 5.0;

	/// <summary> Après la libération d'un voleur capturé, temps pendant lequel ce garde l'ignore. </summary>
	[Export(PropertyHint.Range, "0,10,0.5,suffix:s")] public double DelaiNouvelleCapture { get; set; } = 5.0;

	/// <summary> Temps passé sur place après une capture, avant de reprendre la patrouille. </summary>
	[Export(PropertyHint.Range, "0,5,0.1,suffix:s")] public double PauseCapture { get; set; } = 1.5;

	[Export(PropertyHint.Range, "0.05,2,0.05,suffix:s")] public double IntervalleRecalcul { get; set; } = 0.2;
	[Export(PropertyHint.Range, "0.1,3,0.1,suffix:m")] public float DistancePointAtteint { get; set; } = 0.8f;

	[ExportGroup("Composants")]
	[Export] public Node3D Modele { get; set; } = null!;
	[Export] public NavigationAgent3D Agent { get; set; } = null!;
	[Export] public VisionGarde Vision { get; set; } = null!;
	[Export] public Area3D ZoneCapture { get; set; } = null!;

	private const string AnimationRepos = "Idel";

	public EtatGarde Etat { get; private set; } = EtatGarde.Patrouille;

	private Partie? _partie;
	private IReadOnlyList<Vector3> _points = [];
	private float _multiplicateurVitesse = 1.0f;
	private int _indexPoint;
	private Joueur? _cible;
	private Vector3 _dernierePositionVue;
	private double _tempsSansVue;
	private double _finPause;
	private double _prochainRecalcul;
	private Vector3 _cibleAgent = new(float.NaN, 0.0f, 0.0f);

	/// <summary> Hôte : moment avant lequel chaque voleur déjà capturé est ignoré. </summary>
	private readonly Dictionary<Joueur, double> _finsDeGrace = new();

	public override void _Ready()
	{
		CouchesVisuelles.MasquerSurMiniCarte(Modele);
		JouerAnimationRepos();
	}

	/// <summary> Hôte seulement : donne au garde sa partie, son parcours et sa vitesse. </summary>
	public void Initialiser(Partie partie, IReadOnlyList<Vector3> points, float multiplicateurVitesse)
	{
		_partie = partie;
		_points = points;
		_multiplicateurVitesse = multiplicateurVitesse;
	}

	public void Arreter() => ProcessMode = ProcessModeEnum.Disabled;

	public override void _PhysicsProcess(double delta)
	{
		if (_partie == null || _points.Count == 0 || !Multiplayer.IsServer())
			return;

		float dt = (float)delta;
		double maintenant = Time.GetTicksMsec() / 1000.0;
		switch (Etat)
		{
			case EtatGarde.Patrouille:
				Patrouiller(dt, maintenant);
				break;
			case EtatGarde.Poursuite:
				Poursuivre(dt, maintenant);
				break;
			case EtatGarde.Capture:
				Attendre(maintenant);
				break;
		}

		if (!IsOnFloor())
			Velocity += GetGravity() * dt;
		MoveAndSlide();
	}

	private void Patrouiller(float dt, double maintenant)
	{
		if (TrouverVoleurVisible(maintenant) is { } voleur)
		{
			_cible = voleur;
			_dernierePositionVue = voleur.GlobalPosition;
			_tempsSansVue = 0.0;
			Changer(EtatGarde.Poursuite);
			return;
		}

		if (TenterCapture(maintenant))
			return;

		Vector3 point = _points[_indexPoint];
		if (DistanceHorizontale(GlobalPosition, point) < DistancePointAtteint)
			_indexPoint = (_indexPoint + 1) % _points.Count;

		Avancer(_points[_indexPoint], VitesseMarche, dt);
	}

	private void Poursuivre(float dt, double maintenant)
	{
		if (_cible == null || !EstCapturable(_cible, maintenant))
		{
			ReprendrePatrouille();
			return;
		}

		if (Vision.Voit(_cible))
		{
			_tempsSansVue = 0.0;
			_dernierePositionVue = _cible.GlobalPosition;
		}
		else
		{
			_tempsSansVue += dt;
			if (_tempsSansVue >= DelaiOubli)
			{
				ReprendrePatrouille();
				return;
			}
		}

		if (TenterCapture(maintenant))
			return;

		Avancer(_dernierePositionVue, VitesseCourse, dt);
	}

	private void Attendre(double maintenant)
	{
		Velocity = new Vector3(0.0f, Velocity.Y, 0.0f);
		if (maintenant >= _finPause)
			ReprendrePatrouille();
	}

	/// <summary> L'hôte valide la capture : le voleur touché est immobilisé chez les deux joueurs. </summary>
	private bool TenterCapture(double maintenant)
	{
		RetirerVoleursDisparus();
		foreach (Joueur voleur in ZoneCapture.GetOverlappingBodies().OfType<Joueur>())
		{
			if (!EstCapturable(voleur, maintenant) || !voleur.Immobilisation.ImmobiliserPourTous(DureeImmobilisation))
				continue;

			_finsDeGrace[voleur] = maintenant + DureeImmobilisation + DelaiNouvelleCapture;
			_finPause = maintenant + PauseCapture;
			Changer(EtatGarde.Capture);
			return true;
		}

		return false;
	}

	/// <summary> Un voleur déconnecté ne doit pas rester dans la liste pour toute la partie. </summary>
	private void RetirerVoleursDisparus()
	{
		foreach (Joueur voleur in _finsDeGrace.Keys.Where(voleur => !IsInstanceValid(voleur)).ToList())
			_finsDeGrace.Remove(voleur);
	}

	private Joueur? TrouverVoleurVisible(double maintenant) =>
		_partie!.Apparition.Joueurs.FirstOrDefault(voleur => EstCapturable(voleur, maintenant) && Vision.Voit(voleur));

	/// <summary> Un voleur sorti, déjà immobilisé ou capturé récemment n'intéresse pas le garde. </summary>
	private bool EstCapturable(Joueur voleur, double maintenant) =>
		IsInstanceValid(voleur)
		&& voleur.EstEnJeu
		&& !voleur.Immobilisation.EstActive
		&& (!_finsDeGrace.TryGetValue(voleur, out double finDeGrace) || maintenant >= finDeGrace);

	private void ReprendrePatrouille()
	{
		_cible = null;
		_indexPoint = IndexPointLePlusProche();
		Changer(EtatGarde.Patrouille);
	}

	private int IndexPointLePlusProche()
	{
		int plusProche = 0;
		for (int i = 1; i < _points.Count; i++)
		{
			if (DistanceHorizontale(GlobalPosition, _points[i]) < DistanceHorizontale(GlobalPosition, _points[plusProche]))
				plusProche = i;
		}

		return plusProche;
	}

	private void Changer(EtatGarde nouvelEtat)
	{
		if (nouvelEtat == Etat)
			return;

		Etat = nouvelEtat;
		// Le chemin vers la nouvelle cible se calcule tout de suite.
		_prochainRecalcul = 0.0;
		EmitSignal(SignalName.EtatChange, Variant.From(nouvelEtat));
	}

	/// <summary> Avance vers la cible en suivant le chemin de la région de navigation. </summary>
	private void Avancer(Vector3 cible, float vitesse, float dt)
	{
		MettreAJourCibleAgent(cible);
		Vector3 direction = Agent.GetNextPathPosition() - GlobalPosition;
		direction.Y = 0.0f;
		if (direction.LengthSquared() < Mathf.Epsilon)
		{
			Velocity = new Vector3(0.0f, Velocity.Y, 0.0f);
			return;
		}

		direction = direction.Normalized();
		Vector3 horizontale = direction * vitesse * _multiplicateurVitesse;
		Velocity = new Vector3(horizontale.X, Velocity.Y, horizontale.Z);
		Orienter(direction, dt);
	}

	/// <summary> Le chemin n'est recalculé que si la cible a bougé, et au plus à chaque intervalle. </summary>
	private void MettreAJourCibleAgent(Vector3 cible)
	{
		double maintenant = Time.GetTicksMsec() / 1000.0;
		bool cibleChangee = float.IsNaN(_cibleAgent.X) || DistanceHorizontale(_cibleAgent, cible) > 0.1f;
		if (!cibleChangee || maintenant < _prochainRecalcul)
			return;

		_cibleAgent = cible;
		Agent.TargetPosition = cible;
		_prochainRecalcul = maintenant + IntervalleRecalcul;
	}

	private void Orienter(Vector3 direction, float dt)
	{
		// Le modèle regarde vers -Z, comme celui des voleurs.
		float angleCible = Mathf.Atan2(-direction.X, -direction.Z);
		float ponderation = 1.0f - Mathf.Exp(-VitesseRotation * dt);
		Vector3 rotation = Modele.GlobalRotation;
		rotation.Y = Mathf.LerpAngle(rotation.Y, angleCible, ponderation);
		Modele.GlobalRotation = rotation;
	}

	private static float DistanceHorizontale(Vector3 a, Vector3 b) =>
		new Vector2(a.X, a.Z).DistanceTo(new Vector2(b.X, b.Z));

	private void JouerAnimationRepos()
	{
		var lecteur = Modele.FindChildren("*", nameof(AnimationPlayer), true, false).OfType<AnimationPlayer>().FirstOrDefault();
		if (lecteur == null || !lecteur.HasAnimation(AnimationRepos))
			return;

		lecteur.GetAnimation(AnimationRepos).LoopMode = Animation.LoopModeEnum.Linear;
		lecteur.Play(AnimationRepos);
	}
}
