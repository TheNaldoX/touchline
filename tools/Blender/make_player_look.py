# Tenue et ombrage cuits du joueur (Touchline), bpy 5.x + numpy + pillow, CPU, ~1 min.
#
#   python3 make_player_look.py <Resources/Models>
#
# 1. Forme (deplacements de sommets seulement : memes indices, memes poids, formes de melange intactes) :
#    short de football (plus long, evase, au lieu d'un cuissard), bord des chaussettes nivele,
#    bords coupes de la peau rentres sous le tissu. Ecrit footballer.json (champ "look" = version).
# 2. Occlusion ambiante Cycles de toutes les pieces ensemble (pose de repos) :
#    multipliee dans skin-*.png et hair-short.png, et ecrite dans kit-shade.png (maillot, short,
#    chaussettes : meme atlas d'UV), lu par KitTexture et PlayerView.
# Relancer ensuite make_player_lods.py. Le script refuse un modele deja traite : repartir des
# fichiers d'origine (git) pour recuire.
import json, os, sys, collections
import bpy
import numpy as np
from PIL import Image

OUT = sys.argv[-1]
LOOK = 2
HEM_OLD, HEM_NEW, LEG_TOP = 0.70, 0.635, 0.86            # m : ourlet d'origine, nouvel ourlet, haut des jambes du short
THIGH_TOP = np.array([0.106, 0.887, 0.024]); KNEE = np.array([0.159, 0.528, 0.032]); SHIN_END = np.array([0.182, 0.302, 0.026])  # os upperleg02 / lowerleg01
FLARE_HEM, FLARE_INNER, LOOSE_HIP, WAIST_Y = 0.34, 0.45, 0.07, 1.03
SOCK_TOP, SOCK_OPEN = 0.458, 1.05
AO_DISTANCE, AO_SAMPLES = 0.35, 64                        # m, echantillons
SKIN_POWER, CLOTH_POWER, HAIR_POWER, SHADE_FLOOR, CLOTH_FLOOR = 1.6, 1.5, 1.0, 0.30, 0.5
ATLAS = 512

def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def axis(a, b, y): t = (a[1] - y) / (a[1] - b[1]); return a[0] + t * (b[0] - a[0]), a[2] + t * (b[2] - a[2])

def reshape_shorts(P):
    out = P.copy()
    for i, (x, y, z) in enumerate(P):
        s = 1 if x >= 0 else -1
        ny = LEG_TOP - (LEG_TOP - y) * (LEG_TOP - HEM_NEW) / (LEG_TOP - HEM_OLD) if y < LEG_TOP else y
        ax0, az0 = axis(THIGH_TOP, KNEE, y); ax1, az1 = axis(THIGH_TOP, KNEE, ny)
        leg = 1 - smooth(0.80, 0.90, y)                   # 1 sur les jambes du short, 0 sur le bassin
        nx = x + s * (ax1 - ax0) * leg; nz = z + (az1 - az0) * leg
        flare = FLARE_HEM * (1 - smooth(HEM_NEW, 0.92, ny))
        cx, cz = s * ax1, az1
        f = 1 + flare * (FLARE_INNER if (nx - cx) * s < 0 else 1.0)   # interieur de cuisse moins evase : les jambes ne se touchent pas
        nx = nx * (1 - leg) + (cx + (nx - cx) * f) * leg; nz = nz * (1 - leg) + (cz + (nz - cz) * f) * leg
        hip = 1 + LOOSE_HIP * (1 - smooth(0.98, WAIST_Y, ny)) * (1 - leg)
        out[i] = (nx * hip, ny, nz * hip)
    return out

def tuck_skin(P):
    out = P.copy()
    for i, (x, y, z) in enumerate(P):
        if abs(x) > 0.30 or y > 0.76: continue
        s = 1 if x >= 0 else -1
        if y > 0.60: (ax, az), k = axis(THIGH_TOP, KNEE, y), 1 - 0.20 * smooth(0.655, 0.705, y)
        elif y < 0.485: (ax, az), k = axis(KNEE, SHIN_END, y), 1 - 0.14 * (1 - smooth(0.445, 0.48, y))
        else: continue
        out[i] = (s * ax + (x - s * ax) * k, y, az + (z - az) * k)
    return out

def weld_groups(P):
    key = {}; g = np.zeros(len(P), int)
    for i, q in enumerate(P): g[i] = key.setdefault(tuple(np.round(q, 5)), len(key))
    return g, len(key)

def level_sock(P, T):
    g, _ = weld_groups(P); e = collections.Counter()
    for t in T:
        for k in range(3): a, b = g[t[k]], g[t[(k + 1) % 3]]; e[(min(a, b), max(a, b))] += 1
    edge = {v for (a, b), c in e.items() if c == 1 for v in (a, b)}
    out = P.copy(); ax, az = axis(KNEE, SHIN_END, SOCK_TOP)
    for i, (x, y, z) in enumerate(P):
        if g[i] not in edge or y < 0.35: continue
        s = 1 if x >= 0 else -1
        out[i] = (s * ax + (x - s * ax) * SOCK_OPEN, SOCK_TOP, az + (z - az) * SOCK_OPEN)
    return out

