using System.Collections.Generic;
using System.Linq;
using Godot;
using Godot.Collections;
using ButinsSortis = System.Collections.Generic.Dictionary<long, int>;

/// <summary>
/// Règles d'une partie (GDD p. 5-8 et 10) : départ quand les deux joueurs sont connectés, minuterie
/// selon la difficulté choisie par l'hôte, sortie du musée et résultat de la partie.
/// <para>
/// L'hôte a l'autorité : il valide les sorties, décide de la fin et du gagnant, puis annonce chaque
/// décision au client par RPC. Les deux joueurs appliquent ensuite la même décision et émettent les
/// mêmes signaux, que l'interface, les caméras et les autres systèmes écoutent.
/// </para>
/// </summary>
public partial class Partie : Node
{
	[Signal] public delegate void PartieDemarreeEventHandler(ParametresDifficulte parametres);

	/// <summary> Le joueur local a atteint la sortie ; la partie continue pour son adversaire. </summary>
	[Signal] public delegate void JoueurLocalSortiEventHandler(int valeurButin);

	/// <param name="sorti"> Vrai si le joueur local a atteint la sortie ; sinon, ses œuvres sont perdues. </param>
	/// <param name="valeurButin"> Butin du joueur local s'il est sorti, sinon 0. </param>
	/// <param name="raison"> Cause de la fin, à afficher. </param>
	[Signal] public delegate void PartieTermineeEventHandler(ResultatPartie resultat, bool sorti, int valeurButin, string raison);

	private const string RaisonTempsEcoule = "La minuterie est écoulée.";
	private const string RaisonTousSortis = "Les deux voleurs sont sortis du musée.";
	private const string RaisonAdversaireDeconnecte = "Ton adversaire s'est déconnecté.";

	[ExportGroup("Composants")]
	[Export] public GestionnaireReseau Reseau { get; set; } = null!;
	[Export] public ApparitionJoueurs Apparition { get; set; } = null!;
	[Export] public Sortie Sortie { get; set; } = null!;
	[Export] public Timer Minuterie { get; set; } = null!;

	/// <summary> Un niveau de difficulté par ressource (GDD p. 7). </summary>
	[ExportGroup("Difficulté")]
	[Export] public Array<ParametresDifficulte> Difficultes { get; set; } = new();

	/// <summary> Nombre de voleurs dans une partie. </summary>
	[Export(PropertyHint.Range, "1,4,1")] public int NombreJoueurs { get; set; } = 2;

	public EtatPartie Etat { get; private set; } = EtatPartie.AuMenu;

	/// <summary> Paramètres de la difficulté choisie par l'hôte, connus des deux joueurs au départ. </summary>
	public ParametresDifficulte? Parametres { get; private set; }

	/// <summary> Graine partagée pour que les éléments aléatoires soient identiques chez les deux joueurs. </summary>
	public ulong GraineAleatoire { get; private set; }

	/// <summary> Secondes restantes à la minuterie, pour le HUD. </summary>
	public double TempsRestant => Minuterie.IsStopped() ? 0.0 : Minuterie.TimeLeft;

	/// <summary> Valeur du butin de chaque voleur sorti, selon son identifiant réseau. </summary>
	private readonly ButinsSortis _butinsSortis = new();
	private NiveauDifficulte _niveauChoisi = NiveauDifficulte.Normal;
	private long _identifiantLocal;

	public override void _Ready()
	{
		Minuterie.OneShot = true;
		Minuterie.Timeout += SurMinuterieEcoulee;

		Apparition.Spawned += SurJoueurApparu;
		Reseau.PairConnecte += SurPairConnecte;
		Reseau.PairDeconnecte += SurPairDeconnecte;
		Reseau.HoteDeconnecte += SurHoteDeconnecte;
	}

	public override void _ExitTree()
	{
		Minuterie.Timeout -= SurMinuterieEcoulee;

		Apparition.Spawned -= SurJoueurApparu;
		Reseau.PairConnecte -= SurPairConnecte;
		Reseau.PairDeconnecte -= SurPairDeconnecte;
		Reseau.HoteDeconnecte -= SurHoteDeconnecte;
	}

