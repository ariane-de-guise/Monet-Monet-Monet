using Godot;

/// <summary>
/// Pilote l'AnimationTree du voleur (GDD p. 12 ; cours 10, Travel) : la machine à états « Etats »
/// passe par les fondus entre repos, marche, course, saut et étourdi, et le OneShot « CoupDePoing »
/// joue le coup par-dessus le haut du corps.
/// <para>
/// <see cref="EtatAffiche"/> est répliqué par le MultiplayerSynchronizer du joueur : seule l'instance
/// qui a l'autorité réseau le modifie, les copies distantes ne font que le recevoir et affichent ainsi
/// la même animation. Le coup de poing, lui, est déclenché chez tous les peers par le RPC qui confirme
/// la poussée (<see cref="Interaction"/>).
/// </para>
/// </summary>
public partial class AnimationsVoleur : AnimationTree
{
	[Signal] public delegate void EtatAfficheChangeEventHandler(EtatJoueur etat);

	/// <summary> Nom de ce nœud dans les scènes de Clovis et d'Agnès. </summary>
	public const string NomNoeud = "ArbreAnimation";

	private AnimationNodeStateMachinePlayback _playback = null!;
	private EtatJoueur _etatAffiche = EtatJoueur.Repos;

	/// <summary> État dont l'animation est affichée. Propriété répliquée en réseau. </summary>
	[Export]
	public EtatJoueur EtatAffiche
	{
		get => _etatAffiche;
		set
		{
			if (_etatAffiche == value) return;
			_etatAffiche = value;
			EmitSignal(SignalName.EtatAfficheChange, Variant.From(value));
			if (IsNodeReady()) AfficherEtat();
		}
	}

	public override void _Ready()
	{
		_playback = (AnimationNodeStateMachinePlayback)Get("parameters/Etats/playback");
		AfficherEtat();
	}

	/// <summary> Reçoit le signal <c>EtatChange</c> du joueur. </summary>
	public void SurEtatChange(EtatJoueur nouvelEtat)
	{
		if (IsMultiplayerAuthority())
			EtatAffiche = nouvelEtat;
	}

	public void DonnerCoupDePoing() =>
		Set("parameters/CoupDePoing/request", (int)AnimationNodeOneShot.OneShotRequest.Fire);

	/// <summary> Les noms de <see cref="EtatJoueur"/> sont ceux des états de l'arbre. </summary>
	private void AfficherEtat() => _playback.Travel(_etatAffiche.ToString());
}
