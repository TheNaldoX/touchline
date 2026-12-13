"""Lecteur/ecrivain FBX binaire 7.x (pur Python, sans dependance).

Les tableaux non modifies gardent leurs octets d'origine (compresses ou non) :
lire puis ecrire redonne un fichier identique octet pour octet.
Un tableau modifie (Array.set) est recompresse en zlib.
"""
import struct, zlib

MAGIC = b"Kaydara FBX Binary  \x00\x1a\x00"
ARRAY_FMT = {"f": ("f", 4), "d": ("d", 8), "l": ("q", 8), "i": ("i", 4), "b": ("b", 1)}


class Array:
    """Propriete tableau : type, valeurs decodees a la demande, octets d'origine conserves."""

    def __init__(self, t, count, enc, raw):
        self.t, self.count, self.enc, self.raw = t, count, enc, raw  # raw : octets tels que stockes
        self._vals = None

    @property
    def values(self):
        if self._vals is None:
            data = zlib.decompress(self.raw) if self.enc == 1 else self.raw
            c, _ = ARRAY_FMT[self.t]
            self._vals = list(struct.unpack("<%d%s" % (self.count, c), data))
        return self._vals

    def set(self, vals):
        c, _ = ARRAY_FMT[self.t]
        vals = list(vals)
        data = struct.pack("<%d%s" % (len(vals), c), *vals)
        self.count, self.enc, self.raw, self._vals = len(vals), 1, zlib.compress(data, 6), vals


class Node:
    def __init__(self, name):
        self.name, self.props, self.children, self.term = name, [], [], False

    def find(self, name):
        return [c for c in self.children if c.name == name]

    def first(self, name):
        for c in self.children:
            if c.name == name:
                return c
        return None


class Fbx:
    def __init__(self):
        self.version, self.nodes, self.footer = 7700, [], b""


def _read_prop(b, p):
    t = chr(b[p]); p += 1
    if t == "Y": return ("Y", struct.unpack_from("<h", b, p)[0]), p + 2
    if t == "C": return ("C", b[p]), p + 1
    if t == "I": return ("I", struct.unpack_from("<i", b, p)[0]), p + 4
    if t == "F": return ("F", struct.unpack_from("<f", b, p)[0]), p + 4
    if t == "D": return ("D", struct.unpack_from("<d", b, p)[0]), p + 8
    if t == "L": return ("L", struct.unpack_from("<q", b, p)[0]), p + 8
    if t in ARRAY_FMT:
        n, enc, clen = struct.unpack_from("<III", b, p); p += 12
        return (t, Array(t, n, enc, bytes(b[p:p + clen]))), p + clen
    if t in "SR":
        n = struct.unpack_from("<I", b, p)[0]; p += 4
        return (t, bytes(b[p:p + n])), p + n
    raise ValueError("type de propriete inconnu %r" % t)


def _read_node(b, p, wide):
    if wide: end, nprop, plen, nl = struct.unpack_from("<QQQB", b, p); p += 25
    else: end, nprop, plen, nl = struct.unpack_from("<IIIB", b, p); p += 13
    if end == 0: return None, p
    node = Node(bytes(b[p:p + nl]).decode("latin1")); p += nl
    for _ in range(nprop):
        pr, p = _read_prop(b, p); node.props.append(pr)
    while p < end:
        c, p = _read_node(b, p, wide)
        if c is None:
            node.term = True  # enregistrement nul de fin present
            break
        node.children.append(c)
    return node, end


def read(path):
    b = open(path, "rb").read()
    assert b.startswith(MAGIC), "pas un FBX binaire"
    f = Fbx(); f.version = struct.unpack_from("<I", b, 23)[0]
    wide = f.version >= 7500
    p = 27
    while True:
        n, p = _read_node(b, p, wide)
        if n is None: break
        f.nodes.append(n)
    f.footer = bytes(b[p:])  # pied de fichier (identifiant, remplissage, version, magie), copie telle quelle
    return f


def _write_prop(out, pr):
    t, v = pr
    out += t.encode()
    if t == "Y": out += struct.pack("<h", v)
    elif t == "C": out += bytes([v])
    elif t == "I": out += struct.pack("<i", v)
    elif t == "F": out += struct.pack("<f", v)
    elif t == "D": out += struct.pack("<d", v)
    elif t == "L": out += struct.pack("<q", v)
    elif t in ARRAY_FMT: out += struct.pack("<III", v.count, v.enc, len(v.raw)) + v.raw
    else: out += struct.pack("<I", len(v)) + v


def _write_node(out, n, wide):
    start = len(out)
    hdr = 25 if wide else 13
    out += b"\0" * hdr
    out += n.name.encode("latin1")
    pstart = len(out)
    for pr in n.props: _write_prop(out, pr)
    plen = len(out) - pstart
    for c in n.children: _write_node(out, c, wide)
    if n.term:
        out += b"\0" * hdr  # enregistrement nul de fin
    end = len(out)
    fmt = "<QQQB" if wide else "<IIIB"
    struct.pack_into(fmt, out, start, end, len(n.props), plen, len(n.name))


def write(f, path):
    wide = f.version >= 7500
    out = bytearray(MAGIC + struct.pack("<I", f.version))
    for n in f.nodes: _write_node(out, n, wide)
    out += b"\0" * (25 if wide else 13)
    out += f.footer
    open(path, "wb").write(bytes(out))
