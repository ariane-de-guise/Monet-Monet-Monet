using System.Collections.Generic;
using Godot;

/// <summary>
/// Point d'extraction aux portes d'entrée du musée (GDD p. 5), qui sert aussi de point de départ :
/// les points d'apparition doivent donc se trouver dans la zone. Un voleur doit d'abord quitter la
/// zone avant que son retour compte comme une sortie. Seul l'hôte signale les sorties, qu'il valide.
/// </summary>
public partial class Sortie : Area3D
{
	[Signal] public delegate void SortieAtteinteEventHandler(Joueur joueur);

	/// <summary> Voleurs qui ont quitté la zone depuis le départ de la partie. </summary>
	private readonly HashSet<Joueur> _joueursPartis = new();
	private bool _active;

	public override void _Ready()
	{
		BodyEntered += SurCorpsEntre;
		BodyExited += SurCorpsSorti;
	}

	public override void _ExitTree()
	{
		BodyEntered -= SurCorpsEntre;
		BodyExited -= SurCorpsSorti;
	}

	/// <summary> Appelée au départ de la partie. </summary>
	public void Activer()
	{
		_active = true;
		_joueursPartis.Clear();
	}

	public void Desactiver() => _active = false;

	private void SurCorpsSorti(Node3D corps)
	{
		if (_active && corps is Joueur joueur)
			_joueursPartis.Add(joueur);
	}

	private void SurCorpsEntre(Node3D corps)
	{
		if (!_active || !Multiplayer.IsServer() || corps is not Joueur joueur) return;

		if (joueur.EstEnJeu && _joueursPartis.Contains(joueur))
			EmitSignal(SignalName.SortieAtteinte, joueur);
	}
}
