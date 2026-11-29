using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

/// <summary>
/// Meilleur score de chaque niveau de difficulté, sauvegardé sur l'ordinateur du joueur
/// (GDD p. 10, Sauvegarde). Quand le voleur local sort du musée, la valeur de son butin remplace
/// le record du niveau joué si elle le dépasse (GDD p. 6, Dénouement).
/// <para>
/// Comme le SaveManager du cours 4 : ce nœud garde l'état et décide quand sauvegarder ;
/// <see cref="ServiceClassement"/> s'occupe du disque.
/// </para>
/// </summary>
public partial class Classement : Node
{
	[Signal] public delegate void MeilleurScoreChangeEventHandler(NiveauDifficulte niveau, int score);

	[Export] public Partie Partie { get; set; } = null!;

	/// <summary> Erreur rencontrée à la lecture du fichier, ou <c>null</c> si les scores sont fiables. </summary>
	public string? ErreurChargement { get; private set; }

	private readonly Dictionary<NiveauDifficulte, int> _meilleursScores = new();

	public override void _EnterTree() => Charger();

	public override void _Ready() => Partie.JoueurLocalSorti += SurJoueurLocalSorti;

	public override void _ExitTree() => Partie.JoueurLocalSorti -= SurJoueurLocalSorti;

	public int MeilleurScore(NiveauDifficulte niveau) => _meilleursScores.GetValueOrDefault(niveau, 0);

	/// <summary> Enregistre le score s'il dépasse le record du niveau ; retourne vrai si c'est un nouveau record. </summary>
	public bool Enregistrer(NiveauDifficulte niveau, int score)
	{
		// Relit le fichier pour ne pas effacer les records écrits par une autre instance du jeu.
		Charger();
		if (ErreurChargement != null || score <= MeilleurScore(niveau))
			return false;

		_meilleursScores[niveau] = score;
		Error resultat = ServiceClassement.Sauvegarder(VersDonnees());
		if (resultat != Error.Ok)
		{
			GD.PushError($"Impossible d'enregistrer le classement : {resultat}.");
			return false;
		}

		EmitSignal(SignalName.MeilleurScoreChange, Variant.From(niveau), score);
		return true;
	}

	private void SurJoueurLocalSorti(int valeurButin)
	{
		if (Partie.Parametres != null)
			Enregistrer(Partie.Parametres.Niveau, valeurButin);
	}

	private void Charger()
	{
		_meilleursScores.Clear();
		ErreurChargement = null;

		DonneesClassement? donnees;
		try
		{
			donnees = ServiceClassement.Charger();
		}
		catch (JsonException erreur)
		{
			ErreurChargement = erreur.Message;
			GD.PushError($"Impossible de charger le classement : {erreur.Message}");
			return;
		}

		if (donnees == null)
			return;

		foreach (NiveauDifficulte niveau in Enum.GetValues<NiveauDifficulte>())
		{
			if (donnees.MeilleursScores.TryGetValue(niveau.ToString(), out int score))
				_meilleursScores[niveau] = score;
		}
	}

	private DonneesClassement VersDonnees()
	{
		DonneesClassement donnees = new();
		foreach (KeyValuePair<NiveauDifficulte, int> score in _meilleursScores)
			donnees.MeilleursScores[score.Key.ToString()] = score.Value;
		return donnees;
	}
}
