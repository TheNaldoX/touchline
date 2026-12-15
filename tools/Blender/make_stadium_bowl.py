"""Stade complet (« cuvette ») de Touchline, modelise avec Blender (bpy 5.x), eclairage precalcule Cycles.

Usage : python3 tools/Blender/make_stadium_bowl.py <Resources/Models/StadiumBowl> [rapport.md] [--samples N] [--size N] [--only petit]
Entrees : textures Poly Haven deja telechargees (Resources/Rendering/PolyHaven : beton, metal, ciels).
Sorties (dossier) :
  <variante>.bytes          maillages LOD0 + LOD1 (format TLBW, gzip, voir write_bowl), une variante par taille de stade
  <variante>_<ambiance>.jpg lightmap (UV2) : eclairement / LightmapRange, encodage sRGB ; ambiances day, overcast, night
  <variante>_probes.json    grille de sondes de lumiere au-dessus de la pelouse (ouverture du ciel, direction)
  seat_strip.png            motif des sieges (une place par repetition, teinte par le jeu)
Repere : on modelise en repere Blender (X = x Unity, Y = z Unity, Z = haut) ; l'export ecrit (x, z, y) et inverse
l'ordre des sommets (symetrie). Profil des gradins identique a StadiumGeometry / CrowdCards : le public imposteur
existant tombe sur les nouveaux gradins sans changement.
Emplacements de matiere (sous-maillages) : 0 beton, 1 sieges, 2 acier, 3 toit, 4 sombre (vomitoires, tunnel),
5 LED (atlas des panneaux, UV2.x = motif), 6 lampes. 0 a 4 recoivent la lightmap.
"""
import bpy, bmesh, sys, os, json, math, gzip, struct, random
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

CONCRETE, SEATS, STEEL, ROOF, DARK, LED, LAMP = range(7)
LIT_SLOTS = 5
ALBEDO = [(.55, .55, .53), (.45, .5, .55), (.32, .34, .37), (.62, .64, .66), (.06, .06, .07)]  # albedo moyen pour le rebond Cycles
TEXTURE_METERS = 3.0          # m couverts par une repetition des textures beton/metal
SEAT_PITCH = .5               # m entre deux places
LIGHTMAP_RANGE = 3.0          # eclairement maximal code dans la lightmap (= StadiumBowl.LightmapRange)
LIGHTMAP_MARGIN = .004        # marge entre ilots (fraction de la texture)
# Unity : soleil d'apres-midi Euler(36, -35, 0), intensite 1,9, couleur (1, .94, .84) ; ambiance ciel (StadiumLighting).
SUN_ELEVATION, SUN_YAW, SUN_INTENSITY, SUN_COLOR = 36.0, -35.0, 1.9, (1, .94, .84)
DAY_AMBIENT, OVERCAST_AMBIENT, NIGHT_AMBIENT = (.48, .57, .67), (.78, .80, .83), (.17, .19, .25)
GROUND_ALBEDO = (.16, .27, .11)   # pelouse pour le rebond vert
NIGHT_STAND_TARGET = .62          # eclairement median vise des gradins le soir (ancien StandLight .6)
FLOOD_ANGLE = math.radians(70)    # ouverture des projecteurs

# Profil (m) : identique a StadiumGeometry (tribunes laterales, virages, second anneau, toit).
SIDE_ROWS, SIDE_FRONT, SIDE_DEPTH, SIDE_RISE, SIDE_TREAD = 9, 39.0, 1.1, .65, .3
SIDE_BLOCKS, SIDE_BLOCK0, SIDE_BLOCK_STEP, SIDE_BLOCK_LEN, SIDE_HALF = 6, -47.0, 18.8, 17.1, 59.5
END_ROWS, END_FRONT, END_DEPTH, END_RISE, END_TREAD = 10, 60.0, 1.15, .7, .325
END_BLOCKS, END_BLOCK0, END_BLOCK_STEP, END_BLOCK_LEN, END_HALF = 4, -31.5, 21.0, 17.4, 44.0
UPPER_ROWS, UPPER_FRONT, UPPER_BASE, UPPER_DEPTH, UPPER_RISE, UPPER_HALF = 8, 50.0, 8.6, 1.1, .7, 59.5
ROOF_HEIGHT, ROOF_FRONT, ROOF_THICK, ROOF_HALF, STADIUM_BACK = 17.5, 43.5, .35, 62.0, 60.0
END_WALL_X, END_WALL_HEIGHT = 72.0, 9.0
MAST_X, MAST_Z, MAST_HEIGHT, MAST_HEAD_W, MAST_HEAD_H = 76.0, 44.0, 34.0, 9.0, 4.0
RAIL_HEIGHT, RAIL_WIDTH = 1.0, .05
BENCH_X, BENCH_LENGTH, BENCH_Z = 11.0, 6.8, 37.7
VOMITORY_ROWS = (4, 6)            # rangs ouverts par un vomitoire (inclus)
END_ROOF_HEIGHT, END_ROOF_FRONT = 12.5, 58.5

VARIANTS = {   # paliers StadiumPlan : 0-1 petit, 2 moyen, 3 grand
    "petit": dict(end_roofs=False, corners=False, masts=4, roof_ramps=False, end_led=False),
    "moyen": dict(end_roofs=True, corners=True, masts=4, roof_ramps=False, end_led=False),
    "grand": dict(end_roofs=True, corners=True, masts=0, roof_ramps=True, end_led=True),
}


class Geo:
    """Faces en repere Blender ; lod1 = garde au niveau de detail eloigne ; uv None = projection boite."""
    def __init__(self): self.faces = []
    def quad(self, pts, slot, lod1=True, uv=None, design=-1):
        self.faces.append(dict(p=[tuple(map(float, p)) for p in pts], s=slot, l=lod1, uv=uv, d=design))
    def box(self, x0, x1, y0, y1, z0, z1, slot, lod1=True, skip=()):
        x0, x1 = min(x0, x1), max(x0, x1); y0, y1 = min(y0, y1), max(y0, y1)
        f = {"top": [(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)], "-x": [(x0,y0,z0),(x0,y0,z1),(x0,y1,z1),(x0,y1,z0)],
             "+x": [(x1,y0,z0),(x1,y1,z0),(x1,y1,z1),(x1,y0,z1)], "-y": [(x0,y0,z0),(x1,y0,z0),(x1,y0,z1),(x0,y0,z1)],
             "+y": [(x0,y1,z0),(x0,y1,z1),(x1,y1,z1),(x1,y1,z0)], "bottom": [(x0,y0,z0),(x0,y1,z0),(x1,y1,z0),(x1,y0,z0)]}
        for k, pts in f.items():
            if k not in skip: self.quad(pts, slot, lod1)
    def beam(self, a, b, w, slot, lod1=False):
        a, b = Vector(a), Vector(b); d = (b - a).normalized()
        side = d.cross(Vector((0, 0, 1)) if abs(d.z) < .9 else Vector((1, 0, 0))).normalized() * w * .5
        up = side.cross(d).normalized() * w * .5
        ring = [side + up, -side + up, -side - up, side - up]
        for i in range(4):
            p, q = ring[i], ring[(i + 1) % 4]
            self.quad([a + q, a + p, b + p, b + q], slot, lod1)


