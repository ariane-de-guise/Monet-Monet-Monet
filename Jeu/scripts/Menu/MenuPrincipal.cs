using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Godot;

/// <summary>
/// Menu principal (GDD p. 10) : choix de la difficulté, héberger ou rejoindre une partie, classement.
/// La connexion est confiée à <see cref="GestionnaireReseau"/> et le déroulement à <see cref="Partie"/> ;
/// le menu se cache au départ de la partie.
/// </summary>
public partial class MenuPrincipal : Node3D
{
	private const string CheminClassement = "user://classement.cfg";
	private const string SectionClassement = "meilleurs_scores";
	private const float EspacementAvantOptions = 36.0f;
	private const float HauteurCommande = 72.0f;
	private const int TaillePoliceCommande = 30;

	private const string ArgumentHeberger = "--heberger";
	private const string ArgumentRejoindre = "--rejoindre";
	private const string ArgumentDifficulte = "--difficulte=";
	private const double DelaiRejoindreAutomatique = 1.0;

	[Export] public GestionnaireReseau Reseau { get; set; } = null!;
	[Export] public Partie Partie { get; set; } = null!;

	public NiveauDifficulte DifficulteChoisie { get; private set; } = NiveauDifficulte.Normal;

	private readonly Dictionary<NiveauDifficulte, int> _meilleursScores = new()
	{
		{ NiveauDifficulte.Debutant, 0 },
		{ NiveauDifficulte.Normal, 0 },
		{ NiveauDifficulte.Difficile, 0 },
		{ NiveauDifficulte.Xtreme, 0 },
	};

	private Control _racineInterface = null!;
	private ScrollContainer _vueMenu = null!;
	private ScrollContainer _vueClassement = null!;
	private LineEdit _champAdresse = null!;
	private OptionButton _choixDifficulte = null!;
	private Button _boutonHeberger = null!;
	private Button _boutonRejoindre = null!;
	private Button _boutonAnnuler = null!;
	private Label _message = null!;
	private Label _scores = null!;
	private string? _erreurChargementClassement;

	public override void _Ready()
	{
		ChargerClassement();
		CreerInterface();

		Reseau.ConnexionReussie += SurConnexionReussie;
		Reseau.ConnexionEchouee += SurConnexionEchouee;
		Reseau.HoteDeconnecte += SurHoteDeconnecte;
		Partie.PartieDemarree += SurPartieDemarree;

		LancerSelonArguments();
	}

	/// <summary>
	/// Test local du multijoueur, en version de débogage seulement : les arguments utilisateur
	/// « --heberger » ou « --rejoindre » (Débogage > Personnaliser l'exécution des instances)
	/// lancent la partie sans passer par les boutons. « --difficulte=Xtreme » choisit la difficulté de l'hôte.
	/// </summary>
	private void LancerSelonArguments()
	{
		if (!OS.IsDebugBuild()) return;

		string[] arguments = OS.GetCmdlineUserArgs();
		foreach (string argument in arguments)
		{
			if (argument.StartsWith(ArgumentDifficulte)
				&& Enum.TryParse(argument[ArgumentDifficulte.Length..], ignoreCase: true, out NiveauDifficulte niveau))
			{
				DifficulteChoisie = niveau;
				_choixDifficulte.Select(_choixDifficulte.GetItemIndex((int)niveau));
			}
		}

		if (arguments.Contains(ArgumentHeberger))
			CallDeferred(MethodName.HebergerPartie);
		else if (arguments.Contains(ArgumentRejoindre))
			// Laisse à l'hôte, lancé en même temps, le temps d'ouvrir la partie.
			GetTree().CreateTimer(DelaiRejoindreAutomatique).Timeout += RejoindrePartie;
	}

