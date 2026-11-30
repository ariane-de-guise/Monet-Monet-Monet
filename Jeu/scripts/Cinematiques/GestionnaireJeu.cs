using Godot;

/// <summary>
/// Autoload, seul propriétaire de l'<see cref="EtatJeu"/> local. Les entrées du joueur et l'interface
/// le consultent ou écoutent <see cref="SignalName.EtatChange"/> ; chaque cinématique le passe en
/// <see cref="EtatJeu.Cinematique"/> pendant qu'elle joue, puis le rend (<see cref="CinematiqueCorde"/>,
/// <see cref="CinematiqueVictoire"/>, <see cref="CinematiqueEchec"/>), et <see cref="ControleurCinematiques"/>
/// le remet en <see cref="EtatJeu.Jeu"/> au retour au menu.
/// </summary>
public partial class GestionnaireJeu : Node
{
	[Signal] public delegate void EtatChangeEventHandler(EtatJeu etat);

	public static GestionnaireJeu Instance { get; private set; } = null!;

	public EtatJeu Etat { get; private set; } = EtatJeu.Jeu;

	public bool PermetControle => Etat == EtatJeu.Jeu;

	public override void _Ready() => Instance = this;

	public void Changer(EtatJeu etat)
	{
		if (etat == Etat)
			return;

		Etat = etat;
		EmitSignal(SignalName.EtatChange, Variant.From(etat));
	}
}
