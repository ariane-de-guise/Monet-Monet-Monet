using System.Threading.Tasks;
using Godot;

/// <summary>
/// Cinématique de la corde (GDD p. 12) : le voleur descend du plafond au début de la partie et y
/// remonte à sa sortie. Une doublure du voleur, accrochée à la corde, joue la scène pendant que le
/// vrai modèle est caché ; la chronologie (AnimationPlayer) déplace l'accroche et la corde.
/// Une instance par voleur, retirée à la fin.
/// </summary>
public partial class CinematiqueCorde : Node3D
{
	private static readonly StringName AnimationDescente = "descente";
	private static readonly StringName AnimationRemontee = "remontee";

	[ExportGroup("Composants")]
	[Export] public AnimationPlayer Chronologie { get; set; } = null!;
	[Export] public Node3D Accroche { get; set; } = null!;
	[Export] public Camera3D Camera { get; set; } = null!;

	private AnimationsVoleur? _animationsDoublure;

	/// <param name="doublure"> Copie du voleur (<see cref="Joueur.CreerDoublure"/>). </param>
	/// <param name="modele"> Modèle du vrai voleur, caché pendant la cinématique. </param>
	/// <param name="sens"> Descente au départ, remontée à la sortie. </param>
	/// <param name="cadrer"> Vrai pour le voleur local : la caméra de la cinématique remplace la sienne. </param>
	public async Task Jouer(Node3D doublure, Node3D modele, SensCorde sens, bool cadrer)
	{
		Accroche.AddChild(doublure);
		doublure.GlobalBasis = modele.GlobalBasis;
		_animationsDoublure = doublure.GetNode<AnimationsVoleur>(AnimationsVoleur.NomNoeud);
		modele.Hide();

		Camera3D? cameraPrecedente = cadrer ? GetViewport().GetCamera3D() : null;
		if (cadrer)
			Camera.MakeCurrent();

		Chronologie.Play(sens == SensCorde.Descente ? AnimationDescente : AnimationRemontee);
		Chronologie.Advance(0.0);
		await ToSignal(Chronologie, AnimationMixer.SignalName.AnimationFinished);

		if (IsInstanceValid(modele))
			modele.Show();
		if (cameraPrecedente != null && IsInstanceValid(cameraPrecedente))
			cameraPrecedente.MakeCurrent();
		QueueFree();
	}

	/// <summary> Appelée par la chronologie : la doublure prend la pose de cet état. </summary>
	public void JouerPose(EtatJoueur pose) => _animationsDoublure?.SurEtatChange(pose);
}
