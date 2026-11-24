using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

/// <summary>
/// Cinématique du voleur sorti du musée (GDD p. 6) : il danse sur une étoile, à côté d'un tableau
/// qui détaille chaque œuvre volée, sa valeur et le total (annexe 1). La scène est une petite
/// estrade, à l'écart du musée, filmée par sa propre caméra.
/// <para>
/// La chronologie joue l'entrée (caméra, étoile, tableau), puis la danse en boucle. Faute d'une
/// animation de danse dans Blender, la danse enchaîne les animations existantes du voleur
/// (course sur place, saut, coups de poing) pendant que l'estrade se balance.
/// </para>
/// </summary>
public partial class CinematiqueVictoire : Node3D
{
	private static readonly StringName AnimationEntree = "entree";
	private static readonly StringName AnimationDanse = "danse";

	[ExportGroup("Composants")]
	[Export] public AnimationPlayer Chronologie { get; set; } = null!;
	[Export] public Node3D Danseur { get; set; } = null!;
	[Export] public Camera3D Camera { get; set; } = null!;
	[Export] public CanvasLayer Interface { get; set; } = null!;
	[Export] public TableauButin Tableau { get; set; } = null!;

	private AnimationsVoleur? _animationsDanseur;

	public override void _Ready()
	{
		Hide();
		Interface.Hide();
	}

	/// <summary> Se termine après l'entrée ; la danse continue ensuite jusqu'au retour au menu. </summary>
	/// <param name="doublure"> Copie du voleur local (<see cref="Joueur.CreerDoublure"/>). </param>
	/// <param name="oeuvres"> Œuvres volées, détaillées dans le tableau. </param>
	/// <param name="total"> Valeur du butin validée par l'hôte. </param>
	public async Task Jouer(Node3D doublure, IEnumerable<IOeuvreVolable> oeuvres, int total)
	{
		Danseur.AddChild(doublure);
		_animationsDanseur = doublure.GetNode<AnimationsVoleur>(AnimationsVoleur.NomNoeud);
		Tableau.Remplir(oeuvres, total);

		Show();
		Interface.Show();
		Camera.MakeCurrent();
		Chronologie.Play(AnimationEntree);
		Chronologie.Advance(0.0);
		await ToSignal(Chronologie, AnimationMixer.SignalName.AnimationFinished);
		Chronologie.Play(AnimationDanse);
	}

	/// <summary> Appelée par la chronologie : un pas de danse, joué avec une animation du voleur. </summary>
	public void JouerPose(EtatJoueur pose) => _animationsDanseur?.SurEtatChange(pose);

	/// <summary> Appelée par la chronologie : un coup de poing en l'air. </summary>
	public void Frapper() => _animationsDanseur?.DonnerCoupDePoing();
}
