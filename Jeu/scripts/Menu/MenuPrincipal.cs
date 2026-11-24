using System;
using System.Collections.Generic;
using System.Net;
using Godot;

public enum NiveauDifficulte
{
	Facile,
	Normal,
	Difficile,
	Xtreme,
}

public partial class MenuPrincipal : Node3D
{
	[Signal] public delegate void PartieDemarreeEventHandler(int niveauDifficulte, bool estHote);

	private const string CheminClassement = "user://classement.cfg";
	private const string SectionClassement = "meilleurs_scores";
	private const float EspacementAvantOptions = 36.0f;
	private const float HauteurCommande = 72.0f;
	private const int TaillePoliceCommande = 30;

	[Export(PropertyHint.Range, "1024,65535,1")] public int Port { get; set; } = 7777;
	[Export(PropertyHint.Range, "1,16,1")] public int NombreMaxJoueurs { get; set; } = 8;

	public NiveauDifficulte DifficulteChoisie { get; private set; } = NiveauDifficulte.Normal;

	private readonly Dictionary<NiveauDifficulte, int> _meilleursScores = new()
	{
		{ NiveauDifficulte.Facile, 0 },
		{ NiveauDifficulte.Normal, 0 },
		{ NiveauDifficulte.Difficile, 0 },
		{ NiveauDifficulte.Xtreme, 0 },
	};

	private Control _racineInterface = null!;
	private ScrollContainer _vueMenu = null!;
	private ScrollContainer _vueClassement = null!;
	private LineEdit _champAdresse = null!;
	private OptionButton _choixDifficulte = null!;
	private Label _message = null!;
	private Label _scores = null!;
	private string? _erreurChargementClassement;

	public override void _Ready()
	{
		DesactiverEntreesJoueur();
		ChargerClassement();
		CreerInterface();

		Multiplayer.ConnectedToServer += SurConnexionReussie;
		Multiplayer.ConnectionFailed += SurConnexionEchouee;
	}

	public override void _ExitTree()
	{
		Multiplayer.ConnectedToServer -= SurConnexionReussie;
		Multiplayer.ConnectionFailed -= SurConnexionEchouee;
	}

	/// <summary> Enregistre le nouveau record si le score dépasse celui de la difficulté. </summary>
	public void EnregistrerMeilleurScore(NiveauDifficulte difficulte, int score)
	{
		if (!_meilleursScores.TryGetValue(difficulte, out int meilleurActuel) || score <= meilleurActuel)
			return;

		ConfigFile fichier = new();
		Error chargement = fichier.Load(CheminClassement);
		if (chargement != Error.Ok && chargement != Error.FileNotFound)
		{
			GD.PushError($"Impossible de charger le classement : {chargement}.");
			return;
		}

		fichier.SetValue(SectionClassement, CleDifficulte(difficulte), score);
		Error sauvegarde = fichier.Save(CheminClassement);
		if (sauvegarde != Error.Ok)
		{
			GD.PushError($"Impossible d'enregistrer le classement : {sauvegarde}.");
			return;
		}

		_erreurChargementClassement = null;
		_meilleursScores[difficulte] = score;
		MettreAJourAffichageClassement();
	}

