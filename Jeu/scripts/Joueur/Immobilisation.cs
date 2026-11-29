using Godot;

/// <summary>
/// Immobilise le joueur : poussée (3 s), caméra ou garde (5 s). Un joueur déjà immobilisé ne peut pas
/// l'être de nouveau avant d'avoir récupéré (GDD p. 11).
/// </summary>
public partial class Immobilisation : Node
{
	[Signal] public delegate void DebuteeEventHandler(double duree, CauseImmobilisation cause);
	[Signal] public delegate void TermineeEventHandler();

	[Export] public Joueur Joueur { get; set; } = null!;
	[Export] public Timer Minuterie { get; set; } = null!;

	[ExportGroup("Sons")]
	[Export] public SignalSonore? SonCamera { get; set; }
	[Export] public SignalSonore? SonCoup { get; set; }

	public bool EstActive => !Minuterie.IsStopped();

	public double TempsRestant => Minuterie.TimeLeft;

	/// <summary>
	/// Le serveur a l'autorité de ce nœud, même si le voleur appartient à son joueur : seul le serveur peut
	/// diffuser ses décisions (RPC en mode Authority). Appelé après le _EnterTree du joueur, qui donne
	/// l'autorité de tous ses enfants à son peer.
	/// </summary>
	public override void _EnterTree() => SetMultiplayerAuthority((int)GestionnaireReseau.IdentifiantHote);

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

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void RecevoirImmobilisation(double duree, int cause) => Immobiliser(duree, (CauseImmobilisation)cause);

	/// <summary> Chez chaque peer : un joueur déjà immobilisé ne l'est pas de nouveau. </summary>
	private void Immobiliser(double duree, CauseImmobilisation cause)
	{
		if (EstActive) return;

		Minuterie.Start(duree);
		EmitSignal(SignalName.Debutee, duree, Variant.From(cause));
		JouerSon(cause);
	}

	/// <summary> Seul le joueur de cet écran entend sa propre immobilisation (son non positionnel). </summary>
	private void JouerSon(CauseImmobilisation cause)
	{
		if (!Joueur.IsMultiplayerAuthority())
			return;

		if (cause == CauseImmobilisation.Camera)
			GestionnaireAudio.Instance.JouerEffet(SonCamera);
		else if (cause == CauseImmobilisation.Poussee)
			GestionnaireAudio.Instance.JouerEffet(SonCoup);
	}
}
