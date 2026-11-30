# Crée une Vénus de Milo stylisée (GDD, Contenu, liste des œuvres, 1.b), dans le style des autres
# statues : formes simples, matériaux unis, posée sur le socle de « Statue de Vol-au-Vent ».
#
# Utilisation (depuis la racine du dépôt) :
#   blender -b Blender/oeuvres/04_statue_de_vol_au_vent.blend --python Blender/oeuvres/scripts/creer_venus_de_milo.py
# Le script enregistre Blender/oeuvres/02_la_venus_de_milo.blend et exporte
# Jeu/assets/modeles/oeuvres/02_la_venus_de_milo.glb.

import math
import os

import bmesh
import bpy

RACINE_DEPOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
FICHIER = "02_la_venus_de_milo"
HAUT_SOCLE = 0.16
SEGMENTS = 96
NOMBRE_PLIS = 14

# Profil du corps (rayon, hauteur au-dessus du socle) : drapé du bas, hanches, taille, buste, cou.
PROFIL_CORPS = (
    (0.0, 0.0), (0.16, 0.0), (0.16, 0.03), (0.135, 0.2), (0.125, 0.34), (0.13, 0.4),
    (0.12, 0.46), (0.095, 0.53), (0.1, 0.6), (0.115, 0.65), (0.11, 0.69),
    (0.05, 0.71), (0.028, 0.73), (0.028, 0.78), (0.0, 0.78),
)


def materiau(nom, couleur, rugosite):
    mat = bpy.data.materials.new(nom)
    noeud = mat.node_tree.nodes["Principled BSDF"]
    noeud.inputs["Base Color"].default_value = (*couleur, 1.0)
    noeud.inputs["Roughness"].default_value = rugosite
    return mat


def ajouter(objet, mat, parent):
    objet.data.materials.append(mat)
    objet.parent = parent
    bpy.ops.object.shade_smooth()
    return objet


def tour(nom, profil, ecrasement, plis=0.0):
    """Fait tourner un profil (rayon, hauteur) autour de l'axe z, aplati en y comme un corps.

    plis : creux des plis verticaux, en fraction du rayon (0 = surface lisse).
    """
    maillage = bpy.data.meshes.new(nom)
    bm = bmesh.new()
    anneaux = []
    for rayon, hauteur in profil:
        anneau = []
        for i in range(SEGMENTS):
            t = 2 * math.pi * i / SEGMENTS
            r = rayon * (1 + plis * math.sin(NOMBRE_PLIS * t + 3 * hauteur))
            anneau.append(bm.verts.new((r * math.cos(t), r * ecrasement * math.sin(t), HAUT_SOCLE + hauteur)))
        anneaux.append(anneau)
    for bas, haut in zip(anneaux, anneaux[1:]):
        for i in range(SEGMENTS):
            j = (i + 1) % SEGMENTS
            bm.faces.new((bas[i], bas[j], haut[j], haut[i]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(maillage)
    bm.free()
    objet = bpy.data.objects.new(nom, maillage)
    bpy.context.scene.collection.objects.link(objet)
    bpy.context.view_layer.objects.active = objet
    objet.select_set(True)
    return objet


def primitive(operateur, **parametres):
    operateur(**parametres)
    return bpy.context.active_object


for nom in ("Bird", "Wind"):
    bpy.data.objects.remove(bpy.data.objects[nom], do_unlink=True)
socle = bpy.data.objects["Plinth"]
racine = bpy.data.objects.new("la_venus_de_milo", None)
bpy.context.scene.collection.objects.link(racine)
socle.parent = racine

marbre = materiau("Marbre", (0.93, 0.91, 0.86), 0.35)
drape = materiau("Drape", (0.85, 0.82, 0.76), 0.55)

# Corps : le drapé couvre le bas jusqu'aux hanches ; le haut est nu (même marbre, plus clair).
corps = ajouter(tour("Corps", PROFIL_CORPS, 0.75), marbre, racine)
jupe = ajouter(tour("Drape", PROFIL_CORPS[:7] + ((0.0, 0.46),), 0.8, plis=0.06), drape, racine)
jupe.scale = (1.04, 1.04, 1.0)

# Le pli du drapé, noué en biais sur les hanches.
pli = ajouter(primitive(bpy.ops.mesh.primitive_torus_add, major_radius=0.125, minor_radius=0.018,
                         location=(0, 0, HAUT_SOCLE + 0.45), rotation=(math.radians(12), 0, 0)), drape, racine)
pli.scale = (1.05, 0.85, 1.0)

# Tête légèrement tournée, chignon et moignons des bras (la statue n'a plus de bras).
tete = ajouter(primitive(bpy.ops.mesh.primitive_uv_sphere_add, radius=0.06,
                          location=(0.01, -0.005, HAUT_SOCLE + 0.835)), marbre, racine)
tete.scale = (0.9, 0.95, 1.15)
ajouter(primitive(bpy.ops.mesh.primitive_uv_sphere_add, radius=0.035,
                  location=(0.0, 0.055, HAUT_SOCLE + 0.86)), marbre, racine)
for cote in (-1, 1):
    bras = ajouter(primitive(bpy.ops.mesh.primitive_cylinder_add, radius=0.028, depth=0.07,
                             location=(cote * 0.115, 0, HAUT_SOCLE + 0.655), rotation=(0, math.radians(cote * 40), 0)), marbre, racine)
    bras.name = "Epaule_gauche" if cote < 0 else "Epaule_droite"
tete.name = "Tete"
pli.name = "Pli_drape"

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RACINE_DEPOT, "Blender", "oeuvres", FICHIER + ".blend"))
bpy.ops.export_scene.gltf(filepath=os.path.join(RACINE_DEPOT, "Jeu", "assets", "modeles", "oeuvres", FICHIER + ".glb"),
                          export_format="GLB")
print("Créé :", FICHIER)
