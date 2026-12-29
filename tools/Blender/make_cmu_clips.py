# Convertit des extraits de la base CMU (BVH, conversion Bruce Hahne) en FBX pour Unity (squelette seul, Humanoid),
# comme make_walk.py, pour une liste de gestes. Chaque extrait est borne autour du pic de vitesse du pied qui frappe.
# Usage : python make_cmu_clips.py <cmu-mocap/data> <dossier de sortie>
# Source : https://github.com/una-dinosauria/cmu-mocap (meme conversion que cgspeed.com). Licence : Resources/Animations/CMU-terms.txt.
import sys, os, bpy
data, out = sys.argv[-2], sys.argv[-1]
SCALE = 0.0254 / 0.45  # unites CMU (pouce / 0,45) -> metres
FPS = 120
# nom du clip, fichier, os dont le pic de vitesse donne le contact, secondes gardees avant et apres ce pic
CLIPS = [
    ('Shot Instep A', '010/10_02.bvh', 'RightToeBase', .9, 1.0),
    ('Shot Instep B', '010/10_03.bvh', 'RightToeBase', .9, 1.0),
    ('Shot Instep C', '010/10_05.bvh', 'RightToeBase', .9, 1.0),
    ('Shot Instep D', '010/10_06.bvh', 'RightToeBase', .9, 1.0),
    ('Shot Instep E', '011/11_01.bvh', 'RightToeBase', .9, 1.0),
]
# Deplacements : nom du clip, fichier, premiere et derniere image de la capture (indice BVH, 120 par seconde ; l'indice 0 est la pose en T).
# Run Stop : course a 4,2 m/s puis arret en petits pas (2 s) et debout. Run Turn 90 : virage de 90 degres a gauche en course (2,3 a 3,6 m/s).
# Shuffle Strafe : un cycle de pas chasses (pieds ecartes -> serres -> ecartes) d'un deplacement defensif lateral.
MOVES = [
    ('Run Stop', '104/104_56.bvh', 24, 288),
    ('Run Turn 90', '016/16_51.bvh', 12, 174),
    ('Shuffle Strafe', '078/78_30.bvh', 198, 246),
]
import math
def load(rel, name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene; scene.render.fps = FPS
    bpy.ops.import_anim.bvh(filepath=os.path.join(data, rel), global_scale=SCALE, frame_start=1, use_fps_scale=False, update_scene_fps=False,
                            update_scene_duration=True, rotate_mode='NATIVE', axis_forward='-Z', axis_up='Y')
    arm = bpy.context.object; arm.name = name.replace(' ', '')
    return scene, arm
def export(arm, name):
    bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + '.fbx'), use_selection=True, object_types={'ARMATURE'}, add_leaf_bones=False, bake_anim=True,
        bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True, bake_anim_step=4,
        bake_anim_simplify_factor=0, axis_forward='-Z', axis_up='Y', primary_bone_axis='Y', secondary_bone_axis='X', armature_nodetype='NULL')
