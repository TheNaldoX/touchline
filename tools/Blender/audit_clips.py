"""Audit des clips Mixamo (FBX, squelette seul) du jeu.

Usage : python3 tools/Blender/audit_clips.py <dossier_fbx> <sortie.md> [sortie.json]
Prerequis : module Python `bpy` (Blender 5.x). Un seul processus, ~1 s par clip.

Par clip : images et fps, vitesse du bassin, glissement des pieds d'appui
(moyenne et p95 par pied, pied le plus bas et vitesse verticale faible),
penetration des pieds sous le sol, ecart debut/fin des boucles, pics de
vitesse articulaire (jitter). Les metriques sont en metres et secondes.
"""
import bpy, sys, os, json, math
import numpy as np

LOOP_KEYS = ("idle", "walk", "jog", "run", "strafe", "backward", "sidestep", "dribble", "sprint")
ONESHOT_KEYS = ("stop", "turn", "strike", "kick", "pass", "shot", "chip", "header", "tackle", "trip", "catch",
                "save", "throw", "scoop", "place", "receive", "victory", "celebrat", "defeat", "pump")  # = MixamoImportSettings.cs
FINGERS = ("Thumb", "Index", "Middle", "Ring", "Pinky")
PLANT_Z = 0.02      # m au-dessus de la hauteur de repos : pied pose
PLANT_VZ = 0.30     # m/s : vitesse verticale max d'un pied pose
LOW_MARGIN = 0.03   # m : le pied doit etre le plus bas (a 3 cm pres)
PEN_TOL = 0.01      # m : penetration ignoree en dessous
SPIKE_DEG_S = 240.0 # deg/s : amplitude minimale d'un aller-retour brusque
SEAM_RATIO = 3.0    # saut raccord / saut median > 3 : raccord visible

# Clips lus par Runtime/PlayerMecanimMotion.cs (constantes de clips + MecanimAction), racine figee (applyRootMotion=false).
USED = {"Soccer Idle", "Goalkeeper Idle", "Jog Forward", "Dribble", "Standard Run", "Two Cycle Sprint", "Jog Backward", "Run Backward",
        "Jog Strafe Left", "Jog Strafe Right", "Sprint Turn", "Kick Soccerball", "Kick Soccerball (1)", "Soccer Pass", "Chip",
        "Strike Forward Jog", "Soccer Penalty Kick", "Goalkeeper Drop Kick", "Throw In", "Goalkeeper Overhand Throw", "Goalkeeper Pass",
        "Goalkeeper Diving Save", "Goalkeeper Catch", "Header", "Soccer Header", "Soccer Tackle", "Soccer Trip", "Fallen Idle",
        "Standing Up", "Receive Soccerball", "Header Soccerball (1)", "Kneeing Soccerball", "Kneeing Soccerball (1)"}
# Clips dont le corps touche le sol ou plonge : penetration/glissement attendus.
BY_DESIGN = ("tackle", "trip", "fallen", "standing up", "diving", "scissor", "spin", "body block", "scoop")

def verdicts(r):
    """Liste (probleme, classe) ; classe = 'defaut' ou 'voulu' ou 'info'."""
    out = []; n = r["clip"].lower(); design = any(k in n for k in BY_DESIGN)
    mx = max([v["p95"] for v in r["slide"].values()] + [0])
    if max(r["pen_cm"].values()) > 1.0:
        out.append(("penetration %.1f cm" % max(r["pen_cm"].values()), "voulu" if design else "defaut"))
    if mx > 1.0:
        out.append(("pied pose p95 %.1f m/s" % mx, "voulu" if design or not r["loop"] else "defaut"))
    if r["jitter_n"] >= 5:
        out.append(("%d pics articulaires" % r["jitter_n"], "info"))
    sm = r.get("seam")
    if sm and sm["ratio"] > SEAM_RATIO:
        out.append(("raccord de boucle x%.1f" % sm["ratio"], "defaut"))
    return out

def is_loop(name):
    n = name.lower()
    return any(k in n for k in LOOP_KEYS) and not any(k in n for k in ONESHOT_KEYS)