SEAT_HALF_DEPTH, SEAT_BACK, SEAT_LEAN = .30, .42, .08   # m : demi-profondeur de l'assise, hauteur du dossier, inclinaison
SIDE_SEAT, LOW_SEAT = .31, .06   # m : assise au-dessus de la marche (hanches du public 3D : laterales +0,31, virages et second anneau +0,06)


def seat_strip(g, a0, a1, center, z, toward, seat, axis="x", lod1=True):
    """Rangee de sieges de a0 a a1 le long de `axis`, centree sur le public (centre du rang), dessus de marche z ;
    toward = sens de la pelouse ; seat = hauteur de l'assise au-dessus de la marche."""
    P = (lambda a, c, h: (a, c, h)) if axis == "x" else (lambda a, c, h: (c, a, h))
    n_back = (0, toward, .2) if axis == "x" else (toward, 0, .2)
    front, back, pz = center + toward * SEAT_HALF_DEPTH, center - toward * SEAT_HALF_DEPTH, z + seat
    top = pz + SEAT_BACK
    u = (a1 - a0) / SEAT_PITCH
    pan = [P(a0, front, pz), P(a1, front, pz), P(a1, back, pz), P(a0, back, pz)]
    q = _up(pan); uv = {pan[0]: (0, 0), pan[1]: (u, 0), pan[2]: (u, .45), pan[3]: (0, .45)}
    g.quad(q, SEATS, lod1, uv=[uv[p] for p in q])
    rest = [P(a0, back, pz), P(a1, back, pz), P(a1, back - toward * SEAT_LEAN, top), P(a0, back - toward * SEAT_LEAN, top)]
    q = _face(rest, n_back); uv = {rest[0]: (0, .45), rest[1]: (u, .45), rest[2]: (u, 1), rest[3]: (0, 1)}
    g.quad(q, SEATS, lod1, uv=[uv[p] for p in q])


def spans(lo, hi, holes):
    """Segments [lo, hi] prives des trous (centre, demi-largeur)."""
    cuts = sorted((c - w, c + w) for c, w in holes); out, x = [], lo
    for a, b in cuts:
        if b <= lo or a >= hi: continue
        if a > x: out.append((x, a))
        x = max(x, b)
    if x < hi: out.append((x, hi))
    return out


def side_stand(g, sign, tunnel):
    """Tribune laterale : sign +1 cote camera (y > 0), -1 en face. Tunnel des joueurs au milieu cote camera."""
    aisle = lambda k: SIDE_BLOCK0 + k * SIDE_BLOCK_STEP - SIDE_BLOCK_STEP / 2
    vomit = [(aisle(1), .85), (aisle(5), .85)]
    half = SIDE_BLOCK_STEP - SIDE_BLOCK_LEN
    for r in range(SIDE_ROWS):
        c = SIDE_FRONT + r * SIDE_DEPTH; y0, y1 = sign * (c - SIDE_DEPTH / 2), sign * (c + SIDE_DEPTH / 2)
        top, below = r * SIDE_RISE + SIDE_TREAD, (r - 1) * SIDE_RISE + SIDE_TREAD if r else 0
        holes = [(x, w) for x, w in vomit if VOMITORY_ROWS[0] <= r <= VOMITORY_ROWS[1]]
        if tunnel and r <= 3: holes.append((0, .85))
        for a, b in spans(-SIDE_HALF, SIDE_HALF, holes):
            g.quad(_up([(a, y0, top), (b, y0, top), (b, y1, top), (a, y1, top)]), CONCRETE)
            g.quad(_face([(a, y0, below), (b, y0, below), (b, y0, top), (a, y0, top)], (0, -sign, 0)), CONCRETE)
        for k in range(SIDE_BLOCKS):
            cx = SIDE_BLOCK0 + k * SIDE_BLOCK_STEP
            seat_strip(g, cx - SIDE_BLOCK_LEN / 2, cx + SIDE_BLOCK_LEN / 2, sign * c, top, -sign, SIDE_SEAT)
        for k in range(1, SIDE_BLOCKS):   # demi-marches d'escalier dans les allees
            if any(abs(aisle(k) - x) < .1 for x, _ in holes): continue
            g.box(aisle(k) - .55, aisle(k) + .55, sign * (c - SIDE_DEPTH / 2), sign * c, top, top + SIDE_RISE / 2, CONCRETE, False, skip=("bottom",))
    back = sign * (SIDE_FRONT + (SIDE_ROWS - .5) * SIDE_DEPTH); top = (SIDE_ROWS - 1) * SIDE_RISE + SIDE_TREAD
    front = sign * (SIDE_FRONT - SIDE_DEPTH / 2)
    # Mur avant (sous la main courante), coursive en haut, mur arriere.
    g.quad(_face([(-SIDE_HALF, front, 0), (SIDE_HALF, front, 0), (SIDE_HALF, front, SIDE_TREAD), (-SIDE_HALF, front, SIDE_TREAD)], (0, -sign, 0)), CONCRETE)
    walk = back + sign * 3.0
    g.quad(_up([(-SIDE_HALF, back, top), (SIDE_HALF, back, top), (SIDE_HALF, walk, top), (-SIDE_HALF, walk, top)]), CONCRETE)
    g.box(-SIDE_HALF, SIDE_HALF, walk, walk + sign * .3, 0, top + 1.1, CONCRETE, skip=("bottom",))
    for x in (-SIDE_HALF, SIDE_HALF):   # pignons
        g.quad(_face([(x, front, 0), (x, walk, 0), (x, walk, top), (x, front, top)], (math.copysign(1, x), 0, 0)), CONCRETE)
    # Main courante avant, rampes d'allee.
    rail = sign * (SIDE_FRONT - .62)
    g.beam((-SIDE_HALF, rail, RAIL_HEIGHT + SIDE_TREAD), (SIDE_HALF, rail, RAIL_HEIGHT + SIDE_TREAD), RAIL_WIDTH, STEEL)
    for x in np.arange(-SIDE_HALF, SIDE_HALF + .1, 8.5):
        g.beam((x, rail, SIDE_TREAD), (x, rail, RAIL_HEIGHT + SIDE_TREAD), RAIL_WIDTH, STEEL)
    for x, w in vomit: vomitory_side(g, sign, x, w)
    if tunnel: player_tunnel(g, sign)


