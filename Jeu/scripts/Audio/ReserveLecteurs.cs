using Godot;

/// <summary>
/// Réserve de lecteurs (cours 6, AudioPlayerPool ; patron Object Pool) : un nombre fixe de lecteurs, créés une
/// seule fois et réutilisés pour chaque effet. Le son survit à l'objet qui l'a demandé, le nombre de sons
/// simultanés a un plafond et un son déjà en cours n'est pas superposé à lui-même (deux gardes qui repèrent un
/// voleur en même temps donnent une seule alerte).
/// <para>
/// <see cref="GestionnaireAudio"/> en a deux : des lecteurs 3D (AudioStreamPlayer3D) pour les sons positionnels,
/// entendus selon la distance, et des lecteurs simples (AudioStreamPlayer) pour les sons entendus pareil partout.
/// Un lecteur 3D plafonne le volume à son <c>max_db</c> (6 dB au plus) : l'alerte du garde (18 dB) serait trop
/// faible. Les deux types ont les mêmes propriétés (<c>stream</c>, <c>volume_db</c>, <c>playing</c>) et méthodes
/// (<c>play</c>, <c>stop</c>) : la réserve les règle par leur nom avec Set, Get et Call, comme les paramètres d'un
/// AnimationTree, sans avoir à savoir lequel des deux elle contient.
/// </para>
/// </summary>
public sealed class ReserveLecteurs
{
	private readonly Node[] _lecteurs;
	private int _suivant;

	/// <param name="positionnels"> Vrai : lecteurs 3D ; faux : lecteurs simples. </param>
	/// <param name="distanceMaximale"> Lecteurs 3D : au-delà de cette distance (m), le son n'est plus entendu. </param>
	public ReserveLecteurs(Node proprietaire, StringName bus, int taille, bool positionnels, float distanceMaximale)
	{
		_lecteurs = new Node[taille];
		for (int i = 0; i < taille; i++)
		{
			if (positionnels)
				_lecteurs[i] = new AudioStreamPlayer3D { Bus = bus, MaxDistance = distanceMaximale };
			else
				_lecteurs[i] = new AudioStreamPlayer { Bus = bus };
			proprietaire.AddChild(_lecteurs[i]);
		}
	}

	/// <param name="position"> Position du son ; les lecteurs simples l'ignorent. </param>
	public void Jouer(SignalSonore? signal, Vector3 position)
	{
		if (signal == null || signal.Flux == null || EstEnCours(signal.Flux))
			return;

		Node lecteur = Acquerir();
		lecteur.Call(AudioStreamPlayer.MethodName.Stop);
		if (lecteur is Node3D lecteur3D)
			lecteur3D.GlobalPosition = position;
		lecteur.Set(AudioStreamPlayer.PropertyName.Stream, signal.Flux);
		lecteur.Set(AudioStreamPlayer.PropertyName.VolumeDb, signal.VolumeDb);
		lecteur.Call(AudioStreamPlayer.MethodName.Play);
	}

	public void Arreter()
	{
		foreach (Node lecteur in _lecteurs)
			lecteur.Call(AudioStreamPlayer.MethodName.Stop);
	}

	private static bool JoueEncore(Node lecteur) => lecteur.Get(AudioStreamPlayer.PropertyName.Playing).AsBool();

	private bool EstEnCours(AudioStream flux)
	{
		foreach (Node lecteur in _lecteurs)
		{
			if (JoueEncore(lecteur) && lecteur.Get(AudioStreamPlayer.PropertyName.Stream).AsGodotObject() == flux)
				return true;
		}

		return false;
	}

	/// <summary> Le premier lecteur libre ; si tous sont occupés, on les recycle à tour de rôle. </summary>
	private Node Acquerir()
	{
		foreach (Node lecteur in _lecteurs)
		{
			if (!JoueEncore(lecteur))
				return lecteur;
		}

		_suivant = (_suivant + 1) % _lecteurs.Length;
		return _lecteurs[_suivant];
	}
}
