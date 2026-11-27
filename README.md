# Monet, Monet, Monet

Jeu de cambriolage compétitif à la troisième personne pour PC. Deux voleurs s'affrontent en réseau
dans le Louvre pour dérober les œuvres les plus précieuses et s'échapper avant la fin de la minuterie,
en évitant les caméras et les gardes, et en se bousculant pour ralentir l'adversaire.

TP 2 – Programmation de jeux 3D (420-5A4-ST), Cégep de Saint-Jean-sur-Richelieu, automne 2026.
Document de conception : [`Documents/GDD-TP2.pdf`](Documents/GDD-TP2.pdf).

## Équipe

| Membre | Tâches |
|---|---|
| Eva Beaulieu | Modèles du musée, des œuvres d'art et de la caméra de surveillance (Blender) |
| Artemii Bondar | *À compléter* |
| Ariane De Guise | Projet Godot, InputMap, déplacement du joueur, immobilisation, caméra à la troisième personne, multijoueur en réseau, clic gauche (pousser ou voler), œuvres volables (valeur, poids, collision, dépôt du butin), niveaux de difficulté, minuterie, sortie et fin de partie, HUD, cinématiques |
| Laurianne Loiselle | Modèles, armatures et animations de Clovis, d'Agnès et du gardien (Blender) |
| Galilee Wandji | *À compléter* |

## Lancer le projet

1. Installer **Godot 4.7 .NET** et le **SDK .NET 8** (ou plus récent).
2. Ouvrir `Jeu/project.godot` dans Godot.
3. Lancer la scène principale (F5).

Blender n'est pas nécessaire pour ouvrir le jeu : les modèles sont exportés en `.glb` dans `Jeu/assets/modeles/`.

### Héberger et rejoindre une partie

1. **Hôte** : choisir le niveau de risque, puis cliquer sur **LANCER EN HÔTE**. Le menu affiche
   l'adresse IP à donner à l'adversaire (port UDP **7777**, à autoriser dans le pare-feu au besoin).
2. **Adversaire** : entrer l'adresse IP de l'hôte, puis cliquer sur **REJOINDRE L'ÉQUIPE**.
3. La partie commence dès que les deux joueurs sont connectés, avec la difficulté choisie par l'hôte.

Pour tester sur un seul ordinateur : **Debug > Customize Run Instances…**, cocher **Enable Multiple
Instances** et mettre **2** ; F5 ouvre alors deux fenêtres. Héberger dans l'une et rejoindre
`127.0.0.1` dans l'autre. Ce réglage est propre à l'éditeur de chacun et n'est pas versionné.

## Commandes

| Action (InputMap) | Touche | Effet |
|---|---|---|
| `deplacer_avant`, `deplacer_arriere`, `deplacer_gauche`, `deplacer_droite` | W, S, A, D | Déplace le joueur |
| `sauter` | Espace | Fait sauter le joueur |
| `courir` | Shift (maintenu) | Fait courir le joueur |
| `basculer_inventaire` | E | Ouvre ou ferme l'inventaire |
| `interagir` | Clic gauche | Prend l'œuvre ou pousse le joueur devant soi |
| `retirer_oeuvre` | Clic droit | Retire l'œuvre sélectionnée (inventaire ouvert) ; elle retourne à sa place dans le musée |
| `confirmer_sortie` | F | Confirme la sortie du musée dans la zone de sortie |
| `liberer_souris` | Échap | Rend le curseur ; un clic le capture de nouveau |
| — | Souris | Fait pivoter la caméra |

## Organisation du dépôt

