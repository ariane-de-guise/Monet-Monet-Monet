using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Garde de sécurité (GDD p. 9). Machine à états : il patrouille entre des points de passage, poursuit
/// en courant le voleur qu'il aperçoit, puis le capture au contact ; s'il le perd de vue pendant 3 s,
/// il retourne à sa patrouille. Le garde décide et déplace son corps ; ses composants font le reste :
/// <see cref="DeplacementGarde"/> trouve le chemin et contourne les autres gardes, <see cref="VisionGarde"/> repère le voleur et
/// <see cref="CaptureGarde"/> l'immobilise.
/// <para>
/// Seul l'hôte décide. <see cref="Etat"/> est répliqué par le MultiplayerSynchronizer : chez les deux
/// joueurs, chaque changement émet <see cref="SignalName.EtatChange"/>, qu'écoutent les animations.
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

	/// <summary> Temps passé sur place après une capture (animation « Attraper »), avant de reprendre la patrouille. </summary>
	[Export(PropertyHint.Range, "0,5,0.1,suffix:s")] public double PauseCapture { get; set; } = 1.5;

	[ExportGroup("Composants")]
	[Export] public Node3D Modele { get; set; } = null!;
	[Export] public DeplacementGarde Deplacement { get; set; } = null!;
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

	private Partie? _partie;
	private IReadOnlyList<Vector3> _points = [];
	private float _multiplicateurVitesse = 1.0f;
	private int _indexPoint;
	private Joueur? _cible;
	private Vector3 _dernierePositionVue;
	private double _derniereVue;
	private double _finPause;

	private static double Maintenant => Time.GetTicksMsec() / 1000.0;

	public override void _Ready()
	{
		CouchesVisuelles.MasquerSurMiniCarte(Modele);
		Deplacement.VitesseSureCalculee += Avancer;
	}

	public override void _ExitTree() => Deplacement.VitesseSureCalculee -= Avancer;

	/// <summary> Hôte seulement, avant l'ajout à la scène : donne au garde sa partie, son parcours et sa vitesse. </summary>
	public void Initialiser(Partie partie, IReadOnlyList<Vector3> points, float multiplicateurVitesse)
	{
		_partie = partie;
		_points = points;
		_multiplicateurVitesse = multiplicateurVitesse;
		Etat = EtatGarde.Patrouille;
	}

	/// <summary> Fin de partie : le garde s'arrête sur place, chez les deux joueurs. </summary>
	public void Arreter() => Changer(EtatGarde.Arret);

	public override void _PhysicsProcess(double delta)
	{
		if (_partie == null || _points.Count == 0 || !Multiplayer.IsServer())
			return;

		double maintenant = Maintenant;
		Vector3 vitesse = Etat switch
		{
			EtatGarde.Patrouille => Patrouiller(maintenant),
			EtatGarde.Poursuite => Poursuivre(maintenant),
			EtatGarde.Capture => Attendre(maintenant),
			_ => Vector3.Zero,
		};

		Deplacement.DemanderVitesse(vitesse * _multiplicateurVitesse);
	}

	/// <returns> Vitesse horizontale voulue. </returns>
	private Vector3 Patrouiller(double maintenant)
	{
		if (TrouverVoleurVisible() is { } voleur)
		{
			_cible = voleur;
			Apercevoir(voleur, maintenant);
			Changer(EtatGarde.Poursuite);
			return Vector3.Zero;
		}

		if (TenterCapture(maintenant))
			return Vector3.Zero;

		if (Deplacement.EstArrive(_points[_indexPoint]))
			_indexPoint = (_indexPoint + 1) % _points.Count;

		return Deplacement.DirectionVers(_points[_indexPoint]) * VitesseMarche;
	}

	private Vector3 Poursuivre(double maintenant)
	{
		if (_cible == null || !ZoneCapture.EstCapturable(_cible))
		{
			ReprendrePatrouille();
			return Vector3.Zero;
		}

		if (Vision.Voit(_cible))
			Apercevoir(_cible, maintenant);
		else if (maintenant - _derniereVue >= DelaiOubli)
		{
			ReprendrePatrouille();
			return Vector3.Zero;
		}

		if (TenterCapture(maintenant))
			return Vector3.Zero;

		return Deplacement.DirectionVers(_dernierePositionVue) * VitesseCourse;
	}

	private Vector3 Attendre(double maintenant)
	{
		if (maintenant >= _finPause)
			ReprendrePatrouille();

		return Vector3.Zero;
	}

	private void Apercevoir(Joueur voleur, double maintenant)
	{
		_dernierePositionVue = voleur.GlobalPosition;
		_derniereVue = maintenant;
	}

	private bool TenterCapture(double maintenant)
	{
		if (!ZoneCapture.CapturerVoleurTouche())
			return false;

		_finPause = maintenant + PauseCapture;
		Changer(EtatGarde.Capture);
		return true;
	}

	private Joueur? TrouverVoleurVisible() =>
		_partie!.Apparition.Joueurs.FirstOrDefault(voleur => ZoneCapture.EstCapturable(voleur) && Vision.Voit(voleur));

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
			if (Deplacement.DistanceVers(_points[i]) < Deplacement.DistanceVers(_points[plusProche]))
				plusProche = i;
		}

		return plusProche;
	}

	private void Changer(EtatGarde nouvelEtat)
	{
		Etat = nouvelEtat;
		Deplacement.RecalculerAuProchainAppel();
	}

	/// <summary> Applique la vitesse corrigée par l'évitement (hôte seulement : les copies sont synchronisées). </summary>
	private void Avancer(Vector3 vitesseSure)
	{
		if (_partie == null)
			return;

		float dt = (float)GetPhysicsProcessDeltaTime();
		Vector3 horizontale = new(vitesseSure.X, 0.0f, vitesseSure.Z);
		Velocity = new Vector3(horizontale.X, Velocity.Y, horizontale.Z);
		if (!IsOnFloor())
			Velocity += GetGravity() * dt;

		MoveAndSlide();
		if (horizontale.LengthSquared() > Mathf.Epsilon)
			Orienter(horizontale.Normalized(), dt);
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
}
