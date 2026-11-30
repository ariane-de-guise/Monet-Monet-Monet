# Monet, Monet, Monet

Jeu de cambriolage compétitif à la troisième personne pour PC. Deux voleurs s'affrontent en réseau
dans le Louvre pour dérober les œuvres les plus précieuses et s'échapper avant la fin de la minuterie,
en évitant les caméras et les gardes, et en se bousculant pour ralentir l'adversaire.

TP 2 – Programmation de jeux 3D (420-5A4-ST), groupe 01, Cégep de Saint-Jean-sur-Richelieu, automne 2026.
Document de conception : [`docs/GDD-TP2.pdf`](docs/GDD-TP2.pdf).

## Équipe et répartition des tâches

Répartition tirée des tableaux de projet GitHub de l'équipe
([Monet Monet Monet](https://github.com/orgs/cstjeanA26/projects/17) pour le jeu,
[Monet Monet Monet — Blender](https://github.com/orgs/cstjeanA26/projects/20) pour les modèles).

| Membre | Programmation (Godot) | Modélisation (Blender) et autres |
|---|---|---|
| Eva Beaulieu | Menu principal ; système d'inventaire ; caméras de surveillance ; sauvegarde du meilleur score par niveau de difficulté | Musée ; caméra de surveillance ; statues et tableaux (La Joconde, Le Code de Hammurabi, la Statue de Vol-au-Vent, les statues d'or, Danse des étoiles, La Chambre oubliée, Un hiver sans fin) ; GDD |
| Artemii Bondar | Intégration des sons et de la musique | Enregistrement et intégration d'éléments audio dans le projet |
| Ariane De Guise | InputMap et déplacement du joueur ; caméra à la troisième personne ; animations des voleurs avec un AnimationTree ; intégration du musée dans Godot ; multijoueur en réseau ; clic gauche (pousser un joueur ou prendre une œuvre) ; niveaux de difficulté ; minuterie, sortie et fin de partie ; HUD ; cinématiques | GDD ; README |
| Laurianne Loiselle | Intégration du musée dans Godot ; œuvres à voler (Le Poisson volant, Noir profond) | Clovis et Agnès (modèles, armatures, animations) ; garde de sécurité ; GDD |
| Galilée Wandji | Gardes de sécurité ; mini-carte | — |

La Vénus de Milo, Le Cri des Ombres, La Forêt silencieuse et Mémoire d'un océan sont marqués comme
terminés dans le tableau Blender, mais leurs fichiers n'ont jamais été versés dans le dépôt. Les modèles
actuels ont été recréés à la fin du projet (voir *Écarts par rapport au GDD*).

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

Le bouton **TABLEAU DES BUTINS** affiche le meilleur score de chaque niveau de difficulté.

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

## Emplacement des principales composantes

| Emplacement | Contenu |
|---|---|
| `docs/` | GDD (`GDD-TP2.pdf`) et journal d'utilisation de l'IA (`utilisation-ai.md`) |
| `AGENTS.md` | Consignes données aux outils d'IA (journalisation, conventions du projet) |
| `Blender/` | Fichiers sources des modèles 3D (`.blend`) et déclarations d'utilisation de l'IA de chaque modèle |
| `Jeu/` | Projet Godot (C#) |
| `Jeu/scenes/scene_principale.tscn` | Scène principale : musée, œuvres, caméras de surveillance, région de navigation, gardes, sortie, interface, mini-carte, cinématiques et menu |
| `Jeu/scripts/Menu/`, `Jeu/scenes/Menu/` | Menu principal (`menu_principal.tscn`, nœuds faits dans l'éditeur ; `MenuPrincipal` relie les boutons) : héberger, rejoindre, niveau de difficulté, tableau des butins |
| `Jeu/scripts/Entrees/` | Lecture des entrées par l'InputMap (`ActionsEntree`, `EntreesJoueur`) et capture de la souris (`CaptureSouris`) |
| `Jeu/scenes/Joueur/` | Scène du joueur (`joueur.tscn`) et ses deux variantes héritées, `joueur_clovis.tscn` et `joueur_agnes.tscn` ; `Voleurs/` : modèles de Clovis et d'Agnès et leur AnimationTree (`arbre_animation_voleur.tres`) |
| `Jeu/scripts/Joueur/` | Déplacement (`Joueur`), animations (`AnimationsVoleur` : repos, marche, course, saut, étourdi, coup de poing), immobilisation (`Immobilisation`), clic gauche (`Interaction` : pousser ou voler, validé par l'hôte), délai de grâce d'une caméra ou d'un garde (`DelaisGrace`) |
| `Jeu/scripts/Camera/` | Caméra à la troisième personne (`CameraTroisiemePersonne`, avec un SpringArm3D) et caméras de surveillance (`CameraSurveillance` : rayon rouge, immobilisation de 5 s, mode statique, balayage ou aléatoire) |
| `Jeu/scripts/Reseau/` | Connexion ENet (`GestionnaireReseau`, Autoload), apparition et admission des voleurs (`ApparitionJoueurs`, MultiplayerSpawner) et position validée par l'hôte (`PositionValidee`) |
| `Jeu/scripts/Partie/` | Déroulement de la partie (`Partie` : départ, minuterie, dépôt du butin, sortie, résultat) ; zone de sortie (`Sortie`) ; niveaux de difficulté (`ParametresDifficulte`, Resource) ; sauvegarde du meilleur score (`Classement`, `DonneesClassement`, `ServiceClassement` : JSON dans `user://classement.json`) |
| `Jeu/ressources/difficultes/` | Paramètres de chaque niveau de difficulté (durée, caméras, nombre et vitesse des gardes) |
| `Jeu/scripts/Oeuvres/`, `Jeu/scenes/Oeuvres/` | Œuvre volable (`Oeuvre` : nom, plage de valeur, poids, collision, étiquette du poids, marqueur de mini-carte), scène réutilisable `oeuvre.tscn` |
| `Jeu/scripts/Inventaire/` | Inventaire du voleur (`Inventaire` : 50 lbs, retrait validé par l'hôte), son affichage (`InterfaceInventaire`) et le message de vol refusé (`AvisVol`) |
| `Jeu/scripts/Interface/`, `Jeu/scenes/Interface/` | HUD (`InterfacePartie` : minuterie, butin, espace libre, immobilisation), invite de sortie, écran de fin, format des montants (`FormatMonnaie`) et couleurs communes (`CouleursInterface`) |
| `Jeu/scripts/Gardes/`, `Jeu/scenes/Gardes/` | Gardes de sécurité : `Garde` (machine à états arrêt, patrouille, poursuite, capture, décidée par l'hôte et répliquée ; suit son NavigationAgent3D), `VisionGarde` (10 m, 90°, ligne de vue), `CaptureGarde` (5 s), `AnimationsGarde` (AnimationTree), `ApparitionGardes` (MultiplayerSpawner, nombre et vitesse selon la difficulté) ; parcours de patrouille dans `patrouilles_musee.tscn` |
| `Jeu/ressources/navigation/` | Maillage de navigation du musée, précalculé (`maillage_musee.tres`), utilisé par la NavigationRegion3D `NavigationMusee` |
| `Jeu/scripts/MiniCarte/`, `Jeu/scenes/Interface/mini_carte.tscn` | Mini-carte : SubViewportContainer, SubViewport et Camera3D orthogonale qui suit le voleur ; couches visuelles (`CouchesVisuelles`) ; marqueurs dans `Jeu/ressources/mini_carte/` |
| `Jeu/scripts/Cinematiques/`, `Jeu/scenes/Cinematiques/` | État du jeu (`GestionnaireJeu`, Autoload : jeu ou cinématique), caméra active (`GestionnaireCameras`, Autoload), composant dédié `ControleurCinematiques` et cinématiques : corde (descente et remontée), victoire (danse sur l'étoile et tableau du butin), échec (gyrophares et prison) ; une scène par cinématique avec sa chronologie (`AnimationPlayer`) et sa caméra |
| `Jeu/scripts/Audio/`, `Jeu/scenes/Audio/` | Gestionnaire audio centralisé (`GestionnaireAudio`, Autoload de scène `gestionnaire_audio.tscn`), réserve de lecteurs (`ReserveLecteurs`), sons décrits par des ressources `SignalSonore` ; composants de présentation qui jouent les sons : `SonsVoleur`, `SonsGarde`, `SonsPartie` |
| `Jeu/audio/` | Musiques (`music/`), sons (`environment/`, `sfx/`, `cinematiques/`) et leurs ressources `SignalSonore` (`signaux/`) ; bus `Musique` et `Effets` dans `Jeu/default_bus_layout.tres` |
| `Jeu/scenes/Musee/` | Éclairage du musée : verrières, projecteurs sur rail et plafonniers (`eclairage_musee.tscn`) |
| `Jeu/assets/modeles/` | Modèles exportés de Blender (`.glb`) : musée, voleurs, gardien, caméra et œuvres |

### Couches

| Couche | Nom | Utilisation |
|---|---|---|
| Collision 1 | `decor` | Murs, sol, objets fixes et corps des œuvres pas encore volées ; seule couche détectée par la caméra |
| Collision 2 | `joueurs` | Voleurs |
| Collision 3 | `gardes` | Gardes de sécurité |
| Collision 4 | `oeuvres` | Œuvres volables, détectées par la zone de portée du clic gauche |
| Visuelle 2 | `mini_carte` | Marqueurs de la mini-carte (flèche, œuvres, sortie, caméras et leur zone) : seule la caméra de la mini-carte la voit |
| Visuelle 3 | `carte_agrandie` | Marqueur de l'adversaire et étiquettes, ajoutés quand le voleur est sorti |
| Visuelle 20 | `cache_sur_carte` | Voleurs, gardes et plafond : la caméra de la mini-carte l'exclut (GDD : l'adversaire et les gardes n'y apparaissent pas) |

Une œuvre est un Area3D sur la couche 4, que la zone de portée du joueur détecte, avec un
StaticBody3D enfant sur la couche 1 qui empêche de la traverser. Le réglage
`physics/jolt_physics_3d/simulation/areas_detect_static_bodies` reste activé pour qu'une zone puisse
aussi détecter un StaticBody3D ; avec Jolt, une telle zone doit rester `monitorable`.

### Œuvres

Chaque œuvre de `scene_principale.tscn` est une instance de `oeuvre.tscn` placée à son
emplacement, avec le modèle `.glb` en enfant (`Modele`, qui porte l'échelle et la rotation). Son
nom affiché, sa plage de valeur (`ValeurMin`, `ValeurMax`) et son poids sont des propriétés
exportées. Au départ de chaque partie, la valeur est tirée dans sa plage avec la graine de la
partie : les deux joueurs voient donc la même valeur. Quand le voleur local s'approche à moins de
2,5 m, une étiquette affiche le nom et le poids de l'œuvre. Volée, l'œuvre est cachée ; retirée de
l'inventaire (clic droit), elle revient à sa place chez les deux joueurs. Le socle vide
(`24_socle_vide`) est un décor et ne se vole pas.

En revenant dans la zone de sortie (le rectangle vert), le voleur dépose automatiquement les œuvres
qu'il transporte : elles restent dans son butin, mais ne pèsent plus dans son inventaire. L'hôte
décide du dépôt d'après la position validée du voleur. Comme le veut le GDD, le butin, déposé ou
non, ne compte que si le voleur sort du musée avant la fin de la minuterie.

### Niveaux de difficulté

| Niveau | Durée | Caméras de surveillance | Gardes |
|---|---|---|---|
| Débutant | 5 min | Statiques | 1, plus lent (vitesse × 0,6) |
| Normal | 3 min | Statiques | 1 |
| Difficile | 3 min | Balayage de droite à gauche | 2 |
| Xtreme | 2 min | Mouvement aléatoire | 3 |

### Affichage

L'interface est conçue pour une résolution de base de **1920×1080** et mise à l'échelle de la
fenêtre (étirement `canvas_items`, aspect `expand`) ; la fenêtre s'ouvre en 1280×720.

### Multijoueur

L'hôte agit comme serveur (`ENetMultiplayerPeer`, cours 11). `ApparitionJoueurs` (MultiplayerSpawner)
crée `joueur_clovis.tscn` pour l'hôte et `joueur_agnes.tscn` pour l'adversaire, nommés d'après
l'identifiant du pair ; `Joueur._EnterTree` donne l'autorité du voleur à son joueur. Chaque joueur
envoie la position, la rotation et l'animation de son voleur par le MultiplayerSynchronizer
`SynchroJoueur` ; les gardes sont décidés par l'hôte et répliqués de la même façon.

Les actions déterminantes sont **demandées** à l'hôte par un RPC `AnyPeer`. L'hôte vérifie l'auteur
(`GetRemoteSenderId`) et les règles, puis **diffuse** sa décision par un RPC `Authority` exécuté chez
les deux joueurs : vol d'une œuvre et poussée (`Interaction`), immobilisation par une caméra, un garde
ou un coup (`Immobilisation`), retrait d'une œuvre (`Inventaire`), dépôt, sortie et résultat
(`Partie`). Pour cela, `Interaction`, `Inventaire` et `Immobilisation` appartiennent à l'hôte. Si
les deux joueurs tentent de prendre la même œuvre, seul le premier reconnu par l'hôte l'obtient.
La valeur des œuvres est tirée chez chaque joueur avec la même graine, envoyée par l'hôte au départ.

Pour valider une action, l'hôte n'utilise pas directement la position envoyée par le client, mais
une copie qui ne peut pas avancer plus vite qu'à la course (`PositionValidee`, cours 11 : « le
client peut calculer sa position, mais le serveur doit la valider »). Un joueur qui se connecte
après le départ de la partie, ou en trop, est refusé avec un message. Si un joueur se déconnecte
pendant la partie, l'autre la remporte.

### Audio

`GestionnaireAudio` suit le patron du cours 6 : un Autoload de scène avec un lecteur de musique,
une réserve de lecteurs pour les effets (`ReserveLecteurs`) et des sons décrits par des ressources
`SignalSonore` (flux et volume), dans `Jeu/audio/signaux/`. Les musiques passent par le bus
`Musique`, les effets par le bus `Effets`. Les règles du jeu ne jouent aucun son : des composants de
présentation écoutent leurs signaux et appellent le gestionnaire.

- `SonsPartie` : musiques du menu, de la partie et de fin, sortie réussie, alarme des 10 dernières secondes.
- `SonsVoleur` : pas (lecteur 3D en boucle qui suit le voleur), coup de poing, prise, retrait et dépôt
  d'œuvre, entendus par les deux joueurs selon la distance ; détection par une caméra et coup reçu,
  pour le joueur touché seulement.
- `SonsGarde` : alerte quand un garde se met à poursuivre un voleur.
- Les sons de la victoire, du rire et de la prison sont lancés par la chronologie de leur cinématique
  (piste d'appel de méthode) ; celui de la corde est un lecteur 3D attaché à la corde.

## Collaboration

Chaque fonctionnalité est développée dans une branche `feature/<sujet>`, puis intégrée à `develop`
par une demande de fusion révisée par un autre membre. `develop` est fusionnée dans `main` pour les remises.

## Écarts par rapport au GDD

### Commandes

- **Action `liberer_souris` (Échap)** : ajoutée au tableau des commandes pour rendre le curseur
  capturé par la caméra.
- **Clic gauche** : les lignes « Prendre un objet » et « Pousser un autre joueur » du GDD forment une
  seule action `interagir` ; le jeu choisit selon ce qui est à portée.
- **Action `confirmer_sortie` (F)** : voir *Sortie* ci-dessous.

### Niveau et œuvres

- **Plan du musée agrandi** : l'équipe a décidé d'agrandir le plan initial du musée (GDD, annexe 2),
  car la carte n'était pas assez grande. Trois salles sont ajoutées au nord de la salle principale,
  de part et d'autre de la salle des peintures, dans le même style (murs en plâtre, moulures en bois
  foncé, planchers en parquet ou en marbre) :
  - **salle des antiquités** (nord-ouest) : portes vers la salle principale et la salle des peintures ;
  - **salle des trésors** (nord-est) : portes vers la salle principale, la salle des peintures et la
    salle des sculptures ;
  - **salle des sculptures** (est) : portes vers la salle des statues dorées et la salle des trésors.
- **Œuvres ajoutées** : toutes les œuvres de la liste du GDD sont dans le musée. Pour remplir les
  nouvelles salles, l'équipe en a ajouté trois : une **grande statue de Vol-au-Vent** (deuxième
  version, plus grande, de l'annexe 3), **Le Poisson volant** et **Noir profond** (tableaux). Un
  **socle vide** sert de simple décor et ne se vole pas.
- **Valeur et poids des œuvres** : le GDD n'en donne pas. Chaque œuvre a un poids fixe et une valeur tirée
  au hasard dans une plage à chaque partie. Une étiquette affiche le nom et le poids d'une œuvre
  quand on s'en approche, pour aider à « repérer » (GDD p. 7). Une œuvre retirée de l'inventaire
  retourne à sa place dans le musée.
- **Vénus de Milo, Le Cri des Ombres, La Forêt silencieuse, Mémoire d'un océan** : leurs fichiers
  n'avaient jamais été versés dans le dépôt (pour la Vénus, seul un `.gltf` téléchargé sans sa
  géométrie). Ils ont été recréés à la fin du projet par des scripts Python Blender
  (`Blender/oeuvres/scripts/`), dans le style simplifié des autres statues et tableaux.

### Mécaniques

- **Dépôt du butin** : ajouté par l'équipe. En revenant dans la zone de sortie, le voleur dépose
  automatiquement ses œuvres pour libérer son inventaire et repartir voler ; elles restent dans son
  butin, qui ne compte toujours que s'il sort avant la fin de la minuterie.
- **Sortie** : le point d'extraction est aussi le point de départ ; un voleur doit d'abord quitter
  la zone de sortie (marquée en vert) avant de pouvoir sortir. De retour dans la zone, il doit
  confirmer avec l'action `confirmer_sortie` (F), ajoutée aux commandes, pour ne pas quitter le
  musée par accident.
- **Voleur trop chargé** : à partir de 45 lbs transportés (sur 50), le voleur ne peut plus courir ;
  il marche jusqu'à ce qu'il retire ou dépose des œuvres. Le seuil est la propriété
  `PoidsMaximalCourse` du joueur.
- **Délai avant une nouvelle capture par un garde** : le GDD dit qu'un garde ne peut pas capturer le même voleur
  « avant 5 secondes ». Ce délai est compté à partir de la libération du voleur (5 s
  d'immobilisation, puis 5 s de grâce), sans quoi il serait recapturé dès qu'il peut bouger.
- **Délai de grâce des caméras** : pour la même raison, après une détection, une caméra ignore le
  voleur pendant 2 s de plus que les 5 s d'immobilisation (propriété `DelaiGrace`), le temps qu'il
  sorte du rayon. Le GDD ne le prévoyait pas.

### Fin de partie

- **Fin anticipée** : si les deux voleurs sont sortis avant la fin de la minuterie, la partie se
  termine aussitôt, puisqu'il ne reste personne dans le musée.
- **Butins égaux** : si les deux voleurs sortent avec des butins de même valeur, la partie se solde
  par une égalité (cas non prévu par le GDD).
- **Victoire par déconnexion** : comme le prévoit le GDD, le joueur qui reste gagne. L'écran de fin
  l'indique sans cinématique, puisque l'adversaire n'est plus là pour la partie.

### Sons et musiques

- **Musique d'introduction** : c'est la musique du menu principal, qui joue avant la partie.
- **Alarme de fin de minuterie** : elle sonne en boucle pendant les 10 dernières secondes, pour
  prévenir les voleurs encore dans le musée.
- **Sons ajoutés** : la corde, la prison et la victoire accompagnent les cinématiques ; le rire de la
  prison joue aussi pour le voleur sorti qui perd au butin.

## Utilisation de l'intelligence artificielle

L'équipe a utilisé **Claude** (Anthropic : Claude Code dans VS Code et dans l'application de bureau,
modèle Claude Opus 5.5) et, pour un modèle, **ChatGPT** (OpenAI). Chaque intervention dans le code est
détaillée, avec la personne qui l'a demandée, les fichiers touchés et la vérification faite, dans
[`docs/utilisation-ai.md`](docs/utilisation-ai.md). La plupart des commits faits avec l'aide de Claude
portent la mention `Co-Authored-By: Claude`.

| Partie du projet | Outil | Nature de l'aide | Déclaration |
|---|---|---|---|
| Code du jeu : projet, entrées, joueur, caméra, AnimationTree, multijoueur, partie, œuvres, inventaire, sauvegarde, HUD, cinématiques, gardes, mini-carte | Claude Code | Génération du code et des scènes à partir des issues et du GDD, revues de code, corrections et diagnostics ; chaque changement est relu et testé par le membre responsable | [`docs/utilisation-ai.md`](docs/utilisation-ai.md) |
| Intégration audio | Claude Code | Plan d'intégration, extraits de code (copiés par A. Bondar), diagnostic des erreurs ; traitement des enregistrements d'A. De Guise avec FFmpeg (découpe, débruitage, normalisation des volumes) | [`docs/utilisation-ai.md`](docs/utilisation-ai.md) |
| Musée : textures, collisions, nouvelles salles | Claude Code | Scripts Python Blender (UV, cuisson des textures procédurales, nouvelles salles) | [`docs/utilisation-ai.md`](docs/utilisation-ai.md) |
| Modèles de Clovis et d'Agnès | Claude | Script Python Blender pour les maillages et les armatures ; animations faites par l'équipe dans Blender | [`Blender/player/utilisation-ia-personnages.md`](Blender/player/utilisation-ia-personnages.md) |
| Modèle du gardien | Claude | Script Python Blender | [`Blender/gardien/utilisation-ia-garde.md`](Blender/gardien/utilisation-ia-garde.md) |
| Animations du gardien (marche, course, attraper) | Claude Code | Script Python Blender (`Blender/gardien/scripts/animer_garde.py`) : marche et course reprises de Clovis et adaptées, « Attraper » créée ; le repos est fait par l'équipe | [`docs/utilisation-ai.md`](docs/utilisation-ai.md) |
| Modèles des œuvres | Claude Code | Scripts Python Blender, réajustés à la main | [`Blender/oeuvres/Utilisation IA.md`](Blender/oeuvres/Utilisation%20IA.md) |
| Le Poisson volant | Claude | Script Python Blender | [`Blender/oeuvres/utilisation-ia-poisson-volant.md`](Blender/oeuvres/utilisation-ia-poisson-volant.md) |
| Noir profond | ChatGPT | Script Python Blender | [`Blender/oeuvres/utilisation-ia-noir-profond.md`](Blender/oeuvres/utilisation-ia-noir-profond.md) |
| Vénus de Milo, Le Cri des Ombres, La Forêt silencieuse, Mémoire d'un océan | Claude Code | Scripts Python Blender (`Blender/oeuvres/scripts/`) et placement dans le musée | [`docs/utilisation-ai.md`](docs/utilisation-ai.md) |
| Rapprochement du code des notes de cours et nettoyage final (menu en scène, réseau, joueur, sauvegarde JSON, audio en Autoload, cinématiques, gardes, navigation précalculée, mini-carte en marqueurs 3D) | Claude Code | Comparaison du code avec les notes de cours, refactorisation, tests en partie réseau à deux instances | [`docs/utilisation-ai.md`](docs/utilisation-ai.md) |
| Documentation (README, descriptions des demandes de fusion) | Claude Code | Rédaction à partir du code et des décisions de l'équipe, relue par l'équipe | [`docs/utilisation-ai.md`](docs/utilisation-ai.md) |

Aucune donnée personnelle, aucun identifiant et aucune clé d'accès n'a été transmis à ces outils ni versé dans le dépôt.

### Modèles 3D, sons et images

Aucun modèle, son ou image n'a été téléchargé, à part l'icône par défaut de Godot : tout est fait par l'équipe, en partie avec les outils ci-dessus. Les scripts Python de `Blender/` sont des outils de modélisation, hors du jeu ; tous les scripts du jeu sont en C#.

| Ressource | Emplacement | Source | Licence |
|---|---|---|---|
| Musée et ses textures | `Blender/musee/`, `Jeu/assets/modeles/musee/` | Modélisé par l'équipe, salles ajoutées avec des scripts de Claude Code ; textures cuites à partir de nœuds procéduraux de Blender | Travail de l'équipe |
| Clovis, Agnès et le gardien | `Blender/player/`, `Blender/gardien/`, `Jeu/assets/modeles/` | Générés par un script Python de Claude, armatures et animations de l'équipe | Travail de l'équipe |
| Caméra de surveillance | `Blender/camera/` | Modélisée par l'équipe | Travail de l'équipe |
| Œuvres d'art | `Blender/oeuvres/`, `Jeu/assets/modeles/oeuvres/` | Générées par des scripts Python de Claude (Noir profond : ChatGPT), ajustées par l'équipe | Travail de l'équipe |
| Musiques | `Jeu/audio/music/` | Faites par l'équipe | Travail de l'équipe |
| Sons | `Jeu/audio/environment/`, `Jeu/audio/sfx/`, `Jeu/audio/cinematiques/` | Enregistrés par l'équipe ; certains traités avec FFmpeg par Claude Code (découpe, débruitage, volume) | Travail de l'équipe |
| Icône du projet | `Jeu/icon.svg` | Icône par défaut créée par Godot (logo d'Andrea Calabró) | CC BY 4.0 |
