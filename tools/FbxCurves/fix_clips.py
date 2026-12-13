"""Corrige en place Dribble, Jog Strafe Right et Two Cycle Sprint (courbes FBX uniquement).
Usage : python3 fix_clips.py <dossier Mixamo>   (relancer sur les originaux : git checkout du dossier avant)
1. Pied d'appui : l'approche du pied vers sa position d'appui est amortie (cheville), jambe recalculee par IK
   (orientation du pied et bassin inchanges).
2. Boucle : la derniere image devient la premiere, les images precedentes y convergent."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbxanim, edits

D = sys.argv[1]
JOBS = {
    # clip : (pied, [(image de depart de l'amortissement, image d'appui stable)], images de raccord)
    "Dribble": ("Right", [(18, 23, 4.0), (40, 47, 4.0)], 6),
    "Two Cycle Sprint": ("Left", [(2, 6, 2.0), (18, 23, 2.0)], 6),
    "Jog Strafe Right": (None, [], 6),
}
for name, (side, plants, seam) in JOBS.items():
    p = os.path.join(D, name + ".fbx")
    c = fbxanim.Clip(p)
    if abs(c.R[:, :, :][:, 0] - c.R[:, :, :][:, -1]).max() < 1e-3: print(name, "deja corrige, ignore"); continue
    worst = 0.0
    for kw, kp, lift in plants: worst = max(worst, edits.plant_blend(c, side, kw, kp, lift))
    edits.close_seam(c, seam)
    c.save(p)
    print(name, "jambe limitee de %.2f cm au pire" % worst)
