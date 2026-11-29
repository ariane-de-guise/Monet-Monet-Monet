using Godot;

/// <summary>
/// Immobilise le joueur : poussée (3 s), caméra ou garde (5 s). Un joueur déjà immobilisé ne peut pas
/// l'être de nouveau avant d'avoir récupéré (GDD p. 11). L'hôte a l'autorité de ce nœud
/// (<see cref="Joueur._EnterTree"/>) : lui seul diffuse les immobilisations qu'il a validées.
/// Les sons de l'immobilisation sont joués par <see cref="SonsVoleur"/>.
/// </summary>
public partial class Immobilisation : Node
{
	[Signal] public delegate void DebuteeEventHandler(double duree, CauseImmobilisation cause);
	[Signal] public delegate void TermineeEventHandler();

	[ExportGroup("Composants")]
	[Export] public Timer Minuterie { get; set; } = null!;

	public bool EstActive => !Minuterie.IsStopped();

	/// <summary> Temps restant avant la fin de l'immobilisation (s). </summary>
	public double TempsRestant => Minuterie.TimeLeft;

	public override void _Ready()
	{
		Minuterie.OneShot = true;
		Minuterie.Timeout += SurMinuterieEcoulee;
	}

	/// <summary> Hôte seulement : applique chez tous les peers une immobilisation qu'il a validée. </summary>
	/// <returns> Faux si le voleur est déjà immobilisé. </returns>
	public bool ImmobiliserPourTous(double duree, CauseImmobilisation cause)
	{
		if (!Multiplayer.IsServer() || EstActive || duree <= 0.0)
			return false;

		Rpc(MethodName.RecevoirImmobilisation, duree, (int)cause);
		return true;
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void RecevoirImmobilisation(double duree, int cause) => Immobiliser(duree, (CauseImmobilisation)cause);

	/// <summary> Chez chaque peer : un joueur déjà immobilisé ne l'est pas de nouveau. </summary>
	private void Immobiliser(double duree, CauseImmobilisation cause)
	{
		if (EstActive)
			return;

		Minuterie.Start(duree);
		EmitSignal(SignalName.Debutee, duree, Variant.From(cause));
	}

	private void SurMinuterieEcoulee() => EmitSignal(SignalName.Terminee);
}
