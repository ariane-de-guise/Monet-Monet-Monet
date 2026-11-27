"""
Ajoute au gardien les animations dont le jeu a besoin (GDD p. 9 et 12), puis exporte le modèle.

    blender -b Blender/gardien/Gardien.blend --python Blender/gardien/scripts/animer_garde.py

- Repos : l'animation « Idel » faite à la main, renommée comme celles des voleurs et mise en boucle.
- Marche (patrouille) et Course (poursuite) : reprises de Clovis, dont l'armature a les mêmes os
  aux mêmes positions de repos (même script de création), puis adaptées au garde : marche plus
  raide et tête qui balaie la salle ; course penchée vers l'avant.
- Attraper (capture) : nouvelle, jouée une fois quand le garde touche le voleur.

Le script peut être relancé : il remplace les actions qu'il a créées.
"""
import math
import os

import bpy
from mathutils import Quaternion, Vector

DOSSIER = os.path.dirname(os.path.abspath(bpy.data.filepath))
SOURCE_VOLEUR = os.path.join(DOSSIER, "..", "player", "Clovis.blend")
EXPORT = os.path.join(DOSSIER, "..", "..", "Jeu", "assets", "modeles", "gardien.glb")

ARMATURE = bpy.data.objects["Garde_Armature"]
OS = ("Hanches", "Torse", "Tete", "Bras_G", "Bras_D", "Jambe_G", "Jambe_D")
AXE_X = Vector((1.0, 0.0, 0.0))
AXE_Y = Vector((0.0, 1.0, 0.0))


def signe_vers_avant(nom_os):
    """Signe de l'angle (autour de l'axe X local) qui amène l'os vers l'avant du personnage (-Y)."""
    repere = ARMATURE.data.bones[nom_os].matrix_local.to_3x3()
    avant = (repere @ AXE_Y).y
    apres = (repere @ (Quaternion(AXE_X, math.radians(10.0)) @ AXE_Y)).y
    return 1.0 if apres < avant else -1.0


def rotation_avant(nom_os, degres):
    """Rotation qui amène l'os de « degres » vers l'avant (négatif : vers l'arrière)."""
    return Quaternion(AXE_X, math.radians(degres) * signe_vers_avant(nom_os))


def rotation_axe(degres):
    """Rotation autour de l'axe de l'os (la tête qui regarde à gauche ou à droite)."""
    return Quaternion(AXE_Y, math.radians(degres))


def nouvelle_action(nom, cyclique):
    ancienne = bpy.data.actions.get(nom)
    if ancienne is not None:
        bpy.data.actions.remove(ancienne)
    action = bpy.data.actions.new(nom)
    action.use_fake_user = True
    action.use_cyclic = cyclique
    return action


def assigner(action):
    """Lie l'action à l'armature du garde (créneaux d'action de Blender 4.4+)."""
    donnees = ARMATURE.animation_data or ARMATURE.animation_data_create()
    donnees.action = action
    if donnees.action_slot is None:
        creneau = action.slots[0] if len(action.slots) else action.slots.new("OBJECT", ARMATURE.name)
        donnees.action_slot = creneau


def cle(nom_os, image, rotation, position):
    os_pose = ARMATURE.pose.bones[nom_os]
    os_pose.rotation_mode = "QUATERNION"
    os_pose.rotation_quaternion = rotation if rotation is not None else Quaternion()
    os_pose.location = position if position is not None else Vector()
    os_pose.keyframe_insert("rotation_quaternion", frame=image)
    os_pose.keyframe_insert("location", frame=image)


def poser(image, poses):
    """poses : {os: (rotation, position)} ; les os absents reviennent au repos."""
    for nom_os in OS:
        rotation, position = poses.get(nom_os, (None, None))
        cle(nom_os, image, rotation, position)


def copier_du_voleur(nom):
    """Copie l'action « nom » de Clovis, comme point de départ à adapter au garde."""
    with bpy.data.libraries.load(SOURCE_VOLEUR, link=False) as (_, cible):
        cible.actions = [nom]
    copie = cible.actions[0]
    copie.name = f"{nom}_Voleur"
    return copie


def echantillonner(action_source, image):
    """Rotation et position de chaque os dans l'action source, à l'image donnée."""
    assigner(action_source)
    bpy.context.scene.frame_set(image)
    return {
        nom_os: (ARMATURE.pose.bones[nom_os].rotation_quaternion.copy(),
                 ARMATURE.pose.bones[nom_os].location.copy())
        for nom_os in OS
    }


