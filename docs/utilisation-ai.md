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

## 2026-11-17 — Caméra à la troisième personne (issue #24)

- **Outil :** Claude Code (Claude Opus 5.5, Anthropic)
- **Demandé par :** Ariane De Guise
- **Branche :** `feature/camera`
- **Référence :** GDD, Spécifications → Caméra du joueur (p. 11).

### Nature de l'aide

Génération du code et des scènes, à partir du GDD et de l'issue #24.

### Travail réalisé

1. **`Jeu/scripts/Camera/CameraTroisiemePersonne.cs`** (nouveau) : caméra placée derrière et
   au-dessus du joueur, en `top_level` pour suivre sa position avec un lissage exponentiel
   (`VitesseSuivi`). Le lacet est porté par le nœud racine et l'inclinaison, bornée de −70° à 30°,
   par `PivotVertical`. Un `SpringArm3D` (sphère de 0,2 m, joueur exclu) rapproche la caméra quand
   un obstacle la sépare du joueur, puis lui rend sa distance normale. Seule la caméra du joueur
   local devient `Current`. Distances, angles, sensibilité et vitesse de suivi sont exportés.
2. **`Jeu/scripts/Entrees/EntreesJoueur.cs`** : nouveau signal `RotationCameraDemandee`, émis pour
   les mouvements de la souris quand le curseur est capturé, uniquement pour le joueur local. La
   caméra reste contrôlable pendant une immobilisation ; le déplacement et les actions restent bloqués.
   `ControleLocal` émet maintenant `ControleLocalChange` pour que la caméra s'active ou se désactive.
3. **`Jeu/scripts/Entrees/CaptureSouris.cs`** (nouveau) : capture le curseur au lancement ; Échap
   le rend, un clic dans la fenêtre le capture de nouveau sans déclencher d'action de jeu.
4. **InputMap** (`Jeu/project.godot`, `ActionsEntree.cs`) : action `liberer_souris` (Échap) ajoutée.
   Elle ne figure pas dans le tableau des commandes du GDD : écart à justifier dans le README.
5. **Scènes** : `scenes/Joueur/joueur.tscn` reçoit `CameraJoueur` → `PivotVertical` → `BrasCamera`
   → `Camera`, qui sert aussi de référence d'orientation au déplacement. `scenes/scene_principale.tscn`
   perd `CameraTemporaire` et gagne deux murs de test (`MurNord`, `MurEst`) et le nœud `CaptureSouris`.

### Vérification

Compilation sans avertissement ; test dans Godot 4.7.2 (fenêtre 640×400) :
- souris capturée, caméra active, distance de 3,5 m au repos ;
- 600 px de souris à 0,15 °/px font pivoter la caméra de 90° ; l'inclinaison est bornée à −70° ;
- en course, la caméra suit le joueur avec un retard de 0,21 m ;
- joueur placé derrière `MurNord` : caméra rapprochée à 0,95 m, du côté du joueur (z = −8,46, mur
  entre −8,25 et −7,75) ; une fois l'obstacle dépassé, distance revenue à 3,49 m ;
- avec `ControleLocal` à faux, la caméra n'est plus active.

### À reprendre par l'équipe

- La couche réseau devra régler `EntreesJoueur.ControleLocal` selon l'autorité de chaque joueur.
- Les murs de test seront remplacés par le musée.
- Ajouter `liberer_souris` au tableau des commandes ou le justifier dans le README.

---

## 2026-11-17 — Caméra rapprochée du personnage

- **Outil :** Claude Code (Claude Opus 5.5, Anthropic)
- **Demandé par :** Ariane De Guise
- **Branche :** `feature/camera`

### Nature de l'aide

Ajustement d'une valeur à la demande de l'équipe.

### Travail réalisé

- `Jeu/scripts/Camera/CameraTroisiemePersonne.cs` : distance normale par défaut de la caméra
  ramenée de 3,5 m à 2,8 m (propriété exportée `Distance`).
- `Jeu/scenes/Joueur/joueur.tscn` : `spring_length` du `BrasCamera` aligné sur 2,8 m.

### Vérification

Compilation sans avertissement ; lancement sans erreur ; distance mesurée en jeu : 2,8 m.

### À reprendre par l'équipe

- La distance reste réglable dans l'inspecteur (`CameraJoueur` → Cadrage → Distance).

---

## 2026-11-17 — Corrections de la revue de la caméra, consignes de revue et README

- **Outil :** Claude Code (Claude Opus 5.5, Anthropic)
- **Demandé par :** Ariane De Guise
- **Branche :** `feature/camera`

### Nature de l'aide

Revue de code de `feature/camera`, correction des deux points relevés, documentation.

### Travail réalisé

1. **Couches de collision** (`Jeu/project.godot`, `Jeu/scenes/Joueur/joueur.tscn`) : couches nommées
   `decor` (1), `joueurs` (2) et `gardes` (3). Le joueur est sur la couche 2 et entre en collision avec
   les trois ; le `BrasCamera` ne détecte que le décor. La caméra ne se colle donc plus au joueur quand
   l'adversaire ou un garde passe derrière lui. L'exclusion du joueur dans
   `CameraTroisiemePersonne.cs` devient inutile et est retirée (`Cible` passe en `Node3D`).
2. **Orientation de départ** (`Jeu/scripts/Camera/CameraTroisiemePersonne.cs`) : la caméra reprend
   le lacet du joueur à l'apparition et se place derrière lui.
   `Jeu/scripts/Joueur/Joueur.cs` : le modèle est orienté en rotation globale, pour rester juste
   quand le joueur apparaît déjà tourné.
3. **`Jeu/AGENTS.md`** : les revues de code ne portent pas sur le dossier `Blender/`.
4. **`README.md`** (nouveau, racine du dépôt) : équipe, lancement, commandes, organisation,
   couches de collision, collaboration, écarts au GDD et utilisation de l'IA.

### Vérification

Compilation sans avertissement ; test dans Godot 4.7.2 avec un joueur tourné de 90° et un adversaire
non local placé entre la caméra et le joueur :
- lacet de la caméra au départ : 90° ;
- adversaire derrière le joueur : caméra à 2,8 m, sans rapprochement ;
- en avançant, le joueur part vers l'avant de la caméra et son modèle est tourné à 90° ;
- derrière `MurNord` : caméra rapprochée à 0,77 m.

### À reprendre par l'équipe

- README : compléter les tâches d'Artemii Bondar et de Galilee Wandji, et la façon d'héberger
  et de rejoindre une partie.
- Les gardes devront être placés sur la couche `gardes` (3) et le décor du musée sur la couche `decor` (1).

---

## 2026-11-17 — Animations des voleurs avec un AnimationTree (#25)

- **Outil :** Claude Code (Claude Opus 5.5, Anthropic)
- **Demandé par :** Ariane De Guise
- **Branche :** `feature/animations-player` (après fusion de `feature/camera`)

### Nature de l'aide

