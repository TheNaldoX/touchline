"""Scene Blender des cinematiques pre-calculees (but) : cage, filet, ballon, pelouse, tribune floue, eclairage.

Tout est genere par script (aucune ressource externe, aucun logo, aucun visage). Metres, Z vers le haut.
Ligne de but sur y = 0, terrain vers y < 0, tribune derriere le but vers y > 0.
Les objets a teinter par le jeu portent la propriete "tint" : 1 = couleur principale de l'equipe qui marque,
2 = couleur secondaire. La passe "masque" (render_goal.py) les rend en rouge / vert sur fond noir.
"""
import math
import bpy
import numpy as np

POST_X = 3.72            # m : axe des poteaux (ouverture 7,32 m + rayon 0,06)
BAR_Z = 2.50             # m : axe de la barre (ouverture 2,44 m + rayon)
POST_R = 0.06            # m
NET_TOP_DEPTH = 0.90     # m : profondeur du filet en haut
NET_GROUND_DEPTH = 2.00  # m : profondeur du filet au sol
NET_BACK_TOP_Z = 2.25    # m : hauteur de l'arriere du toit du filet (leger affaissement)
NET_CELL = 0.12          # m : maille carree
NET_TWINE = 0.0022       # m : rayon du fil
BALL_R = 0.11            # m
HIT = np.array([1.9, 0.0, 1.5])   # x et z du point d'impact sur le panneau arriere (y calcule)
STAND_Y0, STAND_Z0 = 12.0, 1.1    # m : premier rang derriere le but
ROW_DEPTH, ROW_RISE, ROWS = 0.8, 0.46, 34
SEAT_PITCH = 0.52                 # m : largeur d'une place
STAND_HALF = 46.0                 # m : demi-largeur de tribune modelisee


def _mat(name, color=(0.8, 0.8, 0.8), rough=0.5, metallic=0.0, emission=None, strength=0.0, tint=0, coat=0.0, spec=0.5):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metallic
    b.inputs["Specular IOR Level"].default_value = spec
    b.inputs["Coat Weight"].default_value = coat
    if emission is not None:
        b.inputs["Emission Color"].default_value = (*emission, 1)
        b.inputs["Emission Strength"].default_value = strength
    m["tint"] = tint
    return m


def _mesh_object(name, verts, faces, mat=None, smooth=False, edges=()):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [tuple(e) for e in edges], [tuple(f) for f in faces])
    me.update()
    if smooth:
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    if mat is not None:
        me.materials.append(mat)
    return ob


def _cylinder(name, a, b, r, mat, seg=24):
    a, b = np.array(a, float), np.array(b, float)
    d = b - a
    L = np.linalg.norm(d)
    d /= L
    up = np.array([0, 0, 1.0]) if abs(d[2]) < 0.9 else np.array([1.0, 0, 0])
    u = np.cross(d, up); u /= np.linalg.norm(u)
    v = np.cross(d, u)
    ring = [(math.cos(2 * math.pi * i / seg), math.sin(2 * math.pi * i / seg)) for i in range(seg)]
    verts = [a + r * (c * u + s * v) for c, s in ring] + [b + r * (c * u + s * v) for c, s in ring]
    faces = [(i, (i + 1) % seg, seg + (i + 1) % seg, seg + i) for i in range(seg)]
    faces += [tuple(range(seg - 1, -1, -1)), tuple(range(seg, 2 * seg))]
    return _mesh_object(name, verts, faces, mat, smooth=True)


# ---------------------------------------------------------------- filet
def back_y(z):
    """y du panneau arriere au repos a la hauteur z."""
    t = np.clip(z / NET_BACK_TOP_Z, 0, 1)
    return NET_GROUND_DEPTH + (NET_TOP_DEPTH - NET_GROUND_DEPTH) * t