	private void CreerInterface()
	{
		CanvasLayer calque = new();
		AddChild(calque);

		_racineInterface = new Control();
		calque.AddChild(_racineInterface);
		_racineInterface.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

		ColorRect fond = new()
		{
			Color = new Color(0.035f, 0.045f, 0.04f),
			MouseFilter = Control.MouseFilterEnum.Ignore,
		};
		_racineInterface.AddChild(fond);
		fond.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

		_vueMenu = CreerPanneau(_racineInterface);
		VBoxContainer contenu = CreerContenu(_vueMenu);
		AjouterTexte(contenu, "DOSSIER 017  /  GALERIE D'ART", 24, new Color(0.78f, 0.63f, 0.31f));
		AjouterTitre(contenu, "MONET, MONET, MONET", 80, new Color(0.94f, 0.91f, 0.81f));
		contenu.AddChild(new HSeparator());

		AjouterTitre(contenu, "LE GRAND BRAQUAGE", 32, new Color(0.91f, 0.75f, 0.39f));
		AjouterTexte(contenu,
			"Une galerie. Une équipe. Des œuvres inestimables.\nPréparez votre coup et repartez avec le butin.",
			30, new Color(0.78f, 0.80f, 0.75f));
		contenu.AddChild(new Control
		{
			CustomMinimumSize = new Vector2(0, EspacementAvantOptions),
			MouseFilter = Control.MouseFilterEnum.Ignore,
		});
		AjouterTexte(contenu, "NIVEAU DE RISQUE", 24, new Color(0.72f, 0.75f, 0.70f));

		_choixDifficulte = new OptionButton
		{
			CustomMinimumSize = new Vector2(0, HauteurCommande),
			Alignment = HorizontalAlignment.Center,
		};
		_choixDifficulte.AddItem("Facile", (int)NiveauDifficulte.Facile);
		_choixDifficulte.AddItem("Normal", (int)NiveauDifficulte.Normal);
		_choixDifficulte.AddItem("Difficile", (int)NiveauDifficulte.Difficile);
		_choixDifficulte.AddItem("Xtreme", (int)NiveauDifficulte.Xtreme);
		_choixDifficulte.Select((int)DifficulteChoisie);
		_choixDifficulte.ItemSelected += SurDifficulteSelectionnee;
		_choixDifficulte.AddThemeColorOverride("font_color", new Color(0.94f, 0.91f, 0.81f));
		_choixDifficulte.AddThemeFontSizeOverride("font_size", TaillePoliceCommande);
		_choixDifficulte.GetPopup().AddThemeFontSizeOverride("font_size", TaillePoliceCommande);
		contenu.AddChild(_choixDifficulte);

		AjouterBouton(contenu, "LANCER EN HÔTE", HebergerPartie);

		_champAdresse = new LineEdit
		{
			PlaceholderText = "Adresse IP de l'hôte",
			Text = "127.0.0.1",
			ClearButtonEnabled = true,
			CustomMinimumSize = new Vector2(0, HauteurCommande),
			Alignment = HorizontalAlignment.Center,
		};
		_champAdresse.AddThemeFontSizeOverride("font_size", TaillePoliceCommande);
		contenu.AddChild(_champAdresse);
		AjouterBouton(contenu, "REJOINDRE L'ÉQUIPE", RejoindrePartie);
		contenu.AddChild(new HSeparator());
		AjouterBouton(contenu, "TABLEAU DES BUTINS", AfficherClassement, secondaire: true);

		_message = new Label
		{
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
			HorizontalAlignment = HorizontalAlignment.Center,
		};
		_message.AddThemeFontSizeOverride("font_size", 26);
		contenu.AddChild(_message);

		_vueClassement = CreerPanneau(_racineInterface);
		_vueClassement.Hide();
		VBoxContainer contenuClassement = CreerContenu(_vueClassement);
		AjouterTexte(contenuClassement, "DOSSIER 017  /  RÉSULTATS", 24, new Color(0.78f, 0.63f, 0.31f));
		AjouterTitre(contenuClassement, "TABLEAU DES BUTINS", 64, new Color(0.91f, 0.75f, 0.39f));
		contenuClassement.AddChild(new HSeparator());
		_scores = new Label
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
		};
		_scores.AddThemeFontSizeOverride("font_size", 36);
		_scores.AddThemeColorOverride("font_color", new Color(0.94f, 0.91f, 0.81f));
		contenuClassement.AddChild(_scores);
		AjouterBouton(contenuClassement, "RETOURNER À L'OPÉRATION", RetourAuMenu, secondaire: true);
		MettreAJourAffichageClassement();
	}

	private static ScrollContainer CreerPanneau(Control parent)
	{
		ScrollContainer panneau = new()
		{
			HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
		};
		parent.AddChild(panneau);
		panneau.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		return panneau;
	}

	private static VBoxContainer CreerContenu(ScrollContainer panneau)
	{
		const float LargeurContenu = 1200.0f;
		const int MargeContenu = 24;

		CenterContainer centre = new()
		{
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			SizeFlagsVertical = Control.SizeFlags.ExpandFill,
		};
		panneau.AddChild(centre);

		MarginContainer marges = new();
		marges.AddThemeConstantOverride("margin_left", MargeContenu);
		marges.AddThemeConstantOverride("margin_top", MargeContenu);
		marges.AddThemeConstantOverride("margin_right", MargeContenu);
		marges.AddThemeConstantOverride("margin_bottom", MargeContenu);
		centre.AddChild(marges);

		VBoxContainer contenu = new();
		contenu.AddThemeConstantOverride("separation", 24);
		marges.AddChild(contenu);

		void AjusterLargeur()
		{
			float largeurDisponible = panneau.Size.X - MargeContenu * 2
				- panneau.GetVScrollBar().GetCombinedMinimumSize().X;
			float largeur = Mathf.Min(LargeurContenu, Mathf.Max(0, largeurDisponible));
			contenu.CustomMinimumSize = new Vector2(largeur, 0);
		}

		panneau.Resized += AjusterLargeur;
		AjusterLargeur();
		return contenu;
	}

	private static void AjouterTitre(VBoxContainer contenu, string texte, int taille, Color couleur)
	{
		Label titre = new()
		{
			Text = texte,
			HorizontalAlignment = HorizontalAlignment.Center,
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
		};
		titre.AddThemeFontSizeOverride("font_size", taille);
		titre.AddThemeColorOverride("font_color", couleur);
		contenu.AddChild(titre);
	}

	private static Label AjouterTexte(VBoxContainer contenu, string texte, int taille, Color couleur)
	{
		Label etiquette = new()
		{
			Text = texte,
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
			HorizontalAlignment = HorizontalAlignment.Center,
		};
		etiquette.AddThemeFontSizeOverride("font_size", taille);
		etiquette.AddThemeColorOverride("font_color", couleur);
		contenu.AddChild(etiquette);
		return etiquette;
	}

	private static void AjouterBouton(VBoxContainer contenu, string texte, Action action, bool secondaire = false)
	{
		Button bouton = new()
		{
			Text = texte,
			CustomMinimumSize = new Vector2(0, HauteurCommande),
			Alignment = HorizontalAlignment.Center,
		};
		bouton.AddThemeFontSizeOverride("font_size", TaillePoliceCommande);
		Color couleurFond = secondaire
			? new Color(0.15f, 0.17f, 0.14f)
			: new Color(0.42f, 0.31f, 0.13f);
		Color couleurSurvol = secondaire
			? new Color(0.21f, 0.23f, 0.18f)
			: new Color(0.54f, 0.40f, 0.17f);
		bouton.AddThemeStyleboxOverride("normal", new StyleBoxFlat { BgColor = couleurFond });
		bouton.AddThemeStyleboxOverride("hover", new StyleBoxFlat { BgColor = couleurSurvol });
		bouton.AddThemeStyleboxOverride("pressed", new StyleBoxFlat { BgColor = new Color(0.32f, 0.24f, 0.12f) });
		bouton.AddThemeColorOverride("font_color", new Color(0.97f, 0.94f, 0.84f));
		bouton.Pressed += action;
		contenu.AddChild(bouton);
	}

	private void DesactiverEntreesJoueur()
	{
		EntreesJoueur? entrees = GetNodeOrNull<EntreesJoueur>("Joueur/EntreesJoueur");
		if (entrees != null)
			entrees.ControleLocal = false;
	}

	private void ActiverEntreesJoueur()
	{
		EntreesJoueur? entrees = GetNodeOrNull<EntreesJoueur>("Joueur/EntreesJoueur");
		if (entrees != null)
			entrees.ControleLocal = true;
	}

	private void SurDifficulteSelectionnee(long index)
	{
		DifficulteChoisie = (NiveauDifficulte)_choixDifficulte.GetItemId((int)index);
	}

	private void HebergerPartie()
	{
		ENetMultiplayerPeer pair = new();
		Error resultat = pair.CreateServer(Port, NombreMaxJoueurs);
		if (resultat != Error.Ok)
		{
			_message.Text = $"Impossible d'héberger la partie : {resultat}.";
			GD.PushWarning(_message.Text);
			return;
		}

		CommencerPartie(pair, estHote: true);
	}

	private void RejoindrePartie()
	{
		string adresse = _champAdresse.Text.Trim();
		if (!IPAddress.TryParse(adresse, out _))
		{
			_message.Text = "Entre une adresse IP valide.";
			return;
		}

		ENetMultiplayerPeer pair = new();
		Error resultat = pair.CreateClient(adresse, Port);
		if (resultat != Error.Ok)
		{
			_message.Text = $"Impossible de rejoindre la partie : {resultat}.";
			GD.PushWarning(_message.Text);
			return;
		}

		Multiplayer.MultiplayerPeer = pair;
		_message.Text = "Connexion à l'hôte…";
	}

	private void CommencerPartie(ENetMultiplayerPeer pair, bool estHote)
	{
		Multiplayer.MultiplayerPeer = pair;
		ActiverEntreesJoueur();
		_racineInterface.Hide();
		EmitSignal(SignalName.PartieDemarree, (int)DifficulteChoisie, estHote);
	}

	private void SurConnexionReussie()
	{
		ActiverEntreesJoueur();
		_racineInterface.Hide();
		EmitSignal(SignalName.PartieDemarree, (int)DifficulteChoisie, false);
	}

	private void SurConnexionEchouee()
	{
		Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();
		_racineInterface.Show();
		_vueClassement.Hide();
		_vueMenu.Show();
		_message.Text = "La connexion a échoué. Vérifie l'adresse IP et réessaie.";
	}

	private void AfficherClassement()
	{
		MettreAJourAffichageClassement();
		_vueMenu.Hide();
		_vueClassement.Show();
	}

	private void RetourAuMenu()
	{
		_vueClassement.Hide();
		_vueMenu.Show();
	}

	private void MettreAJourAffichageClassement()
	{
		if (_scores == null)
			return;

		if (_erreurChargementClassement != null)
		{
			_scores.Text = $"Classement indisponible : {_erreurChargementClassement}";
			return;
		}

		_scores.Text =
			$"Facile : {_meilleursScores[NiveauDifficulte.Facile]}\n" +
			$"Normal : {_meilleursScores[NiveauDifficulte.Normal]}\n" +
			$"Difficile : {_meilleursScores[NiveauDifficulte.Difficile]}\n" +
			$"Xtreme : {_meilleursScores[NiveauDifficulte.Xtreme]}";
	}

	private void ChargerClassement()
	{
		ConfigFile fichier = new();
		Error resultat = fichier.Load(CheminClassement);
		if (resultat == Error.FileNotFound)
			return;

		if (resultat != Error.Ok)
		{
			_erreurChargementClassement = resultat.ToString();
			GD.PushError($"Impossible de charger le classement : {resultat}.");
			return;
		}

		foreach (NiveauDifficulte difficulte in Enum.GetValues<NiveauDifficulte>())
		{
			Variant score = fichier.GetValue(SectionClassement, CleDifficulte(difficulte), 0);
			_meilleursScores[difficulte] = Math.Max(0, score.AsInt32());
		}
	}

	private static string CleDifficulte(NiveauDifficulte difficulte)
	{
		return difficulte switch
		{
			NiveauDifficulte.Facile => "facile",
			NiveauDifficulte.Normal => "normal",
			NiveauDifficulte.Difficile => "difficile",
			NiveauDifficulte.Xtreme => "xtreme",
			_ => throw new ArgumentOutOfRangeException(nameof(difficulte), difficulte, null),
		};
	}
}
