"""Apercus des modules de stade (Workbench, sans GPU) : planche des modules + les 4 paliers assembles.

Usage : python3 tools/Blender/render_previews.py <dossier_apercus>
Les emplacements recopient Core/StadiumPlan.cs (a garder synchronises). Le terrain est un simple plan vert ;
les tribunes procedurales existantes du jeu ne sont pas dessinees : on ne voit que ce que les modules ajoutent.
"""
import bpy, sys, os, math, importlib.util
from mathutils import Vector

here = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("msm", os.path.join(here, "make_stadium_modules.py"))
msm = importlib.util.module_from_spec(spec); sys.argv_backup = sys.argv; spec.loader.exec_module(msm)

def placements(tier):
    P = [("Tunnel", 0, -37, 0, -1)]
    if tier < 1: return P
    i = .70710678
    for sx in (-1, 1):
        for sz in (-1, 1):
            P += [("StandCorner", sx * 60, sz * 44.5, sx * i, sz * i), ("FloodlightMast", sx * 76, sz * 44, sx, 0)]
    if tier < 2: return P
    roof = "RoofCantilever" if tier >= 3 else "RoofOpen"
    for e in (-1, 1):
        for k in range(4): P.append((roof, e * 59, (k - 1.5) * 22, e, 0))
    if tier < 3: return P
    for e in (-1, 1):
        for k in (-1, 0, 1): P.append(("StandDouble", e * 72.5, k * 22, e, 0))
    return P

def place(name, x, y, out_xy, tall_front=False):
    """Cree le module ; l'axe 'arriere' (+Y local) est tourne vers out_xy (vers le terrain si tall_front)."""
    ob = msm.MODULES[name]().mesh(name)
    ox, oy = out_xy
    if tall_front: ox, oy = -ox, -oy
    ob.rotation_euler = (0, 0, math.atan2(-ox, oy))   # +Y local -> (ox, oy)
    ob.location = (x, y, 0)
    return ob

def setup(res=(1600, 900)):
    sc = bpy.context.scene; sc.render.engine = 'BLENDER_WORKBENCH'
    sc.render.resolution_x, sc.render.resolution_y = res
    sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'MATERIAL'; sh.show_cavity = False; sh.background_type = 'VIEWPORT'
    sc.display.render_aa = '8'
    sc.world = bpy.data.worlds.new("w"); sc.world.color = (.62, .78, .95)
    sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 82
    return sc

def camera(loc, target, lens=35):
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); bpy.context.scene.collection.objects.link(cam)
    cam.data.lens = lens; cam.data.clip_end = 2000
    cam.location = loc; d = Vector(target) - Vector(loc); cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.camera = cam
    return cam

def clear():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)

def render(path):
    bpy.context.scene.render.filepath = path; bpy.ops.render.render(write_still=True)

def pitch():
    bpy.ops.mesh.primitive_plane_add(size=1, location=(0, 0, -0.02)); p = bpy.context.object; p.scale = (105, 68, 1)
    m = bpy.data.materials.new("grass"); m.diffuse_color = (.18, .45, .16, 1); p.data.materials.append(m)
    bpy.ops.mesh.primitive_plane_add(size=1, location=(0, 0, -0.05)); g = bpy.context.object; g.scale = (230, 170, 1)
    m2 = bpy.data.materials.new("ground"); m2.diffuse_color = (.35, .36, .34, 1); g.data.materials.append(m2)

def ghost():
    """Tribunes procedurales existantes (StadiumGeometry), grossierement, pour situer les modules."""
    m = bpy.data.materials.new("existing"); m.diffuse_color = (.78, .72, .62, 1)
    def box(cx, cy, cz, sx, sy, sz):
        bpy.ops.mesh.primitive_cube_add(location=(cx, cy, cz)); o = bpy.context.object; o.scale = (sx / 2, sy / 2, sz / 2); o.data.materials.append(m)
    for sz in (-1, 1): box(0, sz * 44, 2.9, 119, 10, 5.85)            # tribunes laterales (z -> Y)
    box(0, -55, 8, 119, 10, 8)                                           # second anneau d'en face
    for e in (-1, 1): box(e * 65.5, 0, 3.1, 11.5, 88, 6.2); box(e * 72, 0, 4.5, .5, 90, 9)   # virages et murs

def main():
    out = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else sys.argv[-1]
    os.makedirs(out, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True); setup()
    # 1) planche des modules (facade 3/4), alignes sur une rangee
    clear(); x = 0; row = 0
    big = ["StandSingle", "StandDouble", "StandCorner", "RoofCantilever", "RoofOpen"]
    for name in msm.MODULES:
        ob = msm.MODULES[name]().mesh(name)
        if name == "FloodlightMast": ob.scale = (1, 1, 1)
        if name in big:
            w = max(ob.dimensions.x, 4); x += w / 2; ob.location = (x, 0, 0); x += w / 2 + 6
    x2 = 0
    for name in msm.MODULES:
        if name in big: continue
        ob = [o for o in bpy.data.objects if o.name == name]
        ob = msm.MODULES[name]().mesh(name); w = max(ob.dimensions.x, 4)
        x2 += w / 2; ob.location = (x2, 40 if name != "FloodlightMast" else 55, 0); x2 += w / 2 + 12
    bpy.ops.mesh.primitive_plane_add(size=600, location=(60, 20, -.01)); gp = bpy.context.object
    mm = bpy.data.materials.new("floor"); mm.diffuse_color = (.45, .47, .45, 1); gp.data.materials.append(mm)
    camera((52, -112, 72), (55, 30, 6), 30); render(os.path.join(out, "modules.jpg"))
    # 2) paliers assembles (camera du cote +Z, comme la tele du jeu)
    for tier in range(4):
        clear(); pitch(); ghost()
        for (n, px, pz, ox, oz) in placements(tier):
            # repere jeu (x long, z large) -> Blender (X, Y) ; Z haut
            place(n, px, pz, (ox, oz), tall_front=(n in msm.TALL_FRONT))
        camera((-105, 135, 95), (0, -4, 4), 34); render(os.path.join(out, "stadium-tier%d.jpg" % tier))
        print("tier", tier, len(placements(tier)), "modules", flush=True)

main()
