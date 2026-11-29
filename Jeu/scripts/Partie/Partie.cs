using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Déroulement de la partie (GDD p. 5-8) : départ, minuterie, dépôts du butin, sorties et résultat. L'hôte décide et
/// annonce chaque décision par RPC ; les deux joueurs émettent ensuite les mêmes signaux.
/// </summary>
public partial class Partie : Node
{
	[Signal] public delegate void PartieDemarreeEventHandler(ParametresDifficulte parametres);
	[Signal] public delegate void JoueurLocalSortiEventHandler(int valeurButin);
	[Signal] public delegate void PartieTermineeEventHandler(ResultatPartie resultat, bool sorti, int valeurButin, string raison);

	/// <summary> Émis chez tous les peers pour chaque voleur qui entre en jeu (cinématique de départ, HUD). </summary>
	[Signal] public delegate void VoleurMisEnJeuEventHandler(Joueur voleur);

	/// <summary> Émis chez tous les peers pour chaque voleur sorti du musée, après sa disparition. </summary>
	[Signal] public delegate void VoleurSortiEventHandler(Joueur voleur);

	/// <summary> Émis chaque fois que le nombre de secondes entières restantes change (HUD). </summary>
	[Signal] public delegate void SecondesRestantesChangeesEventHandler(int secondes);

	private const long AucunGagnant = 0;

	[Export] public ApparitionJoueurs Apparition { get; set; } = null!;
	[Export] public Sortie Sortie { get; set; } = null!;
	[Export] public Timer Minuterie { get; set; } = null!;
	[Export] public Godot.Collections.Array<ParametresDifficulte> Difficultes { get; set; } = new();
	[Export] public int NombreJoueurs { get; set; } = 2;

	[ExportGroup("Sons")]
	[Export] public SignalSonore? MusiquePartie { get; set; }
	[Export] public SignalSonore? SonSortie { get; set; }
	[Export] public SignalSonore? AlarmeMinuterie { get; set; }

	/// <summary> L'alarme de la minuterie joue en boucle pendant ces dernières secondes de la partie. </summary>
	[Export(PropertyHint.Range, "1,60,1,suffix:s")] public int SecondesAlarme { get; set; } = 10;

	public EtatPartie Etat { get; private set; } = EtatPartie.AuMenu;
	public ParametresDifficulte? Parametres { get; private set; }
	public ulong GraineAleatoire { get; private set; }
	public double TempsRestant => Minuterie.TimeLeft;

	private readonly Dictionary<long, int> _butinsSortis = new();
	private NiveauDifficulte _niveauChoisi;
	private long _identifiantLocal;
	private Joueur? _voleurLocal;
	private int _secondesAnnoncees = -1;

	public override void _Ready()
	{
		Minuterie.Timeout += SurMinuterieEcoulee;
		Apparition.Spawned += SurJoueurApparu;
		Sortie.VoleurLocalEntre += DemanderDepotLocal;
		GestionnaireReseau.Instance.PairConnecte += SurPairConnecte;
		GestionnaireReseau.Instance.PairDeconnecte += SurPairDeconnecte;
		GestionnaireReseau.Instance.HoteDeconnecte += SurHoteDeconnecte;
	}

	public override void _ExitTree()
	{
		GestionnaireReseau.Instance.PairConnecte -= SurPairConnecte;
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

		// Le voleur local sorti du musée n'est plus concerné par la minuterie.
		bool localSorti = _butinsSortis.ContainsKey(_identifiantLocal);
		if (secondes > 0 && secondes <= SecondesAlarme && !localSorti)
			GestionnaireAudio.Instance.JouerAlarme(AlarmeMinuterie);
	}

	public ParametresDifficulte? ParametresPour(NiveauDifficulte niveau) =>
		Difficultes.FirstOrDefault(parametres => parametres.Niveau == niveau);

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

	private void SurPairConnecte(long identifiant)
	{
		if (Etat != EtatPartie.EnAttente || Apparition.Joueurs.Count() >= NombreJoueurs)
		{
			RpcId(identifiant, MethodName.RefuserConnexion);
			return;
		}

		Apparition.FaireApparaitre(identifiant);
		if (Apparition.Joueurs.Count() == NombreJoueurs)
			Rpc(MethodName.Demarrer, (int)_niveauChoisi, (long)GD.Randi());
	}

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
		if (!Multiplayer.IsServer() || Etat != EtatPartie.EnCours)
			return;

