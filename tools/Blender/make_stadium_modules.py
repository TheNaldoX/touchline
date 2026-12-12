"""Modules de stade low-poly (originaux) pour Touchline, generes avec Blender (bpy).

Usage : python3 tools/Blender/make_stadium_modules.py <dossier_sortie_fbx> [<dossier_apercus>]
Sortie : un FBX par module + manifest.json (nom, triangles, emprise, emplacements de matiere utilises).

Conventions (metres, repere Blender : X droite, Y vers l'arriere = loin du terrain, Z haut) :
- origine = centre du bord cote terrain, au sol ; la partie la plus haute est a l'arriere (+Y),
  sauf FloodlightMast dont la passerelle avance vers le terrain (-Y).
- 6 emplacements de matiere fixes, remplis par le jeu (aucune texture) :
  0 Concrete, 1 Seats, 2 Roof, 3 Steel, 4 Board, 5 Lamp. Un module ne porte que les emplacements utilises ;
  Unity cree un sous-maillage par emplacement utilise, dans l'ordre croissant (voir manifest.json "slots").
"""
import bpy, bmesh, sys, os, json, math
from mathutils import Vector

SLOTS = ["Concrete", "Seats", "Roof", "Steel", "Board", "Lamp"]
COLORS = [(.62, .62, .60), (.12, .25, .55), (.84, .86, .88), (.34, .36, .40), (.90, .20, .18), (1.0, .93, .65)]
# Budget de triangles par module (mobile : tout le stade complet reste sous ~3 000 triangles ajoutes).
BUDGET = {"StandSingle": 150, "StandDouble": 300, "StandCorner": 350, "RoofCantilever": 100, "RoofOpen": 150,
          "FloodlightMast": 120, "Dugout": 100, "AdBoard": 30, "Tunnel": 100}
TALL_FRONT = {"FloodlightMast"}   # passerelle vers le terrain : le jeu oriente la partie haute vers le terrain

C, S, R, ST, B, L = range(6)

class M:
    def __init__(self): self.bm = bmesh.new()
    def face(self, pts, mat):
        vs = [self.bm.verts.new(p) for p in pts]
        try: f = self.bm.faces.new(vs)
        except ValueError: return
        f.material_index = mat
    def box(self, cx, cy, cz, sx, sy, sz, mat, bottom=True):
        x0, x1, y0, y1, z0, z1 = cx - sx/2, cx + sx/2, cy - sy/2, cy + sy/2, cz - sz/2, cz + sz/2
        v = lambda x, y, z: (x, y, z)
        self.face([v(x0,y0,z1), v(x1,y0,z1), v(x1,y1,z1), v(x0,y1,z1)], mat)           # haut
        self.face([v(x0,y0,z0), v(x0,y0,z1), v(x0,y1,z1), v(x0,y1,z0)], mat)           # gauche
        self.face([v(x1,y0,z0), v(x1,y1,z0), v(x1,y1,z1), v(x1,y0,z1)], mat)           # droite
        self.face([v(x0,y0,z0), v(x1,y0,z0), v(x1,y0,z1), v(x0,y0,z1)], mat)           # avant
        self.face([v(x0,y1,z0), v(x0,y1,z1), v(x1,y1,z1), v(x1,y1,z0)], mat)           # arriere
        if bottom: self.face([v(x0,y0,z0), v(x0,y1,z0), v(x1,y1,z0), v(x1,y0,z0)], mat)
    def prism(self, profile, x0, x1, mat_of_edge):
        """Extrude le profil (y,z) ferme, du plan x0 au plan x1 ; mat_of_edge(i, a, b) -> matiere."""
        n = len(profile)
        for i in range(n):
            a, b = profile[i], profile[(i + 1) % n]
            self.face([(x0, a[0], a[1]), (x1, a[0], a[1]), (x1, b[0], b[1]), (x0, b[0], b[1])], mat_of_edge(i, a, b))
        self.face([(x0, p[0], p[1]) for p in reversed(profile)], C)
        self.face([(x1, p[0], p[1]) for p in profile], C)
    def mesh(self, name):
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        me = bpy.data.meshes.new(name); self.bm.to_mesh(me); self.bm.free()
        for n, c in zip(SLOTS, COLORS):
            m = bpy.data.materials.get(n)
            if m is None:
                m = bpy.data.materials.new(n); m.diffuse_color = (*c, 1)
            me.materials.append(m)
        ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
        return ob