def _face(pts, normal):
    """Ordonne le quadrilatere pour que sa normale (main droite) suive `normal`."""
    a, b, c = map(Vector, pts[:3]); n = (b - a).cross(c - a)
    return pts if n.dot(Vector(normal)) >= 0 else pts[::-1]
def _up(pts): return _face(pts, (0, 0, 1))


def vomitory_side(g, sign, x, w):
    """Vomitoire : rangs VOMITORY_ROWS ouverts, sol au niveau du rang precedent, joues et fond sombre, garde-corps."""
    r0, r1 = VOMITORY_ROWS
    floor = (r0 - 1) * SIDE_RISE + SIDE_TREAD
    y0 = sign * (SIDE_FRONT + (r0 - .5) * SIDE_DEPTH); y1 = sign * (SIDE_FRONT + (r1 + .5) * SIDE_DEPTH)
    roof, lip = (r1 + 1) * SIDE_RISE + SIDE_TREAD, r0 * SIDE_RISE + SIDE_TREAD
    g.quad(_up([(x - w, y0, floor), (x + w, y0, floor), (x + w, y1, floor), (x - w, y1, floor)]), CONCRETE)
    for sx in (-1, 1):
        g.quad(_face([(x + sx * w, y0, floor), (x + sx * w, y1, floor), (x + sx * w, y1, roof), (x + sx * w, y0, lip)], (-sx, 0, 0)), CONCRETE)
    g.quad(_face([(x - w, y1, floor), (x + w, y1, floor), (x + w, y1, roof), (x - w, y1, roof)], (0, -sign, 0)), DARK)
    top = r1 * SIDE_RISE + SIDE_TREAD
    for sx in (-1, 1):
        g.beam((x + sx * w, y0, lip + RAIL_HEIGHT), (x + sx * w, y1, top + RAIL_HEIGHT), RAIL_WIDTH, STEEL)


def player_tunnel(g, sign):
    """Tunnel des joueurs (allee centrale cote camera) : bouche sombre, joues, portique et auvent."""
    w, h = .85, 2.4
    y0 = sign * (SIDE_FRONT - SIDE_DEPTH / 2); y1 = sign * (SIDE_FRONT + 3.5 * SIDE_DEPTH)
    for sx in (-1, 1):
        g.quad(_face([(sx * w, y0, 0), (sx * w, y1, 0), (sx * w, y1, 3 * SIDE_RISE + SIDE_TREAD), (sx * w, y0, SIDE_TREAD)], (-sx, 0, 0)), CONCRETE)
    g.quad(_face([(-w, y1, 0), (w, y1, 0), (w, y1, 4 * SIDE_RISE + SIDE_TREAD), (-w, y1, 4 * SIDE_RISE + SIDE_TREAD)], (0, -sign, 0)), DARK)
    # Auvent telescopique vers la pelouse, portique d'acier.
    ya = sign * (SIDE_FRONT - SIDE_DEPTH / 2 - 1.6)
    g.box(-w - .1, w + .1, ya, y0, h, h + .12, ROOF, skip=("bottom",))
    g.quad(_face([(-w - .1, ya, h), (w + .1, ya, h), (w + .1, y0, h), (-w - .1, y0, h)], (0, 0, -1)), ROOF)
    for sx in (-1, 1):
        g.beam((sx * (w + .05), ya, 0), (sx * (w + .05), ya, h), .1, STEEL, True)
        g.quad(_face([(sx * (w + .1), ya, .9), (sx * (w + .1), y0, .9), (sx * (w + .1), y0, h), (sx * (w + .1), ya, h)], (sx, 0, 0)), ROOF, False)


def dugouts(g, sign):
    """Abris de touche au-dessus des bancs (StadiumGeometry.TechnicalArea) : dos, joues, toit leger en pente."""
    yb = sign * (SIDE_FRONT - SIDE_DEPTH / 2 - .05); yf = sign * (BENCH_Z - .8)
    for cx in (-BENCH_X, BENCH_X):
        x0, x1 = cx - BENCH_LENGTH / 2 - .2, cx + BENCH_LENGTH / 2 + .2
        g.quad(_face([(x0, yb, 0), (x1, yb, 0), (x1, yb, 2.2), (x0, yb, 2.2)], (0, -sign, 0)), DARK)
        g.quad(_face([(x0, yf, 1.95), (x1, yf, 1.95), (x1, yb, 2.25), (x0, yb, 2.25)], (0, 0, 1)), ROOF)
        g.quad(_face([(x0, yf, 1.93), (x1, yf, 1.93), (x1, yb, 2.23), (x0, yb, 2.23)], (0, 0, -1)), ROOF)
        for x in (x0, x1):
            g.quad(_face([(x, yb, 0), (x, yf, 0), (x, yf, 1.95), (x, yb, 2.25)], (1, 0, 0)), ROOF, False)
            g.quad(_face([(x, yb, 0), (x, yf, 0), (x, yf, 1.95), (x, yb, 2.25)], (-1, 0, 0)), ROOF, False)
            g.beam((x, yf, 0), (x, yf, 1.95), .08, STEEL, True)


