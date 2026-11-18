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
| Ariane De Guise | Projet Godot, InputMap, déplacement du joueur, immobilisation, caméra à la troisième personne |
| Laurianne Loiselle | Modèles, armatures et animations de Clovis, d'Agnès et du gardien (Blender) |
| Galilee Wandji | *À compléter* |

## Lancer le projet

1. Installer **Godot 4.7 .NET** et le **SDK .NET 8** (ou plus récent).
2. Ouvrir `Jeu/project.godot` dans Godot.
3. Lancer la scène principale (F5).

Blender n'est pas nécessaire pour ouvrir le jeu : les modèles sont exportés en `.glb` dans `Jeu/assets/modeles/`.

### Héberger et rejoindre une partie

*À compléter lorsque le menu principal et le multijoueur seront programmés* : un joueur héberge la
partie, l'autre la rejoint en entrant l'adresse IP de l'hôte (GDD, Multijoueur en réseau).

## Commandes

| Action (InputMap) | Touche | Effet |
|---|---|---|
| `deplacer_avant`, `deplacer_arriere`, `deplacer_gauche`, `deplacer_droite` | W, S, A, D | Déplace le joueur |
| `sauter` | Espace | Fait sauter le joueur |
| `courir` | Shift (maintenu) | Fait courir le joueur |
| `basculer_inventaire` | E | Ouvre ou ferme l'inventaire |
| `interagir` | Clic gauche | Prend l'œuvre ou pousse le joueur devant soi |
| `retirer_oeuvre` | Clic droit | Retire l'œuvre sélectionnée (inventaire ouvert) |
| `liberer_souris` | Échap | Rend le curseur ; un clic le capture de nouveau |
| — | Souris | Fait pivoter la caméra |

## Organisation du dépôt

| Emplacement | Contenu |
|---|---|
| `Documents/` | GDD et journal d'utilisation de l'IA |
| `Blender/` | Fichiers sources des modèles 3D (`.blend`) |
| `Jeu/` | Projet Godot (C#) |
| `Jeu/scripts/Entrees/` | Lecture des entrées : noms des actions, entrées du joueur, capture de la souris |
| `Jeu/scripts/Joueur/` | Déplacement, états et immobilisation du joueur |
| `Jeu/scripts/Camera/` | Caméra à la troisième personne |
| `Jeu/scenes/` | Scène principale et scène du joueur |
| `Jeu/assets/modeles/` | Modèles exportés de Blender (`.glb`) |

### Couches de collision

| Couche | Nom | Utilisation |
|---|---|---|
| 1 | `decor` | Murs, sol et objets fixes ; seule couche détectée par la caméra |
| 2 | `joueurs` | Voleurs |
| 3 | `gardes` | Gardes de sécurité |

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

## Utilisation de l'intelligence artificielle

L'équipe a utilisé Claude (Anthropic) ; chaque intervention est détaillée dans les journaux suivants.

| Partie | Outil | Nature de l'aide | Journal |
|---|---|---|---|
| Code du jeu (projet, entrées, joueur, caméra) | Claude Code | Génération du code et des scènes, revues de code, corrections | [`Documents/utilisation-ai.md`](Documents/utilisation-ai.md) |
| Modèles de Clovis et d'Agnès | Claude | Script Python Blender pour les maillages et les armatures ; animations faites par l'équipe | [`Blender/player/utilisation-ia-personnages.md`](Blender/player/utilisation-ia-personnages.md) |
| Modèles des œuvres | Claude Code | Scripts Python Blender, réajustés à la main | [`Blender/oeuvres/Utilisation IA.md`](Blender/oeuvres/Utilisation%20IA.md) |
| Modèle du gardien | Claude | Script Python Blender | `Blender/gardien/utilisation-ia-garde.md` |

### Ressources externes

| Ressource | Source | Licence |
|---|---|---|
| Vénus de Milo | SMK – National Gallery of Denmark, Sketchfab | CC0 1.0 ([`Blender/oeuvres/venus/license.txt`](Blender/oeuvres/venus/license.txt)) |
