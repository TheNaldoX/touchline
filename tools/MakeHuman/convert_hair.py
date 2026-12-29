# Coiffures MakeHuman (paquet « makehuman_system_assets », CC0) converties pour le joueur de Touchline.
#   python3 convert_hair.py <Source> <mpfb2/src/mpfb/data/3dobjs/base.obj> <Resources/Models>
# <Source> : dossier hair/ du paquet, recupere par le workflow makehuman.yml (branche makehuman/<nom>).
# Chaque coiffure est un vetement MakeHuman (.mhclo) : chaque sommet est attache a trois sommets du
# maillage de base hm08. Le joueur du jeu est ce meme maillage (peau retrouvee par ses UV), donc la
# coiffure est posee sur la tete du jeu sans retouche : verifie sur short04, deja dans footballer.json
# (ecart nul). Ecrit hair-styles.json (maillages rigides, lies a l'os de la tete), hair-style-<nom>.png
# (texture en gris moyen, teintee par la couleur de cheveux du joueur) et ajoute a footballer-shapes.json
# la forme « Coiffure Masquee » qui rentre la coque d'origine dans le crane quand une coiffure la remplace.
# Depend de numpy, scipy, Pillow.
import json, os, sys
import numpy as np
from scipy.spatial import cKDTree
from PIL import Image

SRC, BASE, MODELS = sys.argv[1], sys.argv[2], sys.argv[3]
STYLES = ['afro01', 'short01', 'short02', 'short03', 'ponytail01']
TEXTURE_SIZE = 512          # pixels (2048 dans le paquet)
TEXTURE_MEAN = 0.5          # luminance moyenne des pixels opaques apres normalisation
HIDDEN = 'Coiffure Masquee'
SKULL = np.array([0, 1.72, 0.045])  # m, centre du crane du modele du jeu
HIDDEN_PULL = 0.9           # part du trajet vers le centre du crane

def obj(path):
    v, vt, f = [], [], []
    for line in open(path):
        p = line.split()
        if not p: continue
        if p[0] == 'v': v.append([float(x) for x in p[1:4]])
        elif p[0] == 'vt': vt.append([float(x) for x in p[1:3]])
        elif p[0] == 'f': f.append([[int(a) if a else 0 for a in (q.split('/') + ['0', '0'])[:2]] for q in p[1:]])
    return np.array(v), np.array(vt), f

source = json.load(open(os.path.join(MODELS, 'footballer.json')))
skin = [p for p in source['parts'] if p['material'] == 0][0]
hair_part = [i for i, p in enumerate(source['parts']) if p['material'] == 7][0]
gp = np.array(skin['position']).reshape(-1, 3); gu = np.array(skin['uv']).reshape(-1, 2)
V, VT, F = obj(BASE)
vt_vertices = {}
for face in F:
    for vi, ti in face: vt_vertices.setdefault(ti - 1, set()).add(vi - 1)
dist, t = cKDTree(VT).query(gu)
assert dist.max() < 1e-4, 'UV de la peau non identiques au maillage de base'
cand = [sorted(vt_vertices[i]) for i in t]
unique = [k for k, c in enumerate(cand) if len(c) == 1]
rows = np.zeros((len(unique) * 3, 4)); rows[:, 0] = V[[cand[k][0] for k in unique]].reshape(-1)
for c in range(3): rows[c::3, 1 + c] = 1
sol, *_ = np.linalg.lstsq(rows, gp[unique].reshape(-1), rcond=None)
scale, shift = sol[0], sol[1:]
# hm08 dans l'espace du jeu : sommet de peau du jeu s'il existe, sinon echelle + translation corrigee par ses voisins connus.
G = V * scale + shift; known = np.zeros(len(V), bool)
for k, c in enumerate(cand):
    b = c[0] if len(c) == 1 else min(c, key=lambda v: np.linalg.norm(V[v] * scale + shift - gp[k]))
    G[b] = gp[k]; known[b] = True
delta = np.zeros_like(G); delta[known] = G[known] - (V[known] * scale + shift)
dd, kk = cKDTree(V[known]).query(V[~known], 4); w = 1 / np.maximum(dd, 1e-3); w /= w.sum(1, keepdims=True)
G[~known] = V[~known] * scale + shift + (delta[known][kk] * w[..., None]).sum(1)

