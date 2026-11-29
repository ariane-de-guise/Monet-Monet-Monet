using Godot;

/// <summary>
/// Gestionnaire audio (cours 6, AudioManager), enregistré en Autoload de scène
/// (<c>scenes/Audio/gestionnaire_audio.tscn</c>). Les composants de présentation (<see cref="SonsVoleur"/>,
/// <see cref="SonsGarde"/>, <see cref="SonsPartie"/>, les cinématiques) l'appellent avec la ressource du son
/// (<see cref="SignalSonore"/>) : il lance la musique et joue les effets, sans choisir lesquels.
/// Les pas et la corde restent des lecteurs enfants de leur objet : ils le suivent dans le monde.
/// </summary>
public partial class GestionnaireAudio : Node
{
	private const int TailleReserve = 8;
	private const int TailleReserveGlobale = 4;

	/// <summary> Un son positionnel est entendu par l'adversaire jusqu'à cette distance (m). </summary>
	private const float DistanceMaximale = 20.0f;

	/// <summary> Bus de default_bus_layout.tres : ils ne sont réglés qu'ici, pour tous les lecteurs du gestionnaire. </summary>
	private static readonly StringName BusMusique = "Musique";
	private static readonly StringName BusEffets = "Effets";

	[ExportGroup("Composants")]
	[Export] public AudioStreamPlayer Musique { get; set; } = null!;

	/// <summary> Alarme des dernières secondes de la minuterie : elle joue en boucle, comme une musique. </summary>
	[Export] public AudioStreamPlayer Alarme { get; set; } = null!;

	public static GestionnaireAudio Instance { get; private set; } = null!;

	private ReserveLecteurs _effets = null!;
	private ReserveLecteurs _effetsGlobaux = null!;

	public override void _Ready()
	{
		Instance = this;
		Musique.Bus = BusMusique;
		Alarme.Bus = BusEffets;
		_effets = new ReserveLecteurs(this, BusEffets, TailleReserve, true, DistanceMaximale);
		_effetsGlobaux = new ReserveLecteurs(this, BusEffets, TailleReserveGlobale, false, DistanceMaximale);
	}

	public void JouerMusique(SignalSonore? signal)
	{
		if (signal == null || signal.Flux == null)
			return;

		Musique.Stream = signal.Flux;
		Musique.VolumeDb = signal.VolumeDb;
		Musique.Play();
	}

	public void ArreterMusique() => Musique.Stop();

	/// <summary> Son positionnel, entendu selon la distance entre la position donnée et la caméra. </summary>
	public void JouerEffet(SignalSonore? signal, Vector3 position) => _effets.Jouer(signal, position);

	/// <summary> Son non positionnel (alerte, son du joueur local), entendu pareil partout. </summary>
	public void JouerEffet(SignalSonore? signal) => _effetsGlobaux.Jouer(signal, Vector3.Zero);

	/// <summary>
	/// Arrête tous les effets des deux réserves (retour au menu, début de la cinématique de fin). Les lecteurs
	/// appartiennent à l'autoload : sans cet appel, un son long (alerte d'un garde) continuerait dans le menu.
	/// </summary>
	public void ArreterEffets()
	{
		_effets.Arreter();
		_effetsGlobaux.Arreter();
	}

	/// <summary> Ne redémarre pas l'alarme qui joue déjà. </summary>
	public void JouerAlarme(SignalSonore? signal)
	{
		if (signal == null || signal.Flux == null || Alarme.Playing)
			return;

		Alarme.Stream = signal.Flux;
		Alarme.VolumeDb = signal.VolumeDb;
		Alarme.Play();
	}

	public void ArreterAlarme() => Alarme.Stop();
}
