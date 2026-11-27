using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Délais de grâce d'une source d'immobilisation (une caméra, un garde) : après avoir immobilisé un
/// voleur, la source l'ignore un moment, pour qu'il ne reste pas bloqué indéfiniment (GDD p. 9).
/// Utilisé par l'hôte seulement, qui valide les immobilisations.
/// </summary>
public sealed class DelaisGrace
{
	/// <summary> Moment (en secondes) avant lequel chaque voleur est ignoré. </summary>
	private readonly Dictionary<Joueur, double> _fins = new();

	private static double Maintenant => Time.GetTicksMsec() / 1000.0;

	public bool EstProtege(Joueur voleur)
	{
		RetirerVoleursDisparus();
		return _fins.TryGetValue(voleur, out double fin) && Maintenant < fin;
	}

	public void Proteger(Joueur voleur, double duree) => _fins[voleur] = Maintenant + duree;

	/// <summary> Un voleur déconnecté ne doit pas rester dans la liste pour toute la partie. </summary>
	private void RetirerVoleursDisparus()
	{
		foreach (Joueur voleur in _fins.Keys.Where(voleur => !GodotObject.IsInstanceValid(voleur)).ToList())
			_fins.Remove(voleur);
	}
}
