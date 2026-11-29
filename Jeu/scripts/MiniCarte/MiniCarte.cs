using Godot;
using Godot.Collections;

/// <summary>
/// Mini-carte du voleur local (GDD p. 11), comme au cours 13 : un SubViewportContainer dans le coin
/// supérieur droit montre le SubViewport, où une Camera3D orthogonale tournée vers le sol
/// (Rotation.X = -90°) suit le voleur dans <see cref="_Process"/> et tourne avec sa caméra.
/// <para>
/// La caméra filme le vrai musée. Les marqueurs (flèche du joueur, œuvres, sortie, caméras de
/// surveillance et leur zone) sont des maillages placés sur la couche
/// <see cref="CouchesVisuelles.CoucheMarqueurs"/>, que seule cette caméra voit. Les voleurs, les gardes
/// et le plafond sont sur la couche <see cref="CouchesVisuelles.CoucheCacheeSurCarte"/>, qu'elle exclut.
/// </para>
/// <para>
/// Quand le voleur est sorti du musée, la carte prend tout l'écran, montre tout le musée et active la
/// couche <see cref="CouchesVisuelles.CoucheCarteAgrandie"/>, où se trouve le marqueur de l'adversaire.
/// </para>
/// </summary>
public partial class MiniCarte : CanvasLayer
{
	/// <summary> Nœuds du marqueur (flèche) sous le modèle de chaque voleur, dans joueur.tscn. </summary>
	private const string NomMarqueur = "MarqueurCarte";
	private const string NomContour = "Contour";

	/// <summary> Rotation.X de la caméra tournée vers le sol (degrés). </summary>
	private const float AngleVersLeSol = -90.0f;

	/// <summary> Couleur de la flèche de l'adversaire (celle du joueur local est blanche). </summary>
	[Export] public Material MateriauAdversaire { get; set; } = null!;

	/// <summary> Hauteur de la caméra au-dessus du sol (m). </summary>
	[ExportGroup("Cadrage")]
	[Export] public float HauteurCamera { get; set; } = 100.0f;

	/// <summary> Centre du musée, au centre de la carte agrandie. </summary>
	[Export] public Vector3 CentreMusee { get; set; } = new(5.2f, 0.0f, -7.8f);

	/// <summary> Hauteur du monde visible (Size de la caméra) sur la carte agrandie (m). </summary>
	[Export] public float TailleCarteAgrandie { get; set; } = 31.0f;

	/// <summary>
	/// Un objet dont le centre est à cette hauteur ou plus haut tient du plafond (plafond, verrières,
	/// projecteurs) : il est retiré de la carte, sans quoi il cacherait le sol. Les murs, qui
	/// s'arrêtent à 4,5 m, restent (m).
	/// </summary>
	[Export] public float HauteurPlafond { get; set; } = 4.3f;

	[ExportGroup("Composants")]
	[Export] public Partie Partie { get; set; } = null!;

	/// <summary> Le musée et son éclairage : ce qui est accroché au plafond est retiré de la carte. </summary>
	[Export] public Array<Node3D> Batiment { get; set; } = new();

	[Export] public Control Cadre { get; set; } = null!;
	[Export] public Camera3D CameraCarte { get; set; } = null!;

	private Joueur? _voleur;

	public override void _Ready()
	{
		Partie.VoleurMisEnJeu += SurVoleurMisEnJeu;
		Partie.JoueurLocalSorti += SurJoueurLocalSorti;
		Visible = false;
	}

	public override void _ExitTree()
	{
		Partie.VoleurMisEnJeu -= SurVoleurMisEnJeu;
		Partie.JoueurLocalSorti -= SurJoueurLocalSorti;
	}

	public override void _Process(double delta)
	{
		Visible = DoitEtreAffichee();
		if (!Visible || Partie.VoleurLocalSorti)
			return;

		// Cours 13 : la caméra suit la position du joueur ; elle tourne aussi avec la caméra du joueur,
		// pour que le haut de la carte soit devant lui.
		Vector3 position = _voleur!.GlobalPosition;
		CameraCarte.Position = new Vector3(position.X, HauteurCamera, position.Z);
		Vector3 rotation = CameraCarte.Rotation;
		rotation.Y = _voleur.ReferenceOrientation.GlobalRotation.Y;
		CameraCarte.Rotation = rotation;
	}

	/// <summary> Pendant la partie, voleur dans le musée ou sorti, hors des cinématiques. </summary>
	private bool DoitEtreAffichee()
	{
		if (Partie.Etat != EtatPartie.EnCours || _voleur == null || !IsInstanceValid(_voleur))
			return false;

		return GestionnaireJeu.Instance.PermetControle;
	}

	private void SurVoleurMisEnJeu(Joueur voleur)
	{
		if (voleur.IsMultiplayerAuthority())
		{
			_voleur = voleur;
			MasquerPlafond();
			return;
		}

		// L'adversaire n'apparaît que sur la carte agrandie, avec une flèche orange.
		MeshInstance3D marqueur = voleur.Modele.GetNode<MeshInstance3D>(NomMarqueur);
		marqueur.MaterialOverride = MateriauAdversaire;
		PasserSurCarteAgrandie(marqueur);
		PasserSurCarteAgrandie(marqueur.GetNode<MeshInstance3D>(NomContour));
	}

	private static void PasserSurCarteAgrandie(VisualInstance3D visuel)
	{
		visuel.SetLayerMaskValue(CouchesVisuelles.CoucheMarqueurs, false);
		visuel.SetLayerMaskValue(CouchesVisuelles.CoucheCarteAgrandie, true);
	}

	/// <summary> Le voleur est sorti : la carte prend tout l'écran et montre tout le musée et l'adversaire. </summary>
	private void SurJoueurLocalSorti(int valeurButin)
	{
		Cadre.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		CameraCarte.Position = new Vector3(CentreMusee.X, HauteurCamera, CentreMusee.Z);
		CameraCarte.RotationDegrees = new Vector3(AngleVersLeSol, 0.0f, 0.0f);
		CameraCarte.Size = TailleCarteAgrandie;
		CameraCarte.SetCullMaskValue(CouchesVisuelles.CoucheCarteAgrandie, true);
	}

	private void MasquerPlafond()
	{
		foreach (Node3D element in Batiment)
		{
			foreach (Node noeud in element.FindChildren("*", "MeshInstance3D", true, false))
			{
				MeshInstance3D maillage = (MeshInstance3D)noeud;
				if ((maillage.GlobalTransform * maillage.GetAabb()).GetCenter().Y >= HauteurPlafond)
					CouchesVisuelles.MasquerVisuel(maillage);
			}
		}
	}
}