def end_stand(g, e, roof):
    """Virage (x = e * ...) : gradins, sieges par bloc, vomitoires dans les allees, coursive et mur du fond."""
    aisle = lambda k: END_BLOCK0 + k * END_BLOCK_STEP - END_BLOCK_STEP / 2
    vomit = [(aisle(1), 1.0), (aisle(3), 1.0)]
    for r in range(END_ROWS):
        c = END_FRONT + r * END_DEPTH; x0, x1 = e * (c - END_DEPTH / 2), e * (c + END_DEPTH / 2)
        top, below = r * END_RISE + END_TREAD, (r - 1) * END_RISE + END_TREAD if r else 0
        holes = [(z, w) for z, w in vomit if VOMITORY_ROWS[0] <= r <= VOMITORY_ROWS[1]]
        for a, b in spans(-END_HALF, END_HALF, holes):
            g.quad(_up([(x0, a, top), (x1, a, top), (x1, b, top), (x0, b, top)]), CONCRETE)
            g.quad(_face([(x0, a, below), (x0, b, below), (x0, b, top), (x0, a, top)], (-e, 0, 0)), CONCRETE)
        for k in range(END_BLOCKS):
            cz = END_BLOCK0 + k * END_BLOCK_STEP
            seat_strip(g, cz - END_BLOCK_LEN / 2, cz + END_BLOCK_LEN / 2, e * c, top, -e, LOW_SEAT, axis="y")
    back = e * (END_FRONT + (END_ROWS - .5) * END_DEPTH); top = (END_ROWS - 1) * END_RISE + END_TREAD
    front = e * (END_FRONT - END_DEPTH / 2)
    g.quad(_face([(front, -END_HALF, 0), (front, END_HALF, 0), (front, END_HALF, END_TREAD), (front, -END_HALF, END_TREAD)], (-e, 0, 0)), CONCRETE)
    g.quad(_up([(back, -END_HALF, top), (e * END_WALL_X, -END_HALF, top), (e * END_WALL_X, END_HALF, top), (back, END_HALF, top)]), CONCRETE)
    g.box(e * END_WALL_X, e * (END_WALL_X + .4), -END_HALF - 4, END_HALF + 4, 0, END_WALL_HEIGHT, CONCRETE, skip=("bottom",))
    for z in (-END_HALF, END_HALF):
        g.quad(_face([(front, z, 0), (e * END_WALL_X, z, 0), (e * END_WALL_X, z, top), (front, z, top)], (0, math.copysign(1, z), 0)), CONCRETE)
    rail = e * (END_FRONT - .7)
    g.beam((rail, -END_HALF, RAIL_HEIGHT + END_TREAD), (rail, END_HALF, RAIL_HEIGHT + END_TREAD), RAIL_WIDTH, STEEL)
    for z in np.arange(-END_HALF, END_HALF + .1, 9.35):
        g.beam((rail, z, END_TREAD), (rail, z, RAIL_HEIGHT + END_TREAD), RAIL_WIDTH, STEEL)
    r0, r1 = VOMITORY_ROWS
    for z, w in vomit:
        floor = (r0 - 1) * END_RISE + END_TREAD; roofz = (r1 + 1) * END_RISE + END_TREAD; lip = r0 * END_RISE + END_TREAD
        xa = e * (END_FRONT + (r0 - .5) * END_DEPTH); xb = e * (END_FRONT + (r1 + .5) * END_DEPTH)
        g.quad(_up([(xa, z - w, floor), (xb, z - w, floor), (xb, z + w, floor), (xa, z + w, floor)]), CONCRETE)
        for sz in (-1, 1):
            g.quad(_face([(xa, z + sz * w, floor), (xb, z + sz * w, floor), (xb, z + sz * w, roofz), (xa, z + sz * w, lip)], (0, -sz, 0)), CONCRETE)
        g.quad(_face([(xb, z - w, floor), (xb, z + w, floor), (xb, z + w, roofz), (xb, z - w, roofz)], (-e, 0, 0)), DARK)
    if roof: end_roof(g, e)


def truss(g, x, y_back, y_front, z_top, depth_back, depth_front, axis="x", panels=6):
    """Ferme de toit en porte-a-faux (sous la couverture) : membrures haute et basse, montants et diagonales."""
    def P(t, z):   # t : 0 arriere -> 1 avant
        y = y_back + (y_front - y_back) * t
        return (x, y, z) if axis == "x" else (y, x, z)
    top = [P(i / panels, z_top) for i in range(panels + 1)]
    bot = [P(i / panels, z_top - (depth_back + (depth_front - depth_back) * i / panels)) for i in range(panels + 1)]
    g.beam(top[0], top[-1], .3, STEEL, True); g.beam(bot[0], bot[-1], .35, STEEL, True)
    for i in range(panels + 1):
        g.beam(top[i], bot[i], .14, STEEL)
        if i < panels: g.beam(top[i] if i % 2 else bot[i], bot[i + 1] if i % 2 else top[i + 1], .12, STEEL)


def led_band(g, p0, p1, z0, z1, normal, panels, run):
    """Bandeau LED de p0 a p1 (points (x, y)), decoupe en panneaux ; le motif (atlas MatchBannerTexts) est choisi par le jeu."""
    p0, p1 = Vector((*p0, 0)), Vector((*p1, 0))
    for i in range(panels):
        a, b = p0.lerp(p1, i / panels), p0.lerp(p1, (i + 1) / panels)
        pts = [(a.x, a.y, z0), (b.x, b.y, z0), (b.x, b.y, z1), (a.x, a.y, z1)]
        q = _face(pts, normal)
        g.quad(q, LED, True, uv=_led_uv(q, normal), design=_design(run, i))


def _led_uv(q, normal):
    """u croissant vers la droite de qui regarde le panneau, v vers le haut."""
    n = Vector(normal); right = Vector((0, 0, 1)).cross(n) * -1
    us = [Vector(p).dot(right) for p in q]; zs = [p[2] for p in q]
    u0, u1, z0, z1 = min(us), max(us), min(zs), max(zs)
    return [((u - u0) / (u1 - u0), (z - z0) / (z1 - z0)) for u, z in zip(us, zs)]


