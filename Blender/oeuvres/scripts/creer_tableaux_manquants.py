# Crée les trois tableaux fictifs du GDD qui manquaient encore (Contenu, liste des œuvres, 3.a, b, d) :
# Le Cri des Ombres, La Forêt silencieuse et Mémoire d'un océan.
#
# Chaque tableau part de « Un hiver sans fin » (12_un_hiver_sans_fin.blend) pour garder le même
# cadre (annexe 6), le même fond en dégradé et le même style : des couches de formes colorées
# superposées de l'arrière (y = 0,085) vers l'avant (y ≈ -0,15).
#
# Utilisation (depuis la racine du dépôt) :
#   blender -b Blender/oeuvres/12_un_hiver_sans_fin.blend --python Blender/oeuvres/scripts/creer_tableaux_manquants.py
# Le script enregistre un .blend par tableau dans Blender/oeuvres/ et exporte le .glb dans
# Jeu/assets/modeles/oeuvres/.

import math
import os

import bmesh
import bpy

RACINE_DEPOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
DOSSIER_BLEND = os.path.join(RACINE_DEPOT, "Blender", "oeuvres")
DOSSIER_GLB = os.path.join(RACINE_DEPOT, "Jeu", "assets", "modeles", "oeuvres")
FICHIER_BASE = os.path.join(DOSSIER_BLEND, "12_un_hiver_sans_fin.blend")

# Toile : x de -0,89 à 0,89 et z de -0,59 à 0,59 ; la face avant regarde vers -y.
DEMI_LARGEUR = 0.89
DEMI_HAUTEUR = 0.59
EPAISSEUR_COUCHE = 0.02
Y_FOND = 0.07
ECART_COUCHES = 0.022
OBJETS_CONSERVES = {"Canvas_Back", "Frame", "Frame_Lip"}


def y_couche(rang):
    """Profondeur de la face arrière de la couche ; plus le rang est grand, plus elle est devant."""
    return Y_FOND - rang * ECART_COUCHES


def materiau(nom, couleur, emission=0.3, rugosite=0.9, metal=0.0):
    mat = bpy.data.materials.new(nom)
    noeud = mat.node_tree.nodes["Principled BSDF"]
    noeud.inputs["Base Color"].default_value = (*couleur, 1.0)
    noeud.inputs["Emission Color"].default_value = (*couleur, 1.0)
    noeud.inputs["Emission Strength"].default_value = emission
    noeud.inputs["Roughness"].default_value = rugosite
    noeud.inputs["Metallic"].default_value = metal
    return mat


def forme(nom, polygones, rang, mat, parent):
    """Extrude un ou plusieurs polygones (listes de points x, z) sur l'épaisseur d'une couche."""
    maillage = bpy.data.meshes.new(nom)
    bm = bmesh.new()
    y = y_couche(rang)
    for points in polygones:
        sommets = [bm.verts.new((x, y, z)) for x, z in points]
        face = bm.faces.new(sommets)
        extrusion = bmesh.ops.extrude_face_region(bm, geom=[face], use_keep_orig=True)
        nouveaux = [g for g in extrusion["geom"] if isinstance(g, bmesh.types.BMVert)]
        bmesh.ops.translate(bm, verts=nouveaux, vec=(0.0, -EPAISSEUR_COUCHE, 0.0))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(maillage)
    bm.free()
    objet = bpy.data.objects.new(nom, maillage)
    objet.data.materials.append(mat)
    objet.parent = parent
    bpy.context.scene.collection.objects.link(objet)
    return objet


def bornes(x, z):
    return (max(-DEMI_LARGEUR, min(DEMI_LARGEUR, x)), max(-DEMI_HAUTEUR, min(DEMI_HAUTEUR, z)))


def bande(profil, bas=-DEMI_HAUTEUR, pas=48):
    """Bande qui part du bas de la toile jusqu'au profil z = profil(x)."""
    xs = [-DEMI_LARGEUR + 2 * DEMI_LARGEUR * i / pas for i in range(pas + 1)]
    return [(-DEMI_LARGEUR, bas), *(bornes(x, profil(x)) for x in xs), (DEMI_LARGEUR, bas)]


def ellipse(cx, cz, rx, rz, cotes=32, angle=0.0):
    points = []
    for i in range(cotes):
        t = 2 * math.pi * i / cotes
        x, z = rx * math.cos(t), rz * math.sin(t)
        points.append(bornes(cx + x * math.cos(angle) - z * math.sin(angle), cz + x * math.sin(angle) + z * math.cos(angle)))
    return points


def sapin(cx, base, hauteur, largeur):
    """Silhouette de sapin à trois étages."""
    points = [(cx - largeur * 0.08, base), (cx - largeur * 0.08, base + hauteur * 0.1)]
    for bas, haut, demi in ((0.1, 0.45, 0.5), (0.38, 0.72, 0.36), (0.65, 1.0, 0.22)):
        points += [(cx - largeur * demi, base + hauteur * bas), (cx - largeur * demi * 0.45, base + hauteur * haut)]
    sommet = [(cx, base + hauteur)]
    droite = [(2 * cx - x, z) for x, z in reversed(points)]
    return [bornes(x, z) for x, z in points + sommet + droite]