	public ParametresDifficulte? ParametresPour(NiveauDifficulte niveau) =>
		Difficultes.FirstOrDefault(parametres => parametres.Niveau == niveau);

	/// <summary> Hôte : la partie est hébergée, on attend l'adversaire. </summary>
	public void OuvrirSalle(NiveauDifficulte niveau)
	{
		_niveauChoisi = niveau;
		Etat = EtatPartie.EnAttente;
		Apparition.FaireApparaitre(GestionnaireReseau.IdentifiantHote, 0);
	}

	/// <summary> Client : connecté à l'hôte, on attend le départ qu'il donnera. </summary>
	public void AttendreDepart() => Etat = EtatPartie.EnAttente;

	/// <summary> Ferme la connexion et recharge la scène pour revenir au menu principal. </summary>
	public void RetournerAuMenu()
	{
		Reseau.Fermer();
		GetTree().ReloadCurrentScene();
	}

	// ----- Hôte -----

	private void SurPairConnecte(long identifiant)
	{
		// Un joueur de trop, ou arrivé après le départ (même sur une place libérée par une
		// déconnexion), est refusé : son menu l'en informe.
		if (Etat != EtatPartie.EnAttente || Apparition.Joueurs().Count >= NombreJoueurs)
		{
			Reseau.Expulser(identifiant);
			return;
		}

		Apparition.FaireApparaitre(identifiant, Apparition.Joueurs().Count);
		if (Apparition.Joueurs().Count >= NombreJoueurs)
			Rpc(MethodName.Demarrer, (int)_niveauChoisi, (long)GD.Randi());
	}

	private void SurPairDeconnecte(long identifiant)
	{
		// Un joueur refusé (de trop ou en retard) n'a pas de voleur : la partie n'est pas touchée.
		if (Apparition.TrouverJoueur(identifiant) == null) return;

		Apparition.Retirer(identifiant);

		// GDD p. 10 : si un joueur se déconnecte, l'autre remporte la partie.
		if (Etat == EtatPartie.EnCours)
			Rpc(MethodName.AnnoncerResultat, GestionnaireReseau.IdentifiantHote, RaisonAdversaireDeconnecte);
	}

	/// <summary> Le joueur a confirmé sa sortie : l'hôte vérifie qu'il est bien dans la zone de sortie. </summary>
	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void DemanderSortie()
	{
		if (!Multiplayer.IsServer() || Etat != EtatPartie.EnCours) return;

		Joueur? joueur = Apparition.TrouverJoueur(Multiplayer.GetRemoteSenderId());
		if (joueur == null || !Sortie.PeutSortir(joueur)) return;

		int valeur = joueur.InventaireJoueur?.ValeurTotale ?? 0;
		Rpc(MethodName.MarquerSorti, joueur.IdentifiantReseau, valeur);

		if (Apparition.Joueurs().All(voleur => !voleur.EstEnJeu))
			Terminer(RaisonTousSortis);
	}

	private void SurMinuterieEcoulee()
	{
		if (Multiplayer.IsServer() && Etat == EtatPartie.EnCours)
			Terminer(RaisonTempsEcoule);
	}

	/// <summary>
	/// GDD p. 8 : un seul voleur sorti gagne, peu importe son butin ; deux voleurs sortis, le plus
	/// gros butin gagne (égalité si les butins sont égaux) ; aucun voleur sorti, égalité.
	/// </summary>
	private void Terminer(string raison)
	{
		long gagnant = 0;
		if (_butinsSortis.Count > 0)
		{
			int meilleur = _butinsSortis.Values.Max();
			List<long> meilleurs = _butinsSortis.Where(butin => butin.Value == meilleur).Select(butin => butin.Key).ToList();
			if (meilleurs.Count == 1)
				gagnant = meilleurs[0];
		}
		Rpc(MethodName.AnnoncerResultat, gagnant, raison);
	}