def _design(run, panel, per_club=4): return (panel & 1) * per_club + (panel // 2 + run) % per_club   # = StadiumGeometry.BoardDesign


def far_structure(g, opt):
    """Tribune d'en face : coursive, bandeau LED, second anneau, mur du fond, toit et charpente."""
    back_low = -(SIDE_FRONT + (SIDE_ROWS - .5) * SIDE_DEPTH); low_top = (SIDE_ROWS - 1) * SIDE_RISE + SIDE_TREAD
    up_front = -(UPPER_FRONT - UPPER_DEPTH / 2)
    g.quad(_up([(-SIDE_HALF, back_low, low_top), (SIDE_HALF, back_low, low_top), (SIDE_HALF, up_front, low_top), (-SIDE_HALF, up_front, low_top)]), CONCRETE)
    g.quad(_face([(-UPPER_HALF, up_front, low_top), (UPPER_HALF, up_front, low_top), (UPPER_HALF, up_front, UPPER_BASE - .6), (-UPPER_HALF, up_front, UPPER_BASE - .6)], (0, 1, 0)), CONCRETE)
    led_band(g, (-UPPER_HALF, up_front + .02), (UPPER_HALF, up_front + .02), low_top + .45, low_top + 1.65, (0, 1, 0), 14, 4)
    for r in range(UPPER_ROWS):
        c = UPPER_FRONT + r * UPPER_DEPTH; y0, y1 = -(c - UPPER_DEPTH / 2), -(c + UPPER_DEPTH / 2)
        top = UPPER_BASE + r * UPPER_RISE; below = UPPER_BASE + (r - 1) * UPPER_RISE if r else UPPER_BASE - .6
        g.quad(_up([(-UPPER_HALF, y0, top), (UPPER_HALF, y0, top), (UPPER_HALF, y1, top), (-UPPER_HALF, y1, top)]), CONCRETE)
        g.quad(_face([(-UPPER_HALF, y0, below), (UPPER_HALF, y0, below), (UPPER_HALF, y0, top), (-UPPER_HALF, y0, top)], (0, 1, 0)), CONCRETE)
        seat_strip(g, -UPPER_HALF + .3, UPPER_HALF - .3, -c, top, 1, LOW_SEAT)
    up_back = -(UPPER_FRONT + (UPPER_ROWS - .5) * UPPER_DEPTH); up_top = UPPER_BASE + (UPPER_ROWS - 1) * UPPER_RISE
    g.quad(_up([(-UPPER_HALF, up_back, up_top), (UPPER_HALF, up_back, up_top), (UPPER_HALF, -STADIUM_BACK, up_top), (-UPPER_HALF, -STADIUM_BACK, up_top)]), CONCRETE)
    for x in (-UPPER_HALF, UPPER_HALF):
        g.quad(_face([(x, up_front, low_top), (x, -STADIUM_BACK, low_top), (x, -STADIUM_BACK, up_top), (x, up_front, up_top)], (math.copysign(1, x), 0, 0)), CONCRETE)
        g.quad(_face([(x, -(SIDE_FRONT - SIDE_DEPTH / 2), 0), (x, -STADIUM_BACK, 0), (x, -STADIUM_BACK, low_top), (x, -(SIDE_FRONT - SIDE_DEPTH / 2), low_top)], (math.copysign(1, x), 0, 0)), CONCRETE)
    # Mur du fond (bardage metallique au-dessus du dernier rang), dos du stade.
    g.box(-ROOF_HALF, ROOF_HALF, -STADIUM_BACK, -STADIUM_BACK - .4, 0, up_top + 1.2, CONCRETE, skip=("bottom",))
    g.quad(_face([(-ROOF_HALF, -STADIUM_BACK, up_top + 1.2), (ROOF_HALF, -STADIUM_BACK, up_top + 1.2), (ROOF_HALF, -STADIUM_BACK, ROOF_HEIGHT), (-ROOF_HALF, -STADIUM_BACK, ROOF_HEIGHT)], (0, 1, 0)), ROOF)
    g.quad(_face([(-ROOF_HALF, -STADIUM_BACK - .4, up_top + 1.2), (ROOF_HALF, -STADIUM_BACK - .4, up_top + 1.2), (ROOF_HALF, -STADIUM_BACK - .4, ROOF_HEIGHT), (-ROOF_HALF, -STADIUM_BACK - .4, ROOF_HEIGHT)], (0, -1, 0)), ROOF)
    # Toit : couverture (dessus et sous-face), bord de toit (fascia), fermes, pannes, poteaux.
    zt, zb = ROOF_HEIGHT + ROOF_THICK / 2, ROOF_HEIGHT - ROOF_THICK / 2
    g.quad(_up([(-ROOF_HALF, -ROOF_FRONT, zt), (ROOF_HALF, -ROOF_FRONT, zt), (ROOF_HALF, -STADIUM_BACK, zt), (-ROOF_HALF, -STADIUM_BACK, zt)]), ROOF)
    g.quad(_face([(-ROOF_HALF, -ROOF_FRONT, zb), (ROOF_HALF, -ROOF_FRONT, zb), (ROOF_HALF, -STADIUM_BACK, zb), (-ROOF_HALF, -STADIUM_BACK, zb)], (0, 0, -1)), ROOF)
    g.box(-ROOF_HALF - .3, ROOF_HALF + .3, -ROOF_FRONT + .3, -ROOF_FRONT - .6, zb - 1.1, zt + .25, STEEL)   # bord de toit
    for i in range(-3, 4):
        x = i * 19.0
        truss(g, x, -STADIUM_BACK + .2, -ROOF_FRONT - .6, zb - .15, 3.2, .9)
        g.beam((x, -STADIUM_BACK + .3, up_top), (x, -STADIUM_BACK + .3, zb), .5, STEEL, True)
    for t in (.25, .5, .75):
        y = -STADIUM_BACK + (STADIUM_BACK - ROOF_FRONT) * t
        g.beam((-ROOF_HALF, y, zb - .2), (ROOF_HALF, y, zb - .2), .2, STEEL)
    if True:   # rampe de projecteurs sous le bord du toit (24 lampes, comme StadiumGeometry)
        for i in range(24):
            x = -57.5 + 115 * i / 23
            g.quad(_face([(x - 1.1, -ROOF_FRONT - .3, zb - 1.35), (x + 1.1, -ROOF_FRONT - .3, zb - 1.35), (x + 1.1, -ROOF_FRONT + .05, zb - .95), (x - 1.1, -ROOF_FRONT + .05, zb - .95)], (0, .5, -1)), LAMP)


def end_roof(g, e):
    zt = END_ROOF_HEIGHT; xf, xb = e * END_ROOF_FRONT, e * (END_WALL_X + .4)
    g.quad(_up([(xf, -END_HALF - 4, zt), (xb, -END_HALF - 4, zt), (xb, END_HALF + 4, zt), (xf, END_HALF + 4, zt)]), ROOF)
    g.quad(_face([(xf, -END_HALF - 4, zt - .3), (xb, -END_HALF - 4, zt - .3), (xb, END_HALF + 4, zt - .3), (xf, END_HALF + 4, zt - .3)], (0, 0, -1)), ROOF)
    g.box(xf - e * .5, xf + e * .2, -END_HALF - 4.3, END_HALF + 4.3, zt - 1.2, zt + .2, STEEL)
    g.quad(_face([(e * END_WALL_X, -END_HALF - 4, END_WALL_HEIGHT), (e * END_WALL_X, END_HALF + 4, END_WALL_HEIGHT), (e * END_WALL_X, END_HALF + 4, zt), (e * END_WALL_X, -END_HALF - 4, zt)], (-e, 0, 0)), ROOF)
    for z in np.arange(-END_HALF, END_HALF + .1, 2 * END_HALF / 4):
        truss(g, z, END_WALL_X * e, xf + e * .3, zt - .35, 2.4, .8, axis="y", panels=5)
        g.beam((e * (END_WALL_X - .3), z, END_WALL_HEIGHT), (e * (END_WALL_X - .3), z, zt - .3), .45, STEEL, True)


def end_ramps_and_led(g, e, led):
    zb = END_ROOF_HEIGHT - .3; xf = e * END_ROOF_FRONT
    for i in range(14):
        z = -40 + 80 * i / 13
        g.quad(_face([(xf - e * .6, z - 1.1, zb - 1.3), (xf - e * .6, z + 1.1, zb - 1.3), (xf + e * .1, z + 1.1, zb - .9), (xf + e * .1, z - 1.1, zb - .9)], (-e * .5, 0, -1)), LAMP)
    if led: led_band(g, (xf - e * .52, -END_HALF), (xf - e * .52, END_HALF), END_ROOF_HEIGHT - 1.1, END_ROOF_HEIGHT + .1, (-e, 0, 0), 10, 6 + (e > 0))


def corner(g, sx, sy):
    """Angle (bloc d'escaliers et de coursives) entre tribune laterale et virage."""
    x0, x1 = sx * (SIDE_HALF + .2), sx * END_WALL_X
    y0, y1 = sy * (END_HALF + .2), sy * (STADIUM_BACK if sy < 0 else 52)
    h = 9.0 if sy < 0 else 6.0
    g.box(x0, x1, y0, y1, 0, h, CONCRETE, skip=("bottom",))
    for k in range(3):   # ouvertures sombres des escaliers
        xa = x0 + (x1 - x0) * (.2 + .25 * k); xb = xa + (x1 - x0) * .12
        yf = sy * (END_HALF + .19)
        g.quad(_face([(xa, yf, 1), (xb, yf, 1), (xb, yf, h - 1.5), (xa, yf, h - 1.5)], (0, -sy, 0)), DARK)


def mast(g, sx, sy):
    head = Vector((sx * MAST_X, sy * MAST_Z, MAST_HEIGHT)); facing = (-head).normalized()
    g.beam((head.x, head.y, 0), (head.x, head.y, MAST_HEIGHT - 2), .9, STEEL, True)
    right = Vector((0, 0, 1)).cross(-facing).normalized(); up = (-facing).cross(right).normalized()
    c = head - facing * .1
    corners = [c + right * a * (MAST_HEAD_W / 2 + .3) + up * b * (MAST_HEAD_H / 2 + .3) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    g.quad(_face([tuple(p) for p in corners], tuple(-facing)), STEEL)
    back = [p - facing * .5 for p in corners]
    g.quad(_face([tuple(p) for p in back], tuple(-facing)), STEEL)   # dos du caisson
    for i in range(6):
        for j in range(3):
            cc = head + right * (-MAST_HEAD_W / 2 + (i + .5) * MAST_HEAD_W / 6) + up * (-MAST_HEAD_H / 2 + (j + .5) * MAST_HEAD_H / 3) + facing * .02
            q = [cc + right * a * .6 + up * b * .5 for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            g.quad(_face([tuple(p) for p in q], tuple(facing)), LAMP)
    # Passerelle et echelle (detail proche seulement).
    g.beam(c + up * (-MAST_HEAD_H / 2 - .5) + right * -(MAST_HEAD_W / 2), c + up * (-MAST_HEAD_H / 2 - .5) + right * (MAST_HEAD_W / 2), .25, STEEL)


def build(variant):
    opt = VARIANTS[variant]; g = Geo()
    side_stand(g, 1, tunnel=True); side_stand(g, -1, tunnel=False); dugouts(g, 1)
    for e in (-1, 1): end_stand(g, e, opt["end_roofs"])
    far_structure(g, opt)
    if opt["end_roofs"]:
        for e in (-1, 1): end_ramps_and_led(g, e, opt["end_led"])
    if opt["corners"]:
        for sx in (-1, 1):
            for sy in (-1, 1): corner(g, sx, sy)
    for sx in (-1, 1):
        for sy in (-1, 1):
            if opt["masts"] or sy > 0: mast(g, sx, sy)   # grand : rampes de toit, pylones seulement cote camera
    return g


def box_uv(p, n):
    a = max(range(3), key=lambda i: abs(n[i]))
    u, v = [(1, 2), (0, 2), (0, 1)][a]
    return (p[u] / TEXTURE_METERS, p[v] / TEXTURE_METERS)


def to_object(g, name, lit_only):
    me = bpy.data.meshes.new(name); bm = bmesh.new(); index = []
    uv0 = bm.loops.layers.uv.new("UV0")
    for k, f in enumerate(g.faces):
        if lit_only and f["s"] >= LIT_SLOTS: continue
        vs = [bm.verts.new(p) for p in f["p"]]
        try: face = bm.faces.new(vs)
        except ValueError: continue
        face.material_index = f["s"]; index.append(k)
        n = face.normal if face.normal.length > 0 else Vector((0, 0, 1))
        for i, loop in enumerate(face.loops):
            loop[uv0].uv = f["uv"][i] if f["uv"] else box_uv(f["p"][i], n)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.002)   # ilots de lightmap continus
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    return ob, index


def lightmap_uv(ob, size):
    me = ob.data; me.uv_layers.new(name="Lightmap"); me.uv_layers.active = me.uv_layers["Lightmap"]
    bpy.context.view_layer.objects.active = ob
    for o in bpy.context.scene.objects: o.select_set(o == ob)
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=LIGHTMAP_MARGIN, scale_to_bounds=False)
    bpy.ops.uv.pack_islands(rotate=True, margin=LIGHTMAP_MARGIN)
    bpy.ops.object.mode_set(mode="OBJECT")


def bake_materials(ob, image):
    mats = []
    for s in range(LIT_SLOTS):
        m = bpy.data.materials.new(f"slot{s}"); m.use_nodes = True
        bsdf = m.node_tree.nodes["Principled BSDF"]; bsdf.inputs["Base Color"].default_value = (*ALBEDO[s], 1)
        bsdf.inputs["Roughness"].default_value = .9
        node = m.node_tree.nodes.new("ShaderNodeTexImage"); node.image = image; m.node_tree.nodes.active = node
        uvn = m.node_tree.nodes.new("ShaderNodeUVMap"); uvn.uv_map = "Lightmap"; m.node_tree.links.new(uvn.outputs[0], node.inputs[0])
        ob.data.materials.append(m); mats.append(m)


def world(sc, color, texture=None, strength=1.0):
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; nt = w.node_tree; bg = nt.nodes["Background"]
    if texture:
        tex = nt.nodes.new("ShaderNodeTexEnvironment"); tex.image = bpy.data.images.load(texture)
        mul = nt.nodes.new("ShaderNodeMixRGB"); mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1
        mul.inputs[2].default_value = (*color, 1)
        nt.links.new(tex.outputs[0], mul.inputs[1]); nt.links.new(mul.outputs[0], bg.inputs[0])
    else: bg.inputs[0].default_value = (*color, 1)
    bg.inputs[1].default_value = strength


def sky_scale(path, target):
    """Facteur pour que la moyenne (ponderee cos) de l'hemisphere haut du ciel photo vaille `target` (luminance)."""
    img = bpy.data.images.load(path); w, h = img.size; px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)[:, :, :3]
    rows = np.arange(h); elev = (rows + .5) / h * math.pi - math.pi / 2   # Blender : ligne 0 = bas
    weight = np.where(elev > 0, np.sin(elev) * np.cos(elev), 0)[:, None]
    lum = (px @ np.array([.2126, .7152, .0722])) * weight
    return target / max(1e-4, lum.sum() / (weight.sum() * w))