def changer_degrade(couleurs):
    rampe = next(n for n in bpy.data.materials["Back_Gradient"].node_tree.nodes if n.type == "VALTORGB")
    for element, couleur in zip(rampe.color_ramp.elements, couleurs):
        element.color = (*couleur, 1.0)


def changer_cadre(couleur_bois, couleur_bordure):
    for nom, couleur in (("Frame_Wood", couleur_bois), ("Frame_Lip", couleur_bordure)):
        noeud = bpy.data.materials[nom].node_tree.nodes["Principled BSDF"]
        noeud.inputs["Base Color"].default_value = (*couleur, 1.0)
        noeud.inputs["Emission Color"].default_value = (*couleur, 1.0)


def preparer(nom_racine):
    """Retire le contenu de « Un hiver sans fin » et renomme la racine."""
    for objet in list(bpy.data.objects):
        if objet.type == "MESH" and objet.name not in OBJETS_CONSERVES:
            bpy.data.objects.remove(objet, do_unlink=True)
    for maillage in [m for m in bpy.data.meshes if m.users == 0]:
        bpy.data.meshes.remove(maillage)
    for mat in [m for m in bpy.data.materials if m.users == 0]:
        bpy.data.materials.remove(mat)
    racine = next(o for o in bpy.data.objects if o.type == "EMPTY")
    racine.name = nom_racine
    return racine


def cri_des_ombres(racine):
    # Couchant rouge et violet ; des ombres étirées crient sur un pont, sous un ciel qui tourbillonne.
    changer_degrade(((0.95, 0.45, 0.12), (0.75, 0.18, 0.2), (0.25, 0.06, 0.22)))
    changer_cadre((0.16, 0.06, 0.05), (0.75, 0.55, 0.2))
    for i, (couleur, rayon) in enumerate((((0.98, 0.6, 0.15), 0.5), ((0.9, 0.3, 0.12), 0.34), ((0.6, 0.12, 0.2), 0.2))):
        anneau = ellipse(0.35, 0.3, rayon * 1.5, rayon * 0.6, angle=0.25)
        forme(f"Tourbillon_{i}", [anneau], i, materiau(f"Tourbillon_{i}", couleur, emission=0.6), racine)
    forme("Fjord", [bande(lambda x: -0.05 + 0.12 * math.sin(3 * x + 1))], 3,
          materiau("Fjord", (0.12, 0.08, 0.3)), racine)
    forme("Pont", [[(-0.89, -0.59), (-0.89, -0.32), (0.89, 0.02), (0.89, -0.12), (-0.2, -0.59)]], 4,
          materiau("Pont", (0.35, 0.18, 0.1)), racine)
    forme("Rambarde", [[(-0.89, -0.2), (0.89, 0.12), (0.89, 0.09), (-0.89, -0.24)]], 5,
          materiau("Rambarde", (0.2, 0.1, 0.06)), racine)
    ombres = []
    for cx, hauteur, penche in ((-0.55, 0.62, -0.15), (-0.2, 0.5, 0.1), (0.45, 0.42, 0.2)):
        corps = [(cx - 0.07, -0.55), (cx + penche - 0.04, -0.55 + hauteur), (cx + penche + 0.04, -0.55 + hauteur), (cx + 0.07, -0.55)]
        ombres += [corps, ellipse(cx + penche, -0.5 + hauteur, 0.075, 0.1, cotes=20)]
    forme("Ombres", ombres, 6, materiau("Ombres", (0.04, 0.02, 0.05), emission=0.1), racine)
    yeux = []
    for cx, hauteur, penche in ((-0.55, 0.62, -0.15), (-0.2, 0.5, 0.1), (0.45, 0.42, 0.2)):
        for dx in (-0.03, 0.03):
            yeux.append(ellipse(cx + penche + dx, -0.48 + hauteur, 0.016, 0.022, cotes=12))
        yeux.append(ellipse(cx + penche, -0.55 + hauteur, 0.022, 0.035, cotes=12))
    forme("Cris", yeux, 7, materiau("Cris", (1.0, 0.85, 0.6), emission=3.0), racine)


