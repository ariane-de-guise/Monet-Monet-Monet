using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Meilleur score de chaque niveau de difficulté, sauvegardé sur l'ordinateur du joueur
/// (GDD p. 10, Sauvegarde). Quand le voleur local sort du musée, la valeur de son butin remplace
/// le record du niveau joué si elle le dépasse (GDD p. 6, Dénouement).
/// </summary>
public partial class Classement : Node
{
	[Signal] public delegate void MeilleurScoreChangeEventHandler(NiveauDifficulte niveau, int score);

	private const string CheminFichier = "user://classement.cfg";
	private const string Section = "meilleurs_scores";
	private const int ScoreParDefaut = 0;

	[Export] public Partie Partie { get; set; } = null!;

	/// <summary> Erreur rencontrée à la lecture du fichier, ou <c>null</c> si les scores sont fiables. </summary>
	public string? ErreurChargement { get; private set; }

	private readonly Dictionary<NiveauDifficulte, int> _meilleursScores = new();

	public override void _EnterTree() => Charger();

	public override void _Ready() => Partie.JoueurLocalSorti += SurJoueurLocalSorti;

	public override void _ExitTree() => Partie.JoueurLocalSorti -= SurJoueurLocalSorti;

	public int MeilleurScore(NiveauDifficulte niveau) =>
		_meilleursScores.GetValueOrDefault(niveau, ScoreParDefaut);

	/// <summary> Enregistre le score s'il dépasse le record du niveau ; retourne vrai si c'est un nouveau record. </summary>
	public bool Enregistrer(NiveauDifficulte niveau, int score)
	{
		if (score <= MeilleurScore(niveau))
			return false;

		// Relit le fichier pour ne pas effacer les records écrits par une autre instance du jeu.
		ConfigFile fichier = new();
		Error chargement = fichier.Load(CheminFichier);
		if (chargement != Error.Ok && chargement != Error.FileNotFound)
		{
			GD.PushError($"Impossible de charger le classement : {chargement}.");
			return false;
		}

		int recordFichier = Math.Max(ScoreParDefaut, fichier.GetValue(Section, Cle(niveau), ScoreParDefaut).AsInt32());
		if (score <= recordFichier)
		{
			_meilleursScores[niveau] = recordFichier;
			return false;
		}

		fichier.SetValue(Section, Cle(niveau), score);
		Error sauvegarde = fichier.Save(CheminFichier);
		if (sauvegarde != Error.Ok)
		{
			GD.PushError($"Impossible d'enregistrer le classement : {sauvegarde}.");
			return false;
		}

		_meilleursScores[niveau] = score;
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

		ConfigFile fichier = new();
		Error resultat = fichier.Load(CheminFichier);
		if (resultat == Error.FileNotFound)
			return;

		if (resultat != Error.Ok)
		{
			ErreurChargement = resultat.ToString();
			GD.PushError($"Impossible de charger le classement : {resultat}.");
			return;
		}

		foreach (NiveauDifficulte niveau in Enum.GetValues<NiveauDifficulte>())
		{
			Variant score = fichier.GetValue(Section, Cle(niveau), ScoreParDefaut);
			_meilleursScores[niveau] = Math.Max(ScoreParDefaut, score.AsInt32());
		}
	}

	private static string Cle(NiveauDifficulte niveau)
	{
		return niveau switch
		{
			// Clé d'avant le renommage de « Facile » en « Débutant », gardée pour relire les scores déjà enregistrés.
			NiveauDifficulte.Debutant => "facile",
			NiveauDifficulte.Normal => "normal",
			NiveauDifficulte.Difficile => "difficile",
			NiveauDifficulte.Xtreme => "xtreme",
			_ => throw new ArgumentOutOfRangeException(nameof(niveau), niveau, null),
		};
	}
}
