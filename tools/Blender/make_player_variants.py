# Variantes du modèle de joueur (Touchline) à partir des données MakeHuman / MPFB2 (CC0).
#
#   python3 make_player_variants.py <mpfb2/src/mpfb/data> <Resources/Models>
#
# Lit Resources/Models/footballer.json (maillage MakeHuman habillé, même squelette
# « game_engine ») et écrit :
#   footballer-shapes.json : formes de mélange (carrure, visage, coiffures, barbe) et
#                            géométrie de barbe ajoutée au sous-maillage des cheveux ;
#   footballer-lod1.json / footballer-lod2.json : niveaux de détail simplifiés (même
#                            format que footballer.json, mêmes os), écrits par
#                            make_player_lods.py (Blender) appelé ensuite.
# Aucune donnée n'est dessinée à la main : les carrures et visages sont les cibles
# MakeHuman (targets/macrodetails, head, chin, nose), transférées sur le maillage du jeu
# par les UV (peau, chaussettes : identiques au maillage de base hm08) puis, pour les
# vêtements et les cheveux, par moyenne pondérée des sommets de peau les plus proches.
# Les squelettes et les poids de peau ne changent pas : l'avatar Humanoid et toutes les
# animations Mixamo restent identiques.
import gzip, json, os, sys
import numpy as np
from scipy.spatial import cKDTree

DATA, OUT = sys.argv[1], sys.argv[2]
SKIN, SHIRT, SHORTS, SOCKS, EYES, HAIR = 0, 1, 2, 3, 6, 7
QUANTUM = 1e-4          # m : pas de quantification des déplacements (0,1 mm)
NEIGHBOURS = 4          # sommets de peau moyennés pour un vêtement

src = json.load(open(os.path.join(OUT, 'footballer.json')))
parts = src['parts']
pos = [np.array(p['position'], float).reshape(-1, 3) for p in parts]
nrm = [np.array(p['normal'], float).reshape(-1, 3) for p in parts]
uvs = [np.array(p['uv'], float).reshape(-1, 2) for p in parts]
offsets = np.cumsum([0] + [len(p) for p in pos])
total = int(offsets[-1])
part_of = {p['material']: i for i, p in enumerate(parts)}

# --- maillage de base hm08 ---
V, VT, F = [], [], []
for line in open(os.path.join(DATA, '3dobjs/base.obj')):
    if line.startswith('v '): V.append([float(x) for x in line.split()[1:4]])
    elif line.startswith('vt '): VT.append([float(x) for x in line.split()[1:3]])
    elif line.startswith('f '): F.append([tuple(int(y) for y in c.split('/')[:2]) for c in line.split()[1:]])
V = np.array(V); VT = np.array(VT)
vt_vertices = {}
for face in F:
    for vi, ti in face: vt_vertices.setdefault(ti - 1, set()).add(vi - 1)
vt_tree = cKDTree(VT)

def match(part):
    """Indice hm08 de chaque sommet d'une pièce copiée du maillage de base (UV identiques)."""
    d, t = vt_tree.query(uvs[part])
    assert d.max() < 1e-4, 'UV non identiques au maillage de base'
    return [sorted(vt_vertices[i]) for i in t]

skin_i, socks_i = part_of[SKIN], part_of[SOCKS]
cand = match(skin_i) + match(socks_i)
game = np.vstack([pos[skin_i], pos[socks_i]])
unique = [k for k, c in enumerate(cand) if len(c) == 1]
Vu = V[[cand[k][0] for k in unique]]
rows = np.zeros((len(unique) * 3, 4)); rows[:, 0] = Vu.reshape(-1)
for c in range(3): rows[c::3, 1 + c] = 1
# Ajustement d'échelle uniforme + translation (décimètres MakeHuman -> mètres du jeu).
sol, *_ = np.linalg.lstsq(rows, game[unique].reshape(-1), rcond=None)
scale, shift = sol[0], sol[1:]
base_index = np.array([c[0] if len(c) == 1 else min(c, key=lambda v: np.linalg.norm(V[v] * scale + shift - game[k])) for k, c in enumerate(cand)])
residual = np.linalg.norm(V[base_index] * scale + shift - game, axis=1)
print('échelle %.4f m/dm, écart médian %.3f m, max %.3f m' % (scale, np.median(residual), residual.max()))