class Net:
    """Filet en polylignes ; les noeuds sont recalcules a chaque image (pas de simulation de tissu)."""

    def __init__(self, mat):
        self.lines = []          # listes d'indices de noeuds
        self.rest = []           # positions au repos
        self.pin = []            # 0 = attache (poteau, barre, sol), 1 = libre
        self.normal = []         # normale sortante du panneau
        self._build()
        self.rest = np.array(self.rest)
        self.pin = np.array(self.pin)
        self.normal = np.array(self.normal)
        rng = np.random.default_rng(7)
        self.phase = rng.uniform(0, 2 * math.pi, len(self.rest))
        cu = bpy.data.curves.new("Filet", "CURVE")
        cu.dimensions = "3D"
        cu.bevel_depth = NET_TWINE
        cu.bevel_resolution = 1
        for line in self.lines:
            sp = cu.splines.new("POLY")
            sp.points.add(len(line) - 1)
        cu.materials.append(mat)
        self.curve = cu
        self.object = bpy.data.objects.new("Filet", cu)
        bpy.context.scene.collection.objects.link(self.object)
        self.apply(self.rest)

    def _grid(self, point, nu, nv, normal, pin):
        base = len(self.rest)
        for j in range(nv + 1):
            for i in range(nu + 1):
                u, v = i / nu, j / nv
                self.rest.append(point(u, v)); self.pin.append(pin(u, v)); self.normal.append(normal)
        idx = lambda i, j: base + j * (nu + 1) + i
        for j in range(nv + 1):
            self.lines.append([idx(i, j) for i in range(nu + 1)])
        for i in range(nu + 1):
            self.lines.append([idx(i, j) for j in range(nv + 1)])

    def _build(self):
        W = 2 * POST_X
        nb = math.hypot(NET_BACK_TOP_Z, NET_GROUND_DEPTH - NET_TOP_DEPTH)
        back_n = np.array([0, NET_BACK_TOP_Z, NET_GROUND_DEPTH - NET_TOP_DEPTH]) / nb
        edge = lambda a: min(1.0, a / 0.25)   # raideur pres des attaches (fraction de panneau)
        # panneau arriere : u = x, v = bas -> haut
        self._grid(lambda u, v: (-POST_X + W * u, back_y(v * NET_BACK_TOP_Z), v * NET_BACK_TOP_Z),
                   round(W / NET_CELL), round(nb / NET_CELL), back_n,
                   lambda u, v: edge(min(v * 1.6, u * 4, (1 - u) * 4, (1 - v) * 3 + 0.35)))
        # toit : u = x, v = barre -> arriere, leger ventre
        self._grid(lambda u, v: (-POST_X + W * u, NET_TOP_DEPTH * v,
                                 BAR_Z + (NET_BACK_TOP_Z - BAR_Z) * v - 0.05 * math.sin(math.pi * v) * math.sin(math.pi * u)),
                   round(W / NET_CELL), round(NET_TOP_DEPTH / NET_CELL), np.array([0, 0, 1.0]),
                   lambda u, v: edge(min(v * 2, u * 4, (1 - u) * 4)))
        # cotes : u = profondeur, v = hauteur
        for sx in (-1, 1):
            self._grid(lambda u, v, sx=sx: (sx * POST_X, u * (NET_GROUND_DEPTH + (NET_TOP_DEPTH - NET_GROUND_DEPTH) * v),
                                            v * (BAR_Z + u * (NET_BACK_TOP_Z - BAR_Z))),
                       round(1.5 / NET_CELL), round(BAR_Z / NET_CELL), np.array([sx, 0, 0.0]),
                       lambda u, v: edge(min(u * 2, v * 1.6, (1 - v) * 2 + 0.3)))

    def apply(self, pos):
        for sp, line in zip(self.curve.splines, self.lines):
            co = np.ones((len(line), 4), np.float32)
            co[:, :3] = pos[line]
            sp.points.foreach_set("co", co.ravel())
        self.curve.update_tag()

    def deform(self, ball, tau):
        """Noeuds pour un ballon au point `ball`, tau secondes apres l'impact (tau < 0 : repos)."""
        p = self.rest.copy()
        # respiration du filet (vent leger), toujours presente
        sway = 0.006 * np.sin(1.7 * tau * 2 * math.pi * 0.6 + self.phase * 0.15 + p[:, 0] * 0.8)
        p += (sway * self.pin)[:, None] * self.normal
        if tau >= 0:
            d = self.rest - ball
            along = np.einsum("ij,ij->i", d, self.normal)          # distance du noeud au ballon le long de la normale
            lateral = np.linalg.norm(d - along[:, None] * self.normal, axis=1)
            pen = np.maximum(0.0, BALL_R - along)                    # avancee du ballon au-dela du filet au repos
            pen = np.where(along > -1.2, pen, 0.0)                   # le panneau d'en face n'est pas concerne
            bulge = pen * np.exp(-(lateral / 0.42) ** 2) * self.pin
            p += bulge[:, None] * self.normal
            # onde amortie partie de l'impact (m, rad/m, rad/s)
            r = np.linalg.norm(self.rest - self.hit, axis=1)
            wave = 0.035 * np.sin(5.5 * r - 26 * tau) * math.exp(-tau / 0.55) * np.exp(-r / 2.2) * np.clip(tau * 14 - r * 2.2, 0, 1)
            p += (wave * self.pin)[:, None] * self.normal
            # aucun noeud dans le ballon
            d2 = p - ball
            dist = np.linalg.norm(d2, axis=1)
            inside = dist < BALL_R + NET_TWINE * 1.5
            p[inside] = ball + d2[inside] / dist[inside, None] * (BALL_R + NET_TWINE * 1.5)
        self.apply(p)

    hit = np.array([HIT[0], NET_GROUND_DEPTH + (NET_TOP_DEPTH - NET_GROUND_DEPTH) * HIT[2] / NET_BACK_TOP_Z, HIT[2]])   # point d'impact au repos