Animations créées par script dans Blender, export des modèles, code généré (script C#, arbre
d'animation, scènes) et tests dans Godot.

### Travail réalisé

1. **`Blender/player/Clovis.blend` et `Blender/player/Agnes.blend`** : les modèles n'avaient que
   repos, saut et voler. Ajout, par un script Python de Blender, de `Marche`, `Course`, `CoupDePoing`
   (bras droit) et `Etourdi` sur le squelette existant. Les noms sont uniformisés entre les deux
   voleurs : `Idel`/`idel` → `Repos`, `Sauter` → `Saut`. Les actions existantes ne sont pas modifiées.
2. **`Jeu/assets/modeles/clovis.glb`** (réexporté) et **`agnes.glb`** (nouveau) : squelette et
   maillage, avec les 7 animations. Leurs `.import` mettent en boucle `Repos`, `Marche`, `Course` et
   `Etourdi`.
3. **`Jeu/scenes/Joueur/Voleurs/arbre_animation_voleur.tres`** (nouveau) : arbre partagé par les
   deux voleurs. Machine à états `Etats` (repos, marche, course, saut, étourdi, fondus de 0,1 à 0,2 s)
   suivie d'un OneShot `CoupDePoing` filtré sur le haut du corps (torse, tête, bras), pour frapper
   sans interrompre les jambes.
4. **`Jeu/scenes/Joueur/Voleurs/clovis.tscn` et `agnes.tscn`** (nouveaux) : modèle centré sur
   l'origine du joueur et `ArbreAnimation` (AnimationTree). Changer de voleur revient à changer la
   scène instanciée sous `Modele/Voleur` dans `joueur.tscn`.
5. **`Jeu/scripts/Joueur/AnimationsVoleur.cs`** (nouveau) : convertit l'`EtatJoueur` en état de
   l'arbre (`EnLAir` → `Saut`, `Immobilise` → `Etourdi`) et déclenche le coup de poing par
   `DonnerCoupDePoing()`. Les propriétés `EtatAffiche` et `NumeroCoup` sont celles qui sont répliquées ;
   seule l'instance qui a l'autorité réseau les modifie.
6. **`Jeu/scenes/Joueur/joueur.tscn`** : instance de `Voleurs/clovis.tscn`, connexion du signal
   `EtatChange` du joueur à `ArbreAnimation`, et `SynchroAnimations` (MultiplayerSynchronizer) qui
   réplique `EtatAffiche` et `NumeroCoup` à chaque changement.

### Vérification

Compilation sans avertissement ; import Godot 4.7.2 sans erreur. Test automatisé (25 vérifications
réussies) : au repos → `Repos`, immobilisation → `Etourdi` puis retour à `Repos`, en l'air → `Saut`,
coup de poing joué et bras droit en mouvement ; une copie non autoritaire ignore son propre état et
affiche les valeurs reçues (course, coup de poing) ; les propriétés répliquées existent ; Agnès passe
par les cinq états et ses jambes bougent en course. Captures de rendu : les deux voleurs sont centrés
et tournés vers l'avant.

### À reprendre par l'équipe

- Les animations créées sont simples : l'équipe peut les retoucher dans Blender et réexporter
  (squelette + maillage, animations « Actions ») sans changer leur nom.
- #29 (clic gauche) : appeler `DonnerCoupDePoing()` sur `Modele/Voleur/ArbreAnimation` au moment de
  la poussée.
- #34 (réseau) : donner l'autorité de chaque joueur à son pair avec
  `SetMultiplayerAuthority(id)` (récursif) et instancier `Voleurs/agnes.tscn` pour le second joueur.
  La position et l'orientation du modèle ne sont pas encore répliquées.
- Les `.blend1` de `Blender/player/` sont suivis par git malgré le `.gitignore` ; ils n'ont pas été
  modifiés.

---

## 2026-11-17 — Boucle du repos saccadée (#25)

- **Outil :** Claude Code (Claude Opus 5.5, Anthropic)
- **Demandé par :** Ariane De Guise
- **Branche :** `feature/animations-player`

### Nature de l'aide

Correction des animations dans Blender et réexport.

### Travail réalisé

- **`Blender/player/Clovis.blend`** : dans `Repos`, les courbes s'arrêtaient à l'image 12 alors que
  l'animation dure jusqu'à 19 ; le bras gauche et le torse restaient figés puis sautaient (~28°) à la
  pose de départ. Chaque courbe se termine maintenant sur la pose de départ.
- **`Blender/player/Clovis.blend` et `Agnes.blend`** : modificateur *Cycles* et action cyclique sur
  `Repos`, `Marche`, `Course` et `Etourdi`, pour que la vitesse soit continue au raccord (plus de
  temps d'arrêt à chaque tour).
- **`Jeu/assets/modeles/clovis.glb` et `agnes.glb`** : réexportés.

### Vérification

Mesure dans les `.glb` : écart de pose début/fin d'au plus 0,03° pour toutes les boucles. Import
Godot 4.7.2 sans erreur ; le test automatisé des animations passe toujours (0 échec).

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

---

## 2026-11-17 — Fusion de develop et nouvelles salles du musée

- **Outil :** Claude Code (Claude Opus 5.5, Anthropic)
- **Demandé par :** Ariane De Guise
- **Branche :** `feature/importMusee`

### Nature de l'aide

Fusion de branche avec résolution de conflits, modélisation de salles par script Blender et documentation.

### Travail réalisé

1. **Fusion de `develop`** : deux conflits résolus.
   - `Jeu/scenes/scene_principale.tscn` : conservation de la version de `develop` (caméra à la
     troisième personne du joueur, `CaptureSouris`), ajout du musée ; la zone de test en CSG (sol,
     plateforme, deux murs), superposée au musée, est retirée.
   - `Documents/utilisation-ai.md` : les entrées des deux branches sont conservées.
2. **Nouvelles salles** (`Blender/musee/Musee.blend`, `Blender/musee/Musee.glb`) : salles des
   antiquités (nord-ouest), des trésors (nord-est) et des sculptures (est), ajoutées par script avec
   les mêmes dimensions que l'existant (murs de 0,3 × 4,5 m, portes de 1,4 × 3 m avec cadre, plinthes,
   corniches et plafond). Cinq portes sont percées dans les murs existants. Chaque salle a son plancher
   et un matériau copié d'une salle existante (parquet, marbre foncé, marbre clair).
3. **Textures** (`Blender/musee/textures/Floor_{Antiquities_Parquet,Treasures_DarkMarble,Sculptures_Marble}_BaseColor.png`
   et les `Jeu/assets/modeles/musee/Musee_*.png` extraits par Godot) : UV et cuisson des nouveaux
   planchers ; les textures des salles existantes sont inchangées.
4. **Import** (`Jeu/assets/modeles/musee/Musee.glb.import`) : collisions générées pour les trois
   nouveaux planchers. `scene_principale.tscn` : index du plafond masqué mis à jour (5 → 8).
5. **README** : décision d'agrandir le plan initial ajoutée aux écarts par rapport au GDD.
6. **Vérification** : compilation C# sans erreur ; réimport Godot 4.7.2 ; script de contrôle
   (texture et collision sur les 11 maillages) ; captures en jeu (portes vues depuis la salle
   principale) et vue de dessus du plan complet.

### À reprendre par l'équipe

- Placer les œuvres, caméras et gardes dans les nouvelles salles, et mettre à jour le plan du GDD.
- Les plinthes du modèle d'origine (et donc des nouvelles salles) sont sous le niveau du plancher
  (z −0,4 à −0,2) : elles ne sont pas visibles.
- Le plafond reste masqué ; à revoir avec l'éclairage intérieur.

---

## 2026-11-17 — Fusion de develop (menu principal) dans feature/importMusee

- **Outil :** Claude Code (Claude Opus 5.5, Anthropic)
- **Demandé par :** Ariane De Guise
- **Branche :** `feature/importMusee`

### Nature de l'aide

Fusion de branche avec résolution de conflit.

### Travail réalisé

1. **`Jeu/scenes/scene_principale.tscn`** : conflit résolu en gardant la scène du musée de la branche
   et en ajoutant le script `MenuPrincipal.cs` de `develop` sur le nœud racine ; la zone de test en
   CSG de `develop` reste retirée.
2. **Plafond du musée** : le masquage avait été retiré lors d'un réenregistrement par l'éditeur ;
   l'équipe a choisi de garder le plafond visible avec la caméra à la troisième personne.
3. **Vérification** : compilation C# sans avertissement ; scène principale chargée dans Godot 4.7.2
   sans erreur ni avertissement.

### À reprendre par l'équipe

- Ajouter un éclairage intérieur : le plafond bloque la lumière du soleil.

---

## 2026-11-17 — Corrections de la revue de feature/importMusee

- **Outil :** Claude Code (Claude Opus 5.5, Anthropic)
- **Demandé par :** Ariane De Guise
- **Branche :** `feature/importMusee`

### Nature de l'aide

Revue de la branche complète, puis correction des deux points relevés (priorité faible).

### Travail réalisé

1. **Plinthes sous le plancher** (`Blender/musee/Musee.blend`, `Blender/musee/Musee.glb`,
   `Jeu/assets/modeles/musee/Musee.glb`) : l'objet `Museum_Trim` avait une transformation parasite
   (échelle verticale 1,128 et décalage de −0,40 m) qui enfonçait les plinthes sous le sol, faisait
   descendre les cadres de portes sous le plancher et faisait traverser le plafond aux corniches. La
   transformation est remise à l'identité : plinthes de 0 à 0,18 m, cadres de 0 à 3 m, corniches de
   4,32 à 4,50 m. Les moulures des nouvelles salles suivent, car elles sont dans le même repère.
2. **Textures en double** (`Jeu/assets/modeles/musee/Musee.glb.import`, suppression des
   `Musee_Floor_*.png` et de leurs `.import`) : les images étaient à la fois dans le `.glb` et extraites
   en PNG. L'import garde maintenant les images intégrées au `.glb`, compressées en Basis Universal
   (`gltf/embedded_image_handling=2`).
3. **Vérification** : réimport Godot 4.7.2 sans erreur (les erreurs « Unrecognized UID » du premier
   passage venaient du cache et ont disparu au second) ; scène principale chargée sans erreur ni
   avertissement ; script de contrôle : texture et collision sur les 11 maillages ; capture de
   l'intérieur montrant plinthes, cadres de portes et corniches.

### À reprendre par l'équipe

- Les PNG cuits restent dans `Blender/musee/textures/` : ce sont les sources du `.blend`.

---

## 2026-11-18 — Caméras de surveillance (issue #30)

- **Outil :** Copilot SDK dans VS Code
- **Modèle :** modèle de session non exposé par l'environnement
- **Demandé par :** Eva-afk
- **Branche :** `develop`

### Nature de l'aide

Génération et intégration de code et de scènes Godot pour les caméras de surveillance, avec ajout
du niveau Xtreme requis par les critères de l'issue.

### Travail réalisé

1. **`Jeu/scripts/Camera/CameraSurveillance.cs`** : activation du rayon et de la détection au
   démarrage; immobilisation du joueur détecté pendant 5 secondes; balayage gauche-droite en mode
   Difficile et orientation aléatoire en mode Xtreme.
2. **`Jeu/scripts/Camera/CameraSurveillance.cs.uid`** : identifiant Godot du nouveau script.
3. **`Jeu/scenes/Camera/camera_surveillance.tscn`** : modèle simple de caméra et zone conique rouge
   transparente, avec sa forme de collision.
4. **`Jeu/scenes/scene_principale.tscn`** : placement de sept caméras dans les salles du musée.
5. **`Jeu/scripts/Menu/MenuPrincipal.cs`** : ajout de Xtreme au choix de difficulté et au tableau
   des meilleurs scores.
6. **`Documents/utilisation-ai.md`** : journalisation de cette intervention.

### Vérification

`dotnet build` réussit sans avertissement ni erreur. Le projet et la scène principale se chargent
dans Godot 4.7.2 en mode headless, sans erreur ni avertissement; `git diff --check` ne signale
aucun problème.

### À valider par l'équipe

- Tester dans l'éditeur Godot que les cônes rouges et les orientations des caméras sont visibles et
  que leurs positions couvrent les zones souhaitées du musée.

---

## 2026-11-18 — Réduction des cônes de surveillance (issue #30)

- **Outil et modèle :** Copilot SDK dans VS Code, gpt-6.1-sol.
- **Demandé par :** Eva-afk.
- **Tâche et branche :** réduire les zones de surveillance qui couvrent trop les salles, sur `develop`.
- **Nature de l'aide :** ajustement de scène et vérification automatisée.

### Fichiers modifiés

- **`Jeu/scenes/Camera/camera_surveillance.tscn`** : rayon au sol réduit de 3,5 m à 1,5 m pour le
  cône rouge et sa collision; hauteur de 4,1 m conservée pour atteindre le sol.
- **`Documents/utilisation-ai.md`** : journalisation de cette intervention.

### Vérification

Un script temporaire exécuté dans Godot 4.7.2 headless vérifie le rayon visuel, les limites des
points de collision, leur alignement et la hauteur conservée. La scène principale démarre sans
erreur ni avertissement; `git diff --check` réussit. Le script temporaire est supprimé après le test.

### À valider par l'équipe

- Parcourir les petites salles dans Godot pour confirmer que les passages autour des cônes sont
  confortables avec le joueur.

---

## 2026-11-18 — Intégration du modèle de caméra de l'équipe (issue #30)

- **Outil et modèle :** Copilot SDK dans VS Code, gpt-6.1-sol; Blender pour l'export.
- **Demandé par :** Eva-afk.
- **Tâche et branche :** remplacer la caméra provisoire par le modèle fourni, sur `develop`.
- **Nature de l'aide :** export du modèle existant et intégration dans la scène Godot.

### Fichiers créés ou modifiés

- **`Jeu/assets/modeles/camera_surveillance.glb`** : export de
  `Blender/camera/CameraSecurite01.blend`, sans modification du fichier source.
- **`Jeu/assets/modeles/camera_surveillance.glb.import`** : configuration d'import Godot du modèle.
- **`Jeu/scenes/Camera/camera_surveillance.tscn`** : remplacement des formes provisoires par les
  deux maillages et les matériaux du modèle de l'équipe, avec échelle et orientation adaptées à
  une fixation au plafond; cônes de 1,5 m conservés.
- **`Documents/utilisation-ai.md`** : journalisation de cette intervention.

### Vérification

Import dans Godot 4.7.2 et démarrage headless de la scène principale sans erreur ni avertissement.
Un script temporaire vérifie que les sept caméras utilisent le GLB fourni, que leurs deux maillages
et leurs matériaux sont présents, et que le rayon des cônes reste de 1,5 m.
Le script temporaire est supprimé après le test. `git diff --check` réussit.

### À valider par l'équipe

- Vérifier visuellement l'échelle et l'orientation du modèle dans le musée.

---

## 2026-11-18 — Fixation murale et visée vers le sol des caméras (issue #30)

- **Outil et modèle :** Copilot SDK dans VS Code, gpt-6.1-sol; Godot et Blender pour la vérification.
- **Demandé par :** Eva-afk.
- **Tâche et branche :** corriger le modèle inversé et installer les caméras aux murs, sur `develop`.
- **Nature de l'aide :** correction des transformations et du placement des scènes.

### Fichiers modifiés

- **`Jeu/scenes/Camera/camera_surveillance.tscn`** : modèle redressé, support mural fixe ajouté,
  pivot de balayage déporté du mur et visée inclinée de 60 degrés vers le sol. Le cône rouge et sa
  collision partent de l'objectif et suivent la même orientation. Leur longueur passe à 5,4 m pour
  atteindre le sol avec cette inclinaison; leur rayon maximal reste de 1,5 m.
- **`Jeu/scenes/scene_principale.tscn`** : sept caméras placées à 3,8 m sur des surfaces murales
  vérifiées par rayons physiques. Balayage limité à 30 degrés dans les salles Préhistoire et
  Peintures pour éviter de traverser les murs voisins; 60 degrés conservés ailleurs.
- **`Documents/utilisation-ai.md`** : journalisation de cette intervention.

### Vérification

Dans Godot 4.7.2 headless, un script temporaire vérifie les sept fixations murales, le modèle
non inversé, l'alignement objectif/cône/collision et l'absence de pénétration du modèle dans le mur.
Pour chacune des cinq orientations testées par caméra, 32 rayons sur le pourtour du cône atteignent
le sol sans traverser de mur. Un rendu temporaire de la scène exportée confirme visuellement
le montage et la visée vers le bas. La scène principale démarre sans erreur ni avertissement et
`git diff --check` réussit. Les scripts et exports de vérification sont supprimés après utilisation.
Le modèle Blender original et son export GLB du jeu ne sont pas modifiés.

### À valider par l'équipe

- Parcourir le musée en partie pour confirmer le confort des passages et le rendu dans Godot.

---

## 2026-11-18 — Annulation du dernier push

- **Outil et modèle :** Copilot SDK dans VS Code; modèle de session non exposé par l'environnement.
- **Demandé par :** Eva-afk.
- **Tâche et branche :** annuler le dernier commit poussé (`2d98cfc`), sur `develop`.
- **Nature de l'aide :** création d'un commit de réversion sans réécriture de l'historique.

### Fichiers modifiés

- **`Jeu/assets/modeles/camera_surveillance.glb`** et **`Jeu/assets/modeles/camera_surveillance.glb.import`** : retrait du modèle de caméra ajouté par le commit annulé.
- **`Jeu/scenes/Camera/camera_surveillance.tscn`** : retrait de la scène de caméra ajoutée par le commit annulé.
- **`Jeu/scenes/scene_principale.tscn`** : retrait des instances de caméra ajoutées par le commit annulé.
- **`Jeu/scripts/Camera/CameraSurveillance.cs`** et **`Jeu/scripts/Camera/CameraSurveillance.cs.uid`** : retrait du script et de son identifiant ajoutés par le commit annulé.
- **`Jeu/scripts/Menu/MenuPrincipal.cs`** : restauration du fichier à son état avant le commit annulé.
- **`Documents/utilisation-ai.md`** : journalisation de cette intervention.

### Vérification

Le commit de réversion `01e1a40` annule le commit `2d98cfc`; `git diff --check` est utilisé avant le push. Aucun test Godot n'est exécuté pour cette annulation.

### À valider par l'équipe

- Vérifier sur `develop` que le jeu retrouve l'état antérieur à l'ajout des caméras.

---

## 2026-11-18 — Restauration locale des caméras (issue #30)

- **Outil et modèle :** Copilot SDK dans VS Code; modèle de session non exposé par l'environnement.
- **Demandé par :** Eva-afk.
- **Tâche et branche :** restaurer localement les changements de caméra pour les publier sur `feature/camera-surveillance`.
- **Nature de l'aide :** réapplication des changements du commit `2d98cfc`, sans création de commit ni push.

### Fichiers restaurés

- **`Jeu/assets/modeles/camera_surveillance.glb`** et **`Jeu/assets/modeles/camera_surveillance.glb.import`** : modèle et configuration d'import.
- **`Jeu/scenes/Camera/camera_surveillance.tscn`** et **`Jeu/scenes/scene_principale.tscn`** : scène et placements des caméras.
- **`Jeu/scripts/Camera/CameraSurveillance.cs`** et **`Jeu/scripts/Camera/CameraSurveillance.cs.uid`** : script de comportement et identifiant.
- **`Jeu/scripts/Menu/MenuPrincipal.cs`** : rétablissement du choix de difficulté Xtreme et de son tableau des scores.
- **`Documents/utilisation-ai.md`** : journalisation de cette intervention.

### Vérification

Les sept fichiers de la fonctionnalité sont restaurés et staged sur `feature/camera-surveillance`. `git diff --cached --check` réussit. Aucun build ni test Godot n'est exécuté.

### À valider par l'équipe

- Réviser les changements, lancer le build et tester dans Godot avant de créer un commit et de pousser la branche.

---

## 2026-11-19 — Publication de la branche des caméras

- **Outil et modèle :** Copilot SDK dans VS Code; modèle de session non exposé par l'environnement; Git et GitHub CLI.
- **Demandé par :** Eva-afk.
- **Tâche et branche :** commiter les changements, pousser `feature/camera-surveillance` et ouvrir une PR vers `develop`.
- **Nature de l'aide :** préparation du commit, publication de la branche et création de la PR; aucun code généré.

### Fichiers inclus dans le commit

- **`Jeu/scenes/Camera/camera_surveillance.tscn`** : mise à jour des identifiants Godot et ajustements du support de caméra et du rayon de détection.
- **`Jeu/scenes/Joueur/Voleurs/arbre_animation_voleur.tres`** : configuration de l'animation de coup et connexion de l'arbre d'animation.
- **`Documents/utilisation-ai.md`** : journalisation des interventions précédentes et de cette publication.

### Vérification

`git diff --check` réussit. Godot n'est pas disponible dans l'environnement; aucun lancement du jeu ni test d'animation n'est exécuté. La présence du commit poussé et de la PR est vérifiée avec GitHub CLI.

### À valider par l'équipe

- Vérifier visuellement les caméras et l'animation de coup dans Godot 4.7 avant la fusion de la PR.

---

## 2026-11-23 — Multijoueur, clic gauche, difficultés, minuterie et fin de partie (issues #34, #29, #32, #33)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** programmer le multijoueur en réseau (#34), le clic gauche (#29), les niveaux de difficulté (#32) ainsi que la minuterie, la sortie et la fin de partie (#33), sur `feature/multijoueur-fin-de-partie`, créée à partir de `develop`.
- **Nature de l'aide :** code et scènes générés, refactorisation du menu principal, documentation.

### Fichiers créés

- **`Jeu/scripts/Reseau/GestionnaireReseau.cs`** : connexion ENet (héberger, rejoindre, fermer) et signaux de connexion et de déconnexion, sans règle de jeu.
- **`Jeu/scripts/Reseau/ApparitionJoueurs.cs`** : MultiplayerSpawner qui fait apparaître chaque voleur (Clovis pour l'hôte, Agnès pour le client) à son point d'apparition, avec l'autorité de son joueur.
- **`Jeu/scripts/Partie/Partie.cs`** : machine à états de la partie ; départ quand deux joueurs sont connectés, minuterie selon la difficulté de l'hôte, sorties et résultat validés par l'hôte, victoire de celui qui reste lorsqu'un joueur se déconnecte.
- **`Jeu/scripts/Partie/Sortie.cs`** : zone d'extraction ; signale à l'hôte le retour d'un voleur qui l'avait quittée.
- **`Jeu/scripts/Partie/ParametresDifficulte.cs`** et **`Jeu/ressources/difficultes/*.tres`** : paramètres de chaque niveau (durée, mode des caméras, nombre et vitesse des gardes).
- **`Jeu/scripts/Partie/NiveauDifficulte.cs`**, **`ModeCameras.cs`**, **`EtatPartie.cs`**, **`ResultatPartie.cs`** : énumérations (l'énumération des niveaux est déplacée du menu et `Facile` devient `Debutant`, comme dans le GDD).
- **`Jeu/scripts/Joueur/Interaction.cs`** : clic gauche ; pousse le joueur à portée, sinon vole l'œuvre à portée ; l'hôte valide la demande et l'applique chez les deux joueurs.
- **`Jeu/scripts/Oeuvres/IOeuvreVolable.cs`** et **`Jeu/scripts/Joueur/IInventaire.cs`** : contrats que les œuvres (#27) et l'inventaire (#28) doivent implémenter.
- **`Jeu/scripts/Interface/EcranFin.cs`** : écran de sortie et de fin de partie, en attendant les cinématiques (#39).

### Fichiers modifiés

- **`Jeu/scenes/scene_principale.tscn`** : nœuds réseau, partie, spawner, points d'apparition, zone de sortie et écran de fin ; le voleur n'est plus placé dans la scène.
- **`Jeu/scenes/Joueur/joueur.tscn`** : synchronisation de la position et de l'orientation, nœud `Interaction` et zone de portée.
- **`Jeu/scripts/Joueur/Joueur.cs`** : déplacement calculé seulement par l'instance qui a l'autorité, état `EstEnJeu`, inventaire optionnel, AnimationTree connecté par le code.
- **`Jeu/scripts/Joueur/Immobilisation.cs`** : `ImmobiliserPourTous`, une immobilisation décidée par l'hôte et appliquée chez les deux joueurs.
- **`Jeu/scripts/Camera/CameraSurveillance.cs`** : mode des caméras lu dans la ressource de difficulté, détection validée par l'hôte, même graine aléatoire chez les deux joueurs.
- **`Jeu/scripts/Entrees/CaptureSouris.cs`** : écoute les signaux de `Partie` et rend le curseur à la sortie et à la fin.
- **`Jeu/scripts/Menu/MenuPrincipal.cs`** : délègue la connexion à `GestionnaireReseau` et le départ à `Partie`, affiche l'adresse IP de l'hôte et un bouton Annuler pendant l'attente ; les noms des niveaux viennent des ressources.
- **`Jeu/project.godot`** : couche de collision `oeuvres` et réglage Jolt `areas_detect_static_bodies`.
- **`README.md`** : instructions pour héberger et rejoindre une partie, organisation, couches et écarts par rapport au GDD.
- **`Documents/utilisation-ai.md`** : journalisation de cette intervention.

### Vérification

- `dotnet build` réussit sans erreur ni avertissement ; l'éditeur Godot 4.7.2 ouvre le projet sans erreur.
- Test automatisé temporaire (retiré avant le commit) : deux instances de Godot sans interface, un hôte et un client sur `127.0.0.1`. Vérifié : départ commun avec la difficulté de l'hôte (Xtreme : 120 s, caméras aléatoires), modèles et autorités des voleurs, poussée (3 s d'immobilisation chez les deux joueurs, deuxième poussée refusée), vol d'une œuvre de test (disparaît chez les deux joueurs), deux demandes de vol de la même œuvre (seule la première est acceptée, l'autre reçoit « Cette œuvre a déjà été volée »), sortie du client, fin de la minuterie (le seul voleur sorti gagne), victoire de l'hôte quand le client se déconnecte et du client quand l'hôte se déconnecte.
- Non vérifié : la partie jouée à la souris et au clavier dans deux fenêtres, l'emplacement visuel de la sortie et des points d'apparition, et le comportement sur deux ordinateurs différents.

### À faire ou à valider par l'équipe

- Placer la zone de sortie et les points d'apparition aux portes d'entrée réelles du musée (actuellement vers `z = 5` dans la salle principale).
- #27 : faire implémenter `IOeuvreVolable` par les œuvres, sur la couche de collision `oeuvres`.
- #28 : faire implémenter `IInventaire` par l'inventaire, l'assigner à la propriété `Inventaire` du joueur et appliquer aussi le retrait d'une œuvre chez les deux joueurs ; afficher le message du signal `VolRefuse`.
- #31 : immobiliser avec `Immobilisation.ImmobiliserPourTous` sur l'hôte et lire `Partie.Parametres` (nombre et vitesse des gardes).
- #36, #37, #39 : écouter les signaux de `Partie` ; `Partie.TempsRestant` pour la minuterie du HUD.

---

## 2026-11-23 — Avertissement de l'étiquette de l'écran de fin

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** corriger l'avertissement « Labels with autowrapping enabled must have a positive custom minimum or maximum width » sur `EcranFin/.../Details`, branche `feature/multijoueur-fin-de-partie`.
- **Nature de l'aide :** correction.
- **Fichiers modifiés :** `Jeu/scenes/scene_principale.tscn` (largeur minimale de 900 px pour l'étiquette `Details`, la même que son conteneur) et `Documents/utilisation-ai.md` (cette entrée).
- **Vérification :** l'avertissement a été signalé par l'éditeur ; la correction n'est pas encore revue dans Godot.

---

## 2026-11-23 — Lancement automatique pour tester le multijoueur

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** ouvrir deux fenêtres depuis Godot pour tester le multijoueur (#34), branche `feature/multijoueur-fin-de-partie`.
- **Nature de l'aide :** code généré et documentation.
- **Fichiers modifiés :** `Jeu/scripts/Menu/MenuPrincipal.cs` (en version de débogage, les arguments `--heberger`, `--rejoindre` et `--difficulte=` lancent la partie sans les boutons), `README.md` (configuration des deux instances) et `Documents/utilisation-ai.md` (cette entrée).
- **Vérification :** `dotnet build` réussit ; deux instances sans interface lancées avec `-- --heberger --difficulte=xtreme` et `-- --rejoindre` démarrent toutes deux la partie en Xtreme.
- **À valider :** la configuration « Personnaliser l'exécution des instances » se fait dans l'éditeur de chaque membre (elle n'est pas versionnée).

---

## 2026-11-23 — Retrait du lancement automatique

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** retirer les arguments `--heberger`, `--rejoindre` et `--difficulte=` ajoutés à l'entrée précédente ; on garde seulement l'ouverture de deux fenêtres par l'éditeur. Branche `feature/multijoueur-fin-de-partie`.
- **Nature de l'aide :** retrait de code.
- **Fichiers modifiés :** `Jeu/scripts/Menu/MenuPrincipal.cs` et `README.md` (retour à leur état d'avant le commit `cb4a883`), `Documents/utilisation-ai.md` (cette entrée).
- **Vérification :** `dotnet build` réussit.

---

## 2026-11-23 — Confirmation de la sortie du musée (issue #33)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** demander une confirmation avant de quitter le musée, pour éviter une sortie par accident en repassant dans la zone verte ; branche `feature/multijoueur-fin-de-partie`.
- **Nature de l'aide :** code généré et documentation.

### Fichiers créés ou modifiés

- **`Jeu/project.godot`** et **`Jeu/scripts/Entrees/ActionsEntree.cs`** : nouvelle action `confirmer_sortie` (F).
- **`Jeu/scripts/Entrees/EntreesJoueur.cs`** : signal `SortieDemandee` émis par cette action.
- **`Jeu/scripts/Partie/Sortie.cs`** : la zone ne déclenche plus la sortie ; elle signale au joueur local qu'il peut sortir (`InviteSortieChangee`) et indique à l'hôte si un voleur peut sortir (`PeutSortir`).
- **`Jeu/scripts/Partie/Partie.cs`** : la touche du joueur local envoie une demande de sortie à l'hôte, qui la valide avant d'appliquer la sortie.
- **`Jeu/scripts/Interface/InviteSortie.cs`** et **`Jeu/scenes/scene_principale.tscn`** : invite « Appuie sur F pour t'échapper avec ton butin » en bas de l'écran.
- **`README.md`** : commande `confirmer_sortie` et écart par rapport au GDD.
- **`Documents/utilisation-ai.md`** : cette entrée.

### Vérification

`dotnet build` réussit sans avertissement. Test temporaire à deux instances sans interface (retiré ensuite) : F au départ est refusé ; revenir dans la zone affiche seulement l'invite, sans faire sortir ; quitter la zone cache l'invite ; F dans la zone fait sortir le client, ce que l'hôte voit aussi. Non vérifié : l'apparence de l'invite à l'écran.

---

## 2026-11-23 — Mise à l'échelle de l'interface

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** le menu principal dépassait la fenêtre par défaut (1152×648) ; branche `feature/multijoueur-fin-de-partie`.
- **Nature de l'aide :** configuration du projet.
- **Fichiers modifiés :** `Jeu/project.godot` (résolution de base 1920×1080, fenêtre de 1280×720, étirement `canvas_items` avec l'aspect `expand` : l'interface est réduite proportionnellement à la taille de la fenêtre) et `Documents/utilisation-ai.md` (cette entrée).
- **Vérification :** capture du menu dans une fenêtre de 1152×648 : tout le menu est visible, du titre au bouton « TABLEAU DES BUTINS ».

---

## 2026-11-23 — Mise à jour du README

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** remettre le README à jour après les derniers changements ; branche `feature/multijoueur-fin-de-partie`.
- **Nature de l'aide :** documentation.
- **Fichiers modifiés :** `README.md` (menu de l'éditeur pour ouvrir deux instances, invite de sortie, section « Affichage » sur la mise à l'échelle, sortie confirmée avec F dans la section « Multijoueur ») et `Documents/utilisation-ai.md` (cette entrée).
- **Vérification :** relecture du README par rapport au code de la branche.

---

## 2026-11-23 — Corrections de la revue du projet (caméras et portée du clic gauche)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** corriger les deux problèmes moyens de la revue du projet complet ; branche `feature/multijoueur-fin-de-partie`.
- **Nature de l'aide :** revue de code, puis corrections.

### Fichiers modifiés

- **`Jeu/scripts/Camera/CameraSurveillance.cs`** : l'hôte vérifie le contenu du cône à chaque image physique au lieu de réagir seulement à l'entrée d'un voleur. Un voleur resté dans le cône, ou entré pendant une autre immobilisation, est donc détecté. Après une détection, un délai de grâce exporté (`DelaiGrace`, 2 s) lui laisse le temps de sortir du cône. Ajout du commentaire de classe.
- **`Jeu/scenes/Joueur/joueur.tscn`** : la zone de portée du clic gauche devient une capsule verticale (rayon 0,8 m, de 0 à 3 m de haut) pour atteindre les tableaux accrochés au mur.
- **`Jeu/scripts/Joueur/Interaction.cs`** : l'hôte valide la portée avec la distance horizontale, et la portée maximale tient compte des capsules.
- **`Documents/utilisation-ai.md`** : cette entrée.

### Vérification

`dotnet build` réussit sans avertissement. Test temporaire à deux instances sans interface (retiré ensuite) : un tableau de test à 2,4 m de haut, à 0,9 m devant le client, est volé ; le client placé dans le cône de la caméra principale est immobilisé à 2,6 s, libéré à 7,6 s, puis immobilisé de nouveau à 9,6 s, à la fin du délai de grâce.

### À valider par l'équipe

- Ajuster `DelaiGrace` en jouant si 2 s est trop court ou trop long.
- Les quatre problèmes faibles de la revue restent ouverts : sortie confirmée trop tôt ignorée sans message, client bloqué s'il se connecte après la fin de la partie, meilleur score « Facile » non relu après le renommage en `debutant`, positions des voleurs envoyées par chaque client sans contrôle de l'hôte.

---

## 2026-11-23 — Corrections de la revue du projet (problèmes faibles)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** corriger les quatre problèmes faibles de la revue du projet complet ; branche `feature/multijoueur-fin-de-partie`.
- **Nature de l'aide :** corrections et documentation.

### Fichiers créés ou modifiés

- **`Jeu/scripts/Reseau/PositionValidee.cs`** (nouveau) et **`Jeu/scenes/Joueur/joueur.tscn`** : position du voleur limitée à 1,5 fois la vitesse de course ; l'hôte s'en sert pour valider le vol, la poussée et la sortie, ce qui neutralise une téléportation envoyée par un client modifié.
- **`Jeu/scripts/Joueur/Joueur.cs`** : référence vers cette position validée.
- **`Jeu/scripts/Joueur/Interaction.cs`** : portée mesurée depuis les positions validées.
- **`Jeu/scripts/Partie/Sortie.cs`** et **`Jeu/scenes/scene_principale.tscn`** : la sortie est validée avec la position validée et une marge exportée (`MargeValidation`, 0,75 m) autour de la boîte, au lieu du chevauchement exact de la copie du voleur chez l'hôte, qui a un léger retard.
- **`Jeu/scripts/Reseau/GestionnaireReseau.cs`** : `Expulser` déconnecte un joueur à l'image suivante ; l'hôte accepte une connexion de plus pour pouvoir refuser aussitôt un joueur de trop, au lieu de le laisser attendre le délai d'ENet.
- **`Jeu/scripts/Partie/Partie.cs`** : refus des joueurs arrivés après le départ ou en trop ; la déconnexion d'un joueur refusé ne termine plus la partie ; un client refusé avant le départ revient à un menu propre (voleurs reçus retirés).
- **`Jeu/scripts/Menu/MenuPrincipal.cs`** : message expliquant le refus ; le niveau Débutant garde la clé de sauvegarde `facile`, pour relire les meilleurs scores déjà enregistrés.
- **`README.md`** et **`Documents/utilisation-ai.md`** : documentation et cette entrée.

### Vérification

`dotnet build` réussit sans avertissement ; l'éditeur s'ouvre sans erreur. Tests temporaires sans interface (retirés ensuite) :
- avec trois instances : F juste après une téléportation de 12 m dans la zone est refusé, puis accepté 2 s plus tard ; un troisième joueur qui se connecte pendant la partie est déconnecté aussitôt, revient au menu sans voleur avec le message de refus, et la partie des deux autres continue, sans erreur ENet chez l'hôte ;
- avec deux instances : la poussée immobilise toujours 3 s, et la déconnexion du vrai adversaire donne toujours la victoire à l'hôte.

Non vérifié : la sortie confirmée juste en entrant dans la zone avec une vraie latence réseau (la marge n'a pas été mesurée sur deux ordinateurs).

---

## 2026-11-23 — Simplification du code selon les notes de cours

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** simplifier le code et le rapprocher des patrons des notes de cours (cours 2, 3, 4, 6, 10, 11 et 12, énoncé du TP2) ; branche `feature/multijoueur-fin-de-partie`.
- **Nature de l'aide :** refactorisation et documentation. Le comportement du jeu ne change pas, sauf la façon de refuser un joueur arrivé en retard.

### Changements

- **`Jeu/scripts/Reseau/GestionnaireReseau.cs`** et **`Jeu/project.godot`** : le gestionnaire réseau devient un Autoload avec une propriété `Instance`, comme le `NetworkManager` et le `GameManager` du cours ; `Heberger` et `Rejoindre` suivent la forme `Host` et `Join` du cours 11. La méthode `Expulser` est retirée.
- **`Jeu/scripts/Partie/Partie.cs`** : abonnements au gestionnaire réseau dans `_Ready` et désabonnements dans `_ExitTree` (cours 4) ; un joueur arrivé en retard reçoit un refus par RPC et se déconnecte lui-même, ce qui évite les erreurs ENet que causait la déconnexion forcée par l'hôte ; calcul du gagnant regroupé dans `DeterminerGagnant`.
- **`Jeu/scripts/Joueur/Joueur.cs`** : `QuitterMusee` et `Figer`, déplacés de `Partie` vers le joueur.
- **`Jeu/scripts/Joueur/Interaction.cs`** : recherche de la cible la plus proche regroupée ; portée validée par une valeur exportée (`PorteeValidation`) au lieu d'un calcul sur la forme de la zone ; refus envoyés par RPC comme les confirmations.
- **`Jeu/scripts/Reseau/ApparitionJoueurs.cs`**, **`Jeu/scripts/Partie/Sortie.cs`**, **`Jeu/scripts/Reseau/PositionValidee.cs`**, **`Jeu/scripts/Interface/EcranFin.cs`**, **`Jeu/scripts/Interface/InviteSortie.cs`** : code raccourci, désabonnements inutiles retirés (les nœuds de la même scène disparaissent ensemble).
- **`Jeu/scripts/Joueur/Immobilisation.cs`**, **`IInventaire.cs`**, **`IOeuvreVolable.cs`**, **`EtatPartie.cs`**, **`ModeCameras.cs`** : commentaires réduits à ce que le code ne dit pas déjà (énoncé du TP2).
- **`Jeu/scripts/Menu/MenuPrincipal.cs`** : utilise `GestionnaireReseau.Instance` ; le reste du menu n'a pas été modifié.
- **`Jeu/scenes/scene_principale.tscn`** et **`Jeu/scenes/Joueur/joueur.tscn`** : nœud `GestionnaireReseau` retiré de la scène ; commandes du joueur désactivées par défaut.
- **`README.md`** et **`Documents/utilisation-ai.md`** : documentation et cette entrée.

Au total : 241 lignes ajoutées et 563 retirées dans les scripts et les scènes.

### Vérification

`dotnet build` réussit sans avertissement ; l'éditeur s'ouvre sans erreur. Tests temporaires sans interface (retirés ensuite) :
- avec trois instances : difficulté Xtreme de l'hôte, Clovis et Agnès, poussée (3 s), vol, deux demandes pour la même œuvre (la seconde refusée), sortie confirmée avec F, fin de la minuterie (le seul voleur sorti gagne) ; un troisième joueur arrivé pendant la partie est refusé avec un message, sans erreur chez l'hôte ;
- avec deux instances : la déconnexion du client donne la victoire à l'hôte, et inversement.

### À valider par l'équipe

- Le menu principal (#35) et les caméras de surveillance (#30) n'ont pas été réécrits : leur style diffère encore un peu du reste (menu construit dans le code).

---

## 2026-11-23 — Correction : animations du client figées

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** les animations ne fonctionnaient plus ; branche `feature/multijoueur-fin-de-partie`.
- **Nature de l'aide :** correction d'une régression introduite par la simplification précédente.
- **Cause :** dans `ApparitionJoueurs.CreerJoueur`, l'autorité réseau était donnée au voleur avant le remplacement de son modèle (Clovis ou Agnès). `SetMultiplayerAuthority` ne s'applique qu'aux enfants déjà présents : l'AnimationTree du nouveau modèle gardait l'autorité de l'hôte, donc le client ne changeait jamais son animation (ni le coup de poing).
- **Fichiers modifiés :** `Jeu/scripts/Reseau/ApparitionJoueurs.cs` (le modèle est remplacé avant de donner l'autorité, avec un commentaire qui l'explique) et `Documents/utilisation-ai.md` (cette entrée).
- **Vérification :** `dotnet build` réussit sans avertissement. Test temporaire à deux instances sans interface (retiré ensuite) : quand les deux voleurs avancent, l'AnimationTree joue « Marche » pour chacun, chez l'hôte comme chez le client. Avant la correction, le voleur du client restait sur « Repos ».

---

## 2026-11-23 — Structure du système d'inventaire (issue #28)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Eva Beaulieu (Eva-afk).
- **Tâche et branche :** structure de base de l'inventaire (issue #28), sans programmer les œuvres
  (issue #27, faite par une autre membre) ; travail laissé non commité sur `feature/camera-surveillance`.
- **Nature de l'aide :** code généré (scripts C# et scènes), d'après le README, le GDD (p. 7, 9, 11, 12) et l'issue.

### Fichiers créés ou modifiés

- **`Jeu/scripts/Inventaire/DonneesOeuvre.cs`** (+ `.uid`) : ressource (nom, poids, valeur) qui sert de point de branchement avec les œuvres.
- **`Jeu/scripts/Inventaire/Inventaire.cs`** (+ `.uid`) : contenu limité à 50 lbs, ajout refusé si trop lourd, retrait de l'œuvre sélectionnée au clic droit (inventaire ouvert), ouverture avec E et signaux `ContenuChange`, `OeuvreAjoutee`, `OeuvreRetiree`, `AjoutRefuse`, `SelectionChange`, `OuvertureChange`.
- **`Jeu/scripts/Inventaire/InterfaceInventaire.cs`** (+ `.uid`) : affichage des œuvres, de l'espace restant et du butin ; l'œuvre survolée devient la sélection ; visible seulement pour le joueur local.
- **`Jeu/scripts/Inventaire/AvisInventairePlein.cs`** (+ `.uid`) : message « Inventaire plein » affiché pendant une durée exportée.
- **`Jeu/scenes/Interface/interface_inventaire.tscn`** : scène de l'interface de l'inventaire et de l'avis.
- **`Jeu/scenes/Joueur/joueur.tscn`** : ajout des nœuds `Inventaire` et `InterfaceInventaire`.
- **`Jeu/scenes/scene_principale.tscn`** : connexion du signal `OuvertureChange` de l'inventaire à `CaptureSouris`.
- **`Jeu/scripts/Entrees/CaptureSouris.cs`** : le curseur est libéré pendant que l'inventaire est ouvert et un clic ne le recapture pas.
- **`Documents/utilisation-ai.md`** : journalisation de cette intervention.

### Vérification

`dotnet build` réussit sans avertissement ni erreur. Godot 4.7.2 en mode headless importe le projet et lance la scène principale sans erreur. Un script de test temporaire (supprimé ensuite) a vérifié : refus d'une œuvre trop lourde avec `AjoutRefuse` et affichage de l'avis, clic droit ignoré inventaire fermé, retrait de l'œuvre sélectionnée inventaire ouvert, émission de `ContenuChange`, mise à jour de l'interface (« Espace restant : 5 / 50 lbs »). Aucun test manuel à la souris dans l'éditeur.

### À faire ou à valider par l'équipe

- Tester dans Godot à la souris : ouverture avec E, survol pour sélectionner, clic droit pour retirer.
- Issue #27/#29 : chaque œuvre porte une `DonneesOeuvre` et le clic gauche appelle `Inventaire.Ajouter` ; l'œuvre reste en place si la méthode renvoie faux. Écouter `OeuvreRetiree` pour replacer l'œuvre dans le musée.
- Le clic gauche (`interagir`) reste actif pendant que l'inventaire est ouvert : à décider dans l'issue #29.
- Multijoueur (issue #34) : l'hôte devra valider les ajouts ; HUD (#37) et fin de partie (#33) peuvent lire `EspaceRestant`, `ValeurTotale` et appeler `Vider`.
- Déplacer ce travail sur une branche `feature/inventaire` avant de commiter.

---

## 2026-11-24 — Agrandissement du panneau d'inventaire (issue #28)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Eva Beaulieu (Eva-afk).
- **Tâche et branche :** agrandir le panneau de l'inventaire à environ 50 % de l'écran, toujours centré ; travail non commité sur `feature/camera-surveillance`.
- **Nature de l'aide :** modification du code et de la scène générés à l'intervention précédente.

### Fichiers modifiés

- **`Jeu/scenes/Interface/interface_inventaire.tscn`** : le cadre est ancré de 15 % à 85 % de l'écran (70 % × 70 %, environ la moitié de la surface) et reste centré ; polices agrandies ; liste placée dans un `ScrollContainer` qui défile à la molette.
- **`Jeu/scripts/Inventaire/InterfaceInventaire.cs`** : police et marges des lignes agrandies ; le survol ne sélectionne que les lignes visibles de la liste.
- **`Documents/utilisation-ai.md`** : journalisation de cette intervention.

### Vérification

`dotnet build` réussit sans avertissement ni erreur. Une exécution fenêtrée temporaire de Godot 4.7.2 (script supprimé ensuite) a capturé le panneau ouvert, d'une taille de 806 × 454 dans une fenêtre de 1152 × 648, et des événements de souris simulés ont confirmé : le survol sélectionne la ligne, le clic droit sur une ligne retire l'œuvre et la molette fait défiler la liste.

### À faire ou à valider par l'équipe

- Vérifier le rendu en plein écran (1920 × 1080) et ajuster les tailles de police au besoin.

---

## 2026-11-24 — Fusion de develop dans feature/inventaire et adaptation de l'inventaire (issue #28)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Eva Beaulieu (Eva-afk).
- **Tâche et branche :** résoudre les conflits de la fusion de `develop` dans `feature/inventaire` ; fusion laissée non commitée.
- **Nature de l'aide :** résolution de conflits et adaptation du code de l'inventaire aux contrats ajoutés dans `develop` (`IInventaire`, `IOeuvreVolable`, `Interaction`, apparition des joueurs en réseau).

### Fichiers modifiés

- **`Documents/utilisation-ai.md`** : entrées de `develop` conservées, entrées de l'inventaire placées après, puis cette entrée.
- **`Jeu/scenes/scene_principale.tscn`** : version de `develop` (le voleur n'est plus dans la scène) ; la connexion statique vers `Joueur/Inventaire` est retirée et `CaptureSouris` reçoit le nœud `Joueurs`.
- **`Jeu/scenes/Joueur/joueur.tscn`** : nœuds des deux branches ; la propriété `Inventaire` du joueur pointe vers le nœud `Inventaire` ; l'interface reçoit le nœud `Interaction`.
- **`Jeu/scripts/Entrees/CaptureSouris.cs`** : méthodes des deux branches ; se branche à l'inventaire de chaque voleur qui apparaît (`ChildEnteredTree` du nœud `Joueurs`).
- **`Jeu/scripts/Inventaire/Inventaire.cs`** : implémente `IInventaire` ; contient des `IOeuvreVolable` (poids et valeur entiers) ; le retrait au clic droit est appliqué chez tous les peers par un RPC du joueur qui contrôle le voleur ; le signal `AjoutRefuse` est retiré, car l'hôte refuse le vol avant l'ajout.
- **`Jeu/scripts/Inventaire/AvisVol.cs`** (renommé depuis `AvisInventairePlein.cs`) : affiche le message du signal `Interaction.VolRefuse` (« Inventaire plein » ou « Cette œuvre a déjà été volée »).
- **`Jeu/scripts/Inventaire/InterfaceInventaire.cs`** et **`Jeu/scenes/Interface/interface_inventaire.tscn`** : affichage des `IOeuvreVolable` et branchement de l'avis à `Interaction.VolRefuse`.
- **`Jeu/scripts/Inventaire/DonneesOeuvre.cs`** (+ `.uid`) : supprimé, remplacé par `IOeuvreVolable` de `develop`.

### Vérification

`dotnet build` réussit sans avertissement ni erreur ; Godot 4.7.2 importe le projet et lance la scène principale sans erreur. Tests temporaires (supprimés ensuite) : test sans interface d'un voleur (capacité, avis « Inventaire plein », clic droit ignoré inventaire fermé, retrait inventaire ouvert, affichage) ; test réseau à deux instances sans interface (hôte et client sur `127.0.0.1`) : le retrait fait au clic droit par le client est appliqué chez les deux joueurs, et une demande de retrait de l'hôte sur le voleur du client est ignorée.

### À faire ou à valider par l'équipe

- Tester à la souris dans deux fenêtres : ouverture avec E, survol, clic droit, avis lors d'un vol refusé.
- #27 : les œuvres implémentent `IOeuvreVolable` ; le nom affiché est le nom du nœud de l'œuvre (ajouter un `Nom` à l'interface si un autre texte est voulu) ; écouter `Inventaire.OeuvreRetiree` pour replacer l'œuvre retirée dans le musée.
- L'inventaire reste ouvert si le joueur sort ou si la partie se termine pendant qu'il est ouvert ; à fermer au besoin avec `Inventaire.Fermer`.

---

## 2026-11-24 — Retrait de l'inventaire validé par l'hôte (issue #28)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Eva Beaulieu (Eva-afk).
- **Tâche et branche :** faire suivre à l'inventaire les mêmes règles réseau que les autres actions du voleur (`Interaction`, `Partie`, `Immobilisation`) ; `feature/inventaire`, fusion de `develop` toujours non commitée.
- **Nature de l'aide :** correction du code réseau de l'inventaire.

### Fichiers modifiés

- **`Jeu/scripts/Inventaire/Inventaire.cs`** : le clic droit n'envoie plus le retrait directement à tous les peers. Comme pour le vol et la poussée, le joueur local envoie `DemanderRetrait` à l'hôte ; l'hôte vérifie que la demande vient du joueur qui contrôle ce voleur, que le voleur est en jeu et non immobilisé et que l'œuvre est dans l'inventaire, puis envoie `ConfirmerRetrait` à tous les peers, qui l'acceptent seulement s'il vient de l'hôte. Ajout de la référence exportée `Joueur`.
- **`Jeu/scenes/Joueur/joueur.tscn`** : assignation de la propriété `Joueur` du nœud `Inventaire`.
- **`Documents/utilisation-ai.md`** : journalisation de cette intervention.

### Vérification

`dotnet build` réussit sans avertissement ni erreur. Test réseau temporaire à deux instances sans interface (hôte et client sur `127.0.0.1`, supprimé ensuite) : retrait du client accepté chez les deux joueurs ; retrait de l'hôte sur son propre voleur accepté ; demande de l'hôte sur le voleur du client refusée ; fausse confirmation envoyée par le client ignorée ; demande envoyée par un client immobilisé refusée par l'hôte.

### À valider par l'équipe

- L'ouverture de l'inventaire reste locale (aucune décision de jeu) : l'hôte ne vérifie donc pas que l'inventaire est ouvert lors d'un retrait.

---

## 2026-11-24 — Demande de fusion de feature/inventaire vers develop (issue #28)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; Git et GitHub CLI.
- **Demandé par :** Eva Beaulieu (Eva-afk).
- **Tâche et branche :** ouvrir une demande de fusion de `feature/inventaire` vers `develop`.
- **Nature de l'aide :** rédaction de la description de la demande de fusion et publication ; aucun code généré.
- **Fichiers modifiés :** `Documents/utilisation-ai.md` (cette entrée).
- **Vérification :** la branche contient la fusion de `develop` (`22d57fc`) ; `dotnet build` réussit sans avertissement ni erreur avant l'ouverture de la demande.
- **À valider par l'équipe :** révision de la demande par un autre membre et test à la souris dans deux fenêtres avant la fusion.

---

## 2026-11-24 — Sauvegarde du meilleur score par niveau de difficulté (issue #36)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Eva Beaulieu (Eva-afk).
- **Tâche et branche :** implémenter l'issue #36 (GDD p. 6 et p. 10) ; `feature/sauvegarde-meilleur-score`.
- **Nature de l'aide :** code généré et réorganisation du code existant (la lecture et l'écriture du classement étaient déjà dans le menu, mais aucun score n'était enregistré).

### Fichiers créés ou modifiés

- **`Jeu/scripts/Partie/Classement.cs`** (+ `.uid`, créés) : gère seul le fichier `user://classement.cfg` (même section et mêmes clés qu'avant, dont « facile » pour Débutant). Écoute `Partie.JoueurLocalSorti` et enregistre la valeur du butin si elle dépasse le record du niveau joué ; relit le fichier avant d'écrire pour ne pas écraser le record d'une autre instance ; émet `MeilleurScoreChange`.
- **`Jeu/scripts/Menu/MenuPrincipal.cs`** : la lecture et l'écriture du fichier sont retirées ; le tableau des butins lit les records dans `Classement` (propriété exportée) et se met à jour sur son signal ; le montant est suivi de « $ ».
- **`Jeu/scenes/scene_principale.tscn`** : ajout du nœud `Classement` (relié à `Partie`) et assignation de la propriété `Classement` du menu.
- **`Documents/utilisation-ai.md`** : cette entrée.

### Vérification

`dotnet build` réussit sans avertissement ni erreur ; Godot 4.7.2 ouvre le projet sans erreur. Test temporaire sans interface (supprimé ensuite, ainsi que le fichier de score qu'il a créé) : départ en Difficile puis sortie du voleur local avec 500 $ → record enregistré ; un score de 300 $ est refusé ; au lancement suivant, le record est relu et le tableau des butins du menu affiche « Difficile : 500 $ ».

### À faire ou à valider par l'équipe

- Tester une vraie partie à deux fenêtres : chaque joueur enregistre son propre score sur son ordinateur quand il sort.
- Un voleur qui ne sort pas (minuterie écoulée, adversaire déconnecté) n'enregistre rien, conformément au GDD p. 6 (œuvres perdues).
- L'écran de fin n'annonce pas encore un nouveau record ; il peut écouter `Classement.MeilleurScoreChange` au besoin.

---

## 2026-11-24 — HUD (issue #37) et cinématiques (issue #39)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** créer le HUD (#37) et les cinématiques (#39) d'après le GDD (p. 6, 10, 12 et annexe 1) et le cours 6 (« Audio, animation et cinématiques ») ; travail fait dans le worktree `claude/taches-assignees-77b199`, partant de `develop`, non commité.
- **Nature de l'aide :** génération du code, des scènes et des animations ; documentation.

### Architecture (cours 6)

- **État du jeu centralisé :** l'Autoload `GestionnaireJeu` est le seul propriétaire de l'`EtatJeu` local (`Jeu` ou `Cinematique`), comme le `GameManager` du cours. `EntreesJoueur`, le HUD et le bandeau de fin le consultent ou écoutent son signal ; aucun booléen « en cinématique » n'est ajouté au joueur.
- **Composant dédié :** `ControleurCinematiques`, comme le `CutsceneController` du cours, ne fait qu'orchestrer : il passe l'état en cinématique, lance la chronologie, attend `AnimationFinished`, puis rend le contrôle. Il choisit la cinématique selon les signaux de `Partie`.
- **Une cinématique, une scène :** chaque cinématique a son `AnimationPlayer` (pistes de propriétés pour la caméra, la corde, l'étoile, les barreaux et les gyrophares ; pistes d'appel de méthode pour les poses du voleur) et, au besoin, sa `Camera3D`. Les minutages sont dans la chronologie, pas dans le code.
- **Doublure :** les cinématiques animent une copie du voleur (`Joueur.CreerDoublure`), sans physique ni réseau, pendant que le vrai modèle est caché.

### Fichiers créés

- **`Jeu/scripts/Cinematiques/EtatJeu.cs`** et **`GestionnaireJeu.cs`** : état de contrôle local et son Autoload (enregistré dans `project.godot`).
- **`Jeu/scripts/Cinematiques/ControleurCinematiques.cs`** : déclenche les cinématiques ; celles du voleur local se jouent l'une après l'autre, celles de l'adversaire en même temps sans retirer le contrôle.
- **`Jeu/scripts/Cinematiques/SensCorde.cs`**, **`CinematiqueCorde.cs`**, **`Jeu/scenes/Cinematiques/cinematique_corde.tscn`** : descente du plafond au départ et remontée à la sortie (animations `descente` et `remontee`).
- **`Jeu/scripts/Cinematiques/CinematiqueVictoire.cs`**, **`TableauButin.cs`**, **`Jeu/scenes/Cinematiques/cinematique_victoire.tscn`** : estrade à l'écart du musée, le voleur danse sur une étoile (animations `entree` puis `danse` en boucle) à côté du tableau de l'annexe 1 (œuvres, montants, total).
- **`Jeu/scripts/Cinematiques/CinematiqueEchec.cs`**, **`Jeu/scenes/Cinematiques/cinematique_echec.tscn`** : gyrophares rouges et bleus pendant 2,5 s, puis barreaux de prison qui descendent avec « Oups :/ » (animation `echec`).
- **`Jeu/scripts/Interface/InterfacePartie.cs`**, **`AffichageMinuterie.cs`**, **`IndicateurImmobilisation.cs`**, **`Jeu/scenes/Interface/interface_partie.tscn`** : HUD du voleur local ; minuterie rouge sous 30 s, butin, espace libre (ex. : 32/50 lbs), indicateur d'immobilisation avec le temps restant, emplacement réservé à la mini-carte (#38). Chaque valeur est mise à jour par un signal.
- **`Jeu/scripts/Interface/FormatMonnaie.cs`** : format unique des montants (inventaire, HUD, tableau, fin de partie).

### Fichiers modifiés

- **`Jeu/scripts/Partie/Partie.cs`** : signaux `VoleurMisEnJeu`, `VoleurSorti` et `SecondesRestantesChangees`.
- **`Jeu/scripts/Entrees/EntreesJoueur.cs`** : aucune entrée, ni rotation de caméra, pendant une cinématique.
- **`Jeu/scripts/Joueur/Joueur.cs`**, **`AnimationsVoleur.cs`** : création de la doublure ; nom du nœud d'animation en constante.
- **`Jeu/scripts/Joueur/IInventaire.cs`** : accès en lecture aux œuvres volées (tableau de fin).
- **`Jeu/scripts/Interface/EcranFin.cs`** et **`Jeu/scenes/scene_principale.tscn`** : l'écran de fin devient un bandeau à droite, affiché seulement hors cinématique ; titre « DÉFAITE » (« Oups :/ » est maintenant dans la cinématique). Ajout du HUD et du nœud `Cinematiques` dans la scène principale.
- **`Jeu/scripts/Inventaire/InterfaceInventaire.cs`** : utilise `FormatMonnaie`.
- **`README.md`** : répartition des tâches et organisation du dépôt.

### Vérification

`dotnet build` : 0 avertissement, 0 erreur. Démarrage de la scène principale dans Godot 4.7.2 sans erreur ni avertissement. Un script temporaire (supprimé ensuite) a simulé une partie à un joueur dans Godot 4.7.2 avec rendu et captures d'écran : descente (état `Cinematique`, HUD caché), puis HUD visible, caméra du joueur rendue, minuterie et indicateur d'immobilisation ; remontée, puis bandeau « Tu t'es échappé » ; danse et tableau, puis bandeau de victoire ; dans un second scénario, gyrophares puis prison et bandeau d'égalité.

### À faire ou à valider par l'équipe

- Tester en réseau avec deux fenêtres (la descente et la remontée de l'adversaire se jouent sans bloquer le joueur local).
- #38 : placer la mini-carte dans `InterfacePartie/Racine/EmplacementMiniCarte` ; le HUD est caché après la sortie, donc la mini-carte agrandie devra être affichée ailleurs.
- Laurianne : des animations Blender de corde et de danse pourront remplacer les poses actuelles (saut, course sur place, coups de poing) dans les chronologies.
- La minuterie tourne pendant la descente d'environ 3 s ; la retarder au besoin.
- L'inventaire, s'il est ouvert à la fin de la partie, reste affiché par-dessus la cinématique de victoire (déjà noté pour #28).

---

## 2026-11-24 — Éclairage du musée

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** donner au musée un éclairage de musée (fenêtres, lumières, au choix) ; `feature/hud-cinematiques`, à la demande d'Ariane.
- **Nature de l'aide :** création des scènes d'éclairage et réglage de l'environnement ; aucun script ajouté au jeu.

### Fichiers créés

- **`Jeu/scenes/Musee/verriere.tscn`** : verrière au plafond (vitre lumineuse, cadre et meneaux en bois foncé) avec une lumière du jour froide, qui projette des ombres, dirigée vers le bas.
- **`Jeu/scenes/Musee/projecteur_rail.tscn`** : projecteur sur rail (boîtier noir et lentille) à la lumière chaude, sans ombre, comme dans les salles d'exposition.
- **`Jeu/scenes/Musee/eclairage_musee.tscn`** : éclairage de chaque salle, regroupé par salle : 5 verrières (salle principale, peintures, statues dorées, sculptures), 71 projecteurs muraux qui visent les murs à 1,6 m de hauteur et 20 plafonniers au-dessus des emplacements des statues et des vitrines (plan du GDD, annexe 2).

### Fichiers modifiés

- **`Jeu/scenes/scene_principale.tscn`** : instance de l'éclairage ; environnement : lumière ambiante neutre plutôt que celle du ciel (qui donnait un plafond brun), rendu AgX, occlusion ambiante (SSAO), réflexions sur les planchers (SSR) et léger halo (glow) autour des verrières.
- **`README.md`** : organisation du dépôt.

### Méthode et vérification

Les projecteurs muraux ont été placés par un script Godot temporaire (supprimé ensuite) qui lançait des rayons contre les murs réels du modèle : un projecteur n'est gardé que s'il vise un mur (et non une porte), qu'il est sous le plafond et que rien ne bloque son faisceau ; sa portée est réglée juste au-delà du mur pour éviter d'éclairer la salle voisine. Captures d'écran avant et après de six points de vue dans Godot 4.7.2 ; démarrage de la scène principale sans erreur ni avertissement.

### À faire ou à valider par l'équipe

- Vérifier la fluidité sur les ordinateurs de la démonstration (96 lumières, dont 5 avec ombres) ; au besoin, retirer des projecteurs ou les ombres des verrières.
- Quand les œuvres (#27) seront placées, orienter au besoin certains projecteurs vers elles.

---

## 2026-11-24 — Demande de fusion de feature/hud-cinematiques vers develop (issues #37 et #39)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; Git et GitHub CLI.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** pousser `feature/hud-cinematiques` et ouvrir la demande de fusion #57 vers `develop` (HUD, cinématiques et éclairage du musée).
- **Nature de l'aide :** rédaction de la description de la demande de fusion et publication ; aucun code généré.
- **Fichiers modifiés :** `Documents/utilisation-ai.md` (cette entrée).
- **Vérification :** la branche contient `develop` à jour ; `dotnet build` réussit sans avertissement ni erreur avant l'ouverture de la demande.
- **À valider par l'équipe :** révision par un autre membre ; test en réseau avec deux fenêtres et test de fluidité de l'éclairage avant la fusion.

---

## 2026-11-24 — Résolution du conflit de fusion de develop dans feature/sauvegarde-meilleur-score (issue #36)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; Git.
- **Demandé par :** Eva Beaulieu (Eva-afk).
- **Tâche et branche :** résoudre le conflit de la fusion de `develop` dans `feature/sauvegarde-meilleur-score`, puis commiter et pousser.
- **Nature de l'aide :** résolution de conflit ; aucun code généré.
- **Fichiers modifiés :** `Documents/utilisation-ai.md` (seul fichier en conflit : les deux côtés ajoutaient des entrées à la fin du journal ; toutes sont conservées, celle de la branche d'abord, puis celles de `develop`, plus cette entrée). Les autres fichiers (`scene_principale.tscn`, etc.) ont été fusionnés automatiquement par Git.
- **Vérification :** aucun marqueur de conflit restant ; `dotnet build` : 0 avertissement, 0 erreur ; Godot 4.7 démarre le projet sans interface sans erreur ni avertissement ; la scène principale contient à la fois le nœud `Classement` et le HUD et les cinématiques.
- **À valider par l'équipe :** tester une partie complète pour confirmer que l'enregistrement du meilleur score fonctionne avec les cinématiques de sortie.

---

## 2026-11-24 — Test de la sauvegarde du meilleur score par niveau de difficulté (issue #36)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; Godot 4.7.2 sans interface.
- **Demandé par :** Eva Beaulieu (Eva-afk).
- **Tâche et branche :** tester l'enregistrement du meilleur score de chaque niveau ; `feature/sauvegarde-meilleur-score` (après la fusion de `develop`).
- **Nature de l'aide :** test ; aucun code du jeu modifié.
- **Fichiers créés ou modifiés :** `Documents/utilisation-ai.md` (cette entrée). Une scène et un script de test temporaires (`Jeu/test_temporaire/`) ont été créés puis supprimés, tout comme le fichier `user://classement.cfg` produit par le test (aucun fichier de score n'existait avant).
- **Méthode :** le test chargeait la vraie `scene_principale.tscn` et passait par `Partie.Demarrer` puis `Partie.MarquerSorti` (le même chemin qu'une sortie réelle, sans réseau) pour chaque niveau.
- **Résultat : 39 vérifications réussies, 0 échouée.**
  - Premier score de chaque niveau (Débutant, Normal, Difficile, Xtreme) écrit sous sa clé (« facile » pour Débutant) ; signal `MeilleurScoreChange` émis ; un niveau n'écrase pas les autres.
  - En Normal : score plus bas refusé, score égal refusé, score plus haut accepté ; les autres niveaux restent inchangés ; une sortie avec 0 $ ne change rien.
  - Au relancement, les records sont relus et le tableau des butins du menu affiche les quatre montants ; le tableau se met à jour sans relancer quand un record tombe.
  - Un record plus haut écrit par une autre instance du jeu est conservé, et l'écriture d'un autre niveau ne l'efface pas.
  - Aucune sauvegarde si le voleur sort sans partie démarrée.
  - Un fichier corrompu est signalé (« Classement indisponible : ParseError ») au lieu d'afficher de faux scores.
- **À valider par l'équipe :** une vraie partie à deux fenêtres (chaque joueur enregistre son score sur son ordinateur à la sortie, après la cinématique de remontée).

---

## 2026-11-24 — Demande de fusion de feature/sauvegarde-meilleur-score vers develop (issue #36)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; Git et GitHub CLI.
- **Demandé par :** Eva Beaulieu (Eva-afk).
- **Tâche et branche :** commiter, pousser `feature/sauvegarde-meilleur-score` et ouvrir la demande de fusion vers `develop`.
- **Nature de l'aide :** rédaction de la description de la demande de fusion et publication ; aucun code généré.
- **Fichiers modifiés :** `Documents/utilisation-ai.md` (l'entrée du test et cette entrée).
- **Vérification :** la branche contient `develop` à jour ; `dotnet build` réussit sans avertissement ni erreur ; test de la sauvegarde : 39 vérifications réussies.
- **À valider par l'équipe :** révision par un autre membre et test d'une vraie partie à deux fenêtres avant la fusion.

---

## 2026-11-25 — Œuvres volables : butin, position, vol et retrait de l'inventaire (issue #27)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; Godot 4.7.2 sans interface.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** ajouter aux œuvres importées par Laurianne les fonctionnalités du GDD (valeur, poids, vol, retrait de l'inventaire), en suivant les notes de cours (cours 4 : objet à collectionner en Area3D, groupes, propriétés exportées) et le code le plus simple possible ; branche `feature/ajout-oeuvres`.
- **Nature de l'aide :** code généré et documentation.

### Fichiers créés ou modifiés

- **`Jeu/scripts/Oeuvres/Oeuvre.cs`** (nouveau) : une œuvre est un `Area3D` avec `Nom`, `Valeur` et `Poids` exportés, comme la clé du cours 4 ; elle est disponible tant qu'elle est visible, cachée quand elle est volée et montrée de nouveau quand elle est replacée.
- **`Jeu/scenes/Oeuvres/oeuvre.tscn`** (nouveau) : scène réutilisable (couche 4 « oeuvres », groupe `oeuvres` pour la future mini-carte, sphère de 0,75 m).
- **`Jeu/scripts/Oeuvres/IOeuvreVolable.cs`** : ajout de `Nom` et de `Replacer()`.
- **`Jeu/scripts/Inventaire/Inventaire.cs`** : le nom affiché vient de `Nom` ; une œuvre retirée de l'inventaire est replacée dans le musée chez tous les peers.
- **`Jeu/scenes/scene_principale.tscn`** : les 25 œuvres deviennent des instances de `oeuvre.tscn` à la même position, avec le modèle `.glb` en enfant `Modele` (même échelle et même rotation qu'avant). Le socle vide reste un décor.
- **`README.md`** et **`Documents/utilisation-ai.md`** : documentation et cette entrée.

### Valeurs et poids

Le GDD ne les donne pas : ils ont été choisis pour que l'inventaire de 50 lbs force des choix (poids total des 25 œuvres : 368 lbs). Les œuvres réelles valent le plus (La Joconde : 900 000 $, 20 lbs ; Code de Hammurabi : 750 000 $, 40 lbs), les petits objets précieux sont légers (Diamant de Minuit : 500 000 $, 2 lbs) et les fossiles valent peu. Tout se modifie dans l'inspecteur.

### Vérification

`dotnet build` : 0 avertissement, 0 erreur ; import Godot sans erreur. Tests temporaires sans interface (retirés ensuite) avec la vraie scène principale :
- 25 œuvres dans le groupe `oeuvres`, chacune avec un nom, un modèle et la couche 4 ;
- chaque œuvre est détectée par la zone de portée d'un joueur placé à 1,2 m devant elle ;
- avec un hôte ENet : vol du Diamant de Minuit (œuvre cachée, butin 500 000 $, espace 48/50), retrait par le clic droit (œuvre de retour dans le musée, inventaire vide), puis La Joconde volée et le Code de Hammurabi refusé avec « Inventaire plein ».

### À valider par l'équipe

- Les valeurs et les poids, et les noms affichés des deux statues de Vol-au-Vent, du Poisson volant et de Noir profond (absents de la liste du GDD).
- Tester à deux fenêtres que l'œuvre disparaît et réapparaît chez les deux joueurs.
- Les modèles n'ont pas de collision : le joueur peut traverser les statues.

---

## 2026-11-25 — Dépôt du butin dans la zone de sortie et valeurs aléatoires des œuvres

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; Godot 4.7.2 sans interface.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** pouvoir rapporter les œuvres dans la zone verte de sortie pour les retirer de l'inventaire tout en les gardant dans le butin ; tirer la valeur de chaque œuvre au hasard à chaque partie, avec un poids fixe ; branche `feature/ajout-oeuvres`.
- **Nature de l'aide :** code généré et documentation.

### Fichiers modifiés

- **`Jeu/scripts/Oeuvres/Oeuvre.cs`** : `Valeur` est remplacée par `ValeurMin` et `ValeurMax` ; au signal `PartieDemarree`, la valeur est tirée (arrondie au millier) avec la graine de la partie plus l'index de l'œuvre, le même patron que `CameraSurveillance`, pour que les deux joueurs aient les mêmes valeurs.
- **`Jeu/scripts/Joueur/IInventaire.cs`** et **`Jeu/scripts/Inventaire/Inventaire.cs`** : liste des œuvres déposées, `Deposer()`, `Butin` (œuvres déposées et transportées) ; `ValeurTotale` compte tout le butin, `PoidsTotal` seulement les œuvres transportées.
- **`Jeu/scripts/Partie/Sortie.cs`** : signal `VoleurLocalEntre` ; `Contient` devient public pour la validation par l'hôte.
- **`Jeu/scripts/Partie/Partie.cs`** : le voleur local qui entre dans la zone avec des œuvres envoie `DemanderDepot` ; l'hôte vérifie la position validée dans la zone, puis `ConfirmerDepot` dépose les œuvres chez tous les peers.
- **`Jeu/scripts/Cinematiques/ControleurCinematiques.cs`** : le tableau de fin affiche tout le butin, y compris les œuvres déposées.
- **`Jeu/scenes/scene_principale.tscn`** : chaque œuvre reçoit une plage de la moitié à une fois et demie de son ancienne valeur (ex. Diamant de Minuit : 250 000 $ à 750 000 $).
- **`README.md`** et **`Documents/utilisation-ai.md`** : documentation et cette entrée.

### Choix

Le butin déposé n'est pas acquis : comme le prévoit le GDD (p. 6 et 8), il ne compte que si le voleur sort du musée avant la fin de la minuterie. Le dépôt sert à libérer de la place pour faire plusieurs allers-retours.

### Vérification

`dotnet build` : 0 avertissement, 0 erreur. Test temporaire sans interface avec un hôte ENet et la vraie scène principale (retiré ensuite) :
- avec la graine 42, les 25 valeurs sont dans leur plage et égales à celles calculées séparément avec la même graine (donc les mêmes chez l'autre joueur) ;
- Diamant de Minuit volé : poids 2, butin 731 000 $ ; en entrant à pied dans la zone de sortie, le poids revient à 0 (espace 50/50), le butin reste 731 000 $ et le diamant reste volé.

### À valider par l'équipe

- Les plages de valeur des œuvres.
- Tester à deux fenêtres le dépôt du client (sa position validée par l'hôte a un léger retard, couvert par la marge de la zone).
- Aucun message n'annonce encore le dépôt : seuls l'espace de l'inventaire et le HUD changent.

---

## 2026-11-25 — Poids affiché à l'approche d'une œuvre et collision des œuvres

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; Godot 4.7.2 sans interface.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** afficher le poids d'une œuvre quand on s'en approche et empêcher de la traverser ; branche `feature/ajout-oeuvres`.
- **Nature de l'aide :** code généré et documentation.

### Fichiers modifiés

- **`Jeu/scenes/Oeuvres/oeuvre.tscn`** : ajout d'un `StaticBody3D` « Corps » (couche `decor`, boîte propre à chaque instance), d'une zone « Proximite » (sphère de 2,5 m qui détecte la couche `joueurs`) et d'une étiquette `Label3D` cachée, toujours tournée vers la caméra et visible à travers le décor.
- **`Jeu/scripts/Oeuvres/Oeuvre.cs`** : au démarrage, la boîte englobante des maillages du modèle donne la taille de la collision, le centre de la zone d'interaction et la hauteur de l'étiquette (nom et poids). L'étiquette s'affiche quand le voleur local entre dans la zone de proximité et se cache quand il en sort. Une œuvre volée désactive sa collision, réactivée quand elle est replacée.
- **`README.md`** et **`Documents/utilisation-ai.md`** : documentation et cette entrée.

### Vérification

`dotnet build` : 0 avertissement, 0 erreur. Tests temporaires sans interface avec la vraie scène principale (retirés ensuite) :
- les 25 boîtes ont des tailles cohérentes avec les modèles (ex. Vase du Dragon 1,4 × 1,6 × 1,3 m, Joconde 1,5 × 2,2 × 0,45 m) ;
- l'étiquette « Le Vase du Dragon | 14 lbs » est cachée à 6 m, visible à 1,5 m, puis cachée de nouveau en s'éloignant ;
- un corps capsule qui avance vers l'œuvre s'arrête au bord de sa boîte, et la traverse une fois l'œuvre volée ;
- placé au bord de la boîte de chaque œuvre, le joueur l'a toujours à portée (la Grande statue de Vol-au-Vent ne l'était pas avant de centrer la zone d'interaction sur la boîte).

### À valider par l'équipe

- La taille et la position de l'étiquette en jeu (rien n'a été vu à l'écran, seulement testé sans interface).
- Les boîtes sont alignées sur les axes : une statue tournée à 45° a une boîte un peu plus grande qu'elle.

---

## 2026-11-25 — Documentation des œuvres, de l'inventaire et du dépôt du butin

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** compléter la documentation des fonctionnalités des œuvres, puis commiter ; branche `feature/ajout-oeuvres`.
- **Nature de l'aide :** documentation ; aucun comportement du jeu modifié.

### Fichiers modifiés

- **`README.md`** : tâches d'Ariane ; effet du clic droit ; lignes `Jeu/scripts/Inventaire/` (absente jusqu'ici) et `Jeu/scenes/Oeuvres/` ; dépôt dans la ligne de `Partie` ; couche `decor` qui comprend les corps des œuvres et paragraphe des couches corrigé (les œuvres bloquent maintenant le joueur) ; retrait et dépôt ajoutés aux actions validées par l'hôte, et valeurs tirées avec la graine commune ; écarts par rapport au GDD (valeurs, poids et étiquette des œuvres, retour à leur place, dépôt du butin).
- **`Jeu/scripts/Partie/Partie.cs`** et **`Jeu/scripts/Inventaire/InterfaceInventaire.cs`** : commentaires de classe mis à jour (dépôts du butin ; œuvres transportées et butin avec les œuvres déposées).
- **`Documents/utilisation-ai.md`** : cette entrée.

### Vérification

Relecture du README et des commentaires des scripts touchés par les œuvres ; `dotnet build` : 0 avertissement, 0 erreur.

### À valider par l'équipe

- La première entrée du 2026-11-25 décrit des valeurs fixes : elles sont remplacées par des plages dans l'entrée suivante (dépôt du butin et valeurs aléatoires).

## 2026-11-24 — Mini-carte du voleur (issue #38)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Sonnet 5.5 ; Godot 4.7.2 .NET.
- **Demandé par :** Galilee Wandji.
- **Tâche et branche :** créer la mini-carte du coin supérieur droit (GDD p. 11) ; `feature/mini-carte`, créée à partir de `develop`.
- **Nature de l'aide :** code généré (scripts C# et scène), revue de code par un agent, test automatisé local ; aucune modification des modèles 3D.
- **Fichiers créés :**
  - `Jeu/scripts/MiniCarte/MiniCarte.cs` : contrôleur ; place la caméra orthographique du SubViewport, choisit entre la petite carte et la carte agrandie (signaux de `Partie` et de `GestionnaireJeu`), retire le plafond de la carte.
  - `Jeu/scripts/MiniCarte/VueMiniCarte.cs` : cadrage immuable (centre, rotation, taille) et projection monde → carte, partagés par la caméra et la superposition.
  - `Jeu/scripts/MiniCarte/SuperpositionMiniCarte.cs` : dessine la flèche du joueur, les œuvres disponibles, la sortie, les caméras de surveillance avec leur zone de détection, et l'adversaire sur la carte agrandie.
  - `Jeu/scripts/MiniCarte/ContenuMiniCarte.cs` : données fournies à la superposition à chaque image.
  - `Jeu/scripts/MiniCarte/CouchesVisuelles.cs` : couche visuelle 20, cachée à la mini-carte (voleurs, gardes à venir).
  - `Jeu/scenes/Interface/mini_carte.tscn` : scène (SubViewport, caméra, superposition).
- **Fichiers modifiés :**
  - `Jeu/scenes/scene_principale.tscn` : instance de la mini-carte, liée à `Partie`, au musée et à l'emplacement réservé du HUD.
  - `Jeu/scripts/Joueur/Joueur.cs` : une ligne qui place le modèle du voleur sur la couche cachée de la mini-carte.
  - `README.md` : tableau de l'organisation et note sur la couche visuelle 20.
- **Vérification :** `dotnet build` : 0 avertissement, 0 erreur. Test local à deux instances (hôte et client, une fenêtre chacune) sur la vraie scène principale, avec des œuvres factices non versionnées : carte centrée et tournée avec la caméra ; flèche orientée selon le voleur ; l'adversaire et son propre modèle absents de la petite carte ; œuvre volée retirée de la carte ; sortie et zones de détection des 8 caméras dessinées ; après la sortie, carte plein écran avec la position de l'adversaire ; carte masquée à la fin de la partie ; aucune erreur dans les journaux de l'hôte ni du client. Revue par un agent de revue C# : zone des caméras corrigée (coupe à hauteur de voleur au lieu de l'ombre du volume), recherches limitées à la scène de la partie, zones mises en cache ; tout le test a été relancé après ces corrections.
- **À valider par l'équipe :** les œuvres de la demande n° 59 ne sont pas encore dans `develop` : elles apparaîtront sur la carte dès qu'une œuvre implémente `IOeuvreVolable`. Les gardes (tâche n° 31) devront appeler `CouchesVisuelles.MasquerSurMiniCarte` sur leur modèle. Le bandeau de fin de partie (`EcranFin`) recouvre le coin inférieur droit de la carte agrandie.

---

## 2026-11-27 — Fusion de develop dans feature/mini-carte (issue #38)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Sonnet 5.5 ; Git.
- **Demandé par :** Galilee Wandji.
- **Tâche et branche :** intégrer `develop` (qui contient maintenant les œuvres, #59) dans `feature/mini-carte`, pour que la demande de fusion n° 60 n'ait plus de conflit.
- **Nature de l'aide :** résolution de conflits ; aucun nouveau code.
- **Fichiers modifiés :** `Jeu/scenes/scene_principale.tscn` (version de `develop`, plus l'instance de la mini-carte), `README.md` et `Documents/utilisation-ai.md` (les deux côtés conservés).
- **Vérification :** `dotnet build` : 0 avertissement, 0 erreur. Test à deux instances sur la vraie scène avec les vraies œuvres (sans œuvres factices) : les œuvres non volées apparaissent sur la mini-carte ; une œuvre volée disparaît de la carte ; carte agrandie avec l'adversaire à la sortie ; aucune erreur dans les journaux de l'hôte.
- **À valider par l'équipe :** une partie à deux fenêtres.

## 2026-11-24 — Gardes de sécurité (issue #31)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Sonnet 5.5 ; Godot 4.7.2 .NET ; Blender (export en ligne de commande, sans modifier le `.blend`).
- **Demandé par :** Galilee Wandji.
- **Tâche et branche :** programmer les gardes qui patrouillent et poursuivent les voleurs (GDD p. 9) ; `feature/gardes`, créée à partir de `feature/mini-carte` (les gardes se cachent de la mini-carte grâce à `CouchesVisuelles`).
- **Nature de l'aide :** code généré (scripts C# et scènes), export du modèle, revue de code par un agent, tests automatisés locaux.
- **Fichiers créés :**
  - `Jeu/scripts/Gardes/Garde.cs` : machine à états (patrouille, poursuite, capture), mouvement avec `NavigationAgent3D`, capture validée par l'hôte.
  - `Jeu/scripts/Gardes/VisionGarde.cs` : champ de vision de 10 m et 90°, bloqué par le décor.
  - `Jeu/scripts/Gardes/ApparitionGardes.cs` : l'hôte crée les gardes au départ (nombre et vitesse selon la difficulté) ; le spawner les copie chez l'adversaire.
  - `Jeu/scripts/Gardes/NavigationMusee.cs` : fabrique la carte de navigation à partir des collisions du musée au chargement.
  - `Jeu/scripts/Gardes/EtatGarde.cs` : les trois états.
  - `Jeu/scenes/Gardes/garde.tscn` et `Jeu/scenes/Gardes/patrouilles_musee.tscn` : scène du garde et trois parcours de patrouille.
  - `Jeu/assets/modeles/gardien.glb` (+ `.import`) : modèle exporté depuis `Blender/gardien/Gardien.blend` (l'animation « Idel » est jouée en boucle ; pas d'animation de marche).
- **Fichiers modifiés :**
  - `Jeu/scenes/scene_principale.tscn` : région de navigation, conteneur et spawner des gardes, parcours, groupe de navigation sur le musée.
  - `Jeu/scripts/Interface/IndicateurImmobilisation.cs` : le décompte ne lit plus la minuterie d'un voleur disparu (erreurs en boucle quand l'adversaire se déconnecte pendant une immobilisation ; défaut déjà présent, rendu plus fréquent par les gardes).
  - `README.md` : tableau de l'organisation.
- **Choix à valider :** après une capture, le garde ignore ce voleur pendant 5 s **après sa libération** (5 s d'immobilisation, puis 5 s de grâce) ; le garde ne voit pas un voleur déjà immobilisé.
- **Vérification :** `dotnet build` : 0 avertissement, 0 erreur. Test local à deux instances sur la vraie scène : apparition chez les deux joueurs et synchronisation de la position ; patrouille ; champ de vision (9 m devant vu, 11 m non, 40° vu, 50° non, derrière non) ; poursuite en courant (7 m/s) et marche à 3,5 m/s ; capture avec immobilisation de 5 s et inventaire conservé (une œuvre volée avant) ; reprise de la patrouille ; pas de recapture pendant 5 s ; recapture possible ensuite ; abandon de la poursuite après 3 s sans vue ; nombre de gardes (1, 1, 2, 3 selon le niveau) et vitesse réduite en Débutant ; gardes absents de la mini-carte ; aucune erreur dans les journaux. 19 vérifications réussies, 0 échouée. Revue par un agent de revue C# : points de passage ramenés sur la carte de navigation, nettoyage des voleurs disparus, recalcul du chemin au changement d'état.
- **À valider par l'équipe :** une partie à deux fenêtres ; les parcours de patrouille (points à ajuster dans `patrouilles_musee.tscn`) ; l'animation de marche du garde reste à faire avec le travail sur les modèles.

---

## 2026-11-27 — Fusion de feature/mini-carte (avec develop) dans feature/gardes (issue #31)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Sonnet 5.5 ; Git.
- **Demandé par :** Galilee Wandji.
- **Tâche et branche :** mettre `feature/gardes` à jour avec `feature/mini-carte`, qui contient maintenant `develop` (donc les œuvres, #59).
- **Nature de l'aide :** résolution de conflits ; aucun nouveau code.
- **Fichiers modifiés :** `Jeu/scenes/scene_principale.tscn` (version de la mini-carte, plus les nœuds des gardes) et `Documents/utilisation-ai.md` (les deux côtés conservés).
- **Vérification :** `dotnet build` : 0 avertissement, 0 erreur. Test à deux instances sur la vraie scène avec les vraies œuvres : 20 vérifications réussies, 0 échouée, aucune erreur dans les journaux de l'hôte (apparition et synchronisation, patrouille, vitesses, champ de vision, poursuite, capture avec butin conservé, délai avant une nouvelle capture, abandon après 3 s). Les points de passage sont ramenés sur la carte de navigation, qui contourne maintenant les œuvres.
- **À valider par l'équipe :** une partie à deux fenêtres.

---

## 2026-11-27 — Gardes : conformité au GDD et au cours, animations du garde, course limitée par le poids (issue #31)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; Godot 4.7.2 .NET ; Blender 5.2 (en ligne de commande).
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** vérifier les gardes par rapport au GDD (p. 7, 9, 10 et 12), à l'énoncé du TP2 et au cours 12 (navigation et agents), puis corriger les écarts ; ajouter les animations du garde ; empêcher le voleur de courir quand il est trop chargé ; `feature/gardes`.
- **Nature de l'aide :** revue, code généré (scripts C#, scènes, script Blender), tests automatisés locaux.
- **Fichiers créés :**
  - `Blender/gardien/scripts/animer_garde.py` : ajoute au gardien les actions Marche et Course (reprises de Clovis, dont l'armature a les mêmes os, puis adaptées : marche plus raide et tête qui balaie la salle, course penchée) et Attraper (nouvelle) ; renomme « Idel » en « Repos » ; exporte `gardien.glb`.
  - `Jeu/scenes/Gardes/arbre_animation_garde.tres` : machine à états de l'AnimationTree du garde (Repos, Marche, Course, Attraper, avec fondus).
  - `Jeu/scripts/Gardes/AnimationsGarde.cs` : choisit l'animation selon l'état du garde (signal `EtatChange`).
  - `Jeu/scripts/Gardes/DeplacementGarde.cs` : direction vers le prochain point du trajet du `NavigationAgent3D` (séparé de `Garde`, comme le contrôleur d'agent du cours 12).
  - `Jeu/scripts/Gardes/CaptureGarde.cs` : zone de capture, immobilisation de 5 s validée par l'hôte, délai avant une nouvelle capture.
  - `Jeu/scripts/Joueur/DelaisGrace.cs` : délais de grâce communs à la caméra de surveillance et au garde (le code était dupliqué).
- **Fichiers modifiés :**
  - `Blender/gardien/Gardien.blend` : nouvelles actions du gardien (le maillage et l'armature ne changent pas).
  - `Jeu/assets/modeles/gardien.glb` (+ `.import`) : réexporté avec les 4 animations ; Repos, Marche et Course en boucle.
  - `Jeu/scripts/Gardes/Garde.cs` : ne garde que la machine à états et le corps ; l'état est une propriété répliquée, donc `EtatChange` est émis chez les deux joueurs ; minuteries toutes basées sur l'horloge ; à la fin de la partie, le garde passe à l'état Arrêt au lieu d'être désactivé (le synchroniseur continue de transmettre).
  - `Jeu/scripts/Gardes/EtatGarde.cs` : nouvel état `Arret`.
  - `Jeu/scenes/Gardes/garde.tscn` : AnimationTree, composants `Deplacement` et `ZoneCapture`, réplication de l'état, connexion du signal aux animations.
  - `Jeu/scripts/Camera/CameraSurveillance.cs` : utilise `DelaisGrace`.
  - `Jeu/scripts/Joueur/Joueur.cs` : `PoidsMaximalCourse` (45 lbs) ; à partir de ce poids, le voleur marche même s'il maintient Shift.
  - `Jeu/scripts/Joueur/IInventaire.cs` : expose `PoidsTotal`.
  - `README.md` : composants des gardes, écarts (voleur trop chargé, délai avant une nouvelle capture), déclaration des animations du gardien.
- **Vérification :** `dotnet build` : 0 avertissement, 0 erreur. Rendu des poses dans Blender. Test temporaire (supprimé ensuite) à deux instances sur la vraie scène, en Xtreme : 22 vérifications réussies côté hôte et 4 côté client, 0 échouée, aucune erreur ni avertissement dans les journaux. Vérifié : 3 gardes, 4 animations importées avec les bonnes boucles, Marche en patrouille, Course en poursuite, Attraper à la capture, Repos à l'arrêt ; voleur immobilisé, inventaire conservé, pas de nouvelle poursuite pendant le délai ; course à 7 m/s à 0 et 44 lbs, marche à 3,5 m/s à 50 lbs ; chez le client, les états reçus de l'hôte et l'animation affichée concordent (162/162).
- **Remarque :** quand le garde change d'état pendant un fondu (par exemple, il reprend sa patrouille puis repère aussitôt un voleur), l'AnimationTree finit le fondu (0,25 s au plus) avant de passer à la course. Le voleur se comporte de la même façon.
- **À valider par l'équipe :** une partie à deux fenêtres ; le rendu des animations du gardien (Laurianne peut retoucher les actions dans `Gardien.blend` puis relancer le script ou réexporter) ; les sons du garde (« Pas », « Alerte du garde ») restent à faire.

---

## 2026-11-27 — Gardes sur la mini-carte (issue #31)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; Godot 4.7.2 .NET.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** afficher les gardes sur la mini-carte, contrairement au GDD (p. 12) ; `feature/gardes`.
- **Nature de l'aide :** code généré, documentation.
- **Fichiers modifiés :**
  - `Jeu/scripts/MiniCarte/SuperpositionMiniCarte.cs` : dessine une flèche par garde (position et direction), bleue en patrouille et rouge en poursuite.
  - `Jeu/scripts/MiniCarte/ContenuMiniCarte.cs` : ajoute la liste des gardes à dessiner.
  - `Jeu/scripts/MiniCarte/MiniCarte.cs` : `ConteneurGardes` (exporté) ; les gardes sont lus à chaque image, car ils apparaissent après la mise en jeu du voleur (et plus tard chez l'adversaire).
  - `Jeu/scenes/scene_principale.tscn` : relie `ConteneurGardes` au nœud `Gardes`.
  - `README.md` : écart au GDD et description de la couche cachée de la mini-carte.
- **Vérification :** `dotnet build` : 0 avertissement, 0 erreur. Partie à deux fenêtres lancée par un script temporaire (supprimé ensuite), avec captures d'écran : les gardes apparaissent sur la mini-carte, en bleu en patrouille et en rouge pendant la poursuite ; aucune erreur dans les journaux.
- **À valider par l'équipe :** l'écart au GDD (les gardes visibles enlèvent l'effet de surprise prévu) ; les couleurs des flèches.

---

## 2026-11-27 — Retrait des gardes de la mini-carte (issue #31)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; Git.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** revenir au GDD (p. 12) : les gardes n'apparaissent pas sur la mini-carte, pour garder l'effet de surprise ; `feature/gardes`.
- **Nature de l'aide :** annulation de l'entrée précédente (`git revert`) et documentation.
- **Fichiers modifiés :** `Jeu/scripts/MiniCarte/SuperpositionMiniCarte.cs`, `ContenuMiniCarte.cs`, `MiniCarte.cs` et `Jeu/scenes/scene_principale.tscn` (retour à l'état d'avant) ; `Jeu/scripts/MiniCarte/CouchesVisuelles.cs` (commentaire : les gardes sont bien cachés, référence à la bonne page du GDD) ; `README.md` (écart retiré).
- **Vérification :** `dotnet build` : 0 avertissement, 0 erreur ; les modèles des gardes restent sur la couche cachée de la mini-carte (`CouchesVisuelles.MasquerSurMiniCarte` dans `Garde._Ready`).
- **À valider par l'équipe :** rien de plus que les entrées précédentes.

---

## 2026-11-27 — Gardes : évitement entre gardes et animation sans délai (issue #31)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; Godot 4.7.2 .NET.
- **Demandé par :** Ariane De Guise.
- **Tâche et branche :** activer l'évitement entre les gardes et supprimer le délai d'animation quand le garde change d'état pendant un fondu ; `feature/gardes`.
- **Nature de l'aide :** code généré, tests automatisés locaux.
- **Fichiers modifiés :**
  - `Jeu/scenes/Gardes/garde.tscn` : `avoidance_enabled` sur le `NavigationAgent3D`.
  - `Jeu/scripts/Gardes/DeplacementGarde.cs` : le garde donne sa vitesse voulue à l'agent et reçoit la vitesse corrigée (`velocity_computed`, relayé par le signal `VitesseSureCalculee`). Un garde immobile sort de l'évitement (sinon celui qui arrive peut rester bloqué). Un garde freiné par un autre serre à droite (`SeuilFreinage`, `EcartDroite`) : deux gardes face à face se bloquaient l'un l'autre.
  - `Jeu/scripts/Gardes/Garde.cs` : applique la vitesse corrigée (`MoveAndSlide`) dans le signal, comme le prévoit l'évitement de Godot.
  - `Jeu/scenes/Gardes/arbre_animation_garde.tres` et `Jeu/scripts/Gardes/AnimationsGarde.cs` : l'AnimationTree utilise un nœud Transition au lieu d'une machine à états. Une machine à états attend la fin du fondu en cours (0,25 s au plus) avant de changer d'animation ; le Transition change tout de suite.
  - `README.md` : description des composants des gardes.
- **Vérification :** `dotnet build` : 0 avertissement, 0 erreur. Test temporaire (supprimé ensuite) à deux instances sur la vraie scène, lancé 3 fois : 24 vérifications réussies côté hôte et 4 côté client à chaque essai, aucune erreur dans les journaux. Vérifié en plus : deux gardes qui marchent l'un vers l'autre sur une même ligne se contournent (0,78 m entre leurs centres au plus près) et vont jusqu'au bout (7,2 m chacun) ; un changement d'état pendant un fondu affiche la nouvelle animation à l'image suivante. Les vérifications précédentes (patrouille, poursuite, capture, animations, course limitée à 45 lbs, réplication) passent toujours.
- **À valider par l'équipe :** une partie à deux fenêtres ; l'allure du croisement de deux gardes dans les passages étroits (portes).

---

## 2026-11-27 — Plan d'intégration de l'audio (conseils seulement)

- **Outil et modèle :** Claude Code (extension VS Code), modèle Claude Opus 5.5.
- **Demandé par :** A. Bondar.
- **Tâche et branche :** proposer comment brancher les sons de `Jeu/audio/` (musique, détection par caméra, alarme des gardes, victoire, coups, pas, prise et dépôt d'œuvre) avec un gestionnaire audio centralisé qui écoute les signaux des systèmes de jeu ; `develop`.
- **Nature de l'aide :** revue du code existant et plan d'implémentation (nœuds, signaux à écouter, petits ajouts de signaux), sans modifier le code.
- **Fichiers modifiés :** aucun fichier du jeu ; seulement cette entrée du journal.
- **Vérification :** aucune (pas de code produit) ; le plan s'appuie sur la lecture de `Partie.cs`, `Garde.cs`, `Immobilisation.cs`, `Interaction.cs`, `Inventaire.cs`, `AnimationsVoleur.cs`, `CameraSurveillance.cs`, `CaptureGarde.cs` et des scènes `scene_principale.tscn` et `joueur.tscn`.
- **À valider par l'équipe :** le choix des sons globaux ou positionnels ; l'ajout d'une cause à l'immobilisation (nécessaire pour distinguer caméra et coup) ; le son `timer_alarm.wav`, qui n'a pas encore d'usage.

---

## 2026-11-27 — Extraits de code pour l'intégration de l'audio (suite)

- **Outil et modèle :** Claude Code (extension VS Code), modèle Claude Opus 5.5.
- **Demandé par :** A. Bondar.
- **Tâche et branche :** suite de l'entrée précédente : extraits de code proposés pour la cause d'immobilisation (`CauseImmobilisation`, `Immobilisation.cs` et ses appelants), le signal `EtatAfficheChange` d'`AnimationsVoleur`, le signal `OeuvresDeposees` d'`Inventaire`, et deux nouveaux scripts, `GestionnaireAudio` (sons globaux, musique) et `SonsVoleur` (sons positionnels) ; `develop`.
- **Nature de l'aide :** code généré par Claude, donné dans la conversation, puis copié dans le projet par A. Bondar ; instructions pas à pas pour créer les nœuds audio dans l'éditeur Godot.
- **Fichiers créés ou modifiés (code fourni par Claude) :**
  - `Jeu/scripts/Joueur/CauseImmobilisation.cs` (nouveau) : énumération de l'origine d'une immobilisation (poussée, caméra, garde).
  - `Jeu/scripts/Joueur/Immobilisation.cs` : le signal `Debutee`, `ImmobiliserPourTous`, `Immobiliser` et le RPC transmettent la cause.
  - `Jeu/scripts/Camera/CameraSurveillance.cs`, `Jeu/scripts/Gardes/CaptureGarde.cs`, `Jeu/scripts/Joueur/Interaction.cs` : passent leur cause à `ImmobiliserPourTous`.
  - `Jeu/scripts/Joueur/Joueur.cs`, `Jeu/scripts/Interface/IndicateurImmobilisation.cs` : signature des écouteurs de `Debutee` mise à jour.
  - `Jeu/scripts/Joueur/AnimationsVoleur.cs` : signal `EtatAfficheChange`, émis chez les deux joueurs (sons de pas).
  - `Jeu/scripts/Inventaire/Inventaire.cs` : signal `OeuvresDeposees`, émis au dépôt dans la zone de sortie.
  - `Jeu/scripts/Audio/GestionnaireAudio.cs` (nouveau) : gestionnaire audio centralisé (musique, détection par caméra, alarme des gardes, victoire, coup reçu).
  - `Jeu/scripts/Audio/SonsVoleur.cs` (nouveau) : sons positionnels du voleur (pas, coup de poing, prise et dépôt d'œuvre).
- **Fichiers créés dans l'éditeur par A. Bondar, selon les instructions :** `Jeu/scenes/GestionnaireAudio.tscn`, les nœuds `SonsVoleur` de `Jeu/scenes/Joueur/joueur.tscn`, l'instance du gestionnaire dans `Jeu/scenes/scene_principale.tscn`, `Jeu/default_bus_layout.tres` (bus `Musique` et `Effets`), réglages d'importation de `game_song.ogg` et `steps.wav` (boucle).
- **Vérification :** `dotnet build` réussi après l'intégration ; essais dans Godot en cours.
- **À valider par l'équipe :** une partie à deux fenêtres pour entendre chaque son ; vérifier que les pas s'arrêtent quand le voleur est figé (`NotificationDisabled`) ; régler la portée des sons 3D.

---

## 2026-11-27 — Aide au dépannage de l'intégration audio

- **Outil et modèle :** Claude Code (extension VS Code), modèle Claude Opus 5.5.
- **Demandé par :** A. Bondar.
- **Tâche et branche :** diagnostiquer les erreurs de Godot pendant l'intégration de l'audio ; `develop`.
- **Nature de l'aide :** diagnostic et explications ; A. Bondar a appliqué les corrections lui-même.
- **Problèmes trouvés :**
  - `CauseImmobilisation` créé sans l'extension `.cs`, donc ignoré par la compilation.
  - Scripts « not compiling » à l'ouverture de Godot : l'assembly C# n'était pas encore compilée.
  - `Unrecognized UID` : le fichier `CauseImmobilisation.cs.uid` contenait un UID invalide ; le supprimer pour que Godot le régénère.
  - La scène principale, enregistrée pendant que le C# ne compilait pas, a perdu la propriété `Parcours` d'`ApparitionGardes` (aucun garde ne pouvait apparaître) ; la ligne d'origine a été remise dans `scene_principale.tscn`.
- **Fichiers modifiés :** `Jeu/scenes/scene_principale.tscn` (ligne `Parcours` restaurée par A. Bondar).
- **Vérification :** lecture du `git diff` des scènes ; `dotnet build` réussi.
- **À valider par l'équipe :** le comportement des caméras de surveillance après la restauration de `Parcours` ; relire le `git diff` de `Jeu/scenes/Gardes/arbre_animation_garde.tres`, réenregistré par Godot, avant de le valider.

---

## 2026-11-28 — Diagnostic des caméras de surveillance inactives

- **Outil et modèle :** Claude Code (extension VS Code), modèle Claude Opus 5.5 ; Godot 4.7.2 .NET (sans interface).
- **Demandé par :** A. Bondar.
- **Tâche et branche :** les caméras ne réagissaient plus depuis l'intégration de l'audio ; trouver la cause ; `develop`.
- **Nature de l'aide :** diagnostic par un test automatisé temporaire (script et scène dans `Jeu/scripts/TestTemp/`, supprimés ensuite).
- **Cause trouvée :** la propriété `Parcours` d'`ApparitionGardes`, perdue quand la scène principale a été enregistrée pendant que le C# ne compilait pas. Avec `Parcours` vide, `ApparitionGardes.Creer` lève une `DivideByZeroException` au départ de la partie. Les abonnés C# d'un signal sont appelés à la suite : l'exception empêche les caméras, abonnées après, de recevoir `PartieDemarree` (pas de rayon rouge, détection désactivée, aucun garde).
- **Fichiers modifiés :** aucun fichier du jeu (la ligne `Parcours` avait déjà été restaurée par A. Bondar) ; cette entrée du journal.
- **Vérification :** `dotnet build` : 0 avertissement, 0 erreur. Test sans interface sur la vraie scène : avec `Parcours` restauré, la caméra détecte le voleur placé dans son cône et l'immobilise, et un garde apparaît ; avec `Parcours` vidé, l'exception se reproduit, la caméra reste inactive et aucun garde n'apparaît. Les changements audio dans `CameraSurveillance.cs`, `CaptureGarde.cs` et `Immobilisation.cs` ne sont pas en cause : ils n'ont donc pas été annulés.
- **À valider par l'équipe :** une partie à deux fenêtres pour confirmer.

---

## 2026-11-28 — Musiques du menu et de fin de partie (conseils et extraits de code)

- **Outil et modèle :** Claude Code (extension VS Code), modèle Claude Opus 5.5.
- **Demandé par :** A. Bondar.
- **Tâche et branche :** faire jouer en boucle `Upbeat-menu.ogg` dans le menu principal et `PartyTonight-fin.ogg` à la fin de la partie ; `develop`.
- **Nature de l'aide :** extraits de code pour `Jeu/scripts/Audio/GestionnaireAudio.cs` (deux lecteurs de plus, menu au chargement de la scène, fin après le son de victoire) et instructions pour l'éditeur (boucle à l'importation, nœuds `AudioStreamPlayer`) ; le code est écrit dans le projet par A. Bondar.
- **Fichiers modifiés :** aucun fichier du jeu ; cette entrée du journal.
- **Vérification :** aucune pour l'instant (code donné dans la conversation).
- **À valider par l'équipe :** compiler après l'intégration ; écouter l'enchaînement menu → partie → fin → retour au menu.

---

## 2026-11-28 — Branche et commit de l'intégration audio

- **Outil et modèle :** Claude Code (extension VS Code), modèle Claude Opus 5.5 ; Git, Godot 4.7.2 .NET (sans interface).
- **Demandé par :** A. Bondar.
- **Tâche et branche :** créer `feature/implementation-audio` à partir de `develop` et y valider le travail audio.
- **Nature de l'aide :** gestion de version (branche, commit).
- **Fichiers :** le commit contient les fichiers décrits dans les entrées audio précédentes (scripts, scènes, `default_bus_layout.tres`, sons de `Jeu/audio/` et leurs `.import`). Laissés hors du commit : les fichiers `.mov` de `Jeu/audio/music/` (sources non utilisées par le jeu) et `Jeu/scenes/Gardes/arbre_animation_garde.tres` (seulement réordonné par Godot).
- **Vérification :** `dotnet build` : 0 avertissement, 0 erreur ; importation sans interface sans erreur. L'UID de `CauseImmobilisation.cs.uid`, signalé plus tôt comme invalide, est en fait valide : Godot l'a régénéré à l'identique ; l'erreur venait de son cache.
- **À valider par l'équipe :** une partie à deux fenêtres avant la demande de fusion.

---

## 2026-11-28 — Demande de fusion de l'intégration audio (#40)

- **Outil et modèle :** Claude Code (extension VS Code), modèle Claude Opus 5.5 ; GitHub CLI.
- **Demandé par :** A. Bondar.
- **Tâche et branche :** ouvrir la demande de fusion #62 de `feature/implementation-audio` vers `develop`, liée à l'issue #40.
- **Nature de l'aide :** rédaction de la description de la demande de fusion.
- **Fichiers modifiés :** cette entrée du journal.
- **Vérification :** critères de l'issue #40 comparés au travail fait.
- **À valider par l'équipe :** l'alarme de fin de minuterie et le son de sortie réussie, qui manquent encore pour fermer #40.

---

## 2026-11-28 — Son de sortie réussie et alarme de fin de minuterie (#40)

- **Outil et modèle :** Claude Code (extension VS Code), modèle Claude Opus 5.5 ; Godot 4.7.2 .NET (sans interface).
- **Demandé par :** A. Bondar.
- **Tâche et branche :** jouer `success` quand le voleur local sort du musée (et non plus à la victoire) ; faire jouer `timer_alarm.wav` en boucle pendant les 10 dernières secondes de la minuterie ; `feature/implementation-audio` (demande de fusion #62).
- **Nature de l'aide :** code généré, modifié directement dans le projet à la demande d'A. Bondar.
- **Fichiers modifiés :**
  - `Jeu/scripts/Audio/GestionnaireAudio.cs` : écoute `Partie.JoueurLocalSorti` (son de sortie, arrêt de l'alarme) et `Partie.SecondesRestantesChangees` (alarme à partir de `SecondesAlarmeMinuterie`, propriété exportée, 10 s par défaut) ; à la fin de la partie, la musique de fin attend la fin du son de sortie s'il joue encore.
  - `Jeu/scenes/Audio/GestionnaireAudio.tscn` : lecteur `AlarmeMinuterie` (bus `Effets`). La boucle de `timer_alarm.wav` était déjà réglée à l'importation.
- **Vérification :** `dotnet build` : 0 avertissement, 0 erreur. Test temporaire sans interface sur la vraie scène (supprimé ensuite) : musique du menu au chargement ; musique de partie au départ ; pas d'alarme à 12 s, alarme à 10 s ; à la sortie, `success` joue et l'alarme s'arrête ; à la fin, la musique de fin attend la fin de `success` puis démarre.
- **À valider par l'équipe :** une partie à deux fenêtres ; le volume de l'alarme par rapport à la musique.

---

## 2026-11-28 — Volume des bus, poussée et mise à jour de la demande de fusion #62

- **Outil et modèle :** Claude Code (extension VS Code), modèle Claude Opus 5.5 ; Git, GitHub CLI.
- **Demandé par :** A. Bondar.
- **Tâche et branche :** expliquer comment baisser le volume de la musique par son bus ; valider le réglage, pousser `feature/implementation-audio` et mettre à jour la demande de fusion #62 (elle ferme maintenant #40).
- **Nature de l'aide :** explications, gestion de version, description de la demande de fusion.
- **Fichiers modifiés :** `Jeu/default_bus_layout.tres` (volumes réglés par A. Bondar dans l'éditeur : `Musique` à environ −14 dB, `Effets` à environ −3 dB) ; `Jeu/scenes/Audio/GestionnaireAudio.tscn` (`unique_id` ajouté par Godot) ; cette entrée du journal. Le reformatage de `arbre_animation_garde.tres` par Godot a été annulé.
- **Vérification :** relecture du `git diff`.
- **À valider par l'équipe :** l'équilibre des volumes pendant une partie à deux fenêtres.

---

## 2026-11-28 — Sons des cinématiques (corde, prison, victoire) et équilibrage des volumes (#40)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; FFmpeg 9.0.2 ; Godot 4.7.2 .NET (sans interface).
- **Demandé par :** A. De Guise.
- **Tâche et branche :** intégrer trois enregistrements d'A. De Guise (`corde`, `prison`, `win`) aux cinématiques et équilibrer les volumes de la musique et des effets ; `feature/implementation-audio`.
- **Nature de l'aide :** traitement audio (découpe des silences, filtre passe-haut à 80 Hz, réduction du bruit de fond, fondus, normalisation à −18 LUFS, crête ≤ −1 dBFS) et modification directe des scènes.
- **Fichiers modifiés :**
  - `Jeu/audio/cinematiques/` : `corde.ogg`, `prison.ogg`, `victoire.ogg`. Dans `prison.ogg`, le « haha loser » est baissé de 9 dB sous le bruit de la prison qui tombe, et le silence entre les deux est raccourci à 0,6 s.
  - `cinematique_corde.tscn` : lecteur 3D `Accroche/Son`, lancé par la chronologie au début de la descente et de la remontée (l'adversaire l'entend selon la distance).
  - `cinematique_echec.tscn` : lecteur `Son`, lancé à 2,6 s, quand les barreaux commencent à tomber.
  - `cinematique_victoire.tscn` : lecteur `Son`, lancé au début de l'entrée (étoile).
  - Volumes : mesurés en LUFS, puis compensés par le `volume_db` de chaque lecteur (`GestionnaireAudio.tscn`, `joueur.tscn`) ; cibles : effets −18 LUFS, musique −21 LUFS, pas −24 LUFS (boucle), sans dépasser −1 dBFS en crête. Les bus `Musique` et `Effets` reviennent à 0 dB et servent de réglage global ; un limiteur (plafond −1 dB) sur `Master` évite la saturation quand plusieurs sons se superposent.
- **Vérification :** `dotnet build` : 0 erreur ; importation sans interface ; test temporaire (supprimé) : chaque son se lance au bon moment de sa chronologie, sur le bus `Effets`.
- **À valider par l'équipe :** l'équilibre à l'écoute pendant une partie à deux fenêtres ; le coup de poing et le dépôt d'œuvre restent un peu plus bas (crêtes déjà proches de 0 dBFS).

---

## 2026-11-28 — Sons de ramassage, de dépôt, de vente et de frappe ; musique de fin après le son de fin (#40)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; FFmpeg 9.0.2 ; Godot 4.7.2 .NET (sans interface).
- **Demandé par :** A. De Guise.
- **Tâche et branche :** remplacer les sons du voleur par quatre enregistrements d'A. De Guise et lancer la musique de fin seulement après le son de victoire, de défaite ou de prison ; `feature/implementation-audio`.
- **Nature de l'aide :** traitement audio (même chaîne que l'entrée précédente, −18 LUFS) et code généré, modifié directement dans le projet.
- **Fichiers modifiés :**
  - `Jeu/audio/sfx/` : `ramasse.ogg` (œuvre ramassée), `depot.ogg` (œuvre retirée de l'inventaire), `vente.ogg` (inventaire vidé sur la case verte), `frappe.ogg` (coup de poing qui touche). `Jeu/audio/cinematiques/haha.ogg` : le rire seul, tiré de `prison.ogg` au même niveau.
  - `joueur.tscn`, `SonsVoleur.cs` : nouveaux flux ; nouveau lecteur `VenteOeuvres`, joué par `OeuvresDeposees` (auparavant le même son que le dépôt).
  - `CinematiqueVictoire.cs` et sa scène : `SonVictoire` ou `SonDefaite` (le rire, sans la prison) selon le résultat ; le voleur sorti qui perd au butin entend le rire. Signal `SonTermine`.
  - `CinematiqueEchec.cs` et sa scène : signal `SonTermine` à la fin du son de prison.
  - `ControleurCinematiques.cs` : signal `SonFinTermine`, relayé depuis la cinématique de fin, ou émis tout de suite si aucune ne joue.
  - `GestionnaireAudio.cs`, `scene_principale.tscn` : la musique de fin démarre sur `SonFinTermine` (et attend toujours la fin du son de sortie).
- **Vérification :** `dotnet build` : 0 erreur ; test temporaire sans interface (supprimé) : signaux `SonTermine` des deux cinématiques, flux et volumes des lecteurs du voleur, musique de fin lancée tout de suite quand aucune cinématique de fin ne joue.
- **À valider par l'équipe :** l'écoute en partie ; `punch.wav`, `take_object.wav` et `place_object.wav` ne sont plus utilisés et peuvent être supprimés.

---

## 2026-11-28 — Deuxième partie du son de frappe en chuchotement (#40)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; FFmpeg 9.0.2.
- **Demandé par :** A. De Guise.
- **Tâche et branche :** rendre la deuxième partie de `frappe.ogg` moins forte, comme un chuchotement ; `feature/implementation-audio`.
- **Nature de l'aide :** traitement audio : deuxième partie baissée de 10 dB et allégée de ses graves (passe-haut à 350 Hz), soit environ 14 dB sous la première ; la première partie ne change pas.
- **Fichiers modifiés :** `Jeu/audio/sfx/frappe.ogg` ; cette entrée du journal.
- **Vérification :** enveloppe de volume mesurée ; importation sans interface sans erreur.
- **À valider par l'équipe :** l'écoute en partie.

---

## 2026-11-28 — « Tiens-toi » de nouveau compréhensible dans le son de frappe (#40)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; FFmpeg 9.0.2.
- **Demandé par :** A. De Guise.
- **Tâche et branche :** la deuxième partie de `frappe.ogg` (« tiens-toi ») n'était pas compréhensible ; `feature/implementation-audio`.
- **Nature de l'aide :** traitement audio. La découpe précédente coupait la fin du « toi » et le passe-haut à 350 Hz enlevait le corps de la voix. Nouvelle découpe jusqu'à la fin du mot, sans passe-haut ; la voix est seulement baissée d'environ 7 dB sous le coup.
- **Fichiers modifiés :** `Jeu/audio/sfx/frappe.ogg` ; cette entrée du journal.
- **Vérification :** enveloppe de volume mesurée (« tiens » et « toi » présents en entier) ; importation sans interface sans erreur.
- **À valider par l'équipe :** l'écoute en partie.

---

## 2026-11-28 — Son de frappe : coup d'origine suivi de « tiens-toi » (#40)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; FFmpeg 9.0.2.
- **Demandé par :** A. De Guise.
- **Tâche et branche :** garder le son de coup qui existait déjà (`punch.wav`) et placer le « tiens-toi » d'A. De Guise juste après ; `feature/implementation-audio`.
- **Nature de l'aide :** traitement audio : `punch.wav` sans ses 0,64 s de silence du début, crête à −1 dBFS ; « tiens-toi » 0,38 s après le coup, environ 2 dB sous lui. La première partie de l'enregistrement `frappe` n'est plus utilisée.
- **Fichiers modifiés :** `Jeu/audio/sfx/frappe.ogg` ; cette entrée du journal. `punch.wav` reste la source du coup : il ne faut plus le supprimer.
- **Vérification :** enveloppe de volume mesurée ; importation sans interface sans erreur.
- **À valider par l'équipe :** l'écoute en partie.

---

## 2026-11-28 — Claque plus forte dans le son de frappe (#40)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; FFmpeg 9.0.2.
- **Demandé par :** A. De Guise.
- **Tâche et branche :** rendre le coup (`punch.wav`) plus fort que le « tiens-toi » ; `feature/implementation-audio`.
- **Nature de l'aide :** traitement audio : coup monté de 14 dB dans un limiteur (crête toujours à −1 dBFS), soit environ 6 dB de plus perçus ; le reste du silence du début est retiré (le coup part tout de suite). Le « tiens-toi » ne change pas.
- **Fichiers modifiés :** `Jeu/audio/sfx/frappe.ogg` ; cette entrée du journal.
- **Vérification :** enveloppe de volume mesurée ; importation sans interface sans erreur.
- **À valider par l'équipe :** l'écoute en partie.

---

## 2026-11-28 — README final et vérification de la remise (#41)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; Blender 5.2 ; Godot 4.7.2 .NET.
- **Demandé par :** A. De Guise.
- **Tâche et branche :** rédiger le README final et vérifier que le projet respecte l'énoncé du TP 2, le GDD et les notes de cours ; `feature/readme-final`.
- **Nature de l'aide :** audit du projet (composantes obligatoires, GDD, contraintes, ressources), modélisation par scripts Python Blender, placement des œuvres dans la scène, ménage du dépôt, rédaction.
- **Fichiers créés ou modifiés :**
  - `README.md` : équipe et répartition des tâches (d'après les demandes de fusion), emplacement des composantes (ajout du menu, de l'audio, de la sauvegarde, des caméras de surveillance, des animations des voleurs), niveaux de difficulté, écarts par rapport au GDD (œuvres ajoutées, Vénus, délai de grâce des caméras, musique d'introduction, alarme), section sur l'IA complétée et tableau des ressources avec leur source et leur licence.
  - `Blender/oeuvres/scripts/creer_tableaux_manquants.py` (nouveau) : crée Le Cri des Ombres, La Forêt silencieuse et Mémoire d'un océan (GDD, liste des œuvres 3.a, b, d) à partir du cadre et du fond d'« Un hiver sans fin ».
  - `Blender/oeuvres/scripts/creer_venus_de_milo.py` (nouveau) : Vénus de Milo stylisée sur le socle de « Statue de Vol-au-Vent ». Le modèle Sketchfab prévu n'était pas utilisable : seul son `.gltf` avait été versé, sans `scene.bin`.
  - `Blender/oeuvres/02_la_venus_de_milo.blend`, `27_le_cri_des_ombres.blend`, `28_la_foret_silencieuse.blend`, `29_memoire_dun_ocean.blend` et leurs `.glb` dans `Jeu/assets/modeles/oeuvres/` (nouveaux).
  - `Jeu/scenes/scene_principale.tscn` : les quatre œuvres, placées contre des murs pleins (lancers de rayons sur le modèle du musée pour éviter les portes) ; Vénus dans la salle des sculptures, Le Cri des Ombres et Mémoire d'un océan dans la salle des peintures, La Forêt silencieuse (échelle 0,85) dans la salle voisine.
  - `Documents/` renommé `docs/`, comme le demande l'énoncé ; chemins mis à jour dans `Jeu/AGENTS.md`.
  - Supprimés, car inutilisés : `Jeu/audio/sfx/punch.wav`, `take_object.wav`, `place_object.wav` (et leurs `.import`) ; `punch.wav` est déjà inclus dans `frappe.ogg`, et l'historique Git le conserve. Aussi : les copies `.blend1`, `Blender/musee/Musee.glb` (doublon de celui du jeu), `Blender/musee/rapport_textures.txt` et `Blender/oeuvres/venus/` (modèle incomplet).
  - `Blender/oeuvres/utilisation-ia-poisson-volant.md` et `utilisation-ia-noir-profond.md` : renommés (noms tronqués qui commençaient par « # ») ; « [Ton nom] » remplacé par l'autrice, comme dans `Blender/gardien/utilisation-ia-garde.md`.
  - `Blender/oeuvres/Utilisation IA.md` : la phrase sur la Vénus téléchargée est remplacée par une explication du remplacement.
- **Vérification :** `dotnet build` : 0 avertissement, 0 erreur ; ouverture de l'éditeur et lancement sans interface sans erreur ni avertissement ; captures dans le jeu (scène temporaire, supprimée ensuite) : les quatre œuvres sont visibles, face à la salle, collées au mur et à l'écart des portes.
- **À valider par l'équipe :** l'apparence des quatre nouvelles œuvres, leurs valeurs et leurs poids ; la répartition des tâches du README ; la source des musiques et des sons `.wav`, déclarés comme faits par l'équipe.

---

## 2026-11-29 — Code rapproché des notes de cours, vérification finale de la remise (#41)

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5, avec des sous-agents ; Godot 4.7.2 .NET ; Blender 5.2.
- **Demandé par :** A. De Guise.
- **Tâche et branche :** rendre le code le plus semblable possible aux notes de cours (sinon le plus simple possible à expliquer), corriger les risques relevés à la vérification de la remise, puis revérifier l'énoncé, le GDD et la propreté du code ; `feature/readme-final`.
- **Nature de l'aide :** comparaison du code avec les notes de cours 1, 2, 3, 4, 6, 10, 11, 12 et 13, refactorisation, revue de code complète, tests automatisés temporaires (supprimés ensuite), mise à jour du README.
- **Changements, par commit :**
  - Avertissements de Godot : largeur minimale des étiquettes à retour à la ligne (écran de fin, aide de l'inventaire).
  - Menu et réseau (cours 11, 4) : menu principal dans une scène faite de nœuds (`scenes/Menu/menu_principal.tscn`) et un script court ; voleurs créés par le MultiplayerSpawner à partir de `joueur_clovis.tscn` et `joueur_agnes.tscn`, autorité donnée dans `Joueur._EnterTree` ; confirmations de l'hôte en `Rpc(Authority)`.
  - Joueur, inventaire, interface (cours 2, 3, 4, 10) : déplacement et orientation comme au cours, caméra enfant du joueur, playback de l'AnimationTree gardé en champ, `IInventaire` et `IOeuvreVolable` supprimés, boucles au lieu de LINQ, sauvegarde du classement en JSON (`DonneesClassement`, `ServiceClassement`, `user://classement.json`).
  - Audio et cinématiques (cours 6) : `GestionnaireAudio` en Autoload de scène avec une réserve de lecteurs et des ressources `SignalSonore` ; `GestionnaireCameras` (Autoload) ; chaque cinématique gère l'état du jeu ; `ControleurCinematiques` simplifié.
  - Gardes et mini-carte (cours 3, 12, 13) : maillage de navigation précalculé (`ressources/navigation/maillage_musee.tres`), déplacement du garde comme l'AgentController du cours, compteurs de temps ; mini-carte en marqueurs 3D sur des couches visuelles, sans dessin 2D.
  - Revue finale : sons qui continuaient dans le menu, inventaire resté ouvert à la fin, texte de la victoire par déconnexion, dépôt réévalué tant que le voleur est dans la zone, montants au format fr-CA, sons déplacés dans des composants de présentation (`SonsVoleur`, `SonsGarde`, `SonsPartie`), code mort, valeurs sans nom, style uniformisé.
  - `Jeu/AGENTS.md` déplacé à la racine du dépôt (ce n'est pas un fichier du jeu) ; README mis à jour (répartition des tâches d'après les tableaux de projet GitHub, emplacements, multijoueur, audio, écarts) ; cette entrée.
- **Vérification :** `dotnet build` : 0 avertissement, 0 erreur ; import, éditeur sans interface et lancement fenêtré sans erreur ni avertissement ; les 21 scènes ouvertes dans l'éditeur sans avertissement de configuration ; parties réseau à deux instances : vol, poussée, garde, caméra, dépôt, inventaire plein, sortie, les trois issues de fin, déconnexion de l'hôte et du client, retour au menu.
- **À valider par l'équipe :** l'écoute des sons en vraie partie, sur deux ordinateurs ; la sensation de la caméra, qui n'est plus lissée ; les modes de caméra balayage et aléatoire ; les anciens records (`classement.cfg`) ne sont plus lus ; une nouvelle cuisson du maillage de navigation dans l'éditeur ne verrait pas les boîtes de collision des œuvres (calculées au lancement) : vérifier les parcours des gardes après une recuisson.

---

## 2026-11-29 — Version 1.0.0 : fusion de develop dans main et builds du jeu

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5 ; Godot 4.7.2 .NET.
- **Demandé par :** A. De Guise.
- **Tâche et branche :** faire la release de `develop` vers `main` (étiquette `1.0.0`) et joindre des builds du jeu ; branche `release/1.0.0`, tirée de `develop`.
- **Nature de l'aide :** préparation de la demande de fusion et de la release GitHub, export des builds.
- **Fichiers créés ou modifiés :**
  - `docs/utilisation-ai.md` : cette entrée.
  - `Jeu/project.godot` : « Import ETC2 ASTC » activé (section `[rendering]`), exigé par Godot pour exporter vers macOS, dont le modèle d'export n'existe qu'en universel (x86_64 et arm64).
  - Hors dépôt (ignorés ou non versionnés) : `Jeu/export_presets.cfg` (préréglages Windows et Linux x86_64 avec pck intégré, macOS universel non signé) et `Jeu/MonetMonetMonet.sln` (exigé par l'export C# de Godot, absent du dépôt).
  - Artefacts joints à la release : `MonetMonetMonet-1.0.0-windows-x86_64.zip`, `MonetMonetMonet-1.0.0-linux-x86_64.zip` et `MonetMonetMonet-1.0.0-macos-universal.zip`.
- **Vérification :** `dotnet build` : 0 avertissement, 0 erreur ; import sans interface sans erreur ni avertissement ; exports Windows, Linux et macOS sans erreur (l'application macOS contient les assemblies .NET pour arm64 et x86_64) ; l'exécutable Windows exporté démarre et charge les scripts C# (lancement sans interface de quelques secondes).
- **À valider par l'équipe :** jouer une partie avec les builds (surtout Linux, non testé ; après décompression, rendre le fichier exécutable avec `chmod +x`). Le build macOS n'est ni signé ni notarié, et n'a pas été testé sur un Mac : au premier lancement, clic droit sur l'application puis « Ouvrir » (ou `xattr -cr "Monet, Monet, Monet.app"`). Après la fusion, ramener `main` dans `develop` pour y reporter cette entrée.

---

## 2026-11-29 — Publication de la version 1.0.0

- **Outil et modèle :** Claude Code (application de bureau), modèle Claude Opus 5.5.
- **Demandé par :** A. De Guise.
- **Tâche et branche :** fusionner la demande de fusion #65 (`release/1.0.0` vers `main`) et publier la release `1.0.0` ; entrée ajoutée sur `retour/main-vers-develop`, tirée de `main`, pour ramener `main` dans `develop`.
- **Nature de l'aide :** fusion de la PR #65 (commit de fusion `bf64fd2`) et publication de la release GitHub `1.0.0`, étiquetée sur ce commit, avec les builds Windows, Linux et macOS.
- **Fichiers créés ou modifiés :**
  - `docs/utilisation-ai.md` : cette entrée.
- **Vérification :** l'étiquette `1.0.0` pointe sur le commit de fusion de `main` ; la release est publiée (plus en brouillon) et marquée comme la plus récente, avec ses trois archives.
- **À valider par l'équipe :** fusionner cette branche dans `develop` (elle y ramène l'entrée du journal de la release et le réglage « Import ETC2 ASTC ») ; jouer une partie avec les builds, surtout macOS et Linux, non testés.
