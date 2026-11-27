using System.Collections.Generic;
using Godot;

/// <summary>
/// Ce que la superposition de la mini-carte dessine à une image donnée. Valeur immuable fournie par
/// <see cref="MiniCarte"/> : la superposition ne cherche rien dans la scène, elle ne fait que dessiner.
/// </summary>
/// <param name="Vue">Cadrage de la carte.</param>
/// <param name="Agrandissement">De 0 (petite carte) à 1 (carte plein écran).</param>
/// <param name="Voleur">Flèche du voleur local ; absent quand il est sorti du musée.</param>
/// <param name="Adversaire">Flèche de l'adversaire ; présent seulement sur la carte agrandie.</param>
public readonly record struct ContenuMiniCarte(
	VueMiniCarte Vue,
	float Agrandissement,
	Joueur? Voleur,
	Joueur? Adversaire,
	Sortie Sortie,
	IReadOnlyList<CameraSurveillance> Cameras,
	IReadOnlyList<Garde> Gardes,
	IReadOnlyList<Node3D> Oeuvres);