def target(name):
    delta = np.zeros_like(V)
    with gzip.open(os.path.join(DATA, 'targets', name + '.target.gz'), 'rt') as f:
        for line in f:
            if line.strip() and not line.startswith('#'):
                i, x, y, z = line.split(); delta[int(i)] = (float(x), float(y), float(z))
    return delta * scale

skin_tree = cKDTree(game)
def spread(skin_delta):
    """Déplacement de tous les sommets du maillage du jeu à partir de celui de la peau."""
    out = np.zeros((total, 3))
    n_skin = len(pos[skin_i])
    out[offsets[skin_i]:offsets[skin_i + 1]] = skin_delta[:n_skin]
    out[offsets[socks_i]:offsets[socks_i + 1]] = skin_delta[n_skin:]
    for i, p in enumerate(parts):
        if i in (skin_i, socks_i): continue
        d, k = skin_tree.query(pos[i], NEIGHBOURS)
        w = 1 / np.maximum(d, 1e-3); w /= w.sum(1, keepdims=True)
        out[offsets[i]:offsets[i + 1]] = (skin_delta[k] * w[..., None]).sum(1)
    return out

def smooth(e0, e1, x): t = np.clip((x - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t)

def macro(muscle, weight): return 'macrodetails/universal-male-young-%smuscle-%sweight' % (muscle, weight)
# --- barbe : copie de la peau du bas du visage, cachée sous la peau par défaut ---
P, N = pos[skin_i], nrm[skin_i]
px, py, pz = P[:, 0], P[:, 1], P[:, 2]
ax = np.abs(px)
# Contour : sous le menton (pas le cou), joues sous une ligne qui descend vers l'oreille.
region = (py > 1.565) & (py < 1.658 - .55 * np.clip(ax - .03, 0, None)) & (pz > .045) & (ax < .075)
region |= (py > 1.545) & (py <= 1.565) & (pz > .07) & (ax < .05)
region &= ~((np.abs(px) < .03) & (py > 1.625) & (py < 1.648) & (pz > .14))   # lèvres
region &= ~((np.abs(px) < .03) & (py > 1.60) & (pz < .13) & (py < 1.66))     # intérieur de la bouche
region &= ~((np.abs(px) < .022) & (py > 1.655) & (pz > .16))                  # nez
skin_tris = np.array(parts[skin_i]['index']).reshape(-1, 3)
tris = skin_tris[region[skin_tris].all(1)]
used = np.unique(tris); remap = {v: i for i, v in enumerate(used)}
HIDDEN, STUBBLE, FULL = -.002, .0025, .007   # m le long de la normale : sous la peau, barbe courte, barbe fournie
moustache = smooth(.035, .015, np.abs(px[used])) * smooth(1.645, 1.652, py[used]) * smooth(1.664, 1.657, py[used])
beard = {
    'position': (P[used] + N[used] * HIDDEN).round(5).reshape(-1).tolist(),
    'normal': N[used].round(4).reshape(-1).tolist(),
    'uv': np.c_[.5 + px[used] * 2, .66 + (py[used] - 1.53) * 1.2].round(4).reshape(-1).tolist(),
    'skinIndex': np.array(parts[skin_i]['skinIndex']).reshape(-1, 4)[used].reshape(-1).tolist(),
    'skinWeight': np.array(parts[skin_i]['skinWeight']).reshape(-1, 4)[used].round(4).reshape(-1).tolist(),
    'index': [remap[v] for v in tris.reshape(-1)],
}
shapes = []
def add(name, delta_all):
    if len(delta_all) == total:   # la barbe suit la peau qu'elle recouvre
        delta_all = np.vstack([delta_all, delta_all[offsets[skin_i] + used]])
    q = np.round(delta_all / QUANTUM).astype(int)
    idx = np.nonzero(np.abs(q).sum(1))[0]
    shapes.append({'name': name, 'index': idx.tolist(), 'delta': q[idx].reshape(-1).tolist()})
    print('%-18s %5d sommets, max %.1f mm' % (name, len(idx), np.abs(delta_all).max() * 1000))

average = target(macro('average', 'average'))
# Genoux inchangés (au sol quand le gardien s'agenouille) : carrure atténuée près de l'articulation.
KNEE_Y, KNEE_KEEP, KNEE_FADE = 0.528, .05, .14   # m : hauteur du genou (os lowerleg01), zone fixe, zone de transition
knee_mask = smooth(KNEE_KEEP, KNEE_FADE, np.abs(game[:, 1] - KNEE_Y))[:, None]
for name, t in (('Mince', macro('average', 'min')), ('Lourd', macro('average', 'max')), ('Muscle', macro('max', 'average'))):
    add(name, spread((target(t) - average)[base_index] * knee_mask))
ethnic = [target('macrodetails/%s-male-young' % e) for e in ('african', 'asian', 'caucasian')]
mean = sum(ethnic) / 3
HEAD_FROM, HEAD_FULL = 1.50, 1.56   # m : seule la tête reçoit les traits (pas les proportions du corps)
head_mask = smooth(HEAD_FROM, HEAD_FULL, game[:, 1])[:, None]
for name, t in zip(('Visage A', 'Visage B', 'Visage C'), ethnic):
    local = (t - mean)[base_index]
    local -= local[game[:, 1] > HEAD_FULL].mean(0)   # sans la translation de toute la tête (taille différente)
    add(name, spread(local * head_mask))
for name, t in (('Visage carre', 'head/head-square'), ('Visage rond', 'head/head-round'), ('Visage ovale', 'head/head-oval'),
                ('Machoire', 'chin/chin-width-incr'), ('Menton', 'chin/chin-prominent-incr'), ('Nez large', 'nose/nose-scale-horiz-incr'),
                ('Nez busque', 'nose/nose-hump-incr'), ('Nez court', 'nose/nose-scale-vert-decr')):
    add(name, spread(target(t)[base_index]))

# --- coiffures : déformations de la coque de cheveux MakeHuman (short04) ---
hair_i = part_of[HAIR]; hair = pos[hair_i]
head_skin = pos[skin_i][pos[skin_i][:, 1] > 1.60]; head_normals = nrm[skin_i][pos[skin_i][:, 1] > 1.60]
_, near = cKDTree(head_skin).query(hair)
scalp = head_skin[near] + head_normals[near] * .003      # m : cheveux ras à 3 mm du crâne
centre = np.array([0, 1.70, .03])                         # m : centre approximatif du crâne
x, y, z = hair[:, 0], hair[:, 1], hair[:, 2]
top = smooth(1.66, 1.80, y)
styles = {
    'Ras': scalp,
    'Volume': centre + (hair - centre) * (1 + .16 * top[:, None]),
    'Houppe': hair + np.outer(smooth(1.76, 1.82, y) * smooth(0, .12, z), [0, .025, .012]),
    'Crete': np.where((np.abs(x) < .03)[:, None], hair + np.outer(smooth(.03, 0, np.abs(x)) * top, [0, .035, 0]), scalp),
    'Afro': centre + (hair - centre) * (1 + .42 * smooth(1.62, 1.78, y)[:, None]),
    'Degrade': np.where(((np.abs(x) < .05) & (y > 1.74))[:, None], centre + (hair - centre) * (1 + .12 * top[:, None]) + np.outer(top, [0, .012, 0]), scalp),
    'Plaque': scalp + (hair - scalp) * .55 + np.outer(smooth(.0, .1, z), [0, -.004, -.012]),
    'Boucle': centre + (hair - centre) * (1 + (.09 + .05 * (np.sin(70 * x) * np.sin(70 * z) + 1) / 2 * top)[:, None]),
    'Long': hair + np.outer(smooth(.0, -.06, z) * smooth(1.74, 1.66, y), [0, -.045, -.012]),
}
for name, moved in styles.items():
    d = np.zeros((total, 3)); d[offsets[hair_i]:offsets[hair_i + 1]] = moved - hair
    add('Coiffure ' + name, d)

for name, lift in (('Barbe courte', STUBBLE), ('Barbe', FULL)):
    d = np.zeros((total + len(used), 3))
    extra = N[used] * (lift - HIDDEN)
    if name == 'Barbe': extra += N[used] * .003 * moustache[:, None]
    d[total:] = extra
    add(name, d)
print('barbe : %d sommets, %d triangles' % (len(used), len(tris)))
json.dump({'source': 'MakeHuman / MPFB2 targets (CC0), base hm08', 'quantum': QUANTUM, 'vertexCount': total,
           'shapes': shapes, 'beard': beard}, open(os.path.join(OUT, 'footballer-shapes.json'), 'w'), separators=(',', ':'))
