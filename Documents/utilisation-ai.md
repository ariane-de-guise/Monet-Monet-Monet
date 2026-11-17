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

---

## 2026-11-17 — Intégration du modèle de Clovis au joueur

- **Outil :** Claude Code (Claude Opus 5.5, Anthropic)
- **Demandé par :** Ariane De Guise
- **Branche :** `feature/deplacement`

### Nature de l'aide

Export et intégration d'un modèle existant. Le modèle, l'armature et les animations sont
le travail de l'équipe (voir `Blender/player/utilisation-ia-personnages.md`) ; l'IA ne les a pas modifiés.

### Travail réalisé

1. **Export** de `Blender/player/Clovis.blend` vers `Jeu/assets/modeles/clovis.glb` avec Blender 5.2
   en ligne de commande (glTF binaire, sans caméra ni lumière, avec les animations Idel, Saut et Voler).
   Le .glb évite d'exiger Blender pour ouvrir le projet. À refaire après chaque modification du .blend :
   Fichier > Exporter > glTF 2.0 (.glb), en décochant caméras et lumières.
2. **Scène du joueur** (`Jeu/scenes/Joueur/joueur.tscn`) : la capsule temporaire est remplacée par le
   modèle `Clovis` sous le nœud `Modele`. Il est tourné de 180° (le personnage regarde vers −Y dans
   Blender, soit +Z dans Godot) et décalé de (−0,49 ; 0 ; 0,033) pour compenser l'armature placée à
   x = −0,5 dans le .blend. La capsule de collision suit la taille du modèle (1,3 m, rayon 0,35 m).
3. **Vérification** : import et lancement sans erreur ; captures en jeu montrant Clovis de dos en
   avançant et de face en reculant, centré sur sa collision.

### À reprendre par l'équipe

- Ramener l'armature à l'origine dans `Clovis.blend` permettrait de retirer le décalage dans la scène.
- Les animations de marche et de course manquent encore pour l'AnimationTree ; « Idel » pourrait être renommée « Repos ».

---

## 2026-11-17 — Corrections issues de la revue de code

- **Outil :** Claude Code (Claude Opus 5.5, Anthropic)
- **Demandé par :** Ariane De Guise
- **Branche :** `feature/deplacement`

### Nature de l'aide

Revue de code de la branche, puis correction de deux points relevés.

### Travail réalisé

1. **Entrées du joueur** (`Jeu/scripts/Entrees/EntreesJoueur.cs`, `Jeu/scripts/Joueur/Joueur.cs`) :
   le booléen `Actif` servait à la fois à l'immobilisation et au futur joueur distant ; la fin d'une
   immobilisation aurait réactivé la lecture du clavier sur la copie de l'adversaire. Il est remplacé par
   `ControleLocal` (exporté, réservé à la couche réseau) et `Suspendues` (réservé au joueur pendant une
   immobilisation) ; les entrées ne sont lues que si les deux le permettent.
2. **Fichier `gitignore` en double** à la racine (sans le point, ignoré par git) : supprimé.
3. **Vérification** : compilation sans avertissement ; test sans fenêtre dans Godot : joueur local
   arrêté puis libéré (0 puis 3,5 m/s), joueur non local toujours inactif après une immobilisation.

---

## 2026-11-17 — Textures et collisions du musée

- **Outil :** Claude Code (Claude Opus 5.5, Anthropic)
- **Demandé par :** Ariane De Guise
- **Branche :** `feature/importMusee`

### Nature de l'aide

Diagnostic de l'import du musée, conversion des textures procédurales et configuration de l'import Godot.

### Travail réalisé

1. **Textures** (`Blender/musee/Musee.blend`, `Blender/musee/Musee.glb`, `Blender/musee/textures/*.png`) :
   les planchers utilisaient des textures procédurales Blender (Checker, Brick, Noise→Bump) et n'avaient
   aucune UV ; le glTF ne peut exporter ni l'un ni l'autre. Ajout d'UV (Smart UV Project) et cuisson
   (bake Cycles) en images : couleur pour les marbres et le parquet, normal map pour la pierre et la roche.
   Les nœuds procéduraux restent dans le `.blend`, débranchés, pour pouvoir recuire.
2. **Modèle du jeu** (`Jeu/assets/modeles/musee/Musee.glb` et les `Musee_*.png` extraits par Godot) :
   réexport avec les textures intégrées.
3. **Collisions** (`Jeu/assets/modeles/musee/Musee.glb.import`) : génération à l'import d'un
   `StaticBody3D` avec forme trimesh pour les huit maillages (planchers, murs, moulures, plafond).
4. **Visibilité** (`Jeu/scenes/scene_principale.tscn`) : le plafond masquait tout l'intérieur depuis la
   caméra temporaire placée au-dessus ; il est masqué (`visible = false`) mais garde sa collision.
5. **Vérification** : réimport sans erreur dans Godot 4.7.2 ; script de contrôle confirmant les textures
   des cinq planchers et un `StaticBody3D` par maillage ; capture en jeu montrant les planchers texturés
   et le joueur posé sur le sol après 3 s.

### À reprendre par l'équipe

- Le damier de la salle principale est cuit sur toute la surface (≈ 22 m) : légèrement flou de près ;
  une texture répétée serait plus nette.
- Réafficher le plafond lorsque la caméra définitive sera à l'intérieur du musée.
