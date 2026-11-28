using Godot;

/// <summary>
/// Immobilise le joueur : poussée (3 s), caméra ou garde (5 s). Un joueur déjà immobilisé ne peut pas
/// l'être de nouveau avant d'avoir récupéré (GDD p. 11).
/// </summary>
public partial class Immobilisation : Node
{
	[Signal] public delegate void DebuteeEventHandler(double duree, CauseImmobilisation cause);
	[Signal] public delegate void TermineeEventHandler();

	[Export] public Timer Minuterie { get; set; } = null!;

	public bool EstActive => !Minuterie.IsStopped();

	public double TempsRestant => Minuterie.TimeLeft;

	public override void _Ready()
	{
		Minuterie.OneShot = true;
		Minuterie.Timeout += () => EmitSignal(SignalName.Terminee);
	}

	/// <summary> Hôte seulement : applique chez tous les peers une immobilisation qu'il a validée. </summary>
	public bool ImmobiliserPourTous(double duree, CauseImmobilisation cause)
	{
		if (!Multiplayer.IsServer() || EstActive || duree <= 0.0) return false;

		Rpc(MethodName.RecevoirImmobilisation, duree, (int)cause);
		return true;
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void RecevoirImmobilisation(double duree, int cause)
	{
		// Seul l'hôte peut immobiliser un joueur.
		if (Multiplayer.GetRemoteSenderId() != GestionnaireReseau.IdentifiantHote) return;

		Immobiliser(duree, (CauseImmobilisation)cause);
	}

	/// <returns> Faux si le joueur était déjà immobilisé ou si la durée n'est pas positive. </returns>
	public bool Immobiliser(double duree, CauseImmobilisation cause)
	{
		if (EstActive || duree <= 0.0) return false;

		Minuterie.Start(duree);
		EmitSignal(SignalName.Debutee, duree, Variant.From(cause));
		return true;
	}
}
