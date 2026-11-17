# Consignes pour les agents d'IA

Ce projet Godot 4 (C#) est le jeu « Monet, Monet, Monet » du TP2. L'énoncé autorise
l'intelligence artificielle à condition de déclarer tout ce qu'elle produit.

## Obligatoire : journaliser chaque intervention

Après **chaque** tâche, ajoute une entrée à la fin de `../Documents/utilisation-ai.md` avec :

- la date, l'outil et le modèle utilisés, et la personne qui a fait la demande ;
- la tâche (avec le numéro d'issue, s'il y en a un) et la branche ;
- la liste des fichiers créés ou modifiés, avec une phrase sur le rôle de chacun ;
- la nature de l'aide (code généré, correction, revue, documentation…) ;
- comment le travail a été vérifié (compilation, test dans Godot) ;
- ce qui reste à faire ou à valider par l'équipe.

Ne modifie pas les entrées existantes, sauf pour corriger une erreur.

## Revues de code

- Les revues ne portent pas sur le dossier `../Blender/` (fichiers sources des modèles 3D de
  l'équipe) : ne pas l'examiner, ne pas y signaler de problème et ne pas le modifier.
- Le modèle exporté utilisé par le jeu (`assets/modeles/*.glb`) fait partie de la revue.

## Conventions du projet

- Scripts en C#, noms et commentaires en français, indentation par tabulations.
- Références au GDD : `../Documents/GDD-TP2.pdf`.
- Aucune touche lue directement : toutes les entrées passent par l'InputMap
  (noms dans `scripts/Entrees/ActionsEntree.cs`).
- États gérés par énumérations ou machines à états, valeurs numériques en propriétés
  exportées ou constantes nommées, une responsabilité par script, signaux plutôt que
  références directes entre systèmes.
- Le projet doit se compiler et s'ouvrir sans erreur ni avertissement dans Godot 4.7.
