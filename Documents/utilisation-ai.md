# Utilisation de l'intelligence artificielle

Journal des travaux réalisés avec l'aide d'un outil d'intelligence artificielle générative,
tenu conformément à la section « Utilisation de l'intelligence artificielle » de l'énoncé du TP2.
Chaque entrée indique l'outil, la tâche, les fichiers touchés et la nature de l'aide obtenue.

---

## 2026-11-17 — Création du projet Godot et déplacement du joueur (issue #23)

- **Outil :** Claude Code (Claude Opus 5.5, Anthropic)
- **Demandé par :** Ariane De Guise
- **Branche :** `feature/deplacement`
- **Références :** GDD, Spécifications → Joueur (p. 9), Comportement en cas d'échec (p. 11), Commandes (p. 12).

### Nature de l'aide

Génération du code et de la configuration, à partir du GDD et de l'énoncé. Le code a été
compilé (`dotnet build`, 0 avertissement) et testé en mode headless dans Godot 4.7.2 :
marche à 3,5 m/s, course à 7 m/s avec Shift, saut avec Espace, immobilisation qui bloque
déplacement et actions puis libère le joueur, refus d'une seconde immobilisation pendant la première.

### Travail réalisé

1. **Projet Godot** dans `Jeu/` : `project.godot` (« Monet, Monet, Monet », C#, Forward Plus),
   `MonetMonetMonet.csproj` (Godot.NET.Sdk 4.7.2, .NET 8), `.gitignore`, `.gitattributes`, `icon.svg`.
2. **InputMap** (`project.godot`, section `[input]`), selon le tableau des commandes du GDD :

   | Action | Touche | Effet |
   |---|---|---|
   | `deplacer_avant` / `deplacer_arriere` / `deplacer_gauche` / `deplacer_droite` | W / S / A / D | Déplace le joueur |
   | `sauter` | Espace | Fait sauter le joueur |
   | `courir` | Shift (maintenu) | Fait courir le joueur |
   | `basculer_inventaire` | E | Ouvre ou ferme l'inventaire |
   | `interagir` | Clic gauche | Prend l'œuvre ou pousse le joueur devant soi |
   | `retirer_oeuvre` | Clic droit | Retire l'œuvre sélectionnée (inventaire ouvert) |

   Les deux lignes « clic gauche » du GDD (prendre, pousser) sont regroupées en une seule
   action `interagir` ; le système d'interaction décidera selon ce qui est à portée.
3. **Scripts C#** :
   - `scripts/Entrees/ActionsEntree.cs` : noms des actions en constantes (aucune chaîne répétée).
   - `scripts/Entrees/EntreesJoueur.cs` : seul composant qui lit l'InputMap ; expose la direction
     et la course, émet des signaux pour sauter, l'inventaire, interagir et retirer une œuvre.
     Propriété `Actif` pour couper toutes les entrées (immobilisation, joueur distant en réseau).
   - `scripts/Joueur/EtatJoueur.cs` : énumération `AuRepos`, `Marche`, `Course`, `EnLAir`, `Immobilise`.
   - `scripts/Joueur/Immobilisation.cs` : immobilisation à durée variable (`Immobiliser(duree)`),
     réutilisable par la poussée (3 s), les caméras (5 s) et les gardes (5 s) ; signaux
     `Debutee` / `Terminee`, propriété `TempsRestant` pour le HUD.
   - `scripts/Joueur/Joueur.cs` : `CharacterBody3D`, déplacement relatif à la caméra,
     vitesses exportées, machine à états avec signal `EtatChange` (pour le futur AnimationTree).
4. **Scènes** :
   - `scenes/Joueur/joueur.tscn` : joueur avec une capsule temporaire (en attendant le modèle Blender).
   - `scenes/scene_principale.tscn` : scène de test (sol, plateforme, caméra fixe temporaire).

### À reprendre par l'équipe

- Remplacer `CameraTemporaire` par la caméra à la troisième personne (issue dédiée).
- Brancher les signaux `InventaireBascule`, `InteractionDemandee` et `RetraitOeuvreDemande`
  lorsque l'inventaire, le vol et la poussée seront programmés.