def setup_lights(sc, ambiance, g, variant, sky_dir):
    for o in [o for o in sc.objects if o.type == "LIGHT"]: bpy.data.objects.remove(o)
    lum = lambda c: .2126 * c[0] + .7152 * c[1] + .0722 * c[2]
    if ambiance == "day":
        path = os.path.join(sky_dir, "sky_day.jpg"); k = sky_scale(path, lum(DAY_AMBIENT))
        world(sc, tuple(c / lum(DAY_AMBIENT) for c in DAY_AMBIENT), path, k)
        sun = bpy.data.lights.new("sun", "SUN"); sun.energy = math.pi * SUN_INTENSITY; sun.color = SUN_COLOR; sun.angle = math.radians(1.5)
        o = bpy.data.objects.new("sun", sun); sc.collection.objects.link(o)
        el, yaw = math.radians(SUN_ELEVATION), math.radians(SUN_YAW)
        fwd_unity = Vector((math.sin(yaw) * math.cos(el), -math.sin(el), math.cos(yaw) * math.cos(el)))
        fwd = Vector((fwd_unity.x, fwd_unity.z, fwd_unity.y))
        o.rotation_mode = "QUATERNION"; o.rotation_quaternion = fwd.to_track_quat("-Z", "Y")
    elif ambiance == "overcast":
        path = os.path.join(sky_dir, "sky_overcast.jpg"); k = sky_scale(path, lum(OVERCAST_AMBIENT))
        world(sc, (1, 1, 1), path, k)
    else:
        world(sc, NIGHT_AMBIENT)
        heads = [f["p"] for f in g.faces if f["s"] == LAMP]
        for pts in heads[::2]:
            c = sum((Vector(p) for p in pts), Vector()) / 4
            l = bpy.data.lights.new("flood", "SPOT"); l.energy = 9000; l.color = (.93, .96, 1); l.spot_size = FLOOD_ANGLE * 2; l.shadow_soft_size = .8
            o = bpy.data.objects.new("flood", l); sc.collection.objects.link(o); o.location = c
            aim = Vector((0, 0, 0)) - c; o.rotation_mode = "QUATERNION"; o.rotation_quaternion = aim.to_track_quat("-Z", "Y")


