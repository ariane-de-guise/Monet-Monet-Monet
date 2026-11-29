# Utilisation de l'IA – Script de la nouvelle peinture

**Projet :** Monet, Monet, Monet (GDD TP-2) – 420-5A4-ST Programmation de jeux 3D
**Auteur :** Laurianne Loiselle

## Outil

Claude (Anthropic), en novembre 2026. Seul le script de la nouvelle peinture est couvert.

## Ce que l'IA a fait

Un script Python pour Blender (`creer_tableau.py`) qui crée un tableau avec :

- un sujet original, absent de la liste du GDD : « La Baleine du Crépuscule » (une baleine qui flotte dans le ciel au coucher du soleil, au-dessus de collines, avec un petit phare et des nuages);
- une image faite de formes 3D colorées superposées en couches, avec des matériaux unis et sans texture;
- le cadre de l'annexe 6 du GDD (rangées de triangles en haut et en bas, vignes sur les côtés);
- un seul objet mesh (cadre et peinture ensemble).

## Mes choix

- Une peinture qui n'est pas déjà dans le GDD, avec un sujet laissé à l'IA.
- Image en formes colorées en 3D, matériaux unis, sans texture.
- Cadre de l'annexe 6 du GDD.
- Format large (environ 2 pour 1), un seul objet, relief marqué.
- Le sujet, la composition et les couleurs ont été choisis par l'IA.

## Ce que j'ai fait moi-même

Exportation dans Godot.