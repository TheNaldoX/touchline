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