def bake(ob, ambiance, size, samples, g, variant, sky_dir, out):
    sc = bpy.context.scene; setup_lights(sc, ambiance, g, variant, sky_dir)
    img = bpy.data.images.new(f"{variant}_{ambiance}", size, size, float_buffer=True)
    for m in ob.data.materials: m.node_tree.nodes.active.image = img
    sc.cycles.samples = samples
    for o in sc.objects: o.select_set(o == ob)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.bake(type="DIFFUSE", pass_filter={"DIRECT", "INDIRECT"}, margin=6, use_clear=True)
    px = np.array(img.pixels[:], dtype=np.float32).reshape(size, size, 4)
    rgb = px[:, :, :3]
    if ambiance == "night":   # projecteurs : niveau ajuste sur l'eclairement median des gradins
        valid = rgb.sum(axis=2) > 1e-4; med = np.median(rgb[valid].mean(axis=1)) if valid.any() else 1
        rgb *= NIGHT_STAND_TARGET / max(med, 1e-4)
    enc = np.clip(rgb / LIGHTMAP_RANGE, 0, 1)
    enc = np.where(enc <= .0031308, enc * 12.92, 1.055 * np.power(enc, 1 / 2.4) - .055)   # sRGB : Unity relinearise
    from PIL import Image
    Image.fromarray((np.flipud(enc) * 255 + .5).astype(np.uint8)).save(os.path.join(out, f"{variant}_{ambiance}.jpg"), quality=88)
    return float(np.median(rgb[rgb.sum(axis=2) > 1e-4].mean(axis=1)))


def probes(ob_all, out, variant):
    """Grille de sondes (1,2 m au-dessus de la pelouse) : ouverture du ciel ponderee cos et direction moyenne libre (SH L1)."""
    deps = bpy.context.evaluated_depsgraph_get(); tree = BVHTree.FromObject(ob_all, deps)
    rnd = random.Random(7); dirs = []
    while len(dirs) < 256:
        v = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1)))
        if .01 < v.length <= 1: dirs.append(v.normalized())
    xs, zs = list(np.linspace(-56, 56, 9)), list(np.linspace(-36, 36, 5)); grid = []
    for z in zs:
        for x in xs:
            p = Vector((x, z, 1.2)); vis = [0.0] * 4; total = 0.0
            for d in dirs:
                free = 1.0 if tree.ray_cast(p, d, 400)[0] is None else .25   # surface touchee : rebond moyen des tribunes
                if d.z < 0: free = .35                                        # dessous : pelouse (deja dans l'ambiance du jeu)
                vis[0] += free; vis[1] += free * d.x; vis[2] += free * d.z; vis[3] += free * d.y; total += 1
            grid.append([round(vis[0] / total, 4), round(3 * vis[1] / total, 4), round(3 * vis[2] / total, 4), round(3 * vis[3] / total, 4)])
    # Reference : meme calcul sans stade (ciel libre partout) pour normaliser l'ouverture.
    ref = sum(1.0 if d.z >= 0 else .35 for d in dirs) / len(dirs)
    with open(os.path.join(out, f"{variant}_probes.json"), "w") as f:
        json.dump({"xs": [round(float(v), 2) for v in xs], "zs": [round(float(v), 2) for v in zs], "height": 1.2, "reference": round(ref, 4),
                   "comment": "par sonde (v) : ouverture du ciel, puis direction libre L1 (x, y haut, z Unity)", "rows": [{"v": v} for v in grid]}, f)


