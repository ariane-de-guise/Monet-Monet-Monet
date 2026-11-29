using Godot;

/// <summary>
/// Description d'un son (cours 6, AudioCue) : flux, volume et variation de ton. Une ressource par son,
/// dans <c>audio/signaux/</c> ; les systèmes la passent à <see cref="GestionnaireAudio"/>, qui ne
/// connaît donc aucun fichier sonore.
/// </summary>
[GlobalClass]
public partial class SignalSonore : Resource
{
	[Export] public AudioStream? Flux { get; set; }

	/// <summary> Volumes mesurés en LUFS puis compensés ici : effets −18 LUFS, musique −21 LUFS. </summary>
	[Export] public float VolumeDb { get; set; }

	/// <summary> Écart de ton au hasard, de part et d'autre de 1 (0 : toujours le même ton). </summary>
	[Export] public float VariationTon { get; set; }
}
