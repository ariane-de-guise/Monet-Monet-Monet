using Godot;

/// <summary>
/// Réserve de lecteurs 3D (cours 6, AudioPlayerPool ; patron Object Pool) : un nombre fixe de lecteurs,
/// créés une seule fois et réutilisés pour chaque son positionnel. Le son survit à l'objet qui l'a
/// demandé et le nombre de sons simultanés a un plafond.
/// </summary>
public sealed class ReserveLecteurs
{
	private readonly AudioStreamPlayer3D[] _lecteurs;
	private int _suivant;

	/// <param name="distanceMaximale"> Au-delà de cette distance (m), le son n'est plus entendu. </param>
	public ReserveLecteurs(Node proprietaire, StringName bus, int taille, float distanceMaximale)
	{
		_lecteurs = new AudioStreamPlayer3D[taille];
		for (int i = 0; i < taille; i++)
		{
			_lecteurs[i] = new AudioStreamPlayer3D { Bus = bus, MaxDistance = distanceMaximale };
			proprietaire.AddChild(_lecteurs[i]);
		}
	}

	public void Jouer(SignalSonore? signal, Vector3 position)
	{
		if (signal?.Flux is null)
			return;

		AudioStreamPlayer3D lecteur = Acquerir();
		lecteur.Stop();
		lecteur.GlobalPosition = position;
		lecteur.Stream = signal.Flux;
		lecteur.VolumeDb = signal.VolumeDb;
		lecteur.PitchScale = 1f + (float)GD.RandRange(-signal.VariationTon, signal.VariationTon);
		lecteur.Play();
	}

	/// <summary> Le premier lecteur libre ; si tous sont occupés, on les recycle à tour de rôle. </summary>
	private AudioStreamPlayer3D Acquerir()
	{
		foreach (AudioStreamPlayer3D lecteur in _lecteurs)
		{
			if (!lecteur.Playing)
				return lecteur;
		}

		_suivant = (_suivant + 1) % _lecteurs.Length;
		return _lecteurs[_suivant];
	}
}