	public override void _ExitTree()
	{
		Reseau.ConnexionReussie -= SurConnexionReussie;
		Reseau.ConnexionEchouee -= SurConnexionEchouee;
		Reseau.HoteDeconnecte -= SurHoteDeconnecte;
		Partie.PartieDemarree -= SurPartieDemarree;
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
		foreach (ParametresDifficulte parametres in Partie.Difficultes)
			_choixDifficulte.AddItem(parametres.Nom, (int)parametres.Niveau);
		_choixDifficulte.Select(_choixDifficulte.GetItemIndex((int)DifficulteChoisie));
		_choixDifficulte.ItemSelected += SurDifficulteSelectionnee;
		_choixDifficulte.AddThemeColorOverride("font_color", new Color(0.94f, 0.91f, 0.81f));
		_choixDifficulte.AddThemeFontSizeOverride("font_size", TaillePoliceCommande);
		_choixDifficulte.GetPopup().AddThemeFontSizeOverride("font_size", TaillePoliceCommande);
		contenu.AddChild(_choixDifficulte);

		_boutonHeberger = AjouterBouton(contenu, "LANCER EN HÔTE", HebergerPartie);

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
		_boutonRejoindre = AjouterBouton(contenu, "REJOINDRE L'ÉQUIPE", RejoindrePartie);
		_boutonAnnuler = AjouterBouton(contenu, "ANNULER", Partie.RetournerAuMenu, secondaire: true);
		_boutonAnnuler.Hide();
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

	private static Button AjouterBouton(VBoxContainer contenu, string texte, Action action, bool secondaire = false)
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
		return bouton;
	}

	private void SurDifficulteSelectionnee(long index)
	{
		DifficulteChoisie = (NiveauDifficulte)_choixDifficulte.GetItemId((int)index);
	}

	private void HebergerPartie()
	{
		Error resultat = Reseau.Heberger();
		if (resultat != Error.Ok)
		{
			_message.Text = $"Impossible d'héberger la partie : {resultat}.";
			GD.PushWarning(_message.Text);
			return;
		}

		Partie.OuvrirSalle(DifficulteChoisie);
		string adresses = string.Join(", ", GestionnaireReseau.AdressesLocales());
		if (adresses.Length == 0)
			adresses = "127.0.0.1";
		AfficherAttente($"En attente d'un adversaire…\nAdresse à lui donner : {adresses}");
	}

	private void RejoindrePartie()
	{
		string adresse = _champAdresse.Text.Trim();
		if (!IPAddress.TryParse(adresse, out _))
		{
			_message.Text = "Entre une adresse IP valide.";
			return;
		}

		Error resultat = Reseau.Rejoindre(adresse);
		if (resultat != Error.Ok)
		{
			_message.Text = $"Impossible de rejoindre la partie : {resultat}.";
			GD.PushWarning(_message.Text);
			return;
		}

		AfficherAttente("Connexion à l'hôte…");
	}

	/// <summary> Pendant l'attente, seul le bouton Annuler reste disponible. </summary>
	private void AfficherAttente(string message)
	{
		_message.Text = message;
		_choixDifficulte.Disabled = true;
		_boutonHeberger.Disabled = true;
		_boutonRejoindre.Disabled = true;
		_champAdresse.Editable = false;
		_boutonAnnuler.Show();
	}

	private void AfficherMenuDisponible(string message)
	{
		_racineInterface.Show();
		_vueClassement.Hide();
		_vueMenu.Show();
		_message.Text = message;
		_choixDifficulte.Disabled = false;
		_boutonHeberger.Disabled = false;
		_boutonRejoindre.Disabled = false;
		_champAdresse.Editable = true;
		_boutonAnnuler.Hide();
	}

	private void SurConnexionReussie()
	{
		Partie.AttendreDepart();
		_message.Text = "Connecté ! La partie commence…";
	}

	private void SurConnexionEchouee() =>
		AfficherMenuDisponible("La connexion a échoué. Vérifie l'adresse IP et réessaie.");

	/// <summary> Avant le départ seulement : pendant la partie, c'est l'écran de fin qui l'annonce. </summary>
	private void SurHoteDeconnecte()
	{
		if (Partie.Etat is EtatPartie.AuMenu or EtatPartie.EnAttente)
			AfficherMenuDisponible("L'hôte a fermé la partie.");
	}

	private void SurPartieDemarree(ParametresDifficulte parametres) => _racineInterface.Hide();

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

		_scores.Text = string.Join("\n", Partie.Difficultes.Select(parametres =>
			$"{parametres.Nom} : {_meilleursScores.GetValueOrDefault(parametres.Niveau)}"));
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
			NiveauDifficulte.Debutant => "debutant",
			NiveauDifficulte.Normal => "normal",
			NiveauDifficulte.Difficile => "difficile",
			NiveauDifficulte.Xtreme => "xtreme",
			_ => throw new ArgumentOutOfRangeException(nameof(difficulte), difficulte, null),
		};
	}
}
