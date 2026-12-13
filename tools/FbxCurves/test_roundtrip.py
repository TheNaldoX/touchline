"""Lecture puis ecriture sans modification : doit redonner chaque fichier a l'identique.
Usage : python3 test_roundtrip.py <dossier de FBX>"""
import sys, os, glob, tempfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbxbin
files = sorted(glob.glob(os.path.join(sys.argv[1], "*.fbx")))
bad = 0
tmp = tempfile.mktemp(suffix=".fbx")
for p in files:
    f = fbxbin.read(p); fbxbin.write(f, tmp)
    ok = open(p, "rb").read() == open(tmp, "rb").read()
    if not ok: bad += 1; print("DIFFERENT", p)
os.remove(tmp)
print("%d fichiers, %d differents" % (len(files), bad))
sys.exit(1 if bad else 0)
