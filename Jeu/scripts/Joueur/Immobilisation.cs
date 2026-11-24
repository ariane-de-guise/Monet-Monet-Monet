using Godot;

/// <summary>
/// Immobilise le joueur pendant une durée donnée. Réutilisé par la poussée (3 s),
/// les caméras de surveillance (5 s) et les gardes (5 s), qui fournissent chacun leur durée.
/// Un joueur déjà immobilisé ne peut pas l'être de nouveau avant d'avoir récupéré (GDD p. 11).
/// </summary>
public partial class Immobilisation : Node
{
	[Signal] public delegate void DebuteeEventHandler(double duree);
	[Signal] public delegate void TermineeEventHandler();

	[Export] public Timer Minuterie { get; set; } = null!;

	public bool EstActive => !Minuterie.IsStopped();

	/// <summary> Secondes restantes avant la fin de l'immobilisation, pour l'indicateur du HUD. </summary>
	public double TempsRestant => EstActive ? Minuterie.TimeLeft : 0.0;

	public override void _Ready()
	{
		Minuterie.OneShot = true;
		Minuterie.Timeout += () => EmitSignal(SignalName.Terminee);
	}

	/// <summary>
	/// Hôte seulement : immobilise le joueur chez les deux joueurs. C'est ainsi que l'hôte applique
	/// une poussée, une détection par caméra ou une capture par un garde qu'il a validée.
	/// </summary>
	/// <returns> Faux si le joueur était déjà immobilisé ou si l'appel ne vient pas de l'hôte. </returns>
	public bool ImmobiliserPourTous(double duree)
	{
		if (!Multiplayer.IsServer() || EstActive || duree <= 0.0) return false;

		Rpc(MethodName.RecevoirImmobilisation, duree);
		return true;
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void RecevoirImmobilisation(double duree)
	{
		// Seul l'hôte peut immobiliser un joueur.
		if (Multiplayer.GetRemoteSenderId() != GestionnaireReseau.IdentifiantHote) return;

		Immobiliser(duree);
	}

	/// <returns> Faux si le joueur était déjà immobilisé ou si la durée n'est pas positive. </returns>
	public bool Immobiliser(double duree)
	{
		if (EstActive || duree <= 0.0) return false;

		Minuterie.Start(duree);
		EmitSignal(SignalName.Debutee, duree);
		return true;
	}
}
