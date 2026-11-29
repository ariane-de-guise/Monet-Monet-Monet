using Godot;

/// <summary>
/// Gestionnaire audio (cours 6, AudioManager), enregistré en Autoload de scène
/// (<c>scenes/Audio/GestionnaireAudio.tscn</c>). Les systèmes l'appellent avec la ressource du son
/// (<see cref="SignalSonore"/>) : il lance la musique et joue les effets, sans choisir lesquels.
/// Les pas et la corde restent des lecteurs enfants de leur objet : ils le suivent dans le monde.
/// </summary>
public partial class GestionnaireAudio : Node
{
	private const int TailleReserve = 8;
	private const int TailleReserveGlobale = 4;

	/// <summary> Un son positionnel est entendu par l'adversaire jusqu'à cette distance (m). </summary>
	private const float DistanceMaximale = 20.0f;

	private static readonly StringName BusMusique = "Musique";
	private static readonly StringName BusEffets = "Effets";

	public static GestionnaireAudio Instance { get; private set; } = null!;

	[Export] private AudioStreamPlayer _musique = null!;

	/// <summary> Alarme des dernières secondes de la minuterie : elle joue en boucle, comme une musique. </summary>
	[Export] private AudioStreamPlayer _alarme = null!;

	private ReserveLecteurs _effets = null!;
	private ReserveLecteursGlobaux _effetsGlobaux = null!;

	public override void _Ready()
	{
		Instance = this;
		_musique.Bus = BusMusique;
		_alarme.Bus = BusEffets;
		_effets = new ReserveLecteurs(this, BusEffets, TailleReserve, DistanceMaximale);
		_effetsGlobaux = new ReserveLecteursGlobaux(this, BusEffets, TailleReserveGlobale);
	}

	public void JouerMusique(SignalSonore? signal)
	{
		if (signal?.Flux is null)
			return;

		_musique.Stream = signal.Flux;
		_musique.VolumeDb = signal.VolumeDb;
		_musique.Play();
	}

	public void ArreterMusique() => _musique.Stop();

	/// <summary> Son positionnel, entendu selon la distance entre la position donnée et la caméra. </summary>
	public void JouerEffet(SignalSonore? signal, Vector3 position) => _effets.Jouer(signal, position);

	/// <summary> Son non positionnel (alerte, son du joueur local), entendu pareil partout. </summary>
	public void JouerEffet(SignalSonore? signal) => _effetsGlobaux.Jouer(signal);

	/// <summary> Ne redémarre pas l'alarme qui joue déjà. </summary>
	public void JouerAlarme(SignalSonore? signal)
	{
		if (signal?.Flux is null || _alarme.Playing)
			return;

		_alarme.Stream = signal.Flux;
		_alarme.VolumeDb = signal.VolumeDb;
		_alarme.Play();
	}

	public void ArreterAlarme() => _alarme.Stop();
}
