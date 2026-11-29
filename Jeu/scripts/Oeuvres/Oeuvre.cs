using Godot;

/// <summary>
/// Œuvre à voler (GDD, Liste des œuvres p. 13), comme la clé à collectionner du cours 4 : un Area3D
/// avec ses données en propriétés exportées. Le modèle 3D est l'enfant « Modele ».
/// <list type="bullet">
/// <item><see cref="Interaction"/> la détecte par la couche « oeuvres », et l'hôte valide le vol (#29).</item>
/// <item>Un corps statique (couche « decor ») empêche de la traverser ; sa boîte est celle du modèle.</item>
/// <item>Quand le voleur local s'approche, une étiquette affiche son nom et son poids.</item>
/// <item>Volée, elle est cachée et ne bloque plus le passage : retirée de l'inventaire, elle revient à sa place.</item>
/// <item>Sa valeur est tirée au hasard à chaque partie, avec la graine de la partie : les deux joueurs
/// obtiennent donc la même valeur, comme les caméras aléatoires. Le poids ne change pas.</item>
/// </list>
/// Elle appartient au groupe « oeuvres » (mini-carte : les œuvres pas encore volées).
/// </summary>
public partial class Oeuvre : Area3D
{
	/// <summary> Les valeurs tirées sont arrondies au millier. </summary>
	private const int Arrondi = 1000;

	/// <summary> Espace entre le haut du modèle et l'étiquette. </summary>
	private const float MargeEtiquette = 0.3f;

	[Export] public string Nom { get; set; } = "";
	[Export] public int ValeurMin { get; set; } = 1000;
	[Export] public int ValeurMax { get; set; } = 1000;

	/// <summary> En livres (lbs). </summary>
	[Export] public int Poids { get; set; } = 1;

	[ExportGroup("Composants")]
	[Export] public CollisionShape3D FormeInteraction { get; set; } = null!;
	[Export] public CollisionShape3D FormeCorps { get; set; } = null!;
	[Export] public Label3D Etiquette { get; set; } = null!;
	[Export] public Area3D Proximite { get; set; } = null!;

	public int Valeur { get; private set; }

	private readonly RandomNumberGenerator _generateurAleatoire = new();
	private Partie _partie = null!;

	/// <summary> Une œuvre visible est encore dans le musée. </summary>
	public bool EstDisponible => Visible;

	public override void _Ready()
	{
		Valeur = ValeurMin;
		AjusterAuModele();
		Etiquette.Text = $"{Nom}\n{Poids} lbs";

		Proximite.BodyEntered += SurCorpsEntre;
		Proximite.BodyExited += SurCorpsSorti;
		_partie = GetNode<Partie>("%Partie");
		_partie.PartieDemarree += SurPartieDemarree;
	}

	public override void _ExitTree() => _partie.PartieDemarree -= SurPartieDemarree;

	/// <summary> Volée : l'œuvre quitte le musée. </summary>
	public void Retirer()
	{
		Hide();
		FormeCorps.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
	}

	/// <summary> Retirée de l'inventaire : l'œuvre revient à sa place dans le musée. </summary>
	public void Replacer()
	{
		Etiquette.Hide();
		Show();
		FormeCorps.SetDeferred(CollisionShape3D.PropertyName.Disabled, false);
	}

	/// <summary>
	/// Chaque œuvre a un modèle de taille différente : la boîte qui englobe tous ses maillages place la
	/// collision, la zone d'interaction et l'étiquette, sans régler chaque œuvre à la main.
	/// </summary>
	private void AjusterAuModele()
	{
		Aabb boite = new();
		bool premiere = true;
		foreach (Node noeud in GetNode("Modele").FindChildren("*", "MeshInstance3D"))
		{
			var maillage = (MeshInstance3D)noeud;
			// Boîte du maillage, ramenée dans le repère de l'œuvre.
			Aabb locale = GlobalTransform.AffineInverse() * maillage.GlobalTransform * maillage.GetAabb();
			boite = premiere ? locale : boite.Merge(locale);
			premiere = false;
		}

		((BoxShape3D)FormeCorps.Shape).Size = boite.Size;
		FormeCorps.Position = boite.GetCenter();
		FormeInteraction.Position = boite.GetCenter();
		Etiquette.Position = new Vector3(boite.GetCenter().X, boite.End.Y + MargeEtiquette, boite.GetCenter().Z);
	}

	private void SurCorpsEntre(Node3D corps)
	{
		if (corps is Joueur joueur && joueur.IsMultiplayerAuthority())
			Etiquette.Show();
	}

	private void SurCorpsSorti(Node3D corps)
	{
		if (corps is Joueur joueur && joueur.IsMultiplayerAuthority())
			Etiquette.Hide();
	}

	private void SurPartieDemarree(ParametresDifficulte parametres)
	{
		_generateurAleatoire.Seed = _partie.GraineAleatoire + (ulong)GetIndex();
		Valeur = _generateurAleatoire.RandiRange(ValeurMin / Arrondi, ValeurMax / Arrondi) * Arrondi;
	}
}
