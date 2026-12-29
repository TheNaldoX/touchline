"""Genere les nouveaux clips en editant les courbes de copies de FBX Mixamo (aucun export Blender).
Usage : python3 build_variants.py <dossier Mixamo>   (lit les originaux, ecrit les nouveaux fichiers, deterministe)"""
import sys, os
import numpy as np
from scipy.spatial.transform import Rotation as Rot
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbxanim, edits
from edits import smoothstep, ik_leg, ik_arm, add_world_rot, ground_fix

D = sys.argv[1]
FPS = 30.0
TICK = fbxanim.TICKS / FPS  # ticks par image
OUT = []


def load(name): return fbxanim.Clip(os.path.join(D, name + ".fbx"))


def save(c, name):
    c.save(os.path.join(D, name + ".fbx")); OUT.append(name)


def bump(k, a, b):
    """Cloche lisse (0 hors de [a, b], 1 au milieu)."""
    u = np.clip((np.asarray(k, float) - a) / (b - a), 0, 1)
    return np.sin(np.pi * u) ** 2


def rep(a, n):
    return Rot.from_rotvec(np.outer(np.ones(n), a))


def _axis(a, deg):
    deg = np.atleast_1d(np.asarray(deg, float))
    return Rot.from_rotvec(np.outer(np.radians(deg), a))
def yaw(deg): return _axis([0, 1, 0], deg)      # axe vertical (Y haut)
def pitch(deg): return _axis([1, 0, 0], deg)    # vers l'avant (+Z) pour un angle positif
def roll(deg): return _axis([0, 0, 1], deg)


def side_sign(c):
    """+1 si l'os 'Left' est du cote +X."""
    p, _ = c.fk()
    return 1.0 if p[c.idx["LeftArm"], 0, 0] > p[c.idx["RightArm"], 0, 0] else -1.0


def resize_frames(c, n, T, R):
    """Remplace tous les canaux par n images (T, R : (os, n, 3)) a 30 images/s."""
    times = (np.arange(n) * TICK).astype(np.int64)
    c.resize(n, times, T, R)
    c.set_stop(int(times[-1]))


def take_frames(c, idx):
    return c.T[:, idx, :].copy(), c.R[:, idx, :].copy()


def tile_cycles(c, cycles):
    """Repete une boucle fermee `cycles` fois (progression de la racine cumulee)."""
    n = c.n - 1
    Ts, Rs = [], []
    for k in range(cycles):
        Ts.append(c.T[:, :n, :] + k * (c.T[:, -1:, :] - c.T[:, :1, :])); Rs.append(c.R[:, :n, :])
    Ts.append(c.T[:, :1, :] + cycles * (c.T[:, -1:, :] - c.T[:, :1, :])); Rs.append(c.R[:, :1, :])
    return np.concatenate(Ts, axis=1), np.concatenate(Rs, axis=1)


def lock_feet(c, ref_pos, frames=None):
    """Remet les deux chevilles aux positions de ref_pos (orientation monde des pieds conservee)."""
    frames = list(range(c.n)) if frames is None else frames
    worst = 0.0
    for s in ("Left", "Right"):
        worst = max(worst, ik_leg(c, s, frames, [ref_pos[c.idx[s + "Foot"], k] for k in frames]))
    return worst


# 1. variantes de vitesse : boucle reechantillonnee sur un nombre entier d'images (30 im/s), derniere = premiere
def speed_variants():
    from scipy.interpolate import CubicSpline
    for src, tag, f in (("Jog Forward", "Slow", .85), ("Jog Forward", "Fast", 1.15), ("Standard Run", "Slow", .85), ("Standard Run", "Fast", 1.15)):
        c = load(src); n0 = c.n - 1
        n1 = int(round(n0 / f)); k0 = np.arange(c.n); k1 = np.arange(n1 + 1) * (n0 / n1)
        T = np.stack([CubicSpline(k0, c.T[b], axis=0)(k1) for b in range(len(c.bones))]); R = np.stack([CubicSpline(k0, c.R[b], axis=0)(k1) for b in range(len(c.bones))])
        T[:, -1], R[:, -1] = c.T[:, -1], c.R[:, -1]
        resize_frames(c, n1 + 1, T, R)
        save(c, "%s %s" % (src, tag)); print("%s %s : %d -> %d intervalles (x%.3f)" % (src, tag, n0, n1, n0 / n1))


