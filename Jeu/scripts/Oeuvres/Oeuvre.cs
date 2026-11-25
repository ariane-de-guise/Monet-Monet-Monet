using Godot;

/// <summary>
/// Œuvre à voler (GDD, Liste des œuvres p. 13), comme la clé à collectionner du cours 4 : un Area3D
/// que le joueur traverse, avec ses données en propriétés exportées. Le modèle 3D est un enfant.
/// <list type="bullet">
/// <item><see cref="Interaction"/> la détecte par la couche « oeuvres », et l'hôte valide le vol.</item>
/// <item>Volée, elle est cachée plutôt que libérée : retirée de l'inventaire, elle revient à sa place.</item>
/// </list>
/// Elle appartient au groupe « oeuvres » (mini-carte : les œuvres pas encore volées).
/// </summary>
public partial class Oeuvre : Area3D, IOeuvreVolable
{
	[Export] public string Nom { get; set; } = "";
	[Export(PropertyHint.Range, "0,1000000000,1000,suffix:$")] public int Valeur { get; set; } = 1000;
	[Export(PropertyHint.Range, "1,50,1,suffix:lbs")] public int Poids { get; set; } = 1;

	/// <summary> Une œuvre visible est encore dans le musée. </summary>
	public bool EstDisponible => Visible;

	public void Retirer() => Hide();

	public void Replacer() => Show();
}