def normals(P0, P, T):
    g, n = weld_groups(P0); fn = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); acc = np.zeros((n, 3))
    for k in range(3): np.add.at(acc, g[T[:, k]], fn)
    nn = acc[g]; return nn / np.maximum(1e-9, np.linalg.norm(nn, axis=1))[:, None]

path = os.path.join(OUT, 'footballer.json'); src = json.load(open(path))
if src.get('look'): sys.exit('footballer.json deja traite (look=%s) : repartir des fichiers d\'origine' % src['look'])
part = {p['material']: p for p in src['parts']}
for material, move in ((2, reshape_shorts), (0, tuck_skin), (3, None)):
    p = part[material]; P0 = np.array(p['position']).reshape(-1, 3); T = np.array(p['index']).reshape(-1, 3)
    P = move(P0) if move else level_sock(P0, T)
    p['position'] = np.round(P, 6).reshape(-1).tolist(); p['normal'] = np.round(normals(P0, P, T), 4).reshape(-1).tolist()
src['look'] = LOOK
json.dump(src, open(path, 'w'), separators=(',', ':'), ensure_ascii=False)

# --- Occlusion ambiante ---
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = AO_SAMPLES; sc.cycles.seed = 1
sc.world = bpy.data.worlds.new('w'); sc.world.light_settings.distance = AO_DISTANCE
images = {0: bpy.data.images.new('skin', 1024, 1024), 7: bpy.data.images.new('hair', 512, 512), 1: bpy.data.images.new('kit', ATLAS, ATLAS)}
images[2] = images[3] = images[1]
for im in set(images.values()): im.generated_color = (1, 1, 1, 1)
objects = []
for p in src['parts']:
    pos = np.array(p['position'], dtype=np.float32).reshape(-1, 3)
    me = bpy.data.meshes.new('part%d' % p['material'])
    # Unity (main gauche, y en haut) -> Blender (main droite, z en haut) : miroir + inversion du sens des triangles.
    me.from_pydata(np.stack([-pos[:, 0], -pos[:, 2], pos[:, 1]], axis=1).tolist(), [], np.array(p['index']).reshape(-1, 3)[:, ::-1].tolist())
    uv = np.array(p['uv'], dtype=np.float32).reshape(-1, 2); layer = me.uv_layers.new(name='uv')
    layer.data.foreach_set('uv', uv[np.array([l.vertex_index for l in me.loops])].reshape(-1)); me.update()
    for poly in me.polygons: poly.use_smooth = True
    ob = bpy.data.objects.new(me.name, me); sc.collection.objects.link(ob)
    if p['material'] in images:
        m = bpy.data.materials.new(me.name); m.use_nodes = True; t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = images[p['material']]; m.node_tree.nodes.active = t
        me.materials.append(m); objects.append(ob)
for ob in objects:
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    # Le maillot tombe par-dessus le short : le short ne doit pas assombrir son ourlet.
    for other in objects: other.hide_render = ob.name == 'part1' and other.name == 'part2'
    bpy.ops.object.bake(type='AO', margin=6, use_clear=False)

def grey(image):
    w, h = image.size; a = np.array(image.pixels[:], dtype=np.float32).reshape(h, w, 4)[::-1, :, 0]   # ligne 0 en haut
    return np.clip(a, 0, 1)
def shade(ao, power, floor=SHADE_FLOOR): return np.maximum(floor, ao ** power)
def resized(a, size): return np.asarray(Image.fromarray((a * 255).astype(np.uint8)).resize((size, size), Image.BICUBIC), dtype=np.float32) / 255

skin = shade(grey(images[0]), SKIN_POWER)
for name in ('skin-light', 'skin-medium', 'skin-dark'):
    f = os.path.join(OUT, name + '.png'); im = Image.open(f).convert('RGB'); a = np.asarray(im, dtype=np.float32)
    Image.fromarray(np.clip(a * resized(skin, im.size[0])[:, :, None], 0, 255).astype(np.uint8)).save(f, optimize=True)
f = os.path.join(OUT, 'hair-short.png'); im = Image.open(f).convert('RGBA'); a = np.asarray(im, dtype=np.float32).copy()
a[:, :, :3] *= resized(shade(grey(images[7]), HAIR_POWER), im.size[0])[:, :, None]
Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(f, optimize=True)
Image.fromarray((shade(grey(images[1]), CLOTH_POWER, CLOTH_FLOOR) * 255).astype(np.uint8), 'L').convert('RGB').save(os.path.join(OUT, 'kit-shade.png'), optimize=True)
print('look', LOOK, 'ecrit dans', OUT)
