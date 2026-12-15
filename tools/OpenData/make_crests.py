#!/usr/bin/env python3
"""Blasons originaux generes pour les clubs sans logo (aucun logo reel : marques deposees).
Forme, motif et couleurs sont derives de l'identifiant et de la couleur du club (deterministe) ; initiales = code court du club.
Convention des logos existants (Resources/Logos/club-<id>.png) : PNG RGBA 384 x 384, fond transparent, marge de ~6 %.
Usage : make_crests.py <Assets/Touchline> [--force]   (ecrit Resources/Logos/club-<id>.png et son .meta pour les clubs de database.json sans fichier)"""
import sys, os, json, hashlib, math, colorsys, re, unicodedata
from PIL import Image, ImageDraw, ImageFont, ImageChops

SIZE, SS = 384, 4                      # taille finale, sur-echantillonnage
N = SIZE * SS
FONT_PATHS = ["/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", "DejaVuSans-Bold.ttf", "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf"]
SHAPES = ["heater", "round", "hexagon", "square", "banner"]
PATTERNS = ["plain", "vstripes", "hbands", "sash", "split", "chevron", "quarters"]

def h(key, salt):  # entier stable (hachage SHA-1, jamais hash())
    return int(hashlib.sha1(f"{key}|{salt}".encode()).hexdigest()[:8], 16)

def hex_rgb(s):
    s = (s or "#444444").lstrip("#")
    if len(s) == 3: s = "".join(c * 2 for c in s)
    try: return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
    except ValueError: return (68, 68, 68)

def lum(c): return (0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]) / 255

def palette(primary, key):
    r, g, b = [x / 255 for x in primary]
    hh, ss, vv = colorsys.rgb_to_hsv(r, g, b)
    if ss < .12: primary = tuple(int(x) for x in primary)           # blanc/gris/noir : on garde, le secondaire sera sombre ou clair
    sec = (250, 250, 250) if lum(primary) < .62 else (24, 32, 60)
    hh2 = (hh + (.08 + .1 * (h(key, 5) % 3))) % 1
    acc = tuple(int(x * 255) for x in colorsys.hsv_to_rgb(hh2, min(1, .55 + ss * .3), .35 if lum(primary) > .5 else .85))
    return primary, sec, acc

def poly_scale(pts, k):
    cx = sum(p[0] for p in pts) / len(pts); cy = sum(p[1] for p in pts) / len(pts)
    return [(cx + (x - cx) * k, cy + (y - cy) * k) for x, y in pts]

def shape_points(kind):
    m = N * .06; l, r, t, b = m, N - m, m, N - m; cx = N / 2
    if kind == "round":
        return [(cx + (cx - m) * math.cos(a), N / 2 + (cx - m) * math.sin(a)) for a in [i * math.pi / 90 for i in range(180)]]
    if kind == "hexagon":
        w = (r - l) / 2
        return [(cx, t), (r, t + (b - t) * .22), (r, t + (b - t) * .68), (cx, b), (l, t + (b - t) * .68), (l, t + (b - t) * .22)]
    if kind == "square":
        pts = []; rad = (r - l) * .16
        for (ox, oy, a0) in [(r - rad, t + rad, -90), (r - rad, b - rad, 0), (l + rad, b - rad, 90), (l + rad, t + rad, 180)]:
            pts += [(ox + rad * math.cos(math.radians(a0 + i * 9)), oy + rad * math.sin(math.radians(a0 + i * 9))) for i in range(11)]
        return pts
    if kind == "banner":
        return [(l, t), (r, t), (r, b - (b - t) * .12), (cx, b - (b - t) * .28), (l, b - (b - t) * .12)]
    # heater : haut plat, flancs droits jusqu'a mi-hauteur puis courbe vers la pointe
    mid = t + (b - t) * .5; right = []
    for i in range(0, 31):
        u = i / 30; right.append((cx + (r - cx) * (1 - u ** 2.2) ** .9, mid + (b - mid) * u))
    left = [(2 * cx - x, y) for x, y in reversed(right)]
    return [(l, t), (r, t)] + right + left

def mask_of(pts):
    m = Image.new("L", (N, N), 0); ImageDraw.Draw(m).polygon(pts, fill=255); return m

