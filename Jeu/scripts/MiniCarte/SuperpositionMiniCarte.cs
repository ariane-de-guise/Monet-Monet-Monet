using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Dessine par-dessus l'image du musée ce qu'une caméra ne peut pas montrer : la flèche du joueur, les
/// œuvres pas encore volées, la sortie, les caméras de surveillance avec leur zone de détection, les
/// gardes (rouges quand ils poursuivent un voleur) et l'adversaire sur la carte agrandie. Chaque position du monde passe par la même
/// <see cref="VueMiniCarte"/> que la caméra de la carte.
/// </summary>
public partial class SuperpositionMiniCarte : Control
{
	private static readonly Color CouleurBordure = new(0.78f, 0.63f, 0.31f);
	private static readonly Color CouleurContour = new(0.02f, 0.02f, 0.02f, 0.9f);
	private static readonly Color CouleurVoleur = new(1.0f, 1.0f, 1.0f);
	private static readonly Color CouleurAdversaire = new(1.0f, 0.55f, 0.1f);
	private static readonly Color CouleurOeuvre = new(1.0f, 0.82f, 0.2f);
	private static readonly Color CouleurSortie = new(0.2f, 0.9f, 0.4f);
	private static readonly Color CouleurCamera = new(1.0f, 0.15f, 0.1f);
	private static readonly Color CouleurGarde = new(0.3f, 0.6f, 1.0f);
	private static readonly Color CouleurGardeEnPoursuite = new(1.0f, 0.15f, 0.1f);

	private const float AlphaRemplissageZone = 0.28f;
	private const float RayonOeuvre = 5.0f;
	private const float RayonCamera = 6.0f;
	private const float TailleFleche = 14.0f;
	private const float TailleFlecheGarde = 11.0f;
	private const float EpaisseurTrait = 2.0f;
	private const float EpaisseurBordure = 4.0f;
	private const int TailleTexte = 20;
	private const int SegmentsCercle = 24;
	private const float LargeurEtiquette = 220.0f;
	private const float DecalageOmbreTexte = 2.0f;
	private const float RemplissageSortie = 1.5f;

	/// <summary> Hauteur du centre d'un voleur : la zone dessinée est la coupe de la zone de détection à cette hauteur. </summary>
	private const float HauteurCoupeZone = 0.65f;

	/// <summary> Les icônes grossissent avec la carte, sans prendre toute la place. </summary>
	private const float EchelleCarteAgrandie = 1.7f;

	/// <summary> Forme de détection de chaque caméra, trouvée une seule fois. </summary>
	private readonly Dictionary<CameraSurveillance, ZoneCamera?> _zones = new();

	private ContenuMiniCarte? _contenu;

	public void Actualiser(ContenuMiniCarte contenu)
	{
		_contenu = contenu;
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_contenu is not { } contenu)
			return;

		float echelle = Mathf.Lerp(1.0f, EchelleCarteAgrandie, contenu.Agrandissement);
		foreach (CameraSurveillance camera in contenu.Cameras)
			DessinerZoneCamera(contenu.Vue, camera);
		DessinerSortie(contenu, echelle);
		foreach (Node3D oeuvre in contenu.Oeuvres)
			DessinerOeuvre(contenu.Vue, oeuvre, echelle);
		foreach (CameraSurveillance camera in contenu.Cameras)
			DessinerIconeCamera(contenu.Vue, camera, echelle);
		foreach (Garde garde in contenu.Gardes)
			DessinerGarde(contenu.Vue, garde, echelle);
		if (contenu.Voleur != null)
			DessinerVoleur(contenu.Vue, contenu.Voleur, CouleurVoleur, echelle);
		if (contenu.Adversaire != null)
			DessinerAdversaire(contenu, echelle);

