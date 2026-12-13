"""Operations d'edition de courbes (pieds d'appui, raccord de boucle) sur un Clip."""
import numpy as np
from scipy.spatial.transform import Rotation as Rot


def smoothstep(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def euler_near(rot, ref):
    """Euler XYZ (degres) de rot, branche la plus proche de ref (continuite des courbes)."""
    e = rot.as_euler("xyz", degrees=True)
    cands = [e, np.array([e[0] + 180, 180 - e[1], e[2] + 180])]
    best = None
    for c in cands:
        c = c + 360 * np.round((ref - c) / 360)
        d = np.abs(c - ref).sum()
        if best is None or d < best[0]: best = (d, c)
    return best[1]


def _align(a, b):
    """Rotation minimale amenant le vecteur a sur b."""
    a, b = a / np.linalg.norm(a), b / np.linalg.norm(b)
    axis = np.cross(a, b); s = np.linalg.norm(axis); c = float(np.dot(a, b))
    if s < 1e-9: return Rot.identity()
    return Rot.from_rotvec(axis / s * np.arctan2(s, c))


def ik_chain(clip, upper, mid, end, frames, targets, poles=None, end_world="keep"):
    """Cinematique inverse a deux os (jambe, bras) : place l'extremite (monde) de `end` sur targets aux `frames`.
    poles : directions monde du plan de flexion (defaut : celle de la pose actuelle).
    end_world : "keep" = orientation monde de l'extremite inchangee, "local" = elle suit l'os parent,
    ou liste de Rotation (une par image de `frames`).
    Retourne le plus grand depassement de portee (cm), 0 si la cible etait atteignable."""
    iu, il, ie = clip.idx[upper], clip.idx[mid], clip.idx[end]
    pos, _ = clip.fk()
    worst = 0.0
    for n, (k, A) in enumerate(zip(frames, targets)):
        A = np.asarray(A, float)
        H, K0, A0 = pos[iu, k], pos[il, k], pos[ie, k]
        L1, L2 = np.linalg.norm(K0 - H), np.linalg.norm(A0 - K0)
        d = A - H; dn = np.linalg.norm(d); u = d / dn
        reach = (L1 + L2) * 0.999
        if dn > reach: worst = max(worst, dn - reach); dn = reach; A = H + u * dn
        a = (L1 * L1 - L2 * L2 + dn * dn) / (2 * dn); h = np.sqrt(max(L1 * L1 - a * a, 1e-9))
        pv = (K0 - H) if poles is None else np.asarray(poles[n], float)
        p = pv - np.dot(pv, u) * u
        p = p / np.linalg.norm(p) if np.linalg.norm(p) > 1e-6 else np.cross(u, [1, 0, 0])
        K = H + u * a + p * h
        Rup0, Rmid0, Rend0 = _world_rot(clip, iu, k), _world_rot(clip, il, k), _world_rot(clip, ie, k)
        Rup1 = _align(K0 - H, K - H) * Rup0
        Rmid1 = _align(A0 - K0, A - K) * Rmid0
        if end_world == "keep": Rend1 = Rend0
        elif end_world == "local": Rend1 = Rmid1 * (Rmid0.inv() * Rend0)
        else: Rend1 = end_world[n]
        par = clip.parent[iu]
        Rpar = _world_rot(clip, par, k) if par >= 0 else Rot.identity()
        for bi, new_world, parent_world in ((iu, Rup1, Rpar), (il, Rmid1, Rup1), (ie, Rend1, Rmid1)):
            r = Rot.from_euler("xyz", clip.pre[bi], degrees=True).inv() * (parent_world.inv() * new_world)
            clip.R[bi, k] = euler_near(r, clip.R[bi, k])
    for b in (upper, mid, end): clip.write_curves(b, "R", clip.R[clip.idx[b]])
    return worst


def ik_leg(clip, side, frames, ankle_targets, end_world="keep"):
    return ik_chain(clip, side + "UpLeg", side + "Leg", side + "Foot", frames, ankle_targets, end_world=end_world)


def ik_arm(clip, side, frames, hand_targets, poles=None, end_world="local"):
    return ik_chain(clip, side + "Arm", side + "ForeArm", side + "Hand", frames, hand_targets, poles, end_world)


def world_rots(clip, bone):
    """Rotation monde de `bone` a chaque image (Rotation de n elements)."""
    _, rot = clip.fk()
    return rot[clip.idx[bone]]


def add_world_rot(clip, bone, delta):
    """Compose, a chaque image, une rotation monde `delta` (Rotation de n elements) devant celle de l'os ;
    les enfants suivent (leurs rotations locales sont inchangees)."""
    i = clip.idx[bone]
    _, rot = clip.fk()
    par = clip.parent[i]
    new = delta * rot[i]
    local = (rot[par].inv() if par >= 0 else Rot.identity()) * new
    r = Rot.from_euler("xyz", clip.pre[i], degrees=True).inv() * local
    out = np.array([euler_near(r[k], clip.R[i, k]) for k in range(clip.n)])
    clip.R[i] = out; clip.write_curves(bone, "R", out)


def ground_fix(clip, side_bones=("LeftFoot", "RightFoot", "LeftToeBase", "RightToeBase")):
    """Releve le bassin des images ou une cheville ou un orteil passe sous sa hauteur de repos (pose neutre). Retourne le gain max (cm)."""
    T0 = np.tile(clip.tdef[:, None, :], (1, clip.n, 1)); R0 = np.tile(clip.rdef[:, None, :], (1, clip.n, 1))
    rest, _ = clip.fk(T0, R0)
    pos, _ = clip.fk()
    lift = np.zeros(clip.n)
    for b in side_bones:
        i = clip.idx[b]; lift = np.maximum(lift, rest[i, 0, 1] - pos[i, :, 1])
    lift = np.maximum(lift, 0)
    if lift.max() > 0:
        h = clip.idx["Hips"]; T = clip.T[h].copy(); T[:, 1] += lift; clip.write_curves("Hips", "T", T)
    return float(lift.max())


def _world_rot(clip, i, k):
    chain = []
    while i >= 0: chain.append(i); i = clip.parent[i]
    r = Rot.identity()
    for b in reversed(chain):
        r = r * Rot.from_euler("xyz", clip.pre[b], degrees=True) * Rot.from_euler("xyz", clip.R[b, k], degrees=True)
    return r


def plant_blend(clip, side, kw, kp, lift=0.0):
    """Amortit l'approche du pied jusqu'a l'appui : de l'image kw (inchangee) a kp (position d'appui),
    la cheville (horizontale) glisse vers sa position a kp avec une vitesse qui tend vers zero ;
    `lift` (cm) releve la cheville en cloche : le pied ne rase pas le sol avant de se poser."""
    pos, _ = clip.fk()
    ifo = clip.idx[side + "Foot"]
    P = pos[ifo, kp]
    frames = list(range(kw + 1, kp))
    targets = []
    for j in frames:
        w = smoothstep((j - kw) / (kp - kw))
        a = pos[ifo, j].copy()
        a[0] += (P[0] - a[0]) * w; a[2] += (P[2] - a[2]) * w
        a[1] += lift * np.sin(np.pi * (j - kw) / (kp - kw))
        targets.append(a)
    return ik_leg(clip, side, frames, targets)


def close_seam(clip, m, trans_tol=3.0):
    """Ferme la boucle : la derniere image devient la premiere, les m images precedentes y convergent."""
    n = clip.n
    ks = np.arange(n - 1 - m, n)
    w = smoothstep((ks - (n - 1 - m)) / m)
    for b in clip.bones:
        i = clip.idx[b]
        if (i, "R", 0) in clip.curve:
            d = clip.R[i, 0] - clip.R[i, -1]; d = (d + 180) % 360 - 180
            arr = clip.R[i].copy(); arr[ks] += w[:, None] * d[None, :]
            arr[-1] = clip.R[i, -1] + d  # = valeur de la premiere image (meme branche que la derniere)
            clip.write_curves(b, "R", arr)
        if (i, "T", 0) in clip.curve:
            d = clip.T[i, 0] - clip.T[i, -1]
            d[np.abs(d) >= trans_tol] = 0  # axes de progression de la racine : laisses tels quels
            arr = clip.T[i].copy(); arr[ks] += w[:, None] * d[None, :]
            clip.write_curves(b, "T", arr)
