using Godot;

/// <summary>
/// Ce que l'inventaire doit savoir d'une œuvre volée : son nom, son poids et sa valeur
/// (GDD, Boucle de jeu : « on évalue chaque œuvre selon sa valeur et l'espace qu'elle occupe »).
/// <para>
/// Point de branchement avec les œuvres à voler (issue #27) : chaque œuvre du musée porte une
/// ressource <see cref="DonneesOeuvre"/> et la remet à <see cref="Inventaire.Ajouter"/> lorsqu'elle
/// est prise (issue #29). Les champs peuvent être enrichis (icône, catégorie…) sans toucher à l'inventaire.
/// </para>
/// </summary>
[GlobalClass]
public partial class DonneesOeuvre : Resource
{
	[Export] public string Nom { get; set; } = "";

	[Export(PropertyHint.Range, "0,50,0.1,suffix:lbs")] public float Poids { get; set; }

	[Export(PropertyHint.Range, "0,100000000,1,suffix:$")] public int Valeur { get; set; }
}
