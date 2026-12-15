# Niveaux de détail du joueur (Touchline) : simplification Blender (bpy 5.x, réduction
# « collapse ») de chaque pièce de footballer.json, mêmes os et mêmes poids de peau.
#
#   python3 make_player_lods.py <Resources/Models>
#
# Écrit footballer-lod1.json et footballer-lod2.json (format de footballer.json) avec,
# pour chaque sommet, « source » : l'indice global du sommet le plus proche du modèle
# détaillé, qui sert au jeu à reporter les formes de mélange (carrure, visage, coiffure).
import json, os, sys
import bpy, bmesh
import numpy as np
from scipy.spatial import cKDTree

OUT = sys.argv[-1]
# Part de triangles conservée par pièce (matériau MakeHuman -> rapport) et par niveau.
RATIOS = {1: {0: .30, 1: .35, 2: .55, 3: .55, 6: 1.0, 7: .55},
          2: {0: .10, 1: .12, 2: .30, 3: .30, 6: .50, 7: .25}}
WELD = 1e-5  # m : fusion des sommets dupliqués aux coutures UV avant simplification

src = json.load(open(os.path.join(OUT, 'footballer.json')))
offsets = np.cumsum([0] + [len(p['position']) // 3 for p in src['parts']])

def simplify(part, ratio):
    P = np.array(part['position']).reshape(-1, 3); UV = np.array(part['uv']).reshape(-1, 2)
    SI = np.array(part['skinIndex']).reshape(-1, 4); SW = np.array(part['skinWeight']).reshape(-1, 4)
    T = np.array(part['index']).reshape(-1, 3)
    bm = bmesh.new(); uv_layer = bm.loops.layers.uv.new('uv'); deform = bm.verts.layers.deform.verify()
    verts = [bm.verts.new(p) for p in P]; bm.verts.ensure_lookup_table()
    for i, v in enumerate(verts):
        for b, w in zip(SI[i], SW[i]):
            if w > 0: v[deform][int(b)] = float(w)
    for t in T:
        try: f = bm.faces.new([verts[k] for k in t])
        except ValueError: continue
        for loop, k in zip(f.loops, t): loop[uv_layer].uv = UV[k]
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=WELD)
    mesh = bpy.data.meshes.new('lod'); bm.to_mesh(mesh); bm.free()
    ob = bpy.data.objects.new('lod', mesh); bpy.context.scene.collection.objects.link(ob)
    if ratio < 1:
        mod = ob.modifiers.new('d', 'DECIMATE'); mod.ratio = ratio; mod.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = ob; bpy.ops.object.modifier_apply(modifier='d')
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.triangulate(bm, faces=bm.faces)
    uv_layer = bm.loops.layers.uv.active; deform = bm.verts.layers.deform.active
    keys, out_p, out_n, out_uv, out_si, out_sw, index = {}, [], [], [], [], [], []
    for f in bm.faces:
        for loop in f.loops:
            v = loop.vert; uv = tuple(round(c, 5) for c in loop[uv_layer].uv)
            key = (v.index, uv)
            if key not in keys:
                keys[key] = len(out_p); out_p.append(tuple(v.co)); out_n.append(tuple(v.normal)); out_uv.append(uv)
                groups = sorted(v[deform].items(), key=lambda g: -g[1])[:4] if deform else []
                s = sum(w for _, w in groups) or 1
                groups += [(0, 0)] * (4 - len(groups))
                out_si.append([g for g, _ in groups]); out_sw.append([round(w / s, 4) for _, w in groups])
            index.append(keys[key])
    bm.free(); bpy.data.objects.remove(ob); bpy.data.meshes.remove(mesh)
    out_p = np.array(out_p)
    _, near = cKDTree(P).query(out_p)
    return {'material': part['material'], 'position': out_p.round(5).reshape(-1).tolist(), 'normal': np.array(out_n).round(4).reshape(-1).tolist(),
            'uv': np.array(out_uv).reshape(-1).tolist(), 'skinIndex': np.array(out_si).reshape(-1).tolist(),
            'skinWeight': np.array(out_sw).reshape(-1).tolist(), 'index': index}, near

for level, ratios in RATIOS.items():
    parts, source = [], []
    for i, part in enumerate(src['parts']):
        lod, near = simplify(part, ratios[part['material']])
        parts.append(lod); source += (near + offsets[i]).tolist()
        print('LOD%d matériau %d : %d -> %d triangles' % (level, part['material'], len(part['index']) // 3, len(lod['index']) // 3))
    json.dump({'height': src['height'], 'bones': src['bones'], 'parts': parts, 'source': source},
              open(os.path.join(OUT, 'footballer-lod%d.json' % level), 'w'), separators=(',', ':'))
