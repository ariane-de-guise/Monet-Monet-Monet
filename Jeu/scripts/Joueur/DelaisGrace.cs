using System.Collections.Generic;
using Godot;

/// <summary>
/// Délais de grâce d'une source d'immobilisation (une caméra, un garde) : après avoir immobilisé un
/// voleur, la source l'ignore un moment, pour qu'il ne reste pas bloqué indéfiniment (GDD p. 9).
/// Utilisé par l'hôte seulement, qui valide les immobilisations.
/// </summary>
public class DelaisGrace
{
	/// <summary> Temps écoulé depuis le lancement du jeu (s). </summary>
	private static double Maintenant => Time.GetTicksMsec() / 1000.0;

	/// <summary> Moment (en secondes) avant lequel chaque voleur est ignoré. </summary>
	private readonly Dictionary<Joueur, double> _fins = new();

	public bool EstProtege(Joueur voleur) => _fins.TryGetValue(voleur, out double fin) && Maintenant < fin;

	public void Proteger(Joueur voleur, double duree) => _fins[voleur] = Maintenant + duree;
}
