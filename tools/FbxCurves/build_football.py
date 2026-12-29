"""Gestes de football ecrits a la main sur les clips Mixamo (courbes FBX, IK a deux os), sans capture.
Usage : python3 build_football.py <dossier Mixamo> [pass] [stand]   (lit les originaux, ecrit les nouveaux fichiers, deterministe)
Reperes : cm, Y haut, +Z vers l'avant, 30 images/s. Pied droit = cote -X ; version miroir faite a l'import Unity."""
import sys, os
import numpy as np
from scipy.spatial.transform import Rotation as Rot
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbxanim, edits
from edits import smoothstep, ik_leg, add_world_rot
from scipy.interpolate import CubicSpline

D = sys.argv[1]
FPS = 30.0
TICK = fbxanim.TICKS / FPS


def load(name): return fbxanim.Clip(os.path.join(D, name + ".fbx"))
def bump(k, a, b):
    u = np.clip((np.asarray(k, float) - a) / (b - a), 0, 1); return np.sin(np.pi * u) ** 2
def _axis(a, deg): return Rot.from_rotvec(np.outer(np.radians(np.atleast_1d(np.asarray(deg, float))), a))
def yaw(deg): return _axis([0, 1, 0], deg)
def pitch(deg): return _axis([1, 0, 0], deg)
def roll(deg): return _axis([0, 0, 1], deg)


def cycles(c, count):
    """Boucle fermee repetee `count` fois (progression de la racine cumulee)."""
    n = c.n - 1; Ts, Rs = [], []
    for k in range(count):
        Ts.append(c.T[:, :n, :] + k * (c.T[:, -1:, :] - c.T[:, :1, :])); Rs.append(c.R[:, :n, :])
    Ts.append(c.T[:, :1, :] + count * (c.T[:, -1:, :] - c.T[:, :1, :])); Rs.append(c.R[:, :1, :])
    T, R = np.concatenate(Ts, axis=1), np.concatenate(Rs, axis=1)
    times = (np.arange(T.shape[1]) * TICK).astype(np.int64); c.resize(T.shape[1], times, T, R); c.set_stop(int(times[-1]))