		float epaisseur = EpaisseurBordure;
		DrawRect(new Rect2(Vector2.One * epaisseur / 2.0f, Size - Vector2.One * epaisseur), CouleurBordure, false, epaisseur);
	}

	private void DessinerZoneCamera(VueMiniCarte vue, CameraSurveillance camera)
	{
		if (!EstDessinable(camera))
			return;

		Vector2[] coupe = TrouverZone(camera)?.CoupeAuSol(HauteurCoupeZone) ?? [];
		if (coupe.Length < 3)
			return;

		var points = new Vector2[coupe.Length];
		for (int i = 0; i < coupe.Length; i++)
			points[i] = vue.Projeter(new Vector3(coupe[i].X, 0.0f, coupe[i].Y), Size);

		DrawColoredPolygon(points, CouleurCamera with { A = AlphaRemplissageZone });
		DrawPolyline([.. points, points[0]], CouleurCamera, EpaisseurTrait);
	}

	private ZoneCamera? TrouverZone(CameraSurveillance camera)
	{
		if (_zones.TryGetValue(camera, out ZoneCamera? zone))
			return zone;

		CollisionShape3D? forme = camera.ZoneDetection.GetChildren().OfType<CollisionShape3D>().FirstOrDefault();
		zone = forme?.Shape is ConvexPolygonShape3D convexe ? new ZoneCamera(forme, convexe.Points) : null;
		_zones[camera] = zone;
		return zone;
	}

	/// <summary> Zone de détection d'une caméra : sa forme locale et un tampon réutilisé à chaque image. </summary>
	private sealed class ZoneCamera(CollisionShape3D forme, Vector3[] pointsLocaux)
	{
		private readonly Vector3[] _pointsMonde = new Vector3[pointsLocaux.Length];

		/// <summary>
		/// Contour, vu d'en haut, de la zone à la hauteur donnée : l'endroit où un voleur est détecté.
		/// L'intersection d'un volume convexe et d'un plan est l'enveloppe des points où les segments
		/// entre ses sommets traversent ce plan.
		/// </summary>
		public Vector2[] CoupeAuSol(float hauteur)
		{
			Transform3D transformation = forme.GlobalTransform;
			for (int i = 0; i < pointsLocaux.Length; i++)
				_pointsMonde[i] = transformation * pointsLocaux[i];

			var traversees = new List<Vector2>();
			for (int i = 0; i < _pointsMonde.Length; i++)
			{
				for (int j = i + 1; j < _pointsMonde.Length; j++)
				{
					Vector3 a = _pointsMonde[i];
					Vector3 b = _pointsMonde[j];
					if ((a.Y - hauteur) * (b.Y - hauteur) >= 0.0f)
						continue;

					Vector3 point = a.Lerp(b, (hauteur - a.Y) / (b.Y - a.Y));
					traversees.Add(new Vector2(point.X, point.Z));
				}
			}

			if (traversees.Count < 3)
				return [];

			// Le contour renvoyé est fermé : son dernier point répète le premier.
			Vector2[] contour = Geometry2D.ConvexHull([.. traversees]);
			return contour.Length > 1 && contour[^1].IsEqualApprox(contour[0]) ? contour[..^1] : contour;
		}
	}

	private void DessinerIconeCamera(VueMiniCarte vue, CameraSurveillance camera, float echelle)
	{
		if (!EstDessinable(camera))
			return;

		Vector2 centre = vue.Projeter(camera.GlobalPosition, Size);
		DrawCircle(centre, RayonCamera * echelle, CouleurCamera);
		DrawArc(centre, RayonCamera * echelle, 0.0f, Mathf.Tau, SegmentsCercle, Colors.White, EpaisseurTrait);
	}

	private void DessinerGarde(VueMiniCarte vue, Garde garde, float echelle)
	{
		if (!EstDessinable(garde))
			return;

		Color couleur = garde.Etat == EtatGarde.Poursuite ? CouleurGardeEnPoursuite : CouleurGarde;
		Vector2 centre = vue.Projeter(garde.GlobalPosition, Size);
		Vector2 direction = vue.ProjeterDirection(-garde.Modele.GlobalBasis.Z);
		DessinerFleche(centre, direction, TailleFlecheGarde * echelle, couleur);
	}

	private void DessinerOeuvre(VueMiniCarte vue, Node3D oeuvre, float echelle)
	{
		if (!EstDessinable(oeuvre) || oeuvre is IOeuvreVolable { EstDisponible: false })
			return;

		Vector2 centre = vue.Projeter(oeuvre.GlobalPosition, Size);
		DrawCircle(centre, RayonOeuvre * echelle, CouleurOeuvre);
		DrawArc(centre, RayonOeuvre * echelle, 0.0f, Mathf.Tau, SegmentsCercle, CouleurContour, EpaisseurTrait);
	}

	private void DessinerSortie(ContenuMiniCarte contenu, float echelle)
	{
		CollisionShape3D forme = contenu.Sortie.Forme;
		if (forme.Shape is not BoxShape3D boite)
			return;

		Vector3 moitie = boite.Size / 2.0f;
		Transform3D transformation = forme.GlobalTransform;
		Vector2[] coins =
		[
			contenu.Vue.Projeter(transformation * new Vector3(-moitie.X, 0.0f, -moitie.Z), Size),
			contenu.Vue.Projeter(transformation * new Vector3(moitie.X, 0.0f, -moitie.Z), Size),
			contenu.Vue.Projeter(transformation * new Vector3(moitie.X, 0.0f, moitie.Z), Size),
			contenu.Vue.Projeter(transformation * new Vector3(-moitie.X, 0.0f, moitie.Z), Size),
		];
		DrawColoredPolygon(coins, CouleurSortie with { A = AlphaRemplissageZone * RemplissageSortie });
		DrawPolyline([.. coins, coins[0]], CouleurSortie, EpaisseurTrait * echelle);

		if (contenu.Agrandissement > 0.0f)
			DessinerEtiquette("SORTIE", contenu.Vue.Projeter(forme.GlobalPosition, Size), CouleurSortie, contenu.Agrandissement);
	}

	private void DessinerVoleur(VueMiniCarte vue, Joueur voleur, Color couleur, float echelle)
	{
		if (!EstDessinable(voleur))
			return;

		Vector2 centre = vue.Projeter(voleur.GlobalPosition, Size);
		Vector2 direction = vue.ProjeterDirection(-voleur.Modele.GlobalBasis.Z);
		DessinerFleche(centre, direction, TailleFleche * echelle, couleur);
	}

	private void DessinerAdversaire(ContenuMiniCarte contenu, float echelle)
	{
		Joueur adversaire = contenu.Adversaire!;
		if (!EstDessinable(adversaire))
			return;

		DessinerVoleur(contenu.Vue, adversaire, CouleurAdversaire, echelle);
		Vector2 position = contenu.Vue.Projeter(adversaire.GlobalPosition, Size);
		DessinerEtiquette("ADVERSAIRE", position + Vector2.Up * TailleFleche * echelle * 2.0f, CouleurAdversaire, contenu.Agrandissement);
	}

	/// <summary> Un nœud retiré de la scène (retour au menu, déconnexion) n'a plus de position. </summary>
	private static bool EstDessinable(Node3D noeud) => IsInstanceValid(noeud) && noeud.IsInsideTree();

	private void DessinerFleche(Vector2 centre, Vector2 direction, float taille, Color couleur)
	{
		Vector2 avant = direction.LengthSquared() > Mathf.Epsilon ? direction.Normalized() : Vector2.Up;
		Vector2 cote = avant.Orthogonal();
		Vector2[] fleche =
		[
			centre + avant * taille,
			centre - avant * taille * 0.7f + cote * taille * 0.7f,
			centre - avant * taille * 0.25f,
			centre - avant * taille * 0.7f - cote * taille * 0.7f,
		];
		DrawColoredPolygon(fleche, couleur);
		DrawPolyline([.. fleche, fleche[0]], CouleurContour, EpaisseurTrait);
	}

	private void DessinerEtiquette(string texte, Vector2 position, Color couleur, float opacite)
	{
		Font police = ThemeDB.FallbackFont;
		Vector2 origine = position + new Vector2(-LargeurEtiquette / 2.0f, TailleTexte / 2.0f);
		DrawString(police, origine + Vector2.One * DecalageOmbreTexte, texte, HorizontalAlignment.Center, LargeurEtiquette, TailleTexte, CouleurContour with { A = opacite });
		DrawString(police, origine, texte, HorizontalAlignment.Center, LargeurEtiquette, TailleTexte, couleur with { A = opacite });
	}
}
