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


def ik_leg(clip, side, frames, ankle_targets):
    """Place la cheville (monde) de `side` sur ankle_targets aux `frames`, orientation du pied inchangee.
    Retourne le plus grand ecart d'allongement (cm) ou le jambe a du etre limitee."""
    up, leg, foot = side + "UpLeg", side + "Leg", side + "Foot"
    iu, il, ifo = clip.idx[up], clip.idx[leg], clip.idx[foot]
    pos, rot = clip.fk()
    worst = 0.0
    for k, A in zip(frames, ankle_targets):
        H, K0, A0 = pos[iu, k], pos[il, k], pos[ifo, k]
        L1, L2 = np.linalg.norm(K0 - H), np.linalg.norm(A0 - K0)
        d = A - H; dn = np.linalg.norm(d); u = d / dn
        reach = (L1 + L2) * 0.999
        if dn > reach: worst = max(worst, dn - reach); dn = reach; A = H + u * dn
        a = (L1 * L1 - L2 * L2 + dn * dn) / (2 * dn); h = np.sqrt(max(L1 * L1 - a * a, 1e-9))
        p = (K0 - H) - np.dot(K0 - H, u) * u
        p = p / np.linalg.norm(p) if np.linalg.norm(p) > 1e-6 else np.cross(u, [1, 0, 0])
        K = H + u * a + p * h
        # rotations monde (par image) : calcul direct depuis les rotations de l'os a l'image k
        Rup0 = _world_rot(clip, iu, k); Rleg0 = _world_rot(clip, il, k); Rfoot0 = _world_rot(clip, ifo, k)
        Rup1 = _align(K0 - H, K - H) * Rup0
        Rleg1 = _align(A0 - K0, A - K) * Rleg0
        par = clip.parent[iu]
        Rpar = _world_rot(clip, par, k) if par >= 0 else Rot.identity()
        for bi, new_world, parent_world in ((iu, Rup1, Rpar), (il, Rleg1, Rup1), (ifo, Rfoot0, Rleg1)):
            local = parent_world.inv() * new_world
            r = Rot.from_euler("xyz", clip.pre[bi], degrees=True).inv() * local
            clip.R[bi, k] = euler_near(r, clip.R[bi, k])
    for b in (up, leg, foot): clip.write_curves(b, "R", clip.R[clip.idx[b]])
    return worst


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