# 2. variantes d'attente : regard autour et transfert d'appui, ajoutes au Soccer Idle (boucle fermee)
def idle_variants():
    c = load("Soccer Idle"); n = c.n; k = np.arange(n)
    # regard : cou et tete tournent a gauche puis a droite, le haut du dos suit un peu
    look = 30 * bump(k, 25, 85) - 24 * bump(k, 105, 160)
    add_world_rot(c, "Spine2", yaw(.25 * look)); add_world_rot(c, "Neck", yaw(.45 * look)); add_world_rot(c, "Head", yaw(.3 * look) * pitch(-3 * bump(k, 25, 160)))
    save(c, "Soccer Idle Look Around")
    c = load("Soccer Idle"); ref, rotref = c.fk()
    foot_rot = {s: rotref[c.idx[s + "Foot"]] for s in ("Left", "Right")}
    sh = bump(k, 20, 100) - .6 * bump(k, 100, 175)   # transfert d'appui d'un cote puis de l'autre
    h = c.idx["Hips"]; T = c.T[h].copy(); T[:, 0] += 3.0 * sh * side_sign(c); T[:, 1] -= 1.0 * np.abs(sh)
    c.write_curves("Hips", "T", T)
    add_world_rot(c, "Hips", roll(3.0 * sh))
    add_world_rot(c, "Spine1", roll(-2.0 * sh)); add_world_rot(c, "Neck", roll(-1.5 * sh))
    for s in ("Left", "Right"):
        ik_leg(c, s, list(range(n)), [ref[c.idx[s + "Foot"], j] for j in range(n)], end_world=foot_rot[s])
    save(c, "Soccer Idle Weight Shift")


# 3. virages sur place : bassin pivote, pieds poses sans glisser, quatre ou trois pas
def turn_clip(name, total, frames, steps, sign):
    c = load("Soccer Idle"); base = [0] * frames
    idx = [0] * frames   # pose de depart figee (le bassin de l'attente oscille trop pour des pieds fixes)
    T, R = take_frames(c, idx); resize_frames(c, frames, T, R)   # n images, pose d'attente vivante
    ref, rotref = c.fk()
    h = c.idx["Hips"]; hip0 = ref[h, 0].copy()
    lead, tail = 3, 4
    gap, flight = 5, 6
    t_end = frames - 1 - tail
    span = t_end - lead
    k = np.arange(frames, dtype=float)
    theta = sign * total * smoothstep((k - lead) / max(span - 4, 1))
    th = lambda t: float(np.interp(t, k, theta))
    first = "Right" if sign > 0 else "Left"                     # le pied exterieur au virage ouvre
    order = [first, "Left" if first == "Right" else "Right"]
    ank = {s: ref[c.idx[s + "Foot"], 0].copy() for s in ("Left", "Right")}
    off = {s: (ank[s] - hip0) * np.array([1, 0, 1]) for s in ank}
    rot0 = {s: rotref[c.idx[s + "Foot"]][0] for s in ank}
    # pas : le i-eme atterrit a e_i, les deux derniers a la fin
    m = steps
    land = [t_end - (m - 1 - i) * gap for i in range(m)]
    planted = {s: (ank[s], 0.0) for s in ank}
    targets = {s: np.tile(ank[s], (frames, 1)) for s in ank}
    foot_yaw = {s: np.zeros(frames) for s in ank}
    cur = {s: (ank[s].copy(), 0.0) for s in ank}
    for i in range(m):
        s = order[i % 2]; e = land[i]; st = e - flight
        p0, y0 = cur[s]
        yl = th(e); pl = hip0 * np.array([1, 0, 1]) + yaw(yl)[0].apply(off[s] * 1.05) + np.array([0, ank[s][1], 0])
        for j in range(frames):
            if j <= st: continue
            u = smoothstep((j - st) / flight) if j < e else 1.0
            p = p0 + (pl - p0) * u; p[1] = ank[s][1] + 9.0 * np.sin(np.pi * min(1, (j - st) / flight)) if j < e else ank[s][1]
            targets[s][j] = p; foot_yaw[s][j] = y0 + (yl - y0) * u
        cur[s] = (pl.copy(), yl)
        for j in range(e, frames): targets[s][j] = pl; foot_yaw[s][j] = yl
    # bassin : pivote, se baisse un peu pendant les pas ; tete et buste devancent le pivot
    add_world_rot(c, "Hips", yaw(theta))
    lead_th = np.interp(k + 5, k, theta)
    add_world_rot(c, "Neck", yaw(.5 * (lead_th - theta))); add_world_rot(c, "Spine2", yaw(.2 * (lead_th - theta)))
    T = c.T[h].copy(); T[:, 1] -= (4.0 if total < 120 else 7.0) * bump(k, lead, t_end) ; c.write_curves("Hips", "T", T)
    worst = 0.0
    for s in ("Left", "Right"):
        ew = yaw(foot_yaw[s]) * rot0[s]
        # genou : toujours vers l'avant du pied et du bassin (direction imposee). Avec la direction de la pose courante, le genou
        # droit du demi-tour basculait de 40 degres en une image au depart du premier pas (film proto-mv4-main, image 114).
        poles = [yaw(.5 * (theta[j] + foot_yaw[s][j]))[0].apply([0.0, 0.0, 1.0]) for j in range(frames)]
        if total < 120: poles = None   # quart de tour : pas de bascule, clip d'origine garde tel quel (SlidingRunHandoffTests y est sensible au centieme)
        worst = max(worst, edits.ik_chain(c, s + "UpLeg", s + "Leg", s + "Foot", list(range(frames)), targets[s], poles=poles, end_world=ew))
    save(c, name); print("%s: portee depassee de %.2f cm au pire" % (name, worst))