def load(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
    return arm

def sample(arm):
    sc = bpy.context.scene
    act = arm.animation_data.action
    f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
    names = [b.name for b in arm.pose.bones]
    P = np.zeros((f1 - f0 + 1, len(names), 3)); Q = np.zeros((f1 - f0 + 1, len(names), 4))
    mw = arm.matrix_world
    for i, fr in enumerate(range(f0, f1 + 1)):
        sc.frame_set(fr)
        for j, pb in enumerate(arm.pose.bones):
            P[i, j] = mw @ pb.head
            q = pb.rotation_quaternion if pb.rotation_mode == 'QUATERNION' else pb.rotation_euler.to_quaternion()
            Q[i, j] = (q.w, q.x, q.y, q.z)
    rest = {b.name: np.array(mw @ b.head_local) for b in arm.data.bones}
    return names, P, Q, rest, sc.render.fps, f1 - f0 + 1

def rotvec_deltas(Q):
    # vecteur de rotation entre images consecutives, (n-1, bones, 3), en degres
    a, b = Q[:-1], Q[1:]
    w = np.sum(a * b, axis=2)
    s = np.where(w < 0, -1.0, 1.0)[..., None]
    b = b * s
    # q_rel = conj(a) * b
    aw, ax, ay, az = a[..., 0], -a[..., 1], -a[..., 2], -a[..., 3]
    bw, bx, by, bz = b[..., 0], b[..., 1], b[..., 2], b[..., 3]
    rw = aw * bw - ax * bx - ay * by - az * bz
    rx = aw * bx + ax * bw + ay * bz - az * by
    ry = aw * by - ax * bz + ay * bw + az * bx
    rz = aw * bz + ax * by - ay * bx + az * bw
    v = np.stack([rx, ry, rz], -1)
    n = np.linalg.norm(v, axis=-1)
    ang = 2 * np.arctan2(n, np.clip(rw, -1, 1))
    axis = v / np.maximum(n, 1e-9)[..., None]
    return np.degrees(ang)[..., None] * axis

def analyse(path):
    arm = load(path)
    names, P, Q, rest, fps, nf = sample(arm)
    idx = {n.split(':')[-1]: i for i, n in enumerate(names)}
    clip = os.path.splitext(os.path.basename(path))[0]
    r = {"clip": clip, "frames": nf, "fps": fps, "duration_s": round(nf / fps, 3), "loop": is_loop(clip)}
    hips = P[:, idx["Hips"]]
    hv = np.hypot(*(np.diff(hips[:, :2], axis=0) * fps).T) if nf > 1 else np.zeros(1)
    r["hips_speed_mean"] = round(float(hv.mean()), 3)
    r["hips_net_xy_m"] = round(float(np.hypot(*(hips[-1, :2] - hips[0, :2]))), 3)
    r["hips_z_min"] = round(float(hips[:, 2].min()), 3)
    # pieds
    feet = {}
    for side in ("Left", "Right"):
        a, t = idx[side + "Foot"], idx[side + "ToeBase"]
        feet[side] = (a, t)
    pen = {}; slide = {}; resid = {}
    contact = {}
    for side, (a, t) in feet.items():
        other = feet["Right" if side == "Left" else "Left"]
        ra, rt = rest[names[a]][2], rest[names[t]][2]
        za, zt = P[:, a, 2] - ra, P[:, t, 2] - rt           # hauteur au-dessus du repos
        pen[side] = float(max(0.0, -min(za.min(), zt.min())))
        va = np.diff(P[:, a], axis=0) * fps; vt = np.diff(P[:, t], axis=0) * fps
        low = np.minimum(za, zt)[1:]
        olow = np.minimum(P[:, other[0], 2] - rest[names[other[0]]][2], P[:, other[1], 2] - rest[names[other[1]]][2])[1:]
        m = (low < PLANT_Z) & (low <= olow + LOW_MARGIN) & (np.abs(va[:, 2]) < PLANT_VZ) & (np.abs(vt[:, 2]) < PLANT_VZ)
        contact[side] = m
        if m.sum() >= 2:
            sp = np.hypot(va[m, 0], va[m, 1])
            slide[side] = (int(m.sum()), float(sp.mean()), float(np.percentile(sp, 95)))
            med = np.median(va[m, :2], axis=0)              # vitesse de tapis du pas (boucles en place)
            rs = np.hypot(va[m, 0] - med[0], va[m, 1] - med[1])
            resid[side] = (float(rs.mean()), float(np.percentile(rs, 95)), float(np.hypot(*med)))
    r["pen_cm"] = {k: round(v * 100, 1) for k, v in pen.items()}
    r["slide"] = {k: {"n": v[0], "mean": round(v[1], 3), "p95": round(v[2], 3)} for k, v in slide.items()}
    r["slide_resid"] = {k: {"mean": round(v[0], 3), "p95": round(v[1], 3), "belt": round(v[2], 3)} for k, v in resid.items()}
    # jitter : aller-retour brusque de rotation locale (hors doigts)
    D = rotvec_deltas(Q)
    ang = np.linalg.norm(D, axis=-1)
    thr = SPIKE_DEG_S / fps
    spikes = []
    for j, n in enumerate(names):
        if any(f in n for f in FINGERS): continue
        for i in range(len(D) - 1):
            a1, a2 = ang[i, j], ang[i + 1, j]
            if a1 > thr and a2 > thr and np.dot(D[i, j], D[i + 1, j]) < -0.5 * a1 * a2:
                spikes.append((n.split(':')[-1], i + 2, round(float(min(a1, a2) * fps), 0)))
    spikes.sort(key=lambda s: -s[2])
    r["jitter_n"] = len(spikes); r["jitter_top"] = spikes[:3]
    hp = np.diff(hips, n=2, axis=0) * fps * fps if nf > 2 else np.zeros((1, 3))
    r["hips_accel_max"] = round(float(np.linalg.norm(hp, axis=1).max()), 1)
    # raccord de boucle
    if r["loop"] and nf > 3:
        Dall = ang.copy()
        body = [j for j, n in enumerate(names) if not any(f in n for f in FINGERS)]
        step = np.sqrt((Dall[:, body] ** 2).sum(1))          # deg par image, norme sur les os
        med = float(np.median(step))
        # ecart entre derniere et premiere image (on compare a un pas normal)
        Qs = np.stack([Q[-1], Q[0]])
        seam = float(np.sqrt((rotvec_deltas(Qs)[0][body] ** 2).sum(-1).sum()))
        # position relative des pieds au bassin
        dfoot = 0.0
        for side, (a, t) in feet.items():
            dfoot = max(dfoot, float(np.linalg.norm((P[-1, a] - hips[-1]) - (P[0, a] - hips[0]))))
        r["seam"] = {"seam_deg": round(seam, 1), "median_step_deg": round(med, 1),
                     "ratio": round(seam / max(med, 1e-6), 2), "closed": bool(seam < 0.15 * med),
                     "foot_rel_cm": round(dfoot * 100, 1)}
    return r

def main():
    args = [a for a in sys.argv[sys.argv.index('--') + 1:]] if '--' in sys.argv else sys.argv[1:]
    src, out_md = args[0], args[1]
    out_js = args[2] if len(args) > 2 else None
    files = sorted(f for f in os.listdir(src) if f.lower().endswith('.fbx'))
    res = []
    for f in files:
        try: res.append(analyse(os.path.join(src, f)))
        except Exception as e: res.append({"clip": f, "error": str(e)})
        print(f, "ok", flush=True)
    for r in res:
        if "error" not in r: r["used"] = r["clip"] in USED; r["issues"] = verdicts(r)
    if out_js:
        json.dump(res, open(out_js, "w"), indent=1)
    L = ["| clip | used | fr | fps | hips m/s | slide L mean/p95 | slide R mean/p95 | pen cm L/R | jitter | seam (ratio) | issues |", "|" + "---|" * 11]
    for r in res:
        if "error" in r: L.append("| %s | ERROR %s |" % (r["clip"], r["error"])); continue
        sl = lambda s: ("%.2f/%.2f" % (r["slide"][s]["mean"], r["slide"][s]["p95"])) if s in r["slide"] else "-"
        sm = r.get("seam"); sm = ("%.1f deg (x%.1f)%s" % (sm["seam_deg"], sm["ratio"], " closed" if sm["closed"] else "")) if sm else "-"
        L.append("| %s | %s | %d | %g | %.2f | %s | %s | %.1f/%.1f | %d | %s | %s |" % (r["clip"], "yes" if r["used"] else "no", r["frames"], r["fps"], r["hips_speed_mean"], sl("Left"), sl("Right"), r["pen_cm"]["Left"], r["pen_cm"]["Right"], r["jitter_n"], sm, "; ".join("%s [%s]" % i for i in r["issues"]) or "-"))
    open(out_md, "w").write("\n".join(L) + "\n")

main()