def adapter(nom, source, retouche):
    """Reprend la source image par image et applique la retouche propre au garde."""
    debut, fin = (int(v) for v in source.frame_range)
    images = list(range(debut, fin + 1, 2))
    if images[-1] != fin:
        images.append(fin)
    poses = {image: echantillonner(source, image) for image in images}

    action = nouvelle_action(nom, cyclique=True)
    assigner(action)
    for image, pose in poses.items():
        phase = (image - debut) / (fin - debut)
        poser(image, retouche(pose, phase))
    bpy.data.actions.remove(source)
    return action


def retouche_marche(pose, phase):
    """Garde en patrouille : buste droit, bras moins amples, tête qui balaie la salle."""
    rotation, position = pose["Torse"]
    pose["Torse"] = (rotation.slerp(Quaternion(), 0.5), position)
    for bras in ("Bras_G", "Bras_D"):
        rotation, position = pose[bras]
        pose[bras] = (Quaternion().slerp(rotation, 0.7), position)
    pose["Tete"] = (rotation_axe(18.0 * math.sin(phase * 2.0 * math.pi)), Vector())
    return pose


def retouche_course(pose, _phase):
    """Garde en poursuite : penché vers l'avant, tête relevée vers le voleur."""
    rotation, position = pose["Torse"]
    pose["Torse"] = (rotation_avant("Torse", 12.0) @ rotation, position)
    pose["Tete"] = (rotation_avant("Tete", -10.0), Vector())
    return pose


def creer_attraper():
    """Le garde plonge vers le voleur, bras tendus, puis l'agrippe (20 images, jouée une fois)."""
    action = nouvelle_action("Attraper", cyclique=False)
    assigner(action)
    accroupi = Vector((0.0, -0.03, 0.0))
    poser(1, {})
    poser(6, {
        "Hanches": (None, accroupi),
        "Torse": (rotation_avant("Torse", 25.0), None),
        "Tete": (rotation_avant("Tete", -20.0), None),
        "Bras_G": (rotation_avant("Bras_G", 95.0), None),
        "Bras_D": (rotation_avant("Bras_D", 95.0), None),
        "Jambe_G": (rotation_avant("Jambe_G", 25.0), None),
        "Jambe_D": (rotation_avant("Jambe_D", -20.0), None),
    })
    poser(11, {
        "Hanches": (None, accroupi),
        "Torse": (rotation_avant("Torse", 20.0), None),
        "Tete": (rotation_avant("Tete", -15.0), None),
        "Bras_G": (rotation_avant("Bras_G", 70.0) @ rotation_axe(-15.0), None),
        "Bras_D": (rotation_avant("Bras_D", 70.0) @ rotation_axe(15.0), None),
        "Jambe_G": (rotation_avant("Jambe_G", 20.0), None),
        "Jambe_D": (rotation_avant("Jambe_D", -15.0), None),
    })
    poser(20, {
        "Torse": (rotation_avant("Torse", 8.0), None),
        "Bras_G": (rotation_avant("Bras_G", 60.0) @ rotation_axe(-15.0), None),
        "Bras_D": (rotation_avant("Bras_D", 60.0) @ rotation_axe(15.0), None),
    })
    return action


def preparer_repos():
    repos = bpy.data.actions.get("Repos") or bpy.data.actions["Idel"]
    repos.name = "Repos"
    repos.use_cyclic = True
    repos.use_fake_user = True
    return repos


def ranger_dans_nla(actions):
    """Une piste NLA (en sourdine) par action, comme pour les voleurs."""
    donnees = ARMATURE.animation_data
    for piste in list(donnees.nla_tracks):
        donnees.nla_tracks.remove(piste)
    for action in actions:
        assigner(action)
        piste = donnees.nla_tracks.new()
        piste.name = action.name
        bande = piste.strips.new(action.name, int(action.frame_range[0]), action)
        bande.action_slot = donnees.action_slot
        piste.mute = True
    assigner(actions[0])


def main():
    bpy.context.preferences.filepaths.save_version = 0
    repos = preparer_repos()
    marche = adapter("Marche", copier_du_voleur("Marche"), retouche_marche)
    course = adapter("Course", copier_du_voleur("Course"), retouche_course)
    attraper = creer_attraper()
    ranger_dans_nla([repos, marche, course, attraper])
    bpy.context.scene.frame_set(1)

    bpy.ops.wm.save_mainfile()
    bpy.ops.export_scene.gltf(
        filepath=os.path.normpath(EXPORT),
        export_format="GLB",
        export_animations=True,
        export_animation_mode="ACTIONS",
        export_cameras=False,
        export_lights=False,
    )
    print("Animations du garde :", [a.name for a in bpy.data.actions])


main()