# Passe de l'interieur du pied droit dans la foulee du trot (Jog Forward, 2,5 m/s).
# La foulee droite devient la passe : armé court, cheville ouverte vers l'exterieur, contact au ras du sol sous le bassin,
# accompagnement bas vers l'avant, puis l'appui se pose un peu plus loin et le trot reprend (une foulee entiere apres la passe).
PASS_CONTACT = 16   # image du contact (0,533 s)
def pass_jog():
    c = load("Jog Forward"); cycles(c, 2); n = c.n; k = np.arange(n, dtype=float)
    ref, rotref = c.fk(); h = c.idx["Hips"]; rf, lf = c.idx["RightFoot"], c.idx["LeftFoot"]
    hips = ref[h]; base = ref[rf].copy(); kc = PASS_CONTACT
    # bassin : s'ouvre vers le pied qui passe, se tasse un peu sur l'appui ; buste en leger retrait, regard vers le ballon
    env = bump(k, kc - 7, kc + 7)
    T = c.T[h].copy(); T[:, 1] -= 5.0 * env; c.write_curves("Hips", "T", T)
    add_world_rot(c, "Hips", yaw(-14 * env))
    add_world_rot(c, "Spine", yaw(9 * env) * pitch(-3 * env)); add_world_rot(c, "Spine2", yaw(8 * env))
    add_world_rot(c, "Neck", pitch(10 * bump(k, kc - 9, kc + 4))); add_world_rot(c, "Head", pitch(8 * bump(k, kc - 9, kc + 4)))
    add_world_rot(c, "LeftArm", roll(-10 * env)); add_world_rot(c, "RightArm", roll(8 * env) * pitch(12 * env))
    pos, _ = c.fk(); hips = pos[h]
    # cheville droite : points de passage relatifs au bassin (x lateral, y hauteur, z avant), puis appui fixe au sol
    start, land, off = kc - 6, kc + 6, kc + 9           # debut de la retouche, pose de l'appui, fin de l'appui retouche
    rel = lambda p, j: np.array([p[0] - hips[j][0], p[1], p[2] - hips[j][2]])   # x et z par rapport au bassin, y depuis le sol
    keys = {start: rel(base[start], start),
            kc - 3: np.array([-13.0, 26.0, -30.0]),       # armé court, pied derriere le bassin
            kc: np.array([-7.0, 11.5, 15.0]),             # contact : interieur du pied sur le ballon (centre a 11 cm)
            kc + 3: np.array([-5.0, 21.0, 35.0]),         # accompagnement bas
            land: None}
    plant = base[20].copy(); plant[2] = base[20][2] + 9.0; plant[1] = base[21][1]   # appui pose 9 cm plus loin que la foulee d'origine
    keys[land] = rel(plant, land)
    ks = sorted(keys); spline = CubicSpline(ks, np.stack([keys[j] for j in ks]), axis=0, bc_type="clamped")
    target = base.copy()
    for j in range(start, land + 1):
        q = spline(j); target[j] = np.array([hips[j][0] + q[0], q[1], hips[j][2] + q[2]])
    target[land] = plant
    for j in range(land + 1, off + 1): target[j] = plant                     # appui fixe pendant que le bassin passe au-dessus
    lift = base[off + 6] if off + 6 < n else base[-1]
    for j in range(off + 1, min(off + 7, n)):                                   # la jambe rejoint la foulee d'origine en trois images
        w = smoothstep(min(1.0, (j - off) / 3.0)); target[j] = plant + (base[j] - plant) * w; target[j][1] = max(target[j][1], base[j][1] * w + plant[1] * (1 - w)) + 1.6 * (1 - w)   # la pointe, deja inclinee pour pousser, ne passe pas sous le sol
    # orientation du pied : ouvert vers l'exterieur autour du contact, pointe un peu relevee, a plat a l'appui
    open_ = -68 * bump(k, kc - 6, kc + 5); toe = 10 * bump(k, kc - 3, kc + 4)
    flat = rotref[rf][20]
    foot = []
    frames = list(range(start, min(off + 7, n)))
    for j in frames:
        r = yaw(open_[j])[0] * rotref[rf][j] * pitch(toe[j])[0]
        if land <= j <= off: r = flat
        elif j > off: r = rotref[rf][j]
        foot.append(r)
    over = ik_leg(c, "Right", frames, [target[j] for j in frames], end_world=foot)
    if over > .5: print("   IK hors de portee :", [(j, round(ik_leg(c, "Right", [j], [target[j]], end_world=[foot[frames.index(j)]]), 1)) for j in frames])
    # appui gauche : memes positions monde qu'avant la retouche du bassin
    ik_leg(c, "Left", list(range(n)), [ref[lf, j] for j in range(n)], end_world=[rotref[lf][j] for j in range(n)])
    c.save(os.path.join(D, "Pass Jog.fbx"))
    pos, _ = c.fk(); a = pos[rf]; v = np.linalg.norm(np.diff(a - pos[h], axis=0), axis=1) * FPS / 100
    tb = pos[c.idx["RightToeBase"]]
    print("Pass Jog : %d images, contact image %d (%.3f s), depassement IK %.1f cm, cheville au contact x %.1f y %.1f z %.1f (bassin), pointe-cheville x %.1f, vitesse du pied au contact %.1f m/s (bassin), max %.1f a l'image %d"
          % (n, kc, kc / FPS, over, a[kc, 0] - pos[h][kc, 0], a[kc, 1], a[kc, 2] - pos[h][kc, 2], tb[kc, 0] - a[kc, 0], v[kc], v.max(), int(v.argmax())))
    lo = min(pos[c.idx[b], :, 1].min() for b in ("LeftFoot", "RightFoot", "LeftToeBase", "RightToeBase")); print("   point le plus bas des pieds %.1f cm ; glissement de l'appui pose (images %d-%d) %.2f cm" % (lo, land, off, np.abs(np.diff(a[land:off + 1], axis=0)).max()))