def right_dir(c):
    """Vecteur unitaire (monde) vers la droite du personnage."""
    p, _ = c.fk()
    v = p[c.idx["RightArm"], 0] - p[c.idx["LeftArm"], 0]; v[1] = 0
    return v / np.linalg.norm(v)


def arm_len(c):
    p, _ = c.fk()
    return np.linalg.norm(p[c.idx["LeftForeArm"], 0] - p[c.idx["LeftArm"], 0]) + np.linalg.norm(p[c.idx["LeftHand"], 0] - p[c.idx["LeftForeArm"], 0])


# 4a. celebration : poing leve (bras droit) sur l'attente, trois pompes, bascule du buste
def fist_pump(frames=100):
    c = load("Soccer Idle"); idx = list(range(frames)); T, R = take_frames(c, idx); resize_frames(c, frames, T, R)
    ref, rotref = c.fk(); k = np.arange(frames); rt = right_dir(c)
    foot_rot = {s: rotref[c.idx[s + "Foot"]] for s in ("Left", "Right")}
    env = smoothstep((k - 4) / 10.0) * (1 - smoothstep((k - 84) / 12.0))
    pump = .5 + .5 * np.cos(2 * np.pi * (k - 16) / 17.0)       # trois pompes entre les images 16 et 67
    pumpenv = smoothstep((k - 12) / 6.0) * (1 - smoothstep((k - 66) / 8.0))
    sh = ref[c.idx["RightArm"]]; hand0 = ref[c.idx["RightHand"]]
    tgt = [hand0[j] + (sh[j] + rt * 14 + np.array([0, 52 + 16 * pump[j] * pumpenv[j], 14]) - hand0[j]) * env[j] for j in range(frames)]
    poles = [rt * .5 + np.array([0, -1, -.6]) for _ in range(frames)]
    h = c.idx["Hips"]; Th = c.T[h].copy(); Th[:, 1] -= 3.0 * env * pumpenv * (.5 - .5 * np.cos(2 * np.pi * (k - 16) / 17.0)); c.write_curves("Hips", "T", Th)
    add_world_rot(c, "Spine1", pitch(-6 * env)); add_world_rot(c, "Head", pitch(-8 * env))
    for s in ("Left", "Right"): ik_leg(c, s, idx, [ref[c.idx[s + "Foot"], j] for j in idx], end_world=foot_rot[s])
    ik_arm(c, "Right", idx, tgt, poles)
    save(c, "Celebration Fist Pump")


