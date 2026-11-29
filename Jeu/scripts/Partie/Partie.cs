using System.Linq;
using Godot;
using Godot.Collections;

/// <summary>
/// Déroulement de la partie (GDD p. 5-8) : départ, minuterie, dépôts du butin, sorties et résultat. L'hôte décide et
/// annonce chaque décision par RPC ; les deux joueurs émettent ensuite les mêmes signaux, qu'écoutent l'interface,
/// les cinématiques et les sons (<see cref="SonsPartie"/>). L'arrivée des joueurs est gérée par
/// <see cref="ApparitionJoueurs"/>.
/// </summary>
public partial class Partie : Node
{
	private const long AucunGagnant = 0;

	[Signal] public delegate void PartieDemarreeEventHandler(ParametresDifficulte parametres);
	[Signal] public delegate void JoueurLocalSortiEventHandler(int valeurButin);
	[Signal] public delegate void PartieTermineeEventHandler(ResultatPartie resultat, bool sorti, int valeurButin, string raison);

	/// <summary> Émis chez tous les peers pour chaque voleur qui entre en jeu (cinématique de départ, HUD). </summary>
	[Signal] public delegate void VoleurMisEnJeuEventHandler(Joueur voleur);

	/// <summary> Émis chez tous les peers pour chaque voleur sorti du musée, après sa disparition. </summary>
	[Signal] public delegate void VoleurSortiEventHandler(Joueur voleur);

	/// <summary> Émis chaque fois que le nombre de secondes entières restantes change (HUD, alarme). </summary>
	[Signal] public delegate void SecondesRestantesChangeesEventHandler(int secondes);

	[Export] public Array<ParametresDifficulte> Difficultes { get; set; } = new();

	[ExportGroup("Composants")]
	[Export] public ApparitionJoueurs Apparition { get; set; } = null!;
	[Export] public Sortie Sortie { get; set; } = null!;
	[Export] public Timer Minuterie { get; set; } = null!;

	public EtatPartie Etat { get; private set; } = EtatPartie.AuMenu;
	public ParametresDifficulte? Parametres { get; private set; }
	public ulong GraineAleatoire { get; private set; }

	/// <summary> Vrai une fois que l'hôte a validé la sortie du voleur de cet écran. </summary>
	public bool VoleurLocalSorti => _butinsSortis.ContainsKey(_identifiantLocal);

	/// <summary> Valeur du butin de chaque voleur sorti, par identifiant de peer. </summary>
	private readonly Dictionary<long, int> _butinsSortis = new();
	private NiveauDifficulte _niveauChoisi;
	private long _identifiantLocal;
	private Joueur? _voleurLocal;
	private int _secondesAnnoncees = -1;

	public override void _Ready()
	{
		Minuterie.Timeout += SurMinuterieEcoulee;
		Apparition.Spawned += SurJoueurApparu;
		Apparition.SalleComplete += SurSalleComplete;
		Sortie.DepotPossible += SurDepotPossible;
		GestionnaireReseau.Instance.PairDeconnecte += SurPairDeconnecte;
		GestionnaireReseau.Instance.HoteDeconnecte += SurHoteDeconnecte;
	}

	public override void _ExitTree()
	{
		Apparition.Spawned -= SurJoueurApparu;
		Apparition.SalleComplete -= SurSalleComplete;
		Sortie.DepotPossible -= SurDepotPossible;
		GestionnaireReseau.Instance.PairDeconnecte -= SurPairDeconnecte;
		GestionnaireReseau.Instance.HoteDeconnecte -= SurHoteDeconnecte;
		if (_voleurLocal != null && IsInstanceValid(_voleurLocal))
			_voleurLocal.Entrees.SortieDemandee -= DemanderSortieLocale;
	}

	public override void _Process(double delta)
	{
		if (Etat != EtatPartie.EnCours)
			return;

		int secondes = Mathf.CeilToInt(Minuterie.TimeLeft);
		if (secondes == _secondesAnnoncees)
			return;

		_secondesAnnoncees = secondes;
		EmitSignal(SignalName.SecondesRestantesChangees, secondes);
	}

	public void OuvrirSalle(NiveauDifficulte niveau)
	{
		_niveauChoisi = niveau;
		Etat = EtatPartie.EnAttente;
		Apparition.FaireApparaitre(GestionnaireReseau.IdentifiantHote);
	}

	public void AttendreDepart() => Etat = EtatPartie.EnAttente;

	public void RetournerAuMenu()
	{
		GestionnaireReseau.Instance.Fermer();
		GetTree().ReloadCurrentScene();
	}

	// ----- Hôte -----

	private void SurSalleComplete() => Rpc(MethodName.Demarrer, (int)_niveauChoisi, (long)GD.Randi());