def write_bowl(g, index, lm_uv, path):
    """TLBW v1 (gzip) : par LOD : nb sommets, nb sous-maillages, positions int16 (cm), normales int8, uv0 float32,
    uv1 uint16 normalise (lightmap ; LED : motif), puis par sous-maillage nb indices + indices uint32."""
    stats = []
    with gzip.open(path, "wb", compresslevel=9) as f:
        f.write(b"TLBW"); f.write(struct.pack("<HB", 1, 2))
        for lod in (0, 1):
            pos, nor, uv0, uv1, subs = [], [], [], [], [[] for _ in range(7)]
            for k, face in enumerate(g.faces):
                if lod == 1 and not face["l"]: continue
                pts = [Vector(p) for p in face["p"]]; n = (pts[1] - pts[0]).cross(pts[2] - pts[0])
                if n.length < 1e-9: continue
                n.normalize(); base = len(pos)
                for i, p in enumerate(pts):
                    pos.append((p.x, p.z, p.y)); nor.append((n.x, n.z, n.y))
                    uv0.append(face["uv"][i] if face["uv"] else box_uv(face["p"][i], n))
                    if face["s"] == LED: uv1.append((face["d"] / 16.0, 0))
                    else: uv1.append(lm_uv.get((k, i), (0, 0)))
                subs[face["s"]] += [base, base + 2, base + 1, base, base + 3, base + 2]   # inverse : repere Unity
            f.write(struct.pack("<IB", len(pos), 7))
            f.write(np.round(np.array(pos) * 100).astype("<i2").tobytes())
            f.write(np.round(np.array(nor) * 127).astype("<i1").tobytes())
            f.write(np.array(uv0, dtype="<f4").tobytes())
            f.write(np.round(np.clip(np.array(uv1), 0, 1) * 65535).astype("<u2").tobytes())
            for s in subs: f.write(struct.pack("<I", len(s))); f.write(np.array(s, dtype="<u4").tobytes())
            stats.append((sum(len(s) for s in subs) // 3, sum(1 for s in subs if s), len(pos)))
    return stats


def seat_texture(out):
    from PIL import Image, ImageDraw
    w, h = 128, 64; img = Image.new("RGB", (w, h), (52, 52, 54)); d = ImageDraw.Draw(img)
    pan = int(h * .45)
    d.rounded_rectangle([7, h - pan + 2, w - 8, h - 3], 6, fill=(235, 235, 235))            # assise (bas de l'image = v 0)
    d.rounded_rectangle([9, 3, w - 10, h - pan - 3], 9, fill=(250, 250, 250))                # dossier
    d.line([12, h - pan - 6, w - 13, h - pan - 6], fill=(205, 205, 205), width=2)
    img.save(os.path.join(out, "seat_strip.png"))


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    out = args[0]; report = args[1] if len(args) > 1 and not args[1].startswith("--") else None
    opt = lambda k, d: type(d)(args[args.index(k) + 1]) if k in args else d
    samples, size, only = opt("--samples", 96), opt("--size", 1024), opt("--only", "")
    os.makedirs(out, exist_ok=True)
    sky_dir = os.path.join(os.path.dirname(os.path.abspath(out.rstrip("/"))), "..", "Rendering", "PolyHaven")
    seat_texture(out); lines = []
    for variant in VARIANTS:
        if only and variant != only: continue
        bpy.ops.wm.read_factory_settings(use_empty=True)
        sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"
        sc.cycles.max_bounces = 3; sc.cycles.diffuse_bounces = 3; sc.cycles.use_denoising = False
        g = build(variant)
        ob, index = to_object(g, variant, lit_only=True)
        lightmap_uv(ob, size)
        lm = ob.data.uv_layers["Lightmap"].data; lm_uv = {}
        for poly, k in zip(ob.data.polygons, index):
            for i, li in enumerate(poly.loop_indices): lm_uv[(k, i)] = tuple(lm[li].uv)
        # Sol (pelouse + abords) pour le rebond et l'occultation ; non exporte.
        bpy.ops.mesh.primitive_plane_add(size=1); ground = bpy.context.object; ground.scale = (170, 125, 1)
        gm = bpy.data.materials.new("ground"); gm.use_nodes = True; gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*GROUND_ALBEDO, 1)
        ground.data.materials.append(gm)
        image = bpy.data.images.new("lm", size, size, float_buffer=True); bake_materials(ob, image)
        medians = {a: bake(ob, a, size, samples, g, variant, sky_dir, out) for a in ("day", "overcast", "night")}
        probes(ob, out, variant)
        stats = write_bowl(g, index, lm_uv, os.path.join(out, f"{variant}.bytes"))
        kb = os.path.getsize(os.path.join(out, f"{variant}.bytes")) / 1024
        lines.append(f"| {variant} | {stats[0][0]} | {stats[0][1]} | {stats[1][0]} | {stats[1][1]} | {kb:.0f} Ko | "
                     + " / ".join(f"{medians[a]:.2f}" for a in ("day", "overcast", "night")) + " |")
        print(lines[-1], flush=True)
    if report:
        with open(report, "w") as f:
            f.write("# Stade Blender (make_stadium_bowl.py)\n\nTriangles et appels de rendu (sous-maillages non vides) par variante ; "
                    f"lightmap {size} px, {samples} echantillons Cycles ; eclairement median des surfaces (jour / couvert / nuit).\n\n"
                    "| Variante | LOD0 triangles | LOD0 appels | LOD1 triangles | LOD1 appels | Maillage | Eclairement median |\n|---|---|---|---|---|---|---|\n"
                    + "\n".join(lines) + "\n")


if __name__ == "__main__":
    main()
