"""Planche d'apercu filaire d'un clip FBX (vue de cote et de dessus, une image sur `step`).
Usage : python3 preview.py <clip.fbx> <sortie.png> [step] [cote|face]"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import fbxanim

c = fbxanim.Clip(sys.argv[1]); step = int(sys.argv[3]) if len(sys.argv) > 3 else 4
view = sys.argv[4] if len(sys.argv) > 4 else "face"
pos, _ = c.fk()
frames = list(range(0, c.n, step)); cols = min(len(frames), 10); rows = (len(frames) + cols - 1) // cols
fig, ax = plt.subplots(rows * 2, cols, figsize=(cols * 1.6, rows * 4.2), squeeze=False)
for a in ax.ravel(): a.axis("off")
for n, k in enumerate(frames):
    r, q = divmod(n, cols)
    root = pos[c.idx["Hips"], k] * np.array([1, 0, 1])
    for row, (hx, vx, flip) in enumerate((((0, 1, 1) if view == "face" else (2, 1, 1)), (0, 2, -1))):
        a = ax[r * 2 + row, q]
        for i, p in enumerate(c.parent):
            if p < 0: continue
            col = "tab:red" if "Left" in c.bones[i] else "tab:blue" if "Right" in c.bones[i] else "k"
            a.plot([pos[p, k, hx] - root[hx], pos[i, k, hx] - root[hx]], [pos[p, k, vx] - root[vx], pos[i, k, vx] - root[vx]], color=col, lw=.8)
        a.set_xlim(-70, 70); a.set_ylim((-5, 190) if row == 0 else (-70, 70)); a.set_aspect("equal")
        if row == 0: a.set_title(str(k), fontsize=6)
plt.savefig(sys.argv[2], dpi=70, bbox_inches="tight")