def foret_silencieuse(racine):
    # Forêt de sapins dans la brume, sous une lune pâle ; plus les arbres sont proches, plus ils sont sombres.
    changer_degrade(((0.75, 0.85, 0.78), (0.45, 0.62, 0.58), (0.12, 0.25, 0.28)))
    changer_cadre((0.12, 0.16, 0.1), (0.6, 0.62, 0.45))
    forme("Lune", [ellipse(-0.45, 0.32, 0.12, 0.12)], 0, materiau("Lune", (0.95, 0.97, 0.9), emission=2.5), racine)
    rangees = (
        (0.55, 0.06, (0.42, 0.58, 0.52), 9),
        (0.65, 0.08, (0.3, 0.45, 0.38), 8),
        (0.8, 0.1, (0.18, 0.32, 0.25), 7),
        (0.95, 0.12, (0.1, 0.2, 0.15), 6),
    )
    for rang, (hauteur, largeur, couleur, nombre) in enumerate(rangees):
        base = -0.25 - rang * 0.1
        arbres = [sapin(-0.85 + (1.7 * (i + 0.5 * (rang % 2))) / nombre, base, hauteur * (0.8 + 0.25 * math.sin(i * 2.3 + rang)), largeur * 2.2)
                  for i in range(nombre)]
        sol = bande(lambda x, b=base: b + 0.02 * math.sin(5 * x + rang))
        forme(f"Sapins_{rang}", arbres + [sol], 1 + rang * 2, materiau(f"Sapins_{rang}", couleur, emission=0.25), racine)
        if rang < 3:
            brume = bande(lambda x, b=base: b + 0.12 + 0.03 * math.sin(4 * x + rang), bas=base + 0.02)
            forme(f"Brume_{rang}", [brume], 2 + rang * 2, materiau(f"Brume_{rang}", (0.85, 0.92, 0.88), emission=0.6), racine)
    lucioles = [ellipse(x, z, 0.012, 0.012, cotes=10) for x, z in ((-0.2, -0.3), (0.1, -0.42), (0.4, -0.25), (0.62, -0.45), (-0.6, -0.48))]
    forme("Lucioles", lucioles, 9, materiau("Lucioles", (1.0, 0.95, 0.5), emission=4.0), racine)


def memoire_ocean(racine):
    # Coucher de soleil sur la mer : vagues en couches, un voilier au loin et une queue de baleine qui replonge.
    changer_degrade(((1.0, 0.8, 0.55), (0.55, 0.7, 0.85), (0.15, 0.3, 0.55)))
    changer_cadre((0.08, 0.12, 0.22), (0.8, 0.7, 0.45))
    forme("Soleil", [ellipse(0.0, 0.02, 0.2, 0.2)], 0, materiau("Soleil", (1.0, 0.65, 0.3), emission=2.5), racine)
    forme("Reflet", [ellipse(0.0, -0.12, 0.05, 0.12, cotes=16)], 2, materiau("Reflet", (1.0, 0.8, 0.45), emission=2.0), racine)
    bleus = ((0.35, 0.55, 0.75), (0.22, 0.42, 0.65), (0.12, 0.3, 0.55), (0.07, 0.2, 0.42), (0.04, 0.12, 0.3))
    for i, couleur in enumerate(bleus):
        hauteur = -0.02 - i * 0.12
        profil = (lambda x, h=hauteur, k=i: h + 0.035 * math.sin(8 * x + k * 1.7) + 0.02 * math.sin(19 * x + k))
        rang = 1 + i * 2
        forme(f"Vagues_{i}", [bande(profil)], rang, materiau(f"Vagues_{i}", couleur, emission=0.3), racine)
        if i in (1, 3):
            ecume = [ellipse(-0.7 + j * 0.35 + 0.1 * i, hauteur + 0.03, 0.06, 0.012, cotes=12) for j in range(5)]
            forme(f"Ecume_{i}", ecume, rang + 1, materiau(f"Ecume_{i}", (0.95, 0.97, 1.0), emission=1.0), racine)
    voilier = [[(-0.55, -0.02), (-0.43, -0.02), (-0.46, -0.05), (-0.53, -0.05)], [(-0.5, -0.02), (-0.5, 0.15), (-0.44, -0.01)]]
    forme("Voilier", voilier, 2, materiau("Voilier", (0.1, 0.08, 0.12)), racine)
    queue = [[(0.4, -0.45), (0.44, -0.3), (0.3, -0.2), (0.38, -0.22), (0.47, -0.27), (0.56, -0.22), (0.64, -0.2), (0.5, -0.3), (0.53, -0.45)]]
    forme("Baleine", queue, 8, materiau("Baleine", (0.05, 0.08, 0.15)), racine)


TABLEAUX = (
    ("27_le_cri_des_ombres", "le_cri_des_ombres", cri_des_ombres),
    ("28_la_foret_silencieuse", "la_foret_silencieuse", foret_silencieuse),
    ("29_memoire_dun_ocean", "memoire_dun_ocean", memoire_ocean),
)

for fichier, racine_nom, composer in TABLEAUX:
    bpy.ops.wm.open_mainfile(filepath=FICHIER_BASE)
    composer(preparer(racine_nom))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(DOSSIER_BLEND, fichier + ".blend"))
    bpy.ops.export_scene.gltf(filepath=os.path.join(DOSSIER_GLB, fichier + ".glb"), export_format="GLB")
    print("Créé :", fichier)