	private void SurPairDeconnecte(long identifiant)
	{
		// Un joueur refusé n'a pas de voleur : la partie continue.
		if (Apparition.TrouverJoueur(identifiant) == null)
			return;

		Apparition.Retirer(identifiant);
		if (Etat == EtatPartie.EnCours)
			Rpc(MethodName.AnnoncerResultat, GestionnaireReseau.IdentifiantHote, "Ton adversaire s'est déconnecté.");
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void DemanderSortie()
	{
		if (Etat != EtatPartie.EnCours)
			return;

		long auteur = Multiplayer.GetRemoteSenderId();
		if (auteur == 0)
			auteur = Multiplayer.GetUniqueId();

		Joueur? joueur = Apparition.TrouverJoueur(auteur);
		if (joueur == null || !joueur.AccepteDemandeDe(auteur) || !Sortie.PeutSortir(joueur))
			return;

		Rpc(MethodName.MarquerSorti, joueur.IdentifiantReseau, joueur.Inventaire.ValeurTotale);
		if (Apparition.Joueurs.All(voleur => !voleur.EstEnJeu))
			Rpc(MethodName.AnnoncerResultat, DeterminerGagnant(), "Les deux voleurs sont sortis du musée.");
	}

	/// <summary> Le voleur est dans la zone de sortie (vérifié par l'hôte) : ses œuvres sont mises à l'abri dans son butin. </summary>
	private void SurDepotPossible(Joueur voleur)
	{
		if (Etat == EtatPartie.EnCours)
			Rpc(MethodName.ConfirmerDepot, voleur.IdentifiantReseau);
	}

	private void SurMinuterieEcoulee()
	{
		if (Multiplayer.IsServer() && Etat == EtatPartie.EnCours)
			Rpc(MethodName.AnnoncerResultat, DeterminerGagnant(), "La minuterie est écoulée.");
	}

	/// <summary> GDD p. 8 : un seul voleur sorti gagne ; deux voleurs sortis, le plus gros butin gagne. </summary>
	private long DeterminerGagnant()
	{
		long gagnant = AucunGagnant;
		int meilleurButin = -1;
		foreach (long identifiant in _butinsSortis.Keys)
		{
			int butin = _butinsSortis[identifiant];
			if (butin > meilleurButin)
			{
				gagnant = identifiant;
				meilleurButin = butin;
			}
			else if (butin == meilleurButin)
			{
				gagnant = AucunGagnant; // Égalité, à moins qu'un butin plus gros suive.
			}
		}
		return gagnant;
	}

	// ----- Décisions de l'hôte, appliquées chez tous les peers -----

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void Demarrer(int niveau, long graine)
	{
		ParametresDifficulte? parametres = ParametresPour((NiveauDifficulte)niveau);
		if (parametres == null)
		{
			GD.PushError($"Aucun paramètre de difficulté pour le niveau {(NiveauDifficulte)niveau}.");
			return;
		}

		Parametres = parametres;
		GraineAleatoire = (ulong)graine;
		_identifiantLocal = Multiplayer.GetUniqueId();
		Etat = EtatPartie.EnCours;
		Minuterie.Start(parametres.DureePartie);
		foreach (Joueur joueur in Apparition.Joueurs)
			MettreEnJeu(joueur);

		EmitSignal(SignalName.PartieDemarree, parametres);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void MarquerSorti(long identifiant, int valeurButin)
	{
		_butinsSortis[identifiant] = valeurButin;
		Joueur? voleur = Apparition.TrouverJoueur(identifiant);
		if (voleur != null)
		{
			voleur.QuitterMusee();
			EmitSignal(SignalName.VoleurSorti, voleur);
		}

		if (identifiant == _identifiantLocal)
			EmitSignal(SignalName.JoueurLocalSorti, valeurButin);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void ConfirmerDepot(long identifiant)
	{
		Joueur? voleur = Apparition.TrouverJoueur(identifiant);
		if (voleur != null)
			voleur.Inventaire.Deposer();
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void AnnoncerResultat(long gagnant, string raison)
	{
		if (gagnant == AucunGagnant)
			Terminer(ResultatPartie.Egalite, raison);
		else
			Terminer(gagnant == _identifiantLocal ? ResultatPartie.Victoire : ResultatPartie.Defaite, raison);
	}

	// ----- Client -----

	private void SurJoueurApparu(Node noeud)
	{
		// Le voleur peut arriver après l'annonce du départ.
		if (Etat == EtatPartie.EnCours && noeud is Joueur joueur)
			MettreEnJeu(joueur);
	}

	private void SurHoteDeconnecte()
	{
		if (Etat == EtatPartie.EnCours)
			Terminer(ResultatPartie.Victoire, "L'hôte s'est déconnecté.");
		else if (Etat == EtatPartie.EnAttente)
			AnnulerAttente();
	}

	/// <summary> Retire les voleurs reçus pour pouvoir héberger ou rejoindre une autre partie. </summary>
	private void AnnulerAttente()
	{
		foreach (Joueur joueur in Apparition.Joueurs)
			joueur.QueueFree();
		Etat = EtatPartie.AuMenu;
	}

	// ----- Commun -----

	private ParametresDifficulte? ParametresPour(NiveauDifficulte niveau)
	{
		foreach (ParametresDifficulte parametres in Difficultes)
		{
			if (parametres.Niveau == niveau)
				return parametres;
		}
		return null;
	}

	private void MettreEnJeu(Joueur joueur)
	{
		joueur.EntrerEnJeu();
		if (joueur.IsMultiplayerAuthority())
		{
			_voleurLocal = joueur;
			joueur.Entrees.ControleLocal = true;
			joueur.Entrees.SortieDemandee += DemanderSortieLocale;
		}

		EmitSignal(SignalName.VoleurMisEnJeu, joueur);
	}

	private void DemanderSortieLocale()
	{
		if (Etat == EtatPartie.EnCours && _voleurLocal != null && Sortie.PeutSortir(_voleurLocal))
			RpcId(GestionnaireReseau.IdentifiantHote, MethodName.DemanderSortie);
	}

	private void Terminer(ResultatPartie resultat, string raison)
	{
		if (Etat == EtatPartie.Terminee)
			return;

		Etat = EtatPartie.Terminee;
		Minuterie.Stop();
		foreach (Joueur joueur in Apparition.Joueurs)
			joueur.Figer();

		// GDD p. 6 : un voleur qui n'est pas sorti perd ses œuvres.
		bool sorti = _butinsSortis.TryGetValue(_identifiantLocal, out int valeur);
		EmitSignal(SignalName.PartieTerminee, Variant.From(resultat), sorti, valeur, raison);
	}
}