		Joueur? joueur = Apparition.TrouverJoueur(Multiplayer.GetRemoteSenderId());
		if (joueur == null || !Sortie.PeutSortir(joueur))
			return;

		Rpc(MethodName.MarquerSorti, joueur.IdentifiantReseau, joueur.Inventaire.ValeurTotale);
		if (Apparition.Joueurs.All(voleur => !voleur.EstEnJeu))
			Rpc(MethodName.AnnoncerResultat, DeterminerGagnant(), "Les deux voleurs sont sortis du musée.");
	}

	/// <summary> Le voleur est dans la zone de sortie : ses œuvres sont mises à l'abri dans son butin. </summary>
	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void DemanderDepot()
	{
		if (!Multiplayer.IsServer() || Etat != EtatPartie.EnCours)
			return;

		Joueur? joueur = Apparition.TrouverJoueur(Multiplayer.GetRemoteSenderId());
		if (joueur != null && joueur.EstEnJeu && Sortie.Contient(joueur.PositionValidee.Position))
			Rpc(MethodName.ConfirmerDepot, joueur.IdentifiantReseau);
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
		foreach (KeyValuePair<long, int> butin in _butinsSortis)
		{
			if (butin.Value > meilleurButin)
			{
				gagnant = butin.Key;
				meilleurButin = butin.Value;
			}
			else if (butin.Value == meilleurButin)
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
		Parametres = ParametresPour((NiveauDifficulte)niveau)!;
		GraineAleatoire = (ulong)graine;
		_identifiantLocal = Multiplayer.GetUniqueId();
		Etat = EtatPartie.EnCours;
		Minuterie.Start(Parametres.DureePartie);
		Sortie.Activer();
		foreach (Joueur joueur in Apparition.Joueurs)
			MettreEnJeu(joueur);

		GestionnaireAudio.Instance.JouerMusique(MusiquePartie);
		EmitSignal(SignalName.PartieDemarree, Parametres);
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
		{
			GestionnaireAudio.Instance.ArreterAlarme();
			GestionnaireAudio.Instance.JouerEffet(SonSortie);
			EmitSignal(SignalName.JoueurLocalSorti, valeurButin);
		}
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void ConfirmerDepot(long identifiant) => Apparition.TrouverJoueur(identifiant)?.Inventaire.Deposer();

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void AnnoncerResultat(long gagnant, string raison)
	{
		if (gagnant == AucunGagnant)
			Terminer(ResultatPartie.Egalite, raison);
		else
			Terminer(gagnant == _identifiantLocal ? ResultatPartie.Victoire : ResultatPartie.Defaite, raison);
	}

	// ----- Client -----

	/// <summary> La partie est déjà commencée : le client se déconnecte lui-même. </summary>
	[Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void RefuserConnexion() => GestionnaireReseau.Instance.QuitterSurRefus();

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

	private void MettreEnJeu(Joueur joueur)
	{
		joueur.EstEnJeu = true;
		if (joueur.IsMultiplayerAuthority())
		{
			_voleurLocal = joueur;
			joueur.Entrees.ControleLocal = true;
			joueur.Entrees.SortieDemandee += DemanderSortieLocale;
		}

		EmitSignal(SignalName.VoleurMisEnJeu, joueur);
	}

	private void DemanderDepotLocal(Joueur joueur)
	{
		if (Etat == EtatPartie.EnCours && joueur.Inventaire.Oeuvres.Count > 0)
			RpcId(GestionnaireReseau.IdentifiantHote, MethodName.DemanderDepot);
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
		// La musique de fin suit la cinématique de fin (ControleurCinematiques).
		GestionnaireAudio.Instance.ArreterMusique();
		GestionnaireAudio.Instance.ArreterAlarme();
		Sortie.Desactiver();
		foreach (Joueur joueur in Apparition.Joueurs)
			joueur.Figer();

		// GDD p. 6 : un voleur qui n'est pas sorti perd ses œuvres.
		bool sorti = _butinsSortis.TryGetValue(_identifiantLocal, out int valeur);
		EmitSignal(SignalName.PartieTerminee, Variant.From(resultat), sorti, valeur, raison);
	}
}
