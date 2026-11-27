using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Mini-carte du voleur local (GDD p. 11, #38). Un SubViewport dessine le musée vu de dessus avec une
/// caméra orthographique ; la superposition ajoute les icônes (flèche du joueur, œuvres, sortie,
/// caméras de surveillance). Pendant la partie la carte est dans le coin supérieur droit, centrée sur
/// le voleur et tournée comme sa caméra. Quand il est sorti du musée, elle s'agrandit à tout l'écran
/// pour montrer tout le musée et la position de l'adversaire.
/// <para>
/// Le contenu de la carte est celui du monde, sans copie : les voleurs et les gardes, placés sur la
/// couche visuelle <see cref="CouchesVisuelles.NumeroCoucheMasquee"/>, n'y apparaissent pas.
/// La carte écoute les signaux de <see cref="Partie"/> et de <see cref="GestionnaireJeu"/>.
/// </para>
/// </summary>
public partial class MiniCarte : CanvasLayer
{
	[Export] public Partie Partie { get; set; } = null!;

	/// <summary> Zone du HUD qui réserve la place de la petite carte. </summary>
	[Export] public Control Emplacement { get; set; } = null!;

	/// <summary> Le musée : sert à cadrer la carte agrandie sur tout le bâtiment. </summary>
	[Export] public Node3D Musee { get; set; } = null!;

	/// <summary> Conteneur où apparaissent les gardes, en début de partie (après la mise en jeu du voleur). </summary>
	[Export] public Node ConteneurGardes { get; set; } = null!;

	[ExportGroup("Composants")]
	[Export] public Control Cadre { get; set; } = null!;
	[Export] public SubViewport VueRendu { get; set; } = null!;
	[Export] public Camera3D CameraCarte { get; set; } = null!;
	[Export] public SuperpositionMiniCarte Superposition { get; set; } = null!;

	[ExportGroup("Cadrage")]
	/// <summary> Hauteur du monde visible dans la petite carte. </summary>
	[Export(PropertyHint.Range, "5,60,0.5,suffix:m")] public float TaillePetiteCarte { get; set; } = 20.0f;

	/// <summary> Marge laissée autour du musée dans la carte agrandie (1 = aucune). </summary>
	[Export(PropertyHint.Range, "1,1.5,0.01")] public float MargeCarteAgrandie { get; set; } = 1.08f;

	[Export(PropertyHint.Range, "0.1,3,0.1,suffix:s")] public double DureeAgrandissement { get; set; } = 0.7;

	[ExportGroup("Caméra")]
	[Export(PropertyHint.Range, "10,100,1,suffix:m")] public float HauteurCamera { get; set; } = 40.0f;

	/// <summary>
	/// Un objet dont le centre est à cette hauteur ou plus haut tient du plafond (plafond, projecteurs
	/// fixés en haut des murs) : il est retiré de la carte, sans quoi il cacherait le sol. Les murs, qui
	/// s'arrêtent à 4,5 m, restent.
	/// </summary>
	[Export(PropertyHint.Range, "1,20,0.05,suffix:m")] public float HauteurPlafond { get; set; } = 4.3f;

	/// <summary> Distance sous la caméra, plus bas que le sol, au-delà de laquelle rien n'est dessiné. </summary>
	private const float ProfondeurMax = 1.0f;

	private static readonly Aabb LimitesParDefaut = new(new Vector3(-10.0f, 0.0f, -10.0f), new Vector3(20.0f, 1.0f, 20.0f));

	private Joueur? _voleur;
	private bool _voleurSorti;
	private bool _partieTerminee;
	private float _agrandissement;
	private Aabb _limitesMusee;
	private List<CameraSurveillance> _cameras = [];
	private List<Node3D> _oeuvres = [];

	public override void _Ready()
	{
		CameraCarte.CullMask = ~CouchesVisuelles.MasqueCoucheMasquee;
		CameraCarte.Far = HauteurCamera + ProfondeurMax;

		Partie.VoleurMisEnJeu += SurVoleurMisEnJeu;
		Partie.JoueurLocalSorti += SurJoueurLocalSorti;
		Partie.PartieTerminee += SurPartieTerminee;
		Visible = false;
	}

	public override void _ExitTree()
	{
		Partie.VoleurMisEnJeu -= SurVoleurMisEnJeu;
		Partie.JoueurLocalSorti -= SurJoueurLocalSorti;
		Partie.PartieTerminee -= SurPartieTerminee;
	}

	public override void _Process(double delta)
	{
		bool affichee = DoitEtreAffichee();
		Visible = affichee;
		VueRendu.RenderTargetUpdateMode = affichee
			? SubViewport.UpdateMode.Always
			: SubViewport.UpdateMode.Disabled;
		if (!affichee)
			return;

		float cible = _voleurSorti ? 1.0f : 0.0f;
		_agrandissement = Mathf.MoveToward(_agrandissement, cible, (float)(delta / DureeAgrandissement));
		float progression = Mathf.SmoothStep(0.0f, 1.0f, _agrandissement);

		Vector2 ecran = GetViewport().GetVisibleRect().Size;
		VueMiniCarte vue = VueMiniCarte.Interpoler(VuePetite(), VueAgrandie(ecran), progression);
		PlacerCadre(ecran, progression);
		PlacerCamera(vue);
		Superposition.Actualiser(new ContenuMiniCarte(
			vue,
			progression,
			_voleurSorti ? null : _voleur,
			_voleurSorti ? TrouverAdversaire() : null,
			Partie.Sortie,
			_cameras,
			ConteneurGardes.GetChildren().OfType<Garde>().ToList(),
			_oeuvres));
	}

	private bool DoitEtreAffichee()
	{
		if (_partieTerminee || _voleur == null || !IsInstanceValid(_voleur) || !_voleur.IsInsideTree())
			return false;

		return GestionnaireJeu.Instance.PermetControle && (_voleur.EstEnJeu || _voleurSorti);
	}

	private void SurVoleurMisEnJeu(Joueur voleur)
	{
		if (!voleur.IsMultiplayerAuthority())
			return;

		_voleur = voleur;
		_voleurSorti = false;
		_partieTerminee = false;
		_agrandissement = 0.0f;
		_cameras = Lister<CameraSurveillance>();
		_oeuvres = ListerOeuvres();
		_limitesMusee = CalculerLimites(Musee);
		MasquerPlafond();

		// La carte montre la zone de détection exacte, pas le rayon rouge qui n'est qu'un effet visuel.
		foreach (CameraSurveillance camera in _cameras)
			CouchesVisuelles.MasquerSurMiniCarte(camera.RayonRouge);
	}

	private void SurJoueurLocalSorti(int valeurButin) => _voleurSorti = true;

	private void SurPartieTerminee(ResultatPartie resultat, bool sorti, int valeurButin, string raison) =>
		_partieTerminee = true;

	/// <summary> Centrée sur le voleur, le haut de la carte dans la direction où regarde sa caméra. </summary>
	private VueMiniCarte VuePetite()
	{
		Vector3 position = _voleur!.GlobalPosition;
		Vector3 devant = -(_voleur.ReferenceOrientation ?? _voleur).GlobalBasis.Z;
		return new VueMiniCarte(
			new Vector3(position.X, 0.0f, position.Z),
			VueMiniCarte.LacetVers(devant),
			TaillePetiteCarte);
	}

	/// <summary> Tout le musée, le nord en haut, à la proportion de l'écran. </summary>
	private VueMiniCarte VueAgrandie(Vector2 ecran)
	{
		Vector3 centre = _limitesMusee.GetCenter();
		float rapport = ecran.X / ecran.Y;
		float taille = Mathf.Max(_limitesMusee.Size.Z, _limitesMusee.Size.X / rapport) * MargeCarteAgrandie;
		return new VueMiniCarte(new Vector3(centre.X, 0.0f, centre.Z), 0.0f, taille);
	}

	private void PlacerCadre(Vector2 ecran, float progression)
	{
		Rect2 petite = Emplacement.GetGlobalRect();
		Rect2 grande = new(Vector2.Zero, ecran);
		Cadre.Position = petite.Position.Lerp(grande.Position, progression);
		Cadre.Size = petite.Size.Lerp(grande.Size, progression);
	}

	private void PlacerCamera(VueMiniCarte vue)
	{
		CameraCarte.Size = vue.Taille;
		CameraCarte.GlobalTransform = new Transform3D(
			vue.OrientationCamera,
			new Vector3(vue.Centre.X, HauteurCamera, vue.Centre.Z));
	}

	private Joueur? TrouverAdversaire() =>
		Partie.Apparition.Joueurs.FirstOrDefault(joueur => !joueur.IsMultiplayerAuthority() && joueur.EstEnJeu);

	private void MasquerPlafond()
	{
		foreach (Node noeud in RacineJeu.FindChildren("*", nameof(MeshInstance3D), true, false))
		{
			var maillage = (MeshInstance3D)noeud;
			if ((maillage.GlobalTransform * maillage.GetAabb()).GetCenter().Y >= HauteurPlafond)
				maillage.Layers = CouchesVisuelles.MasqueCoucheMasquee;
		}
	}

	private static Aabb CalculerLimites(Node3D racine)
	{
		Aabb? limites = null;
		foreach (Node noeud in racine.FindChildren("*", nameof(MeshInstance3D), true, false))
		{
			var maillage = (MeshInstance3D)noeud;
			if (maillage.Mesh == null || !maillage.IsVisibleInTree())
				continue;

			Aabb englobante = maillage.GlobalTransform * maillage.GetAabb();
			limites = limites?.Merge(englobante) ?? englobante;
		}

		return limites ?? LimitesParDefaut;
	}

	/// <summary> La scène de la partie : le parent de <see cref="Partie"/>. </summary>
	private Node RacineJeu => Partie.GetParent();

	private List<T> Lister<T>() where T : Node =>
		RacineJeu.FindChildren("*", "", true, false).OfType<T>().ToList();

	/// <summary> Les œuvres sont celles qui respectent le contrat <see cref="IOeuvreVolable"/>. </summary>
	private List<Node3D> ListerOeuvres() =>
		RacineJeu.FindChildren("*", "", true, false)
			.Where(noeud => noeud is IOeuvreVolable)
			.OfType<Node3D>()
			.ToList();
}