def fill_pattern(kind, p, s, a, key):
    img = Image.new("RGBA", (N, N), p + (255,)); d = ImageDraw.Draw(img)
    if kind == "vstripes":
        n = 5; w = N / n
        for i in range(1, n, 2): d.rectangle([i * w, 0, (i + 1) * w, N], fill=s + (255,))
    elif kind == "hbands":
        d.rectangle([0, N * .36, N, N * .50], fill=s + (255,)); d.rectangle([0, N * .50, N, N * .56], fill=a + (255,))
    elif kind == "sash":
        d.polygon([(0, N * .18), (0, N * .46), (N, N * .86), (N, N * .58)], fill=s + (255,)); d.polygon([(0, N * .46), (0, N * .50), (N, N * .90), (N, N * .86)], fill=a + (255,))
    elif kind == "split":
        d.rectangle([N / 2, 0, N, N], fill=s + (255,)); d.rectangle([N / 2 - N * .012, 0, N / 2 + N * .012, N], fill=a + (255,))
    elif kind == "chevron":
        d.polygon([(0, N * .30), (N / 2, N * .62), (N, N * .30), (N, N * .46), (N / 2, N * .78), (0, N * .46)], fill=s + (255,))
    elif kind == "quarters":
        d.rectangle([0, 0, N / 2, N / 2], fill=s + (255,)); d.rectangle([N / 2, N / 2, N, N], fill=s + (255,))
    return img

def initials(club):
    t = club.get("short") or ""
    if not t:
        w = [x for x in re.sub(r"[^A-Za-z0-9 ]", " ", unicodedata.normalize("NFKD", club["name"]).encode("ascii", "ignore").decode()).split() if len(x) > 1 and not x.isdigit()]
        t = (w[0][:3] if len(w) == 1 else "".join(x[0] for x in w[:3])) if w else "CLB"
    return t.upper()[:4]

def font_for(text, width):
    path = next((p for p in FONT_PATHS if os.path.exists(p)), None)
    size = int(N * (.34 if len(text) <= 2 else .27 if len(text) == 3 else .22))
    while size > 20:
        f = ImageFont.truetype(path, size) if path else ImageFont.load_default()
        if f.getlength(text) <= width: return f
        size -= 8
    return f

def crest(club):
    key = club["id"]; primary, sec, acc = palette(hex_rgb(club.get("color")), key)
    kind = SHAPES[h(key, 1) % len(SHAPES)]; pat = PATTERNS[h(key, 2) % len(PATTERNS)]
    if lum(primary) > .85 and pat == "plain": pat = "hbands"
    pts = shape_points(kind); outer = mask_of(pts); inner = mask_of(poly_scale(pts, .90)); core = mask_of(poly_scale(pts, .84))
    dark = (18, 22, 34)
    out = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    out.paste(Image.new("RGBA", (N, N), dark + (255,)), (0, 0), outer)                 # contour sombre
    out.paste(Image.new("RGBA", (N, N), sec + (255,)), (0, 0), inner)                  # liseré clair
    field = fill_pattern(pat, primary, sec if lum(sec) != lum(primary) else acc, acc, key)
    out.paste(field, (0, 0), core)
    # initiales : plaque semi-opaque sombre derriere pour garantir la lisibilite sur tous les motifs
    text = initials(club); d = ImageDraw.Draw(out)
    f = font_for(text, N * .62); tw = f.getlength(text); asc, desc = f.getmetrics(); th = asc + desc
    cx, cy = N / 2, N * (.46 if kind in ("heater", "banner", "hexagon") else .5)
    plate = Image.new("RGBA", (N, N), (0, 0, 0, 0)); pd = ImageDraw.Draw(plate)
    pd.rounded_rectangle([cx - tw / 2 - N * .045, cy - th / 2 - N * .0, cx + tw / 2 + N * .045, cy + th / 2 + N * .01], radius=int(N * .05), fill=dark + (170,))
    plate = ImageChops.multiply(plate, Image.merge("RGBA", (core, core, core, core)))   # reste dans la forme
    out.alpha_composite(plate)
    d.text((cx - tw / 2, cy - th / 2 + N * .005), text, font=f, fill=(255, 255, 255, 255), stroke_width=int(N * .006), stroke_fill=dark + (255,))
    return out.resize((SIZE, SIZE), Image.LANCZOS)

def meta(template, club_id):
    guid = hashlib.md5(("touchline-crest|" + club_id).encode()).hexdigest()
    return re.sub(r"guid: [0-9a-f]{32}", "guid: " + guid, template, count=1)

def main(assets, force=False):
    logos = os.path.join(assets, "Resources", "Logos"); db = json.load(open(os.path.join(assets, "Resources", "Data", "database.json"), encoding="utf-8"))
    # Gabarit d'import : un .meta de blason genere deja present (les logos reels ont ete retires du depot).
    template = open(os.path.join(logos, sorted(f for f in os.listdir(logos) if f.startswith("club-") and f.endswith(".png.meta"))[0]), encoding="utf-8").read()
    made = []
    for c in db["clubs"]:
        f = os.path.join(logos, f"club-{c['id']}.png")
        if os.path.exists(f) and not force: continue
        crest(c).save(f, optimize=True); open(f + ".meta", "w", encoding="utf-8", newline="\n").write(meta(template, c["id"])); made.append(c["id"])
    print("blasons generes :", len(made), "; taille :", sum(os.path.getsize(os.path.join(logos, f"club-{i}.png")) for i in made) // 1024, "Ko")

if __name__ == "__main__":
    main(sys.argv[1], "--force" in sys.argv)