def fitted(name):
    """Sommets de la coiffure dans l'espace du jeu, et part des sommets attaches a la peau du jeu."""
    sc, rows = {}, []
    for line in open(os.path.join(SRC, name, name + '.mhclo')):
        p = line.split()
        if not p or p[0].startswith('#'): continue
        if p[0] in ('x_scale', 'y_scale', 'z_scale'):
            a, b, den = int(p[1]), int(p[2]), float(p[3]); ax = 'xyz'.index(p[0][0]); sc[ax] = abs(G[a][ax] - G[b][ax]) / den
        elif p[0].isdigit() and len(p) == 9: rows.append([int(p[0]), int(p[1]), int(p[2])] + [float(x) for x in p[3:]])
        elif p[0].isdigit() and len(p) == 1: rows.append([int(p[0])] * 3 + [1., 0., 0., 0., 0., 0.])
    r = np.array(rows); idx = r[:, :3].astype(int)
    return (G[idx] * r[:, 3:6, None]).sum(1) + r[:, 6:9] * np.array([sc[0], sc[1], sc[2]]), known[idx].all(1).mean()

def build(name):
    v, vt, f = obj(os.path.join(SRC, name, name + '.obj')); P, share = fitted(name)
    assert len(P) == len(v), 'mhclo et obj de tailles differentes'
    key, pos, uv, tri = {}, [], [], []
    def index(vi, ti):
        k = (vi, ti)
        if k not in key: key[k] = len(pos); pos.append(P[vi - 1]); uv.append(vt[ti - 1] if ti > 0 else [0, 0])
        return key[k]
    for face in f:
        ids = [index(a, b) for a, b in face]
        for i in range(1, len(ids) - 1): tri.append([ids[0], ids[i], ids[i + 1]])
    pos, uv, tri = np.array(pos), np.array(uv), np.array(tri)
    # Normales par sommet de position (pas par sommet d'UV : pas de couture visible), ponderees par l'aire.
    owner = np.array([k[0] - 1 for k in key]); face_n = np.cross(pos[tri[:, 1]] - pos[tri[:, 0]], pos[tri[:, 2]] - pos[tri[:, 0]])
    acc = np.zeros((len(v), 3))
    for c in range(3): np.add.at(acc, owner[tri[:, c]], face_n)
    n = acc[owner]; n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
    return pos, n, uv, tri, share

def texture(name):
    folder = os.path.join(SRC, name)
    file = [x for x in sorted(os.listdir(folder)) if x.endswith('.png') and 'normal' not in x][0]
    image = Image.open(os.path.join(folder, file)).convert('RGBA').resize((TEXTURE_SIZE, TEXTURE_SIZE), Image.LANCZOS)
    a = np.asarray(image).astype(float) / 255; grey = a[..., :3] @ np.array([.299, .587, .114]); opaque = a[..., 3] > .5
    grey = np.clip(grey * TEXTURE_MEAN / max(grey[opaque].mean(), 1e-3), 0, 1)
    out = np.dstack([grey, grey, grey, a[..., 3]])
    Image.fromarray((out * 255 + .5).astype(np.uint8), 'RGBA').save(os.path.join(MODELS, 'hair-style-%s.png' % name), optimize=True)

# Controle : short04 recalcule doit retomber sur la coque du jeu.
check, _ = fitted('short04'); shell = np.array(source['parts'][hair_part]['position']).reshape(-1, 3)
gap, _ = cKDTree(check).query(shell); assert gap.max() < 1e-3, 'short04 ne retombe pas sur la coque du jeu (%.4f m)' % gap.max()
styles = []
for name in STYLES:
    pos, n, uv, tri, share = build(name); texture(name)
    styles.append({'name': name, 'position': [round(float(x), 5) for x in pos.reshape(-1)], 'normal': [round(float(x), 4) for x in n.reshape(-1)],
                   'uv': [round(float(x), 5) for x in uv.reshape(-1)], 'index': [int(x) for x in tri.reshape(-1)]})
    print('%s : %d sommets, %d triangles, %.0f %% attaches a la peau du jeu' % (name, len(pos), len(tri), share * 100))
json.dump({'source': 'MakeHuman Community, makehuman_system_assets (CC0), converti par tools/MakeHuman/convert_hair.py', 'styles': styles},
          open(os.path.join(MODELS, 'hair-styles.json'), 'w'), separators=(',', ':'))

# Forme qui rentre la coque d'origine dans le crane (la barbe, ajoutee apres la coque, ne bouge pas).
path = os.path.join(MODELS, 'footballer-shapes.json'); shapes = json.load(open(path))
offset = sum(len(p['position']) // 3 for p in source['parts'][:hair_part])
move = (SKULL - shell) * HIDDEN_PULL / shapes['quantum']
shapes['shapes'] = [s for s in shapes['shapes'] if s['name'] != HIDDEN]
shapes['shapes'].append({'name': HIDDEN, 'index': list(range(offset, offset + len(shell))), 'delta': [int(round(x)) for x in move.reshape(-1)]})
json.dump(shapes, open(path, 'w'), separators=(',', ':'))
print('forme « %s » : %d sommets' % (HIDDEN, len(shell)))
