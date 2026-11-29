using Godot;

/// <summary>
/// Même réserve que <see cref="ReserveLecteurs"/>, avec des lecteurs non positionnels
/// (AudioStreamPlayer) : alertes et sons du joueur local, entendus de la même façon partout (cours 6).
/// </summary>
public sealed class ReserveLecteursGlobaux
{
	private readonly AudioStreamPlayer[] _lecteurs;
	private int _suivant;

	public ReserveLecteursGlobaux(Node proprietaire, StringName bus, int taille)
	{
		_lecteurs = new AudioStreamPlayer[taille];
		for (int i = 0; i < taille; i++)
		{
			_lecteurs[i] = new AudioStreamPlayer { Bus = bus };
			proprietaire.AddChild(_lecteurs[i]);
		}
	}

	/// <summary> Un son déjà en cours n'est pas superposé à lui-même : deux gardes donnent une seule alerte. </summary>
	public void Jouer(SignalSonore? signal)
	{
		if (signal?.Flux is null || EstEnCours(signal.Flux))
			return;

		AudioStreamPlayer lecteur = Acquerir();
		lecteur.Stop();
		lecteur.Stream = signal.Flux;
		lecteur.VolumeDb = signal.VolumeDb;
		lecteur.PitchScale = 1f + (float)GD.RandRange(-signal.VariationTon, signal.VariationTon);
		lecteur.Play();
	}

	private bool EstEnCours(AudioStream flux)
	{
		foreach (AudioStreamPlayer lecteur in _lecteurs)
		{
			if (lecteur.Playing && lecteur.Stream == flux)
				return true;
		}

		return false;
	}

	private AudioStreamPlayer Acquerir()
	{
		foreach (AudioStreamPlayer lecteur in _lecteurs)
		{
			if (!lecteur.Playing)
				return lecteur;
		}

		_suivant = (_suivant + 1) % _lecteurs.Length;
		return _lecteurs[_suivant];
	}
}