def steps(y0, z0, rows, rise, depth, front=0.9, tread=S):
    """Profil en gradins : paroi avant, rangs (marche = tread), paroi arriere. Retourne (profil, mat_of_edge)."""
    pts = [(y0, z0), (y0, z0 + front)]; kinds = ["wall"]
    y, z = y0, z0 + front
    for r in range(rows):
        y += depth; pts.append((y, z)); kinds.append("tread")
        z += rise; pts.append((y, z)); kinds.append("riser")
    pts.append((y, z0)); kinds.append("back")          # arriere vertical jusqu'au sol (fermeture : dernier point -> premier)
    kinds.append("floor")
    def mat(i, a, b): return tread if kinds[i] == "tread" else C
    return pts, mat

def stand_single():
    m = M(); pts, mat = steps(0, 0, 10, .45, .8)
    m.prism(pts, -11, 11, mat)
    m.box(0, .15, 1.45, 22, .06, .06, ST)               # main courante
    return m

def stand_double():
    m = M(); pts, mat = steps(0, 0, 8, .45, .8, front=.9)
    m.prism(pts, -11, 11, mat)
    top = .9 + 8 * .45                                   # 4,5 m : dessus du rang bas
    m.box(0, 5.2, top + 1.1, 22, 7.2, .4, C)             # dalle du deuxieme anneau (sous le gradin)
    for x in (-10.5, -3.5, 3.5, 10.5): m.box(x, 6.9, (top + .9) / 2 - .9, .45, .45, top + .9, ST)
    pts2, mat2 = steps(2.4, top + 1.3, 10, .5, .8, front=.9)
    pts2 = [(p[0], p[1]) for p in pts2]; pts2[-1] = (pts2[-1][0], top + 1.3); 
    m.prism(pts2, -11, 11, mat2)
    return m

def stand_corner():
    """Secteur de 90 deg autour de l'origine (coin interieur), axe a 45 deg : symetrique par rapport a la diagonale."""
    m = M(); r0, rows, rise, depth, N = 1.5, 8, .5, .9, 6
    prof, _ = steps(r0, 0, rows, rise, depth, front=.9)
    kinds = ["wall"] + ["tread", "riser"] * rows + ["back", "floor"]
    ang = lambda k: math.radians(k * 90 / N)             # de 0 a 90 deg, dans le plan XY ; axe = 45 deg
    P = lambda r, z, k: (r * math.cos(ang(k)), r * math.sin(ang(k)), z)
    n = len(prof)
    for k in range(N):
        for i in range(n):
            a, b = prof[i], prof[(i + 1) % n]
            if kinds[i] == "floor": continue
            mt = S if kinds[i] == "tread" else C
            if kinds[i] == "wall" or kinds[i] in ("tread", "riser", "back"):
                m.face([P(a[0], a[1], k), P(a[0], a[1], k + 1), P(b[0], b[1], k + 1), P(b[0], b[1], k)], mt)
    for k in (0, N):
        m.face([P(p[0], p[1], k) for p in (reversed(prof) if k == 0 else prof)], C)
    # tourne de 45 deg pour que l'axe de symetrie soit +Y... l'axe est deja a 45 deg dans XY : on garde (diagonale)
    return m

def roof_cantilever():
    m = M(); hb, hf = 12.5, 11.2
    pts = [(0, hf - .35), (0, hf), (11.5, hb), (11.5, hb - .35)]
    m.prism(pts, -11, 11, lambda i, a, b: R)
    for x in (-10, 0, 10): m.box(x, 5.75, hb - .9, .3, 11.5, .5, ST)      # poutres
    for x in (-10.5, 10.5): m.box(x, 11.2, (hb - .35) / 2, .5, .5, hb - .35, ST)  # poteaux arriere
    return m

def roof_open():
    m = M(); hb, hf = 12.5, 11.7
    m.box(0, 11.5, hb, 22, .4, .4, ST); m.box(0, 0, hf, 22, .3, .3, ST)
    for x in (-11, -5.5, 0, 5.5, 11): m.box(x, 5.75, (hb + hf) / 2, .25, 11.5, .25, ST)
    for x in (-10.5, 10.5): m.box(x, 11.5, hb / 2, .45, .45, hb, ST)
    return m

