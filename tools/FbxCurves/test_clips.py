"""Controles des clips edites et nouveaux (sans Blender) : boucles fermees, pas de penetration, pieds d'appui fixes.
Usage : python3 test_clips.py <dossier Mixamo>   (code de sortie 1 si un controle echoue)"""
import sys, os
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbxanim

D = sys.argv[1]
LOOPS = ["Dribble", "Jog Strafe Right", "Two Cycle Sprint", "Jog Forward Slow", "Jog Forward Fast", "Standard Run Slow", "Standard Run Fast",
         "Soccer Idle Look Around", "Soccer Idle Weight Shift", "Dejected Idle", "Celebration Arms Out Run"]
STANDING = ["Turn 180", "Turn 90", "Celebration Fist Pump", "Celebration Knee Slide", "Soccer Idle Look Around", "Soccer Idle Weight Shift", "Dejected Idle"]
bad = []
for name in LOOPS:
    c = fbxanim.Clip(os.path.join(D, name + ".fbx"))
    d = np.abs((c.R[:, 0] - c.R[:, -1] + 180) % 360 - 180).max()
    if d > .05: bad.append("%s : boucle ouverte (%.2f deg)" % (name, d))
T0 = None
for name in STANDING:
    c = fbxanim.Clip(os.path.join(D, name + ".fbx"))
    rest, _ = c.fk(np.tile(c.tdef[:, None, :], (1, c.n, 1)), np.tile(c.rdef[:, None, :], (1, c.n, 1)))
    pos, _ = c.fk()
    for b in ("LeftFoot", "RightFoot", "LeftToeBase", "RightToeBase"):
        i = c.idx[b]; pen = (rest[i, 0, 1] - pos[i, :, 1]).max()
        if pen > .3: bad.append("%s : %s sous le sol de %.1f cm" % (name, b, pen))
# pieds d'appui des virages : une cheville posee (hauteur de repos + 3 mm) ne bouge pas de plus de 1 cm par image
for name in ("Turn 180", "Turn 90"):
    c = fbxanim.Clip(os.path.join(D, name + ".fbx")); pos, _ = c.fk()
    for s in ("Left", "Right"):
        a = pos[c.idx[s + "Foot"]]; low = (a[1:, 1] < a[:, 1].min() + 0.3) & (a[:-1, 1] < a[:, 1].min() + 0.3)
        v = np.linalg.norm(np.diff(a, axis=0)[:, [0, 2]], axis=1)
        if v[low].size and v[low].max() > 1.0: bad.append("%s : pied %s glisse de %.1f cm/image" % (name, s, v[low].max()))
print("\n".join(bad) if bad else "controles OK (%d boucles, %d clips debout)" % (len(LOOPS), len(STANDING)))
sys.exit(1 if bad else 0)