# NON ADOPTEE (films proto-mv4-sans-main / proto-mv6-main : plus sobre que « Soccer Pass », mais buste raide, pas visiblement meilleure).
# Gardee pour reprise : python3 build_football.py <dossier> stand
# Passe courte de l'interieur du pied droit, a l'arret ou au pas. Ecrite depuis la pose d'attente : le geste tient dans le delai du
# moteur (contact 0,18 s apres le debut du geste), la ou la frappe « Soccer Pass » etait prise en plein armé et montait le pied a 75 cm.
STAND_CONTACT = 6   # image du contact (0,2 s)
def pass_stand():
    c = load("Soccer Idle"); n = 26
    T, R = c.T[:, [0] * n, :].copy(), c.R[:, [0] * n, :].copy()
    times = (np.arange(n) * TICK).astype(np.int64); c.resize(n, times, T, R); c.set_stop(int(times[-1]))
    k = np.arange(n, dtype=float); kc = STAND_CONTACT
    ref, rotref = c.fk(); h = c.idx["Hips"]; rf, lf = c.idx["RightFoot"], c.idx["LeftFoot"]
    a0 = ref[rf, 0].copy(); hip0 = ref[h, 0].copy()
    # appui : le bassin passe au-dessus du pied gauche et avance un peu, genou d'appui flechi ; retour a l'attente en fin de clip
    w = smoothstep(k / 3.0) * (1 - smoothstep((k - 13) / 11.0))
    T = c.T[h].copy(); side = np.sign(ref[lf, 0, 0] - hip0[0])
    T[:, 0] += side * 10.0 * w; T[:, 2] += 9.0 * w; T[:, 1] -= 6.0 * w; c.write_curves("Hips", "T", T)
    env = bump(k, kc - 6, kc + 9); lean = 9 * bump(k, -3, kc + 2) - 5 * bump(k, kc, kc + 12)   # buste vers l'avant a l'armé, redresse a l'accompagnement
    add_world_rot(c, "Hips", yaw(-side * 18 * env)); add_world_rot(c, "Spine", yaw(side * 13 * env) * pitch(lean)); add_world_rot(c, "Spine2", yaw(side * 6 * env))
    add_world_rot(c, "Neck", pitch(12 * bump(k, -4, kc + 6))); add_world_rot(c, "Head", pitch(8 * bump(k, -4, kc + 6)))
    swing = bump(k, kc - 5, kc + 10)
    add_world_rot(c, "LeftArm", pitch(-24 * swing) * roll(-side * 14 * swing)); add_world_rot(c, "RightArm", pitch(26 * swing) * roll(side * 14 * swing)); add_world_rot(c, "LeftForeArm", pitch(-14 * swing))
    # pied droit : armé court, contact au ras du sol devant le pied d'appui, accompagnement bas, repose a sa place
    inward = side * 9.0    # vers l'axe du corps
    keys = {0: a0, 3: a0 + np.array([inward * .3, 17.0, -34.0]), kc: a0 + np.array([inward, 3.0, 18.0]), kc + 3: a0 + np.array([inward * .9, 20.0, 50.0]),
            kc + 9: a0 + np.array([inward * .3, 6.0, 14.0]), kc + 14: a0}
    ks = sorted(keys); spline = CubicSpline(ks, np.stack([keys[j] for j in ks]), axis=0, bc_type="clamped")
    frames = list(range(0, kc + 15)); target = [spline(j) if j <= kc + 14 else a0 for j in frames]
    for j, q in zip(frames, target): q[1] = max(q[1], a0[1]) + 1.3 * float(bump(j, 0, kc + 14))   # la pointe tournee vers l'exterieur ne passe pas sous le sol
    open_ = -side * 65 * bump(k, kc - 6, kc + 9)
    foot = [yaw(open_[j])[0] * rotref[rf][0] for j in frames]
    over = ik_leg(c, "Right", frames, target, end_world=foot)
    over = max(over, ik_leg(c, "Left", list(range(n)), [ref[lf, 0]] * n, end_world=[rotref[lf][0]] * n))
    c.save(os.path.join(D, "Pass Stand.fbx"))
    pos, _ = c.fk(); a = pos[rf]; v = np.linalg.norm(np.diff(a, axis=0), axis=1) * FPS / 100
    lo = min(pos[c.idx[b], :, 1].min() for b in ("LeftFoot", "RightFoot", "LeftToeBase", "RightToeBase")); rest = min(ref[c.idx[b], 0, 1] for b in ("LeftToeBase", "RightToeBase"))
    print("Pass Stand : %d images, contact image %d (%.3f s), depassement IK %.1f cm, vitesse du pied au contact %.1f m/s, hauteur max de la cheville %.1f cm, pieds au plus bas %.1f cm (attente %.1f)"
          % (n, kc, kc / FPS, over, v[kc - 1], a[:, 1].max(), lo, rest))

if __name__ == "__main__":
    which = sys.argv[2:] or ["pass"]
    if "pass" in which: pass_jog()
    if "stand" in which: pass_stand()