| Emplacement | Contenu |
|---|---|
| `Documents/` | GDD et journal d'utilisation de l'IA |
| `Blender/` | Fichiers sources des modèles 3D (`.blend`) |
| `Jeu/` | Projet Godot (C#) |
| `Jeu/scripts/Entrees/` | Lecture des entrées : noms des actions, entrées du joueur, capture de la souris |
| `Jeu/scripts/Joueur/` | Déplacement, états et immobilisation du joueur ; `DelaisGrace`, délai pendant lequel une caméra ou un garde ignore le voleur qu'il vient d'immobiliser |
| `Jeu/scripts/Camera/` | Caméra à la troisième personne et caméras de surveillance |
| `Jeu/scripts/Reseau/` | Connexion ENet (`GestionnaireReseau`, Autoload), apparition des voleurs (`ApparitionJoueurs`) et position validée par l'hôte (`PositionValidee`) |
| `Jeu/scripts/Partie/` | Déroulement de la partie (`Partie`) : départ, minuterie, dépôt du butin, sortie, résultat ; niveaux de difficulté |
| `Jeu/scripts/Joueur/Interaction.cs` | Clic gauche : pousser un joueur ou voler une œuvre, validé par l'hôte |
| `Jeu/scripts/Oeuvres/` | `Oeuvre` (nom, plage de valeur, poids, collision et étiquette du poids) et son contrat `IOeuvreVolable` |
| `Jeu/scripts/Inventaire/` | Inventaire du voleur (`Inventaire` : 50 lbs, retrait et dépôt validés par l'hôte), son affichage (`InterfaceInventaire`) et le message de vol refusé (`AvisVol`) |
| `Jeu/scripts/Interface/` | HUD (`InterfacePartie` : minuterie, butin, espace libre, immobilisation, emplacement de la mini-carte), invite de sortie (« Appuie sur F… ») et bandeau de sortie et de fin de partie |
| `Jeu/scripts/Gardes/` | Gardes de sécurité : `Garde` (machine à états arrêt, patrouille, poursuite, capture, décidée par l'hôte et répliquée), `DeplacementGarde` (chemin donné par le `NavigationAgent3D`), `VisionGarde` (champ de vision de 10 m et 90°), `CaptureGarde` (immobilisation de 5 s au contact), `AnimationsGarde` (AnimationTree : repos, marche, course, attraper), `ApparitionGardes` (nombre et vitesse selon la difficulté), `NavigationMusee` (fabrique la carte de navigation du musée au chargement) |
| `Jeu/scenes/Gardes/` | Scène du garde et parcours de patrouille (`patrouilles_musee.tscn` : un nœud par parcours, ses `Marker3D` sont les points de passage) |
| `Jeu/scripts/MiniCarte/` | Mini-carte (`MiniCarte`, scène `scenes/Interface/mini_carte.tscn`) : un SubViewport montre le musée vu de dessus, centré sur le voleur et tourné comme sa caméra ; `SuperpositionMiniCarte` dessine la flèche, les œuvres, la sortie, les caméras de surveillance et les gardes ; une fois sorti, le voleur voit la carte agrandie avec son adversaire |
| `Jeu/scripts/Cinematiques/` | État du jeu local (`GestionnaireJeu`, Autoload : jeu ou cinématique), composant dédié `ControleurCinematiques` et cinématiques : corde (descente et remontée), victoire (danse sur l'étoile et tableau du butin), échec (gyrophares et prison) |
| `Jeu/scenes/Musee/` | Éclairage du musée : verrières, projecteurs sur rail et plafonniers, placés salle par salle (`eclairage_musee.tscn`) |
| `Jeu/scenes/Cinematiques/` | Une scène par cinématique, chacune avec sa chronologie (`AnimationPlayer`) et, au besoin, sa caméra |
| `Jeu/ressources/difficultes/` | Paramètres de chaque niveau de difficulté (durée, caméras, gardes) |
| `Jeu/scenes/Oeuvres/` | Scène réutilisable d'une œuvre (`oeuvre.tscn`), instanciée pour chaque œuvre de la scène principale |
| `Jeu/scenes/` | Scène principale et scène du joueur |
| `Jeu/assets/modeles/` | Modèles exportés de Blender (`.glb`) |

### Couches de collision

| Couche | Nom | Utilisation |
|---|---|---|
| 1 | `decor` | Murs, sol, objets fixes et corps des œuvres pas encore volées ; seule couche détectée par la caméra |
| 2 | `joueurs` | Voleurs |
| 3 | `gardes` | Gardes de sécurité |
| 4 | `oeuvres` | Œuvres volables, détectées par la zone de portée du clic gauche |

Côté affichage, la **couche visuelle 20** regroupe ce que la mini-carte ne doit pas montrer : les voleurs
(placés dessus par `Joueur`) et les modèles des gardes (`CouchesVisuelles.MasquerSurMiniCarte`) : les
gardes y sont dessinés comme des flèches par `SuperpositionMiniCarte`, pas photographiés. Les
caméras du jeu la voient ; seule la caméra de la mini-carte l'exclut. La mini-carte retire aussi
d'elle-même tout ce qui est au plafond (plafond, projecteurs muraux). Les œuvres y apparaissent
automatiquement dès qu'un nœud respecte `IOeuvreVolable` et tant que `EstDisponible` est vrai.

Une œuvre est un Area3D sur la couche 4 (groupe `oeuvres`), que la zone de portée du joueur
détecte, avec un StaticBody3D enfant sur la couche 1 qui empêche de la traverser. Le réglage
`physics/jolt_physics_3d/simulation/areas_detect_static_bodies` reste activé pour qu'une zone puisse
aussi détecter un StaticBody3D ; avec Jolt, une telle zone doit rester `monitorable`.

### Œuvres

Chaque œuvre de `scene_principale.tscn` est une instance de `oeuvre.tscn` placée à son
emplacement, avec le modèle `.glb` en enfant (`Modele`, qui porte l'échelle et la rotation). Son
nom affiché, sa plage de valeur (`ValeurMin`, `ValeurMax`) et son poids sont des propriétés
exportées, modifiables dans l'inspecteur. Au départ de chaque partie, la valeur est tirée dans sa
plage avec la graine de la partie, comme les caméras aléatoires : les deux joueurs voient donc la
même valeur. Le poids ne change pas. Quand le voleur local s'approche à moins de 2,5 m, une
étiquette affiche le nom et le poids de l'œuvre. Un corps statique (couche `decor`), dont la boîte
est calculée d'après le modèle au démarrage, empêche de traverser l'œuvre ; la zone d'interaction est
centrée sur cette boîte. Volée, l'œuvre est cachée et ne bloque plus le passage ; retirée de l'inventaire (clic
droit), elle revient à sa place, chez tous les peers. Le socle vide (`24_socle_vide`) est un décor
et ne se vole pas.

En revenant dans la zone de sortie (le rectangle vert), le voleur dépose les œuvres qu'il
transporte : elles restent dans son butin, mais ne pèsent plus dans son inventaire. Il peut ainsi
repartir voler d'autres œuvres. L'hôte valide le dépôt (`Partie.DemanderDepot`). Comme le veut le
GDD, le butin, déposé ou non, ne compte que si le voleur sort du musée avant la fin de la minuterie.

### Affichage

L'interface est conçue pour une résolution de base de **1920×1080** et mise à l'échelle de la
fenêtre (étirement `canvas_items`, aspect `expand`) ; la fenêtre s'ouvre en 1280×720. Les tailles
des textes et des contrôles se choisissent donc pour du 1080p.

### Multijoueur

L'hôte agit comme serveur. Chaque joueur a l'autorité sur le déplacement et les animations de son
voleur, répliqués par le MultiplayerSynchronizer `SynchroJoueur`. Les actions déterminantes sont
demandées à l'hôte, qui les valide puis les applique chez les deux joueurs par RPC : vol d'une
œuvre et poussée (`Interaction`), immobilisation (`Immobilisation.ImmobiliserPourTous`, à utiliser
aussi par les gardes), retrait d'une œuvre de l'inventaire (`Inventaire`), dépôt du butin, sortie
confirmée avec F et résultat de la partie (`Partie`). La valeur des œuvres est tirée chez chaque
joueur avec la même graine, envoyée par l'hôte au départ : aucune valeur n'est transmise. Les autres systèmes écoutent
les signaux de `Partie` (`PartieDemarree`, `JoueurLocalSorti`, `PartieTerminee`).

Pour ces validations, l'hôte n'utilise pas directement la position envoyée par le client, mais une
position qui ne peut pas avancer plus vite qu'à la course (`PositionValidee`) : un client modifié ne
peut donc pas se téléporter près d'une œuvre ou dans la zone de sortie. Un joueur qui se connecte
après le départ de la partie, ou en trop, reçoit un refus de l'hôte par RPC : il se déconnecte et son
menu l'en informe.

## Collaboration

Chaque fonctionnalité est développée dans une branche `feature/<sujet>`, puis intégrée à `develop`
par une demande de fusion révisée par un autre membre. `develop` est fusionnée dans `main` pour les remises.

## Écarts par rapport au GDD

- **Action `liberer_souris` (Échap)** : ajoutée au tableau des commandes pour rendre le curseur
  capturé par la caméra.
- **Clic gauche** : les lignes « Prendre un objet » et « Pousser un autre joueur » du GDD forment une
  seule action `interagir` ; le jeu choisit selon ce qui est à portée.
- **Plan du musée agrandi** : l'équipe a décidé d'agrandir le plan initial du musée (GDD, annexe 2),
  car la carte n'était pas assez grande. Trois salles sont ajoutées au nord de la salle principale,
  de part et d'autre de la salle des peintures, dans le même style (murs en plâtre, moulures en bois
  foncé, planchers en parquet ou en marbre) :
  - **salle des antiquités** (nord-ouest) : portes vers la salle principale et la salle des peintures ;
  - **salle des trésors** (nord-est) : portes vers la salle principale, la salle des peintures et la
    salle des sculptures ;
  - **salle des sculptures** (est) : portes vers la salle des statues dorées et la salle des trésors.

- **Fin anticipée** : si les deux voleurs sont sortis avant la fin de la minuterie, la partie se
  termine aussitôt, puisqu'il ne reste personne dans le musée.
- **Butins égaux** : si les deux voleurs sortent avec des butins de même valeur, la partie se solde
  par une égalité (cas non prévu par le GDD).
- **Sortie** : le point d'extraction est aussi le point de départ ; un voleur doit d'abord quitter
  la zone de sortie (marquée en vert) avant de pouvoir sortir. De retour dans la zone, il doit
  confirmer avec l'action `confirmer_sortie` (F), ajoutée aux commandes, pour ne pas quitter le
  musée par accident.

- **Œuvres** : le GDD ne donne ni valeur ni poids. Chaque œuvre a un poids fixe et une valeur tirée
  au hasard dans une plage à chaque partie. Une étiquette affiche le nom et le poids d'une œuvre
  quand on s'en approche, pour aider à « repérer » (GDD p. 7). Une œuvre retirée de l'inventaire
  retourne à sa place dans le musée.
- **Dépôt du butin** : ajouté par l'équipe. En revenant dans la zone de sortie, le voleur dépose ses
  œuvres pour libérer son inventaire et repartir voler ; elles restent dans son butin, qui ne compte
  toujours que s'il sort avant la fin de la minuterie.
- **Gardes sur la mini-carte** : le GDD (p. 12) les cache pour garder l'effet de surprise. L'équipe a
  choisi de les montrer : une flèche bleue indique la position et la direction de chaque garde ; elle
  devient rouge quand il poursuit un voleur. L'adversaire reste caché pendant la partie.
- **Voleur trop chargé** : à partir de 45 lbs transportés (sur 50), le voleur ne peut plus courir ;
  il marche jusqu'à ce qu'il retire ou dépose des œuvres. Le seuil est la propriété
  `PoidsMaximalCourse` du joueur.
- **Délai avant une nouvelle capture** : le GDD dit qu'un garde ne peut pas capturer le même voleur
  « avant 5 secondes ». Ce délai est compté à partir de la libération du voleur (5 s
  d'immobilisation, puis 5 s de grâce), sans quoi il serait recapturé dès qu'il peut bouger.

## Utilisation de l'intelligence artificielle

L'équipe a utilisé Claude (Anthropic) ; chaque intervention est détaillée dans les journaux suivants.

| Partie | Outil | Nature de l'aide | Journal |
|---|---|---|---|
| Code du jeu (projet, entrées, joueur, caméra, multijoueur, partie) | Claude Code | Génération du code et des scènes, revues de code, corrections | [`Documents/utilisation-ai.md`](Documents/utilisation-ai.md) |
| Modèles de Clovis et d'Agnès | Claude | Script Python Blender pour les maillages et les armatures ; animations faites par l'équipe | [`Blender/player/utilisation-ia-personnages.md`](Blender/player/utilisation-ia-personnages.md) |
| Modèles des œuvres | Claude Code | Scripts Python Blender, réajustés à la main | [`Blender/oeuvres/Utilisation IA.md`](Blender/oeuvres/Utilisation%20IA.md) |
| Modèle du gardien | Claude | Script Python Blender | `Blender/gardien/utilisation-ia-garde.md` |
| Animations du gardien (marche, course, attraper) | Claude Code | Script Python Blender (`Blender/gardien/scripts/animer_garde.py`) : marche et course reprises de Clovis et adaptées, « Attraper » créée ; « Idel » (repos) faite par l'équipe | [`Documents/utilisation-ai.md`](Documents/utilisation-ai.md) |

### Ressources externes

| Ressource | Source | Licence |
|---|---|---|
| Vénus de Milo | SMK – National Gallery of Denmark, Sketchfab | CC0 1.0 ([`Blender/oeuvres/venus/license.txt`](Blender/oeuvres/venus/license.txt)) |
