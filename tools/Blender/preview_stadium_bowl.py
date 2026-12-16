"""Apercu d'une variante exportee (relit le .bytes TLBW comme le jeu : verifie l'export et la lightmap).

Usage : python3 tools/Blender/preview_stadium_bowl.py <Resources/Models/StadiumBowl> <variante> <ambiance> <sortie.png> [lod]
Rendu sans lumiere : couleur = texture (UV1) x lightmap (UV2) x LightmapRange, comme le shader Touchline/StadiumBaked.
Plans : camera de diffusion (Unity 0, 24, 62 -> centre) et plan large depuis le coin.
"""
import bpy, sys, os, gzip, struct, math
import numpy as np
from mathutils import Vector

LIGHTMAP_RANGE = 3.0
SLOT_TINT = [(1, 1, 1), (.35, .45, .6), (.55, .58, .62), (1, 1, 1), (.05, .05, .06), (.9, .3, .2), (1, 1, .9)]


def read(path, lod):
    data = gzip.open(path).read(); o = 7
    for level in range(2):
        n, subs = struct.unpack_from("<IB", data, o); o += 5
        pos = np.frombuffer(data, "<i2", n * 3, o).reshape(n, 3) / 100.0; o += n * 6
        o += n * 3   # normales
        uv0 = np.frombuffer(data, "<f4", n * 2, o).reshape(n, 2); o += n * 8
        uv1 = np.frombuffer(data, "<u2", n * 2, o).reshape(n, 2) / 65535.0; o += n * 4
        tris = []
        for s in range(subs):
            c, = struct.unpack_from("<I", data, o); o += 4
            idx = np.frombuffer(data, "<u4", c, o).reshape(-1, 3); o += c * 4; tris.append(idx)
        if level == lod: return pos, uv0, uv1, tris


def main():
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    folder, variant, ambiance, out = a[:4]; lod = int(a[4]) if len(a) > 4 else 0
    pos, uv0, uv1, tris = read(os.path.join(folder, variant + ".bytes"), lod)
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    me = bpy.data.meshes.new("bowl"); verts = [(p[0], p[2], p[1]) for p in pos]
    faces, mats = [], []
    for s, idx in enumerate(tris):
        for t in idx: faces.append((int(t[0]), int(t[2]), int(t[1]))); mats.append(s)
    me.from_pydata(verts, [], faces)
    l0, l1 = me.uv_layers.new(name="UV0"), me.uv_layers.new(name="UV1")
    for poly in me.polygons:
        poly.material_index = mats[poly.index]
        for li in poly.loop_indices:
            v = me.loops[li].vertex_index; l0.data[li].uv = uv0[v]; l1.data[li].uv = uv1[v]
    rendering = os.path.join(folder, "..", "..", "Rendering", "PolyHaven")
    lm = bpy.data.images.load(os.path.join(folder, f"{variant}_{ambiance}.jpg"))
    textures = [os.path.join(rendering, "concrete_albedo.jpg"), os.path.join(folder, "seat_strip.png"), os.path.join(rendering, "metal_albedo.jpg"),
                os.path.join(rendering, "metal_albedo.jpg"), None, None, None]
    for s in range(7):
        m = bpy.data.materials.new(f"s{s}"); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
        outn = nt.nodes.new("ShaderNodeOutputMaterial"); em = nt.nodes.new("ShaderNodeEmission"); nt.links.new(em.outputs[0], outn.inputs[0])
        mul = nt.nodes.new("ShaderNodeMixRGB"); mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1
        mul.inputs[1].default_value = (*SLOT_TINT[s], 1); mul.inputs[2].default_value = (1, 1, 1, 1)
        if textures[s]:
            t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(textures[s])
            u = nt.nodes.new("ShaderNodeUVMap"); u.uv_map = "UV0"; nt.links.new(u.outputs[0], t.inputs[0])
            tint = nt.nodes.new("ShaderNodeMixRGB"); tint.blend_type = "MULTIPLY"; tint.inputs[0].default_value = 1
            tint.inputs[2].default_value = (*SLOT_TINT[s], 1); nt.links.new(t.outputs[0], tint.inputs[1]); nt.links.new(tint.outputs[0], mul.inputs[1])
        if s < 5:
            lt = nt.nodes.new("ShaderNodeTexImage"); lt.image = lm; u1 = nt.nodes.new("ShaderNodeUVMap"); u1.uv_map = "UV1"
            nt.links.new(u1.outputs[0], lt.inputs[0])
            sc_ = nt.nodes.new("ShaderNodeVectorMath"); sc_.operation = "SCALE"; sc_.inputs[3].default_value = LIGHTMAP_RANGE
            nt.links.new(lt.outputs[0], sc_.inputs[0]); nt.links.new(sc_.outputs[0], mul.inputs[2])
        nt.links.new(mul.outputs[0], em.inputs[0]); me.materials.append(m)
    ob = bpy.data.objects.new("bowl", me); sc.collection.objects.link(ob)
    bpy.ops.mesh.primitive_plane_add(size=1); g = bpy.context.object; g.scale = (170, 125, 1)
    gm = bpy.data.materials.new("g"); gm.use_nodes = True; e = gm.node_tree.nodes.new("ShaderNodeEmission")
    e.inputs[0].default_value = (.12, .3, .08, 1) if ambiance != "night" else (.1, .25, .07, 1)
    gm.node_tree.links.new(e.outputs[0], gm.node_tree.nodes["Material Output"].inputs[0]); g.data.materials.append(gm)
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (.5, .62, .78, 1) if ambiance != "night" else (.02, .025, .04, 1)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.lens_unit = "FOV"; cam.data.angle = math.radians(60); cam.data.clip_end = 600
    cam.location = (0, 62, 24) if "coin" not in out else (95, 70, 30)
    cam.rotation_mode = "QUATERNION"; cam.rotation_quaternion = (Vector((0, -12, 4)) - cam.location).to_track_quat("-Z", "Y")
    sc.render.engine = "CYCLES"; sc.cycles.samples = 4; sc.cycles.device = "CPU"
    sc.view_settings.view_transform = "Standard"; sc.render.resolution_x, sc.render.resolution_y = 1280, 640
    sc.render.filepath = out; bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