# 4b. celebration : course bras ecartes (4 cycles de Standard Run, boucle repetee)
def arms_out_run(cycles=4):
    c = load("Standard Run"); T, R = tile_cycles(c, cycles); resize_frames(c, T.shape[1], T, R)
    n = c.n
    # la pose neutre du squelette Mixamo est une pose en T : bras, avant-bras et mains remis a leurs valeurs neutres
    # (stable, sans cinematique inverse), ils suivent le buste de la course
    for s in ("Left", "Right"):
        for b in ("Arm", "ForeArm", "Hand"):
            c.write_curves(s + b, "R", np.tile(c.rdef[c.idx[s + b]], (n, 1)))
    add_world_rot(c, "Head", pitch(-6 * np.ones(n)))
    save(c, "Celebration Arms Out Run")


# 4c. celebration : glissade a genoux (descente calee sur celle du tacle glisse, buste redresse, bras ouverts)
def knee_slide(frames=96):
    from scipy.optimize import brentq
    c = load("Soccer Idle"); T, R = take_frames(c, [0] * frames); resize_frames(c, frames, T, R)
    ref, rotref = c.fk(); k = np.arange(frames); rt = right_dir(c); h = c.idx["Hips"]
    tk = load("Soccer Tackle"); ptk, _ = tk.fk(); hy = ptk[tk.idx["Hips"], :, 1]
    prof = np.clip((hy[0] - hy[:16]) / (hy[0] - hy[15]), 0, 1); prof = np.maximum.accumulate(prof)
    p = np.ones(frames); p[:16] = prof; p[0] = 0
    hip0 = ref[h, 0]; L1 = np.linalg.norm(ref[c.idx["LeftLeg"], 0] - ref[c.idx["LeftUpLeg"], 0]); L2 = np.linalg.norm(ref[c.idx["LeftFoot"], 0] - ref[c.idx["LeftLeg"], 0])
    hipjoint = ref[c.idx["LeftUpLeg"], 0, 1] - hip0[1]   # hauteur de l'articulation de la hanche sous l'origine du bassin
    back = 40.0; ankle_y = 9.5
    def knee_y(hy_):
        H = np.array([0, hy_ + hipjoint, 0]); A = np.array([0, ankle_y, -back]); d = A - H; dn = np.linalg.norm(d); u = d / dn
        a = (L1 * L1 - L2 * L2 + dn * dn) / (2 * dn); hh = np.sqrt(max(L1 * L1 - a * a, 0)); pv = np.array([0, 0, 1.0]); pp = pv - pv.dot(u) * u; pp /= np.linalg.norm(pp)
        return (H + u * a + pp * hh)[1]
    hk = brentq(lambda v: knee_y(v) - 6.0, 35, 95)            # hauteur du bassin pour que le genou touche le sol
    Th = c.T[h].copy(); y0 = Th[0, 1]; Th[:, 1] = y0 + (hk - hip0[1]) * p; Th[:, 1] += .8 * np.sin(2 * np.pi * (k - 16) / 40.0) * p
    c.write_curves("Hips", "T", Th)
    # pieds : cheville derriere le bassin, pied pose sur le dessus (orteils vers l'arriere)
    foot0 = {s: rotref[c.idx[s + "Foot"]][0] for s in ("Left", "Right")}
    loc = {s: foot0[s].inv().apply(ref[c.idx[s + "ToeBase"], 0] - ref[c.idx[s + "Foot"], 0]) for s in ("Left", "Right")}
    best = None
    for phi in range(90, 271, 5):
        r = pitch(phi)[0] * foot0["Left"]; tp = r.apply(loc["Left"])
        if tp[1] > -ankle_y + 2.0 and tp[2] < 0 and (best is None or abs(tp[1] + ankle_y - 2) < best[0]): best = (abs(tp[1] + ankle_y - 2), phi)
    phi = best[1]
    add_world_rot(c, "Hips", pitch(-6 * p))
    ph = [ref[h, 0] + np.array([0, (hk - hip0[1]) * q, 0]) for q in p]
    for s in ("Left", "Right"):
        x = (ref[c.idx[s + "Foot"], 0] - hip0)[0] * .9
        ew = [pitch(phi * p[j])[0] * foot0[s] for j in range(frames)]
        toe_dy = [ew[j].apply(loc[s])[1] for j in range(frames)]            # hauteur de l'orteil au-dessus de la cheville
        tg = [np.array([hip0[0] + x, max(ref[c.idx[s + "Foot"], 0, 1] + (ankle_y - ref[c.idx[s + "Foot"], 0, 1]) * p[j], 1.0 - toe_dy[j]),
                        hip0[2] - back * p[j] + (ref[c.idx[s + "Foot"], 0, 2] - hip0[2]) * (1 - p[j])]) for j in range(frames)]
        ik_leg(c, s, list(range(frames)), tg, end_world=ew)
    add_world_rot(c, "Spine1", pitch(-14 * p)); add_world_rot(c, "Spine2", pitch(-6 * p)); add_world_rot(c, "Head", pitch(-10 * p))
    add_world_rot(c, "Spine2", pitch(2.0 * np.sin(2 * np.pi * (k - 16) / 40.0) * p))
    ref2, rot2 = c.fk(); al = arm_len(c); aenv = smoothstep((k - 6) / 10.0)
    for s, sg in (("Left", -1.0), ("Right", 1.0)):
        tg, pl = [], []
        for j in range(frames):
            sh = ref2[c.idx[s + "Arm"], j]; hand = ref2[c.idx[s + "Hand"], j]
            tg.append(hand + (sh + rt * sg * al * .9 + np.array([0, 16, 0]) - hand) * aenv[j]); pl.append(np.array([0, -1.0, -.4]))
        ik_arm(c, s, list(range(frames)), tg, pl)
    print("Knee slide : bassin a %.0f cm, pied phi=%d" % (hk, phi))
    save(c, "Celebration Knee Slide")


