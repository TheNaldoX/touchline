"""Aller-retour FBX : importe un clip Mixamo (squelette seul), applique une
fonction de correction optionnelle, reexporte avec des reglages qui gardent le
squelette, les noms d'os, l'echelle (cm) et les axes (Y haut) du fichier d'origine.

Usage : python3 fbx_roundtrip.py <entree.fbx> <sortie.fbx> [mode]
mode : 'none' (test pur) ou nom d'une correction de fix_clips.py
"""
import bpy, sys, os

def export(out, scale_opt='FBX_SCALE_ALL'):
    bpy.ops.export_scene.fbx(
        filepath=out, use_selection=False, object_types={'ARMATURE'},
        global_scale=1.0, apply_unit_scale=True, apply_scale_options=scale_opt,
        bake_space_transform=False, axis_forward='-Z', axis_up='Y',
        add_leaf_bones=False, armature_nodetype='NULL', use_armature_deform_only=False,
        primary_bone_axis='Y', secondary_bone_axis='X',
        bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True,
        bake_anim_simplify_factor=0.0, bake_anim_step=1.0, path_mode='AUTO')

if __name__ == '__main__':
    a = [x for x in sys.argv[sys.argv.index('--') + 1:]] if '--' in sys.argv else sys.argv[1:]
    src, out = a[0], a[1]
    opt = a[2] if len(a) > 2 else 'FBX_SCALE_ALL'
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=src)
    export(out, opt)