	// ----- Décisions de l'hôte, appliquées chez les deux joueurs -----

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void Demarrer(int niveau, long graine)
	{
		Parametres = ParametresPour((NiveauDifficulte)niveau);
		if (Parametres == null)
		{
			GD.PushError($"Aucune ressource de difficulté pour le niveau {(NiveauDifficulte)niveau}.");
			return;
		}

		_identifiantLocal = Multiplayer.GetUniqueId();
		GraineAleatoire = (ulong)graine;
		_butinsSortis.Clear();
		Etat = EtatPartie.EnCours;
		Minuterie.Start(Parametres.DureePartie);

		foreach (Joueur joueur in Apparition.Joueurs())
			MettreEnJeu(joueur);
		Sortie.Activer();

		EmitSignal(SignalName.PartieDemarree, Parametres);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void MarquerSorti(long identifiant, int valeurButin)
	{
		_butinsSortis[identifiant] = valeurButin;

		Joueur? joueur = Apparition.TrouverJoueur(identifiant);
		if (joueur != null)
			RetirerDuMusee(joueur);

		if (identifiant == _identifiantLocal)
			EmitSignal(SignalName.JoueurLocalSorti, valeurButin);
	}

	/// <param name="gagnant"> Identifiant du gagnant, ou 0 pour une égalité. </param>
	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void AnnoncerResultat(long gagnant, string raison)
	{
		ResultatPartie resultat = gagnant == 0 ? ResultatPartie.Egalite
			: gagnant == _identifiantLocal ? ResultatPartie.Victoire
			: ResultatPartie.Defaite;
		TerminerLocalement(resultat, raison);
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
		{
			TerminerLocalement(ResultatPartie.Victoire, "L'hôte s'est déconnecté.");
			return;
		}

		// Avant le départ (ex. : refusé par l'hôte), on revient au menu sans les voleurs reçus,
		// pour pouvoir ensuite héberger ou rejoindre une autre partie.
		if (Etat == EtatPartie.EnAttente)
		{
			foreach (Joueur joueur in Apparition.Joueurs())
				joueur.QueueFree();
			Etat = EtatPartie.AuMenu;
		}
	}

	// ----- Commun -----

	private void MettreEnJeu(Joueur joueur)
	{
		joueur.EstEnJeu = true;
		if (!joueur.IsMultiplayerAuthority()) return;

		joueur.Entrees.ControleLocal = true;
		joueur.Entrees.SortieDemandee += () => DemanderSortieLocale(joueur);
	}

	private void DemanderSortieLocale(Joueur joueur)
	{
		if (Etat == EtatPartie.EnCours && Sortie.PeutSortir(joueur))
			RpcId(GestionnaireReseau.IdentifiantHote, MethodName.DemanderSortie);
	}

	/// <summary> Le voleur sorti disparaît du musée : il n'est plus visible ni détectable. </summary>
	private static void RetirerDuMusee(Joueur joueur)
	{
		joueur.EstEnJeu = false;
		joueur.Hide();
		joueur.CollisionLayer = 0;
		joueur.CollisionMask = 0;
		joueur.ProcessMode = ProcessModeEnum.Disabled;
	}

	private void TerminerLocalement(ResultatPartie resultat, string raison)
	{
		if (Etat == EtatPartie.Terminee) return;

		Etat = EtatPartie.Terminee;
		Minuterie.Stop();
		Sortie.Desactiver();
		foreach (Joueur joueur in Apparition.Joueurs())
		{
			joueur.EstEnJeu = false;
			joueur.ProcessMode = ProcessModeEnum.Disabled;
		}

		// GDD p. 6 : un voleur qui n'est pas sorti perd ses œuvres, et aucun montant n'est calculé.
		bool sorti = _butinsSortis.TryGetValue(_identifiantLocal, out int valeur);
		EmitSignal(SignalName.PartieTerminee, Variant.From(resultat), sorti, valeur, raison);
	}
}