# ---------------------------------------------------------------- ballon
def make_ball():
    """Ballon a 32 panneaux (icosaedre tronque) : coutures en creux, pentagones sombres. Aucun marquage."""
    import bmesh
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=6, radius=1.0)
    me = bpy.data.meshes.new("Ballon")
    bm.to_mesh(me); bm.free()
    n = len(me.vertices)
    v = np.zeros(n * 3, np.float32); me.vertices.foreach_get("co", v); v = v.reshape(-1, 3)
    v /= np.linalg.norm(v, axis=1)[:, None]
    phi = (1 + 5 ** 0.5) / 2
    ico = np.array([(0, s1, s2 * phi) for s1 in (-1, 1) for s2 in (-1, 1)] +
                   [(s1, s2 * phi, 0) for s1 in (-1, 1) for s2 in (-1, 1)] +
                   [(s2 * phi, 0, s1) for s1 in (-1, 1) for s2 in (-1, 1)], float)
    ico /= np.linalg.norm(ico, axis=1)[:, None]
    # centres des hexagones = centres des 20 faces de l'icosaedre
    hexes = []
    for i in range(12):
        for j in range(i + 1, 12):
            for k in range(j + 1, 12):
                if abs(ico[i] @ ico[j] - 0.4472) < 0.01 and abs(ico[j] @ ico[k] - 0.4472) < 0.01 and abs(ico[i] @ ico[k] - 0.4472) < 0.01:
                    c = ico[i] + ico[j] + ico[k]; hexes.append(c / np.linalg.norm(c))
    hexes = np.array(hexes)
    # partition de l'icosaedre tronque : angle au centre, ramene a la taille de chaque type de panneau
    ang_p = np.arccos(np.clip(v @ ico.T, -1, 1)) / 0.3479     # rayon angulaire du pentagone (apotheme)
    ang_h = np.arccos(np.clip(v @ hexes.T, -1, 1)) / 0.4115   # apotheme de l'hexagone
    allang = np.concatenate([ang_p, ang_h], axis=1)
    order = np.sort(allang, axis=1)
    seam = order[:, 1] - order[:, 0]                           # 0 sur la couture
    is_pent = np.argmin(allang, axis=1) < 12
    groove = np.exp(-(seam / 0.045) ** 2)
    radius = BALL_R * (1 - 0.012 * groove + 0.004 * (1 - groove) * (1 - np.minimum(order[:, 0], 1) ** 2))
    me.vertices.foreach_set("co", (v * radius[:, None]).astype(np.float32).ravel())
    col = me.color_attributes.new("panneau", "FLOAT_COLOR", "POINT")
    data = np.ones((n, 4), np.float32)
    data[:, 0] = is_pent; data[:, 1] = groove
    col.data.foreach_set("color", data.ravel())
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    m = bpy.data.materials.new("Ballon"); m.use_nodes = True; m["tint"] = 0
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    attr = nt.nodes.new("ShaderNodeAttribute"); attr.attribute_name = "panneau"
    sep = nt.nodes.new("ShaderNodeSeparateColor")
    nt.links.new(attr.outputs["Color"], sep.inputs["Color"])
    noise = nt.nodes.new("ShaderNodeTexNoise"); noise.inputs["Scale"].default_value = 60; noise.inputs["Detail"].default_value = 6
    mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"
    mix.inputs["A"].default_value = (0.86, 0.86, 0.84, 1); mix.inputs["B"].default_value = (0.035, 0.04, 0.05, 1)
    nt.links.new(sep.outputs["Red"], mix.inputs["Factor"])
    dirt = nt.nodes.new("ShaderNodeMix"); dirt.data_type = "RGBA"; dirt.blend_type = "MULTIPLY"
    ramp = nt.nodes.new("ShaderNodeMapRange"); ramp.inputs["From Min"].default_value = 0.35; ramp.inputs["From Max"].default_value = 0.75
    ramp.inputs["To Min"].default_value = 1.0; ramp.inputs["To Max"].default_value = 0.82
    nt.links.new(noise.outputs["Fac"], ramp.inputs["Value"])
    nt.links.new(mix.outputs["Result"], dirt.inputs["A"])
    dirt.inputs["Factor"].default_value = 1.0
    comb = nt.nodes.new("ShaderNodeCombineColor")
    for c in ("Red", "Green", "Blue"):
        nt.links.new(ramp.outputs["Result"], comb.inputs[c])
    nt.links.new(comb.outputs["Color"], dirt.inputs["B"])
    seamdark = nt.nodes.new("ShaderNodeMix"); seamdark.data_type = "RGBA"
    seamdark.inputs["B"].default_value = (0.05, 0.05, 0.05, 1)
    nt.links.new(dirt.outputs["Result"], seamdark.inputs["A"])
    scale = nt.nodes.new("ShaderNodeMath"); scale.operation = "MULTIPLY"; scale.inputs[1].default_value = 0.7
    nt.links.new(sep.outputs["Green"], scale.inputs[0]); nt.links.new(scale.outputs[0], seamdark.inputs["Factor"])
    nt.links.new(seamdark.outputs["Result"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.34
    b.inputs["Coat Weight"].default_value = 0.35; b.inputs["Coat Roughness"].default_value = 0.2
    bump = nt.nodes.new("ShaderNodeBump"); bump.inputs["Strength"].default_value = 0.06; bump.inputs["Distance"].default_value = 0.002
    tex = nt.nodes.new("ShaderNodeTexNoise"); tex.inputs["Scale"].default_value = 900
    nt.links.new(tex.outputs["Fac"], bump.inputs["Height"]); nt.links.new(bump.outputs["Normal"], b.inputs["Normal"])
    me.materials.append(m)
    ob = bpy.data.objects.new("Ballon", me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def ball_state(tau):
    """Position (m) et rotation (rad) du ballon, tau secondes par rapport a l'impact."""
    yhit = back_y(HIT[2]) - BALL_R * 0.9
    hit = np.array([HIT[0], yhit, HIT[2]])
    vel = np.array([3.5, 21.0, 1.2])                 # m/s a l'impact
    T, D = 0.085, 0.50                               # s, m : arret dans le filet
    spin = np.array([-9.0, 2.0, 3.0])                # rad/s avant l'impact
    if tau < 0:
        return hit + vel * tau + np.array([0, 0, -4.9 * tau * tau]), spin * tau
    n = vel / np.linalg.norm(vel)
    if tau < T:
        s = D * math.sin(math.pi / 2 * tau / T)
        return hit + n * s, spin * tau * 0.5
    # retour puis chute dans la cage
    t = tau - T
    top = hit + n * D
    back = 0.42 * (1 - math.exp(-t / 0.16))
    x = top[0] + 0.25 * t / (1 + t)
    y = top[1] - back
    z, vz, t_left = top[2], 0.0, t
    g = 9.81 * 0.8                                    # le filet freine la chute
    while True:
        tf = (vz + math.sqrt(vz * vz + 2 * g * max(z - BALL_R, 0))) / g
        if t_left < tf or abs(vz) < 0.25 and z - BALL_R < 0.005:
            z = max(BALL_R, z + vz * t_left - 0.5 * g * t_left * t_left) if t_left < tf else BALL_R
            break
        t_left -= tf
        vz = 0.42 * (g * tf - vz); z = BALL_R
        if vz < 0.3:
            break
    return np.array([x, y, z]), spin * T * 0.5 + np.array([-2.5, 0.6, 0.4]) * min(t, 1.6)


# ---------------------------------------------------------------- pelouse
def make_pitch(hair=True):
    m = bpy.data.materials.new("Pelouse"); m.use_nodes = True; m["tint"] = 0
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    coord = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(coord.outputs["Object"], sep.inputs[0])
    # bandes de tonte de 5,5 m (le long de y)
    stripe = nt.nodes.new("ShaderNodeMath"); stripe.operation = "PINGPONG"; stripe.inputs[1].default_value = 5.5
    nt.links.new(sep.outputs["Y"], stripe.inputs[0])
    step = nt.nodes.new("ShaderNodeMath"); step.operation = "GREATER_THAN"; step.inputs[1].default_value = 2.75
    nt.links.new(stripe.outputs[0], step.inputs[0])
    noise = nt.nodes.new("ShaderNodeTexNoise"); noise.inputs["Scale"].default_value = 1.3; noise.inputs["Detail"].default_value = 8
    green = nt.nodes.new("ShaderNodeMix"); green.data_type = "RGBA"
    green.inputs["A"].default_value = (0.045, 0.13, 0.022, 1); green.inputs["B"].default_value = (0.075, 0.19, 0.035, 1)
    nt.links.new(step.outputs[0], green.inputs["Factor"])
    var = nt.nodes.new("ShaderNodeMix"); var.data_type = "RGBA"; var.blend_type = "MULTIPLY"; var.inputs["Factor"].default_value = 0.55
    nt.links.new(green.outputs["Result"], var.inputs["A"]); nt.links.new(noise.outputs["Color"], var.inputs["B"])
    # lignes blanches : ligne de but (y = 0) et surface de but (y = -5,5 ; x = +-9,16)
    def band(axis, center, half=0.06):
        sub = nt.nodes.new("ShaderNodeMath"); sub.operation = "SUBTRACT"; sub.inputs[1].default_value = center
        nt.links.new(sep.outputs[axis], sub.inputs[0])
        ab = nt.nodes.new("ShaderNodeMath"); ab.operation = "ABSOLUTE"; nt.links.new(sub.outputs[0], ab.inputs[0])
        lt = nt.nodes.new("ShaderNodeMath"); lt.operation = "LESS_THAN"; lt.inputs[1].default_value = half
        nt.links.new(ab.outputs[0], lt.inputs[0]); return lt
    def both(a, b, op="MULTIPLY"):
        n = nt.nodes.new("ShaderNodeMath"); n.operation = op
        nt.links.new(a.outputs[0], n.inputs[0]); nt.links.new(b.outputs[0], n.inputs[1]); return n
    line = band("Y", -0.06)
    line = both(line, both(band("Y", -5.5), band("X", 0, 9.22)), "MAXIMUM")       # surface de but
    line = both(line, both(band("Y", -16.5), band("X", 0, 20.22)), "MAXIMUM")     # surface de reparation
    line = both(line, both(band("X", 9.16), band("Y", -2.75, 2.81)), "MAXIMUM")
    line = both(line, both(band("X", -9.16), band("Y", -2.75, 2.81)), "MAXIMUM")
    paint = nt.nodes.new("ShaderNodeMix"); paint.data_type = "RGBA"; paint.inputs["B"].default_value = (0.78, 0.8, 0.76, 1)
    nt.links.new(line.outputs[0], paint.inputs["Factor"]); nt.links.new(var.outputs["Result"], paint.inputs["A"])
    nt.links.new(paint.outputs["Result"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.55; b.inputs["Specular IOR Level"].default_value = 0.35
    b.inputs["Subsurface Weight"].default_value = 0.0
    ground = _mesh_object("Pelouse", [(-60, -112, 0), (60, -112, 0), (60, 11.5, 0), (-60, 11.5, 0)], [(0, 1, 2, 3)], m)
    if hair:
        # brins seulement la ou la camera peut les voir nets (devant et dans la cage)
        patch = _mesh_object("Brins", [(-6, -14, 0.001), (6, -14, 0.001), (6, 3, 0.001), (-6, 3, 0.001)], [(0, 1, 2, 3)], m)
        ps = patch.modifiers.new("brins", "PARTICLE_SYSTEM").particle_system.settings
        ps.type = "HAIR"; ps.count = 90000; ps.hair_length = 0.032; ps.hair_step = 3
        ps.child_type = "INTERPOLATED"; ps.rendered_child_count = 14; ps.child_length = 1.0
        ps.clump_factor = 0.0; ps.roughness_2 = 0.012; ps.roughness_endpoint = 0.01
        ps.brownian_factor = 0.018; ps.length_random = 0.45
        ps.root_radius = 0.0016 / 2 * 100; ps.tip_radius = 0.0003 / 2 * 100; ps.radius_scale = 0.01
        ps.material = 1; ps.use_hair_bspline = False
        patch.show_instancer_for_render = True
    return ground


# ---------------------------------------------------------------- tribune et public
class Crowd:
    """Public en volumes simples (flou de profondeur obligatoire) : tronc, tete, deux bras. Anime par image."""

    def __init__(self, seed=3, fill=0.93):
        rng = np.random.default_rng(seed)
        verts, faces, color, person, part, pivot = [], [], [], [], [], []
        self.base = []            # position du siege
        skin = [(0.78, 0.57, 0.45), (0.62, 0.42, 0.31), (0.36, 0.22, 0.15), (0.85, 0.66, 0.55)]
        neutral = [(0.03, 0.03, 0.035), (0.08, 0.09, 0.12), (0.25, 0.25, 0.27), (0.16, 0.1, 0.07), (0.45, 0.43, 0.4)]
        self.tintv = []           # 0 neutre, 1 principale, 2 secondaire (par sommet)

        # ellipsoide a facettes lissees (2 poles + 3 anneaux de 6) : assez rond une fois flou
        ring = [(math.cos(math.pi / 3 * i), math.sin(math.pi / 3 * i)) for i in range(6)]
        unit = [(0, 0, -1)] + [(c * math.sin(a), s * math.sin(a), -math.cos(a)) for a in (math.pi / 4, math.pi / 2, 3 * math.pi / 4) for c, s in ring] + [(0, 0, 1)]
        unit = np.array(unit)
        ufaces = [(0, 1 + (i + 1) % 6, 1 + i) for i in range(6)]
        for k in range(2):
            ufaces += [(1 + 6 * k + i, 1 + 6 * k + (i + 1) % 6, 7 + 6 * k + (i + 1) % 6, 7 + 6 * k + i) for i in range(6)]
        ufaces += [(13 + i, 13 + (i + 1) % 6, 19) for i in range(6)]

        def box(c, h, col, pid, prt, piv, tint):
            o = len(verts)
            for u in unit * np.array(h) * 1.25 + np.array(c):
                verts.append(u); color.append(col); person.append(pid); part.append(prt); pivot.append(piv); self.tintv.append(tint)
            for f in ufaces:
                faces.append(tuple(o + i for i in f))

        pid = 0
        for r in range(ROWS):
            y = STAND_Y0 + r * ROW_DEPTH; z = STAND_Z0 + r * ROW_RISE
            for k in range(int(2 * STAND_HALF / SEAT_PITCH)):
                if rng.random() > fill:
                    continue
                x = -STAND_HALF + (k + 0.5) * SEAT_PITCH + rng.normal(0, 0.03)
                roll = rng.random()
                tint = 1 if roll < 0.56 else 2 if roll < 0.70 else 0
                cloth = (0.7, 0.7, 0.7) if tint else neutral[rng.integers(len(neutral))]
                sk = skin[rng.integers(len(skin))]
                hgt = rng.normal(1.0, 0.05)
                base = np.array([x, y, z]); self.base.append(base)
                box(base + [0, 0, 0.62 * hgt], (0.2, 0.11, 0.3 * hgt), cloth, pid, 0, base, tint)                 # tronc (debout)
                box(base + [0, 0, 0.28 * hgt], (0.17, 0.11, 0.28 * hgt), neutral[rng.integers(3)], pid, 0, base, 0)  # jambes
                box(base + [0, -0.01, 1.03 * hgt], (0.085, 0.095, 0.11), sk, pid, 0, base, 0)                       # tete
                if rng.random() < 0.6:
                    box(base + [0, 0.02, 1.1 * hgt], (0.09, 0.1, 0.05), neutral[rng.integers(4)], pid, 0, base, 0)  # cheveux
                for s in (-1, 1):
                    sh = base + [s * 0.24, 0, 0.86 * hgt]
                    box(sh + [0, 0, -0.26], (0.05, 0.05, 0.27), cloth, pid, 1 if s < 0 else 2, sh, tint)             # bras
                    box(sh + [0, 0, -0.58], (0.045, 0.045, 0.05), sk, pid, 1 if s < 0 else 2, sh, 0)                # main
                pid += 1
        self.n = pid
        self.rest = np.array(verts); self.person = np.array(person); self.part = np.array(part); self.pivot = np.array(pivot)
        self.delay = rng.uniform(0.0, 0.55, pid)        # s : temps de reaction
        self.rate = rng.uniform(2.0, 2.9, pid)          # Hz : sauts
        self.amp = rng.uniform(0.04, 0.2, pid)          # m : hauteur des sauts
        self.arm = rng.uniform(1.9, 3.0, (pid, 2))      # rad : bras leves
        self.arm[rng.random((pid, 2)) < 0.22] = 0.3     # certains gardent un bras bas
        self.lean = rng.normal(0, 0.05, pid)
        me = bpy.data.meshes.new("Public")
        me.from_pydata([tuple(v) for v in verts], [], faces); me.update()
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
        col = me.color_attributes.new("couleur", "FLOAT_COLOR", "POINT")
        c = np.ones((len(verts), 4), np.float32); c[:, :3] = np.array(color); col.data.foreach_set("color", c.ravel())
        tv = np.array(self.tintv)
        tcol = me.color_attributes.new("teinte", "FLOAT_COLOR", "POINT")
        t = np.zeros((len(verts), 4), np.float32); t[:, 0] = tv == 1; t[:, 1] = tv == 2; t[:, 3] = 1
        tcol.data.foreach_set("color", t.ravel())
        m = bpy.data.materials.new("Public"); m.use_nodes = True; m["tint"] = -1    # masque lu dans l'attribut "teinte"
        nt = m.node_tree; b = nt.nodes["Principled BSDF"]
        a = nt.nodes.new("ShaderNodeAttribute"); a.attribute_name = "couleur"
        nt.links.new(a.outputs["Color"], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = 0.8
        me.materials.append(m)
        self.mesh = me
        self.object = bpy.data.objects.new("Public", me); bpy.context.scene.collection.objects.link(self.object)

    def animate(self, tau):
        """tau : secondes apres le but (tau < 0 : public debout, bras bas, tendu)."""
        t = np.maximum(0.0, tau - self.delay)                     # par personne
        up = np.clip(t / 0.28, 0, 1); up = up * up * (3 - 2 * up)
        jump = self.amp * np.abs(np.sin(math.pi * self.rate * t)) * np.clip(t / 0.2, 0, 1)
        p = self.rest.copy()
        pp = self.person
        for side in (1, 2):
            sel = self.part == side
            ang = (self.arm[pp[sel], side - 1] * up[pp[sel]] + 0.12 * np.sin(6 * t[pp[sel]] + side))
            rel = p[sel] - self.pivot[sel]
            # rotation autour de x (bras vers l'avant puis le haut), leger ecart lateral
            c, s = np.cos(ang), np.sin(ang)
            y = rel[:, 1] * c + rel[:, 2] * s
            z = -rel[:, 1] * s + rel[:, 2] * c
            p[sel] = self.pivot[sel] + np.stack([rel[:, 0] + (0.1 if side == 2 else -0.1) * up[pp[sel]], y, z], axis=1)
        p[:, 2] += jump[pp]
        p[:, 0] += (self.lean[pp] * up[pp]) * (self.rest[:, 2] - np.array(self.base)[pp][:, 2])
        self.mesh.vertices.foreach_set("co", p.astype(np.float32).ravel())
        self.mesh.update()


def make_stand(night):
    concrete = _mat("Beton", (0.22, 0.22, 0.23), 0.85)
    verts, faces = [], []
    for r in range(ROWS + 1):
        y = STAND_Y0 - 0.45 + r * ROW_DEPTH; z = STAND_Z0 - 0.02 + (r - 1) * ROW_RISE
        o = len(verts)
        verts += [(-STAND_HALF, y, z + ROW_RISE), (STAND_HALF, y, z + ROW_RISE), (STAND_HALF, y + ROW_DEPTH, z + ROW_RISE), (-STAND_HALF, y + ROW_DEPTH, z + ROW_RISE),
                  (-STAND_HALF, y, z), (STAND_HALF, y, z)]
        faces += [(o, o + 1, o + 2, o + 3), (o + 4, o + 5, o + 1, o)]
    _mesh_object("Gradins", verts, faces, concrete)
    # mur de pied de tribune et panneaux lumineux (teinte principale, sans texte)
    _mesh_object("Mur", [(-STAND_HALF, STAND_Y0 - 0.5, 0), (STAND_HALF, STAND_Y0 - 0.5, 0), (STAND_HALF, STAND_Y0 - 0.5, STAND_Z0 + 0.5), (-STAND_HALF, STAND_Y0 - 0.5, STAND_Z0 + 0.5)], [(0, 1, 2, 3)], _mat("MurPied", (0.05, 0.05, 0.055), 0.6))
    led = bpy.data.materials.new("Panneaux"); led.use_nodes = True; led["tint"] = 1
    nt = led.node_tree; b = nt.nodes["Principled BSDF"]
    coord = nt.nodes.new("ShaderNodeTexCoord"); sep = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(coord.outputs["Object"], sep.inputs[0])
    wave = nt.nodes.new("ShaderNodeTexWave"); wave.inputs["Scale"].default_value = 0.22; wave.inputs["Distortion"].default_value = 1.5
    ramp = nt.nodes.new("ShaderNodeMapRange"); ramp.inputs["To Min"].default_value = 0.25; ramp.inputs["To Max"].default_value = 1.0
    nt.links.new(wave.outputs["Fac"], ramp.inputs["Value"])
    b.inputs["Base Color"].default_value = (0.02, 0.02, 0.02, 1)
    b.inputs["Emission Color"].default_value = (1, 1, 1, 1)
    nt.links.new(ramp.outputs["Result"], b.inputs["Emission Strength"])
    mult = nt.nodes.new("ShaderNodeMath"); mult.operation = "MULTIPLY"; mult.inputs[1].default_value = 5.0 if night else 14.0
    nt.links.new(ramp.outputs["Result"], mult.inputs[0]); nt.links.new(mult.outputs[0], b.inputs["Emission Strength"])
    _mesh_object("PanneauxLED", [(-STAND_HALF, 6.0, 0.02), (STAND_HALF, 6.0, 0.02), (STAND_HALF, 6.15, 0.95), (-STAND_HALF, 6.15, 0.95)], [(0, 1, 2, 3)], led)
    # toit et bandeau de projecteurs (points lumineux pour le flou d'arriere-plan)
    top_y = STAND_Y0 + ROWS * ROW_DEPTH; top_z = STAND_Z0 + ROWS * ROW_RISE
    _mesh_object("FondTribune", [(-STAND_HALF, top_y, 0), (STAND_HALF, top_y, 0), (STAND_HALF, top_y, top_z + 9), (-STAND_HALF, top_y, top_z + 9)], [(0, 1, 2, 3)], _mat("Fond", (0.03, 0.03, 0.035), 0.8))
    _mesh_object("Toit", [(-STAND_HALF, top_y, top_z + 9), (STAND_HALF, top_y, top_z + 9), (STAND_HALF, STAND_Y0 - 3, top_z + 12), (-STAND_HALF, STAND_Y0 - 3, top_z + 12)], [(0, 1, 2, 3)], _mat("ToitMat", (0.12, 0.12, 0.13), 0.5, metallic=0.6))
    lamp = _mat("Projecteurs", (0, 0, 0), 0.5, emission=(1.0, 0.96, 0.9), strength=220.0 if night else 30.0)
    lv, lf = [], []
    for i in range(int(2 * STAND_HALF / 1.6)):
        x = -STAND_HALF + 0.8 + i * 1.6; yy = STAND_Y0 - 2.6; zz = top_z + 11.6
        o = len(lv)
        lv += [(x - 0.22, yy, zz - 0.22), (x + 0.22, yy, zz - 0.22), (x + 0.22, yy + 0.1, zz + 0.22), (x - 0.22, yy + 0.1, zz + 0.22)]
        lf.append((o, o + 1, o + 2, o + 3))
    _mesh_object("RampeProjecteurs", lv, lf, lamp)


def make_far_stand(night):
    """Tribune opposee (a 105 m) : toujours tres floue, public en bruit colore, rampe de projecteurs."""
    m = bpy.data.materials.new("TribuneLoin"); m.use_nodes = True; m["tint"] = 0
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    vc = nt.nodes.new("ShaderNodeTexCoord")
    vor = nt.nodes.new("ShaderNodeTexVoronoi"); vor.inputs["Scale"].default_value = 2.0
    nt.links.new(vc.outputs["Object"], vor.inputs["Vector"])
    hsv = nt.nodes.new("ShaderNodeHueSaturation"); hsv.inputs["Saturation"].default_value = 0.55; hsv.inputs["Value"].default_value = 0.6
    nt.links.new(vor.outputs["Color"], hsv.inputs["Color"]); nt.links.new(hsv.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.9
    nt.links.new(hsv.outputs["Color"], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = 9.0 if night else 0.0
    y0 = -118.0
    ribbon = _mat("RubanLoin", (0.02, 0.02, 0.02), 0.5, emission=(1, 1, 1), strength=16.0 if night else 20.0, tint=1)
    _mesh_object("RubanLoin", [(-70, y0 - 13.2, 9.6), (70, y0 - 13.2, 9.6), (70, y0 - 13.3, 10.5), (-70, y0 - 13.3, 10.5)], [(0, 1, 2, 3)], ribbon)
    _mesh_object("TribuneLoin", [(-70, y0, 1.5), (70, y0, 1.5), (70, y0 - 30, 20), (-70, y0 - 30, 20)], [(0, 1, 2, 3)], m)
    _mesh_object("MurLoin", [(-70, y0, 0), (70, y0, 0), (70, y0, 1.5), (-70, y0, 1.5)], [(0, 1, 2, 3)], _mat("MurLoinMat", (0.04, 0.04, 0.045), 0.7))
    _mesh_object("ToitLoin", [(-70, y0 - 30, 20), (70, y0 - 30, 20), (70, y0 - 30, 30), (-70, y0 - 30, 30), (70, y0 + 4, 33), (-70, y0 + 4, 33)], [(0, 1, 2, 3), (3, 2, 4, 5)], _mat("ToitLoinMat", (0.05, 0.05, 0.055), 0.6))
    lamp = _mat("ProjecteursLoin", (0, 0, 0), 0.5, emission=(1.0, 0.96, 0.9), strength=900.0 if night else 60.0)
    lv, lf = [], []
    for i in range(46):
        x = -68 + i * 3.0; o = len(lv)
        lv += [(x - 0.45, y0 + 3.5, 32.2), (x + 0.45, y0 + 3.5, 32.2), (x + 0.45, y0 + 3.4, 33.0), (x - 0.45, y0 + 3.4, 33.0)]
        lf.append((o + 3, o + 2, o + 1, o))
    rng = np.random.default_rng(11)
    for i in range(34):   # eclairage des coursives, plus bas et irregulier : points lumineux des plans au ras du sol
        x = -69 + i * 4.1 + rng.uniform(-1.2, 1.2); o = len(lv); zz = 11.6 + rng.uniform(0, 7.5); h = rng.uniform(0.04, 0.11)
        lv += [(x - h, y0 - 14.0, zz), (x + h, y0 - 14.0, zz), (x + h, y0 - 14.0, zz + 2 * h), (x - h, y0 - 14.0, zz + 2 * h)]
        lf.append((o + 3, o + 2, o + 1, o))
    _mesh_object("RampeLoin", lv, lf, lamp)


def make_goal():
    white = _mat("Poteaux", (0.86, 0.86, 0.86), 0.28, coat=0.3)
    _cylinder("PoteauG", (-POST_X, 0, 0), (-POST_X, 0, BAR_Z + POST_R), POST_R, white)
    _cylinder("PoteauD", (POST_X, 0, 0), (POST_X, 0, BAR_Z + POST_R), POST_R, white)
    _cylinder("Barre", (-POST_X - POST_R, 0, BAR_Z), (POST_X + POST_R, 0, BAR_Z), POST_R, white)
    grey = _mat("Supports", (0.4, 0.4, 0.42), 0.4, metallic=0.8)
    for sx in (-1, 1):   # mats arriere et haubans du filet
        _cylinder("Mat%d" % sx, (sx * (POST_X + 0.5), NET_GROUND_DEPTH + 1.0, 0), (sx * (POST_X + 0.5), NET_GROUND_DEPTH + 1.0, 2.9), 0.03, grey)
        _cylinder("Hauban%d" % sx, (sx * (POST_X + 0.5), NET_GROUND_DEPTH + 1.0, 2.85), (sx * POST_X, NET_TOP_DEPTH, NET_BACK_TOP_Z), 0.004, white, seg=6)
    net_mat = _mat("FilMat", (0.9, 0.9, 0.9), 0.6)
    net_mat.node_tree.nodes["Principled BSDF"].inputs["Subsurface Weight"].default_value = 0.0
    return Net(net_mat)


def setup_light(night):
    sc = bpy.context.scene
    w = bpy.data.worlds.new("Monde"); w.use_nodes = True; sc.world = w
    bg = w.node_tree.nodes["Background"]
    if night:
        bg.inputs["Color"].default_value = (0.012, 0.016, 0.03, 1); bg.inputs["Strength"].default_value = 1.0
        # quatre rampes de projecteurs (W, taille m) : deux cote terrain, deux lateraux
        for i, (pos, power) in enumerate([((-38, -55, 34), 1.5e6), ((40, -50, 34), 1.5e6), ((-45, 12, 30), 6e5), ((46, 10, 30), 6e5)]):
            L = bpy.data.lights.new("Rampe%d" % i, "AREA"); L.energy = power; L.size = 7; L.color = (1.0, 0.97, 0.92)
            o = bpy.data.objects.new("Rampe%d" % i, L); sc.collection.objects.link(o); o.location = pos
            o.rotation_euler = _look(pos, (0, 1.0, 1.2))
    else:
        sky = w.node_tree.nodes.new("ShaderNodeTexSky")
        try:
            sky.sun_elevation = math.radians(38); sky.sun_rotation = math.radians(215); sky.sun_intensity = 1.0
        except Exception:
            pass
        w.node_tree.links.new(sky.outputs[0], bg.inputs["Color"]); bg.inputs["Strength"].default_value = 0.22


def _look(pos, target):
    from mathutils import Vector
    return (Vector(target) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()


def setup_camera(pos, target, lens, fstop, focus=None):
    sc = bpy.context.scene
    cam = bpy.data.cameras.new("Camera"); cam.lens = lens; cam.sensor_width = 36
    cam.dof.use_dof = True; cam.dof.aperture_fstop = fstop; cam.dof.aperture_blades = 9
    cam.dof.focus_distance = float(np.linalg.norm(np.array(focus if focus is not None else target) - np.array(pos)))
    o = bpy.data.objects.new("Camera", cam); sc.collection.objects.link(o)
    o.location = pos; o.rotation_euler = _look(pos, target); sc.camera = o
    return o


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.view_settings.exposure = -6.0     # regle sur les rampes de projecteurs (nuit)
    sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"
    sc.cycles.use_denoising = True
    sc.cycles.max_bounces = 5; sc.cycles.diffuse_bounces = 3; sc.cycles.glossy_bounces = 3; sc.cycles.transmission_bounces = 2
    sc.cycles.caustics_reflective = False; sc.cycles.caustics_refractive = False
    sc.cycles.sample_clamp_indirect = 8.0
    sc.render.threads_mode = "AUTO"
    sc.view_settings.view_transform = "AgX"
    try:
        sc.view_settings.look = "AgX - Medium High Contrast"
    except Exception:
        pass
    return sc


def build(night=True, hair=True):
    sc = reset()
    setup_light(night)
    make_pitch(hair)
    net = make_goal()
    make_stand(night)
    make_far_stand(night)
    crowd = Crowd()
    ball = make_ball()
    return sc, net, crowd, ball


def pose(net, crowd, ball, tau):
    pos, rot = ball_state(tau)
    ball.location = pos; ball.rotation_euler = rot
    net.deform(pos, tau)
    crowd.animate(tau)
