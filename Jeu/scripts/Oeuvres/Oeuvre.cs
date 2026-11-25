using Godot;

/// <summary>
/// Œuvre à voler (GDD, Liste des œuvres p. 13), comme la clé à collectionner du cours 4 : un Area3D
/// que le joueur traverse, avec ses données en propriétés exportées. Le modèle 3D est un enfant.
/// <list type="bullet">
/// <item><see cref="Interaction"/> la détecte par la couche « oeuvres », et l'hôte valide le vol.</item>
/// <item>Volée, elle est cachée plutôt que libérée : retirée de l'inventaire, elle revient à sa place.</item>
/// <item>Sa valeur est tirée au hasard à chaque partie, avec la graine de la partie : les deux joueurs
/// obtiennent donc la même valeur, comme les caméras aléatoires. Le poids ne change pas.</item>
/// </list>
/// Elle appartient au groupe « oeuvres » (mini-carte : les œuvres pas encore volées).
/// </summary>
public partial class Oeuvre : Area3D, IOeuvreVolable
{
	/// <summary> Les valeurs tirées sont arrondies au millier. </summary>
	private const int Arrondi = 1000;

	[Export] public string Nom { get; set; } = "";
	[Export(PropertyHint.Range, "0,1000000000,1000,suffix:$")] public int ValeurMin { get; set; } = 1000;
	[Export(PropertyHint.Range, "0,1000000000,1000,suffix:$")] public int ValeurMax { get; set; } = 1000;
	[Export(PropertyHint.Range, "1,50,1,suffix:lbs")] public int Poids { get; set; } = 1;

	public int Valeur { get; private set; }

	private readonly RandomNumberGenerator _generateurAleatoire = new();
	private Partie _partie = null!;

	/// <summary> Une œuvre visible est encore dans le musée. </summary>
	public bool EstDisponible => Visible;

	public override void _Ready()
	{
		Valeur = ValeurMin;
		_partie = GetNode<Partie>("%Partie");
		_partie.PartieDemarree += SurPartieDemarree;
	}

	public override void _ExitTree() => _partie.PartieDemarree -= SurPartieDemarree;

	public void Retirer() => Hide();

	public void Replacer() => Show();

	private void SurPartieDemarree(ParametresDifficulte parametres)
	{
		_generateurAleatoire.Seed = _partie.GraineAleatoire + (ulong)GetIndex();
		Valeur = _generateurAleatoire.RandiRange(ValeurMin / Arrondi, ValeurMax / Arrondi) * Arrondi;
	}
}
