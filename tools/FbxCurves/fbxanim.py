"""Animation d'un FBX Mixamo (cm, Y haut) : lecture des courbes, cinematique directe, ecriture des valeurs."""
import copy, numpy as np
from scipy.spatial.transform import Rotation as Rot
import fbxbin

TICKS = 46186158000  # ticks FBX par seconde


def _cstr(b): return b.split(b"\x00")[0].decode()


class Clip:
    def __init__(self, path):
        self.path = path
        self.fbx = fbxbin.read(path)
        top = {n.name: n for n in self.fbx.nodes}
        self.objects, self.conns = top["Objects"], top["Connections"]
        byid = {n.props[0][1]: n for n in self.objects.children}
        self.byid = byid
        models = [n for n in self.objects.children if n.name == "Model"]
        self.bones = [_cstr(m.props[1][1]).replace("mixamorig:", "") for m in models]
        mid = {m.props[0][1]: i for i, m in enumerate(models)}
        self.parent = [-1] * len(models)
        self.pre = np.zeros((len(models), 3)); self.tdef = np.zeros((len(models), 3)); self.rdef = np.zeros((len(models), 3))
        for i, m in enumerate(models):
            for p in m.first("Properties70").children:
                k = p.props[0][1]; v = [x[1] for x in p.props[4:7]]
                if k == b"PreRotation": self.pre[i] = v
                elif k == b"Lcl Translation": self.tdef[i] = v
                elif k == b"Lcl Rotation": self.rdef[i] = v
        self.curve = {}  # (bone idx, 'T'|'R', axis) -> noeud AnimationCurve
        cnode = {}
        for c in self.conns.children:
            t, a, b = c.props[0][1], c.props[1][1], c.props[2][1]
            if a in mid and b in mid: self.parent[mid[a]] = mid[b]
            if t == b"OP" and byid.get(a) is not None and byid[a].name == "AnimationCurveNode" and b in mid:
                cnode[a] = (mid[b], "T" if c.props[3][1] == b"Lcl Translation" else "R")
        for c in self.conns.children:
            if c.props[0][1] == b"OP" and c.props[2][1] in cnode and byid.get(c.props[1][1]) is not None and byid[c.props[1][1]].name == "AnimationCurve":
                bi, kind = cnode[c.props[2][1]]
                self.curve[(bi, kind, "XYZ".index(_cstr(c.props[3][1])[-1]))] = byid[c.props[1][1]]
        k = max(self.curve.values(), key=lambda c: c.first("KeyTime").props[0][1].count)
        self.times = np.array(k.first("KeyTime").props[0][1].values, dtype=np.int64)
        self.n = len(self.times)
        self.fps = TICKS / float(np.median(np.diff(self.times)))
        for c in self.curve.values(): assert c.first("KeyTime").props[0][1].count in (1, self.n)  # 1 cle = constante
        self.T = np.tile(self.tdef[:, None, :], (1, self.n, 1))  # (os, image, 3)
        self.R = np.tile(self.rdef[:, None, :], (1, self.n, 1))
        for (bi, kind, ax), c in self.curve.items():
            (self.T if kind == "T" else self.R)[bi, :, ax] = c.first("KeyValueFloat").props[0][1].values  # 1 valeur : diffusee
        self.idx = {b: i for i, b in enumerate(self.bones)}
        # les os doivent etre ordonnes parent avant enfant pour la cinematique
        order = []
        seen = set()
        def visit(i):
            if i in seen: return
            if self.parent[i] >= 0: visit(self.parent[i])
            seen.add(i); order.append(i)
        for i in range(len(self.bones)): visit(i)
        self.order = order

    # rotation locale complete = Rpre * R (R = Rz Ry Rx)
    def local_rot(self, i, eul=None):
        e = self.R[i] if eul is None else eul
        return Rot.from_euler("xyz", self.pre[i], degrees=True) * Rot.from_euler("xyz", e, degrees=True)

    def fk(self, T=None, R=None):
        """Retourne positions monde (os, image, 3) et rotations monde (liste de Rotation par os)."""
        T = self.T if T is None else T; R = self.R if R is None else R
        pos = np.zeros_like(T); rot = [None] * len(self.bones)
        for i in self.order:
            lr = Rot.from_euler("xyz", self.pre[i], degrees=True) * Rot.from_euler("xyz", R[i], degrees=True)
            p = self.parent[i]
            if p < 0: pos[i] = T[i]; rot[i] = lr
            else: pos[i] = pos[p] + rot[p].apply(T[i]); rot[i] = rot[p] * lr
        return pos, rot

    def write_curves(self, bone, kind, arr):
        """arr (image, 3) : remplace les valeurs des courbes (meme nombre de cles)."""
        for ax in range(3):
            c = self.curve[(self.idx[bone], kind, ax)]
            if c.first("KeyTime").props[0][1].count != self.n:  # courbe constante : etendue a toutes les cles
                c.first("KeyTime").props[0][1].set([int(t) for t in self.times]); c.first("KeyAttrRefCount").props[0][1].set([self.n])
            c.first("KeyValueFloat").props[0][1].set([float(v) for v in arr[:, ax]])
        (self.T if kind == "T" else self.R)[self.idx[bone]] = arr

    def set_times(self, times):
        """Remplace KeyTime de toutes les courbes (meme nombre de cles)."""
        for c in self.curve.values():
            if c.first("KeyTime").props[0][1].count == self.n: c.first("KeyTime").props[0][1].set([int(t) for t in times])
        self.times = np.array(times, dtype=np.int64)

    def resize(self, new_n, times, T, R):
        """Change le nombre de cles de toutes les courbes (T, R : (os, image, 3))."""
        for (bi, kind, ax), c in self.curve.items():
            c.first("KeyTime").props[0][1].set([int(t) for t in times])
            c.first("KeyValueFloat").props[0][1].set([float(v) for v in (T if kind == "T" else R)[bi, :, ax]])
            c.first("KeyAttrRefCount").props[0][1].set([new_n])
        self.times = np.array(times, dtype=np.int64); self.n = new_n; self.T, self.R = T.copy(), R.copy()

    def set_stop(self, last_time):
        """Met a jour la duree (LocalStop/ReferenceTime/LocalTime) a last_time (ticks)."""
        top = {n.name: n for n in self.fbx.nodes}
        for st in self.objects.children:
            if st.name == "AnimationStack":
                for p in st.first("Properties70").children:
                    if p.props[0][1] in (b"LocalStop", b"ReferenceStop"): p.props[4] = ("L", int(last_time))
        for take in top["Takes"].children:
            if take.name == "Take":
                for ch in take.children:
                    if ch.name in ("LocalTime", "ReferenceTime"): ch.props[1] = ("L", int(last_time))

    def save(self, path): fbxbin.write(self.fbx, path)
