# Convertit un cycle de marche CMU (BVH, conversion Bruce Hahne) en FBX pour Unity (squelette seul, Humanoid).
# Usage : python make_walk.py 35_01.bvh debut fin sortie.fbx
import sys, bpy, math
src, start, end, out = sys.argv[-4], int(sys.argv[-3]), int(sys.argv[-2]), sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.fps = 120
SCALE = 0.0254 / 0.45  # unites CMU (pouce / 0,45) -> metres
bpy.ops.import_anim.bvh(filepath=src, global_scale=SCALE, frame_start=1, use_fps_scale=False, update_scene_fps=False, update_scene_duration=True, rotate_mode='NATIVE', axis_forward='-Z', axis_up='Y')
arm = bpy.context.object
arm.name = 'Walk'
scene.frame_start, scene.frame_end = start + 1, end + 1  # image BVH n = image Blender n + 1
# mesures de controle : hauteur des pieds et avance du bassin
import mathutils
def world(bone, f):
    scene.frame_set(f); return arm.matrix_world @ arm.pose.bones[bone].head
h0 = world('Hips', scene.frame_start); h1 = world('Hips', scene.frame_end)
print('WALK hips start', tuple(round(v, 3) for v in h0), 'end', tuple(round(v, 3) for v in h1), 'stride', round((h1 - h0).length, 3))
for f in range(scene.frame_start, scene.frame_end + 1, 10):
    l = world('LeftToeBase', f); r = world('RightToeBase', f); hp = world('Hips', f); hd = world('Head', f)
    print('WALK f', f, 'L z', round(l.z, 3), 'R z', round(r.z, 3), 'hips z', round(hp.z, 3), 'head z', round(hd.z, 3))
bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'ARMATURE'}, add_leaf_bones=False, bake_anim=True, bake_anim_use_all_bones=True,
    bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True, bake_anim_step=4, bake_anim_simplify_factor=0,
    axis_forward='-Z', axis_up='Y', primary_bone_axis='Y', secondary_bone_axis='X', armature_nodetype='NULL')
print('WALK exported', out)