def floodlight():
    m = M(); r0, r1, h, N = .55, .3, 34, 8
    for k in range(N):
        a0, a1 = 2 * math.pi * k / N, 2 * math.pi * (k + 1) / N
        m.face([(r0*math.cos(a0), r0*math.sin(a0), 0), (r0*math.cos(a1), r0*math.sin(a1), 0),
                (r1*math.cos(a1), r1*math.sin(a1), h), (r1*math.cos(a0), r1*math.sin(a0), h)], ST)
    m.box(0, 0, 32, 9.4, .3, .2, ST); m.box(0, 0, 36, 9.4, .3, .2, ST)    # cadre de la tete (9 x 4 m), centre a 34 m = tete des lampes existantes
    for x in (-4.7, 0, 4.7): m.box(x, 0, 34, .2, .3, 4, ST)
    m.box(0, -1.2, 34, 1.0, 2.4, .12, ST)                                 # passerelle vers le terrain
    return m

def dugout():
    m = M()
    m.box(0, 2.1, 1.15, 8, .12, 2.3, C)                  # paroi arriere
    for x in (-4, 4): m.box(x, 1.05, 1.1, .12, 2.1, 2.2, C)
    m.prism([(0, 2.05), (0, 2.2), (2.4, 2.4), (2.4, 2.25)], -4.2, 4.2, lambda i, a, b: R)   # toit translucide
    m.box(0, 1.7, .28, 7.2, .5, .08, S); m.box(0, 1.95, .55, 7.2, .1, .5, S)             # banc + dossier
    return m

def adboard():
    m = M(); m.box(0, 0, .5, 6, .12, .8, B); m.box(0, .12, .25, 5.9, .2, .5, ST)
    return m

def tunnel():
    m = M()
    for x in (-1.9, 1.9): m.box(x, 2.0, 1.5, .5, 4.0, 3.0, C)           # parois
    m.box(0, 2.0, 3.25, 4.3, 4.0, .5, C)                                 # linteau
    m.box(0, 3.95, 1.5, 3.4, .1, 3.0, ST)                                # fond sombre
    m.box(0, 2.0, 3.6, 4.5, 4.2, .12, R)                                 # auvent
    m.box(0, 2.0, .02, 3.3, 4.0, .04, ST)                                # sol
    return m

MODULES = {"StandSingle": stand_single, "StandDouble": stand_double, "StandCorner": stand_corner, "RoofCantilever": roof_cantilever,
           "RoofOpen": roof_open, "FloodlightMast": floodlight, "Dugout": dugout, "AdBoard": adboard, "Tunnel": tunnel}

def export(ob, path):
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, global_scale=1.0, apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE',
        use_mesh_modifiers=True, bake_anim=False, add_leaf_bones=False, path_mode='AUTO')

def main():
    out = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else sys.argv[1]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    os.makedirs(out, exist_ok=True)
    manifest = []
    for name, fn in MODULES.items():
        ob = fn().mesh(name); ob.data.name = name
        me = ob.data
        tris = sum(len(p.vertices) - 2 for p in me.polygons)
        used = sorted({p.material_index for p in me.polygons})
        dims = ob.dimensions
        assert tris <= BUDGET[name], (name, tris, BUDGET[name])
        manifest.append({"name": name, "tall": "front" if name in TALL_FRONT else "back", "file": name + ".fbx", "triangles": tris, "budget": BUDGET[name], "slots": used,
                         "slotNames": [SLOTS[i] for i in used], "width": round(dims.x, 2), "depth": round(dims.y, 2), "height": round(dims.z, 2),
                         "bounds": [round(c, 2) for c in (min(v.co.x for v in me.vertices), max(v.co.x for v in me.vertices), min(v.co.y for v in me.vertices),
                                                           max(v.co.y for v in me.vertices), min(v.co.z for v in me.vertices), max(v.co.z for v in me.vertices))]})
        export(ob, os.path.join(out, name + ".fbx"))
        print(name, tris, "tris", used, flush=True)
        bpy.data.objects.remove(ob)
    json.dump({"unit": "m", "slotNames": SLOTS, "modules": manifest}, open(os.path.join(out, "manifest.json"), "w"), indent=1)

if __name__ == "__main__":
    main()