for name, rel, first, last in MOVES:
    scene, arm = load(rel, name)
    scene.frame_start, scene.frame_end = first + 1, last + 1  # image Blender = indice BVH + 1
    def world(b, f):
        scene.frame_set(f); return (arm.matrix_world @ arm.pose.bones[b].head).copy()
    def side(f):  # vecteur unitaire horizontal vers la droite du sujet
        v = world('RightUpLeg', f) - world('LeftUpLeg', f); v.z = 0; return v.normalized()
    # Cap : la capture est tournee autour de la verticale pour que le sujet regarde vers l'avant (-Y de Blender, +Z d'Unity) a la premiere image.
    # Unity garde alors l'orientation d'origine du clip (MixamoImportSettings) : son reglage par defaut redresse le corps de la premiere image,
    # et un coureur penche en avant ou un defenseur flechi se retrouvait bascule en arriere, pieds en l'air (film proto-dep1).
    import mathutils
    hip = arm.pose.bones['Hips']; frames = list(range(scene.frame_start, scene.frame_end + 1)); mats = []
    for f in frames: scene.frame_set(f); mats.append(arm.matrix_world @ hip.matrix)
    scene.frame_set(scene.frame_start); r0 = side(scene.frame_start); facing = mathutils.Vector((0, 0, 1)).cross(r0)
    turn = mathutils.Matrix.Rotation(-math.atan2(facing.x, -facing.y), 4, 'Z')
    inv = arm.matrix_world.inverted()
    for f, m in zip(frames, mats):
        scene.frame_set(f); hip.matrix = inv @ turn @ m
        hip.keyframe_insert('location', frame=f); hip.keyframe_insert('rotation_euler', frame=f)
    scene.frame_set(scene.frame_start); r1 = side(scene.frame_start); f1 = mathutils.Vector((0, 0, 1)).cross(r1)
    lean = lambda f: math.degrees((world('Neck', f) - world('Hips', f)).angle(mathutils.Vector((0, 0, 1))))
    print('CMU %s : regard a la premiere image (%.2f, %.2f) attendu (0, -1) ; buste penche de %.0f deg au debut, %.0f a la fin ; pied le plus bas %.3f m'
          % (name, f1.x, f1.y, lean(scene.frame_start), lean(scene.frame_end), min(min(world('LeftToeBase', f).z, world('RightToeBase', f).z) for f in range(scene.frame_start, scene.frame_end + 1, 6))))
    # vitesse du bassin tous les 0,1 s (m/s), sa composante vers la droite du sujet, et lacet du bassin depuis le debut (deg, + = vers la gauche du sujet)
    s0 = side(scene.frame_start); rows = []
    for f in range(scene.frame_start, scene.frame_end - 11, 12):
        d = world('Hips', f + 12) - world('Hips', f); d.z = 0; s = side(f)
        rows.append('%.2f/%.2f/%.0f' % (d.length * 10, d.dot(s) * 10, math.degrees(math.atan2(s0.x * s.y - s0.y * s.x, s0.dot(s)))))
    print('CMU %s : %s indices %d a %d, duree %.3f s ; vitesse/vers la droite/lacet par 0,1 s : %s' % (name, rel, first, last, (last - first) / FPS, ' '.join(rows)))
    # Pose de reference du fichier : Blender ecrit comme pose par defaut celle de l'image courante, et Unity en tire l'avatar du clip (taille, sens des pieds).
    # Avec une pose flechie (fin du cycle de pas chasses), le bassin sortait 15 cm trop haut et les pieds pointes vers le sol (films proto-dep1 et 2).
    # On exporte donc depuis l'image 1 (pose en T de la conversion), remontee pour que ses chevilles soient a la hauteur d'un pied pose de l'extrait.
    ankle = min(min(world('LeftFoot', f).z, world('RightFoot', f).z) for f in range(scene.frame_start, scene.frame_end + 1, 3))
    scene.frame_set(1); rest = min(world('LeftFoot', 1).z, world('RightFoot', 1).z)
    hip.matrix = inv @ mathutils.Matrix.Translation((0, 0, ankle - rest)) @ arm.matrix_world @ hip.matrix; hip.keyframe_insert('location', frame=1)
    bpy.context.view_layer.update()
    print('CMU %s : pose de reference image 1, bassin %.2f m, chevilles %.2f m (extrait : cheville posee %.2f m)' % (name, (arm.matrix_world @ hip.head).z,
          min((arm.matrix_world @ arm.pose.bones[b].head).z for b in ('LeftFoot', 'RightFoot')), ankle))
    export(arm, name)
for name, rel, bone, before, after in CLIPS:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene; scene.render.fps = FPS
    bpy.ops.import_anim.bvh(filepath=os.path.join(data, rel), global_scale=SCALE, frame_start=1, use_fps_scale=False, update_scene_fps=False,
                            update_scene_duration=True, rotate_mode='NATIVE', axis_forward='-Z', axis_up='Y')
    arm = bpy.context.object; arm.name = name.replace(' ', '')
    last = scene.frame_end
    def world(b, f):
        scene.frame_set(f); return (arm.matrix_world @ arm.pose.bones[b].head).copy()
    # image 1 = pose en T ajoutee par la conversion : jamais dans l'extrait
    peak, speed, prev = 2, 0, world(bone, 2)
    for f in range(3, last + 1):
        cur = world(bone, f); v = (cur - prev).length * FPS; prev = cur
        if v > speed: speed, peak = v, f
    start = max(2, peak - round(before * FPS)); end = min(last, peak + round(after * FPS))
    scene.frame_start, scene.frame_end = start, end
    h0, h1 = world('Hips', start), world('Hips', end)
    low = min(min(world('LeftToeBase', f).z, world('RightToeBase', f).z) for f in range(start, end + 1, 6))
    print('CMU %s : %s images %d a %d, contact image %d (%.3f s dans le clip, pied %.1f m/s), duree %.3f s, bassin %.2f m, pied le plus bas %.3f m'
          % (name, rel, start, end, peak, (peak - start) / FPS, speed, (end - start) / FPS, (h1 - h0).length, low))
    bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + '.fbx'), use_selection=True, object_types={'ARMATURE'}, add_leaf_bones=False, bake_anim=True,
        bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True, bake_anim_step=4,
        bake_anim_simplify_factor=0, axis_forward='-Z', axis_up='Y', primary_bone_axis='Y', secondary_bone_axis='X', armature_nodetype='NULL')
