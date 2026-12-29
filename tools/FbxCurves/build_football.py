"""Gestes de football ecrits a la main sur les clips Mixamo (courbes FBX, IK a deux os), sans capture.
Usage : python3 build_football.py <dossier Mixamo> [pass]   (lit les originaux, ecrit les nouveaux fichiers, deterministe)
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


if __name__ == "__main__":
    which = sys.argv[2:] or ["pass"]
    if "pass" in which: pass_jog()