# 5. abattement : tete basse, mains sur les hanches, sur l'attente (boucle fermee)
def dejected():
    c = load("Soccer Idle"); n = c.n; idx = list(range(n)); k = np.arange(n); ref, rotref = c.fk(); rt = right_dir(c)
    add_world_rot(c, "Spine1", pitch(6 * np.ones(n))); add_world_rot(c, "Spine2", pitch(6 * np.ones(n)))
    add_world_rot(c, "Neck", pitch(14 * np.ones(n))); add_world_rot(c, "Head", pitch(10 * np.ones(n)))
    ref2, rot2 = c.fk()
    for s, sg in (("Left", -1.0), ("Right", 1.0)):
        tg, pl = [], []
        for j in idx:
            hp = ref2[c.idx["Hips"], j]; tg.append(hp + rt * sg * 21 + np.array([0, 9, 5])); pl.append(rt * sg * .8 + np.array([0, 0, -.8]))
        ik_arm(c, s, idx, tg, pl)
    save(c, "Dejected Idle")


def ground_report(c, name):
    g = ground_fix(c); return g


if __name__ == "__main__":
    which = sys.argv[2:] or ["speed", "idle", "turn"]
    if "speed" in which: speed_variants()
    if "idle" in which: idle_variants()
    if "turn" in which:
        sprint = load("Sprint Turn"); _, rs = sprint.fk(); f = rs[sprint.idx["Hips"]].apply([0, 0, 1]); ydeg = np.degrees(np.arctan2(f[:, 0], f[:, 2]))
        sg = float(np.sign(ydeg[-1] - ydeg[0]))   # sens de rotation du clip Sprint Turn (le meme que celui des clips de virage)
        turn_clip("Turn 180", 180, 34, 4, sg); turn_clip("Turn 90", 90, 24, 3, sg)
    if "celebrations" in which: fist_pump(); arms_out_run(); knee_slide()
    if "dejected" in which: dejected()
    print("ecrits :", OUT)
