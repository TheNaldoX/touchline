#!/usr/bin/env python3
"""Photos de joueurs, de stades et de villes (Wikidata CC0 + Wikimedia Commons, licences libres uniquement).

Usage : fetch_photos.py <database.json> <data-open-data-dir> <sortie> [--max-minutes N]

Entrees  : database.json du jeu ; dossier de la branche data/open-data (open-players.json : clubs -> identifiant Wikidata ;
           stadiums/wikidata-stadiums.json : clubs Wikidata et leur stade).
Sorties  : <sortie>/photos-index.txt (index, voir docs/PHOTOS.md), <sortie>/players-N.bin, <sortie>/venues-N.bin (JPEG concatenes),
           <sortie>/report.md. Rien n'est invente : une image sans licence libre lisible est ignoree.
Identifiants Wikidata : joueurs par identifiant Transfermarkt (propriete trouvee par son libelle, jamais codee a la main),
           par identifiant « wp-Q... », ou par libelle + date de naissance exacts (unique) ; clubs par la table open-players,
           puis par nom (egalite exacte ou quasi-egalite confirmee par le nom du stade), puis par libelle anglais unique.
"""
import hashlib, html, io, json, os, re, sys, time, unicodedata, urllib.error, urllib.parse, urllib.request
import difflib

UA = "TouchlineOpenData/1.0 (https://github.com/TheNaldoX/touchline; personal offline football manager game; photos) python-urllib"
SPARQL = "https://query.wikidata.org/sparql"
COMMONS = "https://commons.wikimedia.org/w/api.php"
XSD_DATE = "<http://www.w3.org/2001/XMLSchema#date>"
PLAYER_SIDE = 160          # pixels, carre
VENUE_SIZE = (640, 360)    # pixels, 16:9
PLAYER_FETCH_WIDTH = 250   # largeurs standard de miniature Wikimedia
VENUE_FETCH_WIDTH = 960
PLAYER_QUALITY, VENUE_QUALITY = 70, 66
BLOB_LIMIT = 45 * 1024 * 1024  # chaque fichier du depot < 50 Mo
MIN_PLAYER_SIDE, MIN_VENUE_WIDTH = 96, 480
FREE = [r"^CC0", r"^Public domain", r"^PD\b", r"^PD-", r"^CC[ -]BY[ -]\d", r"^CC[ -]BY[ -]SA[ -]\d"]
CACHE = os.environ.get("OPEN_DATA_CACHE", "cache")
START = time.time()
DEADLINE = None


def log(*a):
    print(*a, flush=True)


# ---------------------------------------------------------------- fonctions pures (testees)
def license_ok(short_name, nonfree=False):
    """Licence libre : CC0, domaine public, CC BY, CC BY-SA. NC, ND et « non libre » exclues."""
    if nonfree or not short_name:
        return False
    lic = short_name.strip()
    if re.search(r"\b(NC|ND)\b", lic, re.I):
        return False
    return any(re.search(p, lic, re.I) for p in FREE)


def clean_author(raw):
    s = html.unescape(re.sub(r"<[^>]+>", "", raw or ""))
    s = re.sub(r"\s+", " ", s).strip()
    return (s[:80] or "Auteur inconnu").replace("\t", " ")


def file_title_from_url(url):
    """http://commons.wikimedia.org/wiki/Special:FilePath/Nom%20du%20fichier.jpg -> « Nom du fichier.jpg »."""
    name = urllib.parse.unquote(url.rsplit("/", 1)[-1]).replace("_", " ")
    return name.strip()


def square_box(w, h):
    """Carre le plus grand ; portrait : decalage vers le haut (le visage est en haut), paysage : centre."""
    if w >= h:
        return ((w - h) // 2, 0, (w - h) // 2 + h, h)
    top = int((h - w) * 0.15)
    return (0, top, w, top + w)


def cover_box(w, h, ratio):
    """Plus grande zone de rapport ratio (largeur/hauteur), centree."""
    if w / h > ratio:
        nw = int(h * ratio)
        return ((w - nw) // 2, 0, (w - nw) // 2 + nw, h)
    nh = int(w / ratio)
    return (0, (h - nh) // 2, w, (h - nh) // 2 + nh)


STOP = {"fc", "afc", "cf", "ac", "as", "sc", "ss", "us", "rc", "sv", "vfl", "fsv", "sk", "kv", "kaa", "krc", "fk", "bk", "club", "football", "futbol",
        "calcio", "de", "the", "of", "1", "ssc", "ud", "cd", "sd", "ca", "olympique", "real", "associazione", "sporting"}


def norm(s):
    s = (s or "").replace(".", "")
    s = unicodedata.normalize("NFKD", s).encode("ascii", "ignore").decode().lower()
    return " ".join(t for t in re.sub(r"[^a-z0-9 ]", " ", s).split() if t not in STOP)


def esc(s):
    return s.replace("\\", "\\\\").replace('"', '\\"')


# ---------------------------------------------------------------- reseau
def check_time():
    if DEADLINE and time.time() > DEADLINE:
        raise TimeoutError("budget de temps atteint")


def http(url, data=None, tries=6, accept=None):
    for i in range(tries):
        check_time()
        req = urllib.request.Request(url, data=data, headers={"User-Agent": UA, **({"Accept": accept} if accept else {})})
        try:
            with urllib.request.urlopen(req, timeout=120) as r:
                return r.read()
        except urllib.error.HTTPError as e:
            if e.code in (429, 500, 502, 503, 504):
                wait = int(e.headers.get("Retry-After", "0") or 0) or 15 * (i + 1)
                log("retry", e.code, wait)
                time.sleep(min(wait, 300))
                continue
            if e.code in (400, 404, 413, 414):
                return None
            raise
        except Exception as e:
            log("retry", repr(e))
            time.sleep(10 * (i + 1))
    return None


def cached(key, fn):
    os.makedirs(CACHE, exist_ok=True)
    f = os.path.join(CACHE, hashlib.sha1(key.encode()).hexdigest())
    if os.path.exists(f):
        return open(f, "rb").read()
    body = fn()
    if body:
        open(f, "wb").write(body)
    return body


def sparql(q):
    def go():
        time.sleep(1.5)
        return http(SPARQL, urllib.parse.urlencode({"query": q, "format": "json"}).encode(), accept="application/sparql-results+json")
    body = cached("sparql" + q, go)
    if body is None:
        log("sparql echec", q[:80].replace("\n", " "))
        return []
    return [{k: v["value"] for k, v in b.items()} for b in json.loads(body)["results"]["bindings"]]


def qid(u):
    return u.rsplit("/", 1)[-1]


def batches(seq, n):
    seq = list(seq)
    for i in range(0, len(seq), n):
        yield seq[i:i + n]


def property_by_label(label):
    rows = sparql('SELECT ?p WHERE { ?p a wikibase:Property; rdfs:label "%s"@en }' % esc(label))
    ids = sorted({qid(r["p"]) for r in rows})
    if len(ids) != 1:
        raise SystemExit("propriete %r : %d resultats %s" % (label, len(ids), ids))
    log("propriete", label, ids[0])
    return ids[0]


# ---------------------------------------------------------------- Wikidata : joueurs
def pick_img(images):
    return sorted(images)[0] if images else None


def players_by_tm(db_players, prop):
    tm = {}
    for p in db_players:
        t = p.get("tmId")
        if t:
            tm.setdefault(str(t), []).append(p["id"])
    res = {}
    for chunk in batches(sorted(tm), 200):
        vals = " ".join('"%s"' % esc(t) for t in chunk)
        rows = sparql("SELECT ?tm ?q ?img WHERE { VALUES ?tm { %s } ?q wdt:%s ?tm; wdt:P18 ?img }" % (vals, prop))
        acc = {}
        for r in rows:
            acc.setdefault((r["tm"], qid(r["q"])), []).append(file_title_from_url(r["img"]))
        per = {}
        for (t, q), imgs in acc.items():
            per.setdefault(t, []).append((q, pick_img(imgs)))
        for t, lst in per.items():
            if len(lst) != 1:
                continue  # identifiant Transfermarkt partage : ambigu
            for pid in tm[t]:
                res[pid] = lst[0]
        log("tm", len(res), "joueurs avec image")
    return res


def players_by_wp(db_players, skip):
    ids = {p["id"]: re.match(r"^(?:wp|wd)-(Q\d+)$", p["id"]) for p in db_players}
    ids = {k: m.group(1) for k, m in ids.items() if m and k not in skip}
    res = {}
    byq = {}
    for pid, q in ids.items():
        byq.setdefault(q, []).append(pid)
    for chunk in batches(sorted(byq), 150):
        vals = " ".join("wd:" + q for q in chunk)
        rows = sparql("SELECT ?q ?img WHERE { VALUES ?q { %s } ?q wdt:P18 ?img }" % vals)
        acc = {}
        for r in rows:
            acc.setdefault(qid(r["q"]), []).append(file_title_from_url(r["img"]))
        for q, imgs in acc.items():
            for pid in byq[q]:
                res[pid] = (q, pick_img(imgs))
    log("wp", len(res), "joueurs avec image")
    return res


def players_by_name(db_players, skip):
    rows_in = [(p["id"], p["name"], p["birthDate"][:10]) for p in db_players
               if p["id"] not in skip and p.get("birthDate") and re.fullmatch(r"\d{4}-\d{2}-\d{2}", p["birthDate"][:10]) and p.get("name")]
    res = {}
    for chunk in batches(rows_in, 40):
        vals = " ".join('("%s" "%s"@en "%s"^^%s)' % (esc(pid), esc(name), dob, XSD_DATE) for pid, name, dob in chunk)
        q = """SELECT ?pid ?q ?img WHERE { VALUES (?pid ?name ?dobv) { %s }
  ?q rdfs:label ?name; wdt:P569 ?dob; wdt:P106 wd:Q937857; wdt:P18 ?img. FILTER(%s(?dob)=?dobv) }""" % (vals, XSD_DATE)
        acc = {}
        for r in sparql(q):
            acc.setdefault(r["pid"], {}).setdefault(qid(r["q"]), []).append(file_title_from_url(r["img"]))
        for pid, per in acc.items():
            if len(per) == 1:  # homonyme exact : on n'attribue rien
                (qq, imgs), = per.items()
                res[pid] = (qq, pick_img(imgs))
    log("nom+naissance", len(res), "joueurs avec image")
    return res


# ---------------------------------------------------------------- Wikidata : clubs, stades, villes
def match_clubs(db_clubs, open_dir):
    """club du jeu -> identifiant Wikidata. Retourne ({club: qid}, {club: methode})."""
    out, how = {}, {}
    op = os.path.join(open_dir, "open-players.json")
    if os.path.exists(op):
        for cid, q in json.load(open(op, encoding="utf-8")).get("clubs", {}).items():
            out[cid] = q
            how[cid] = "open-players"
    sp = os.path.join(open_dir, "stadiums", "wikidata-stadiums.json")
    index = {}
    entries = []
    if os.path.exists(sp):
        for country, lst in json.load(open(sp, encoding="utf-8")).items():
            for e in lst:
                names = {norm(e["label"])} | {norm(a) for a in e.get("aliases", "").split("|") if a}
                entries.append((e["club"], e.get("venueLabel", ""), names))
                for n in names:
                    if n:
                        index.setdefault(n, []).append(len(entries) - 1)
    for c in db_clubs:
        if c["id"] in out:
            continue
        n = norm(c["name"])
        cand = {entries[i][0] for i in index.get(n, [])}
        if len(cand) == 1:
            out[c["id"]] = cand.pop(); how[c["id"]] = "stades-nom"; continue
        best = None
        for q, venue, names in entries:
            r = max((difflib.SequenceMatcher(None, n, x).ratio() for x in names if x), default=0)
            if r >= 0.85 and c.get("stadium") and difflib.SequenceMatcher(None, norm(c["stadium"]), norm(venue)).ratio() >= 0.8:
                if best is None or r > best[0]:
                    best = (r, q)
        if best:
            out[c["id"]] = best[1]; how[c["id"]] = "stades-flou+stade"
    # libelle anglais exact, unique
    todo = [c for c in db_clubs if c["id"] not in out]
    for chunk in batches(todo, 40):
        vals = " ".join('("%s" "%s"@en)' % (esc(c["id"]), esc(c["name"])) for c in chunk)
        rows = sparql("SELECT ?cid ?q WHERE { VALUES (?cid ?name) { %s } ?q rdfs:label ?name; wdt:P31 wd:Q476028 }" % vals)
        acc = {}
        for r in rows:
            acc.setdefault(r["cid"], set()).add(qid(r["q"]))
        for cid, qs in acc.items():
            if len(qs) == 1:
                out[cid] = next(iter(qs)); how[cid] = "libelle-en"
    log("clubs apparies", len(out), "sur", len(db_clubs))
    return out, how


def venue_and_city(club_q):
    """{club qid: {'venues': [...], ...}} et villes candidates."""
    qs = sorted(set(club_q.values()))
    venues = {}
    for chunk in batches(qs, 150):
        vals = " ".join("wd:" + q for q in chunk)
        for r in sparql("SELECT ?c ?v ?vl ?img WHERE { VALUES ?c { %s } ?c wdt:P115 ?v. OPTIONAL{?v rdfs:label ?vl FILTER(lang(?vl)=\"en\")} OPTIONAL{?v wdt:P18 ?img} }" % vals):
            d = venues.setdefault(qid(r["c"]), {}).setdefault(qid(r["v"]), {"label": r.get("vl", ""), "imgs": []})
            if r.get("img"):
                d["imgs"].append(file_title_from_url(r["img"]))
    log("clubs avec stade P115", len(venues))
    vq = sorted({v for d in venues.values() for v in d})
    cities = {}  # entite -> liste ordonnee de villes candidates
    def collect(entities, path, tag):
        for chunk in batches(entities, 150):
            vals = " ".join("wd:" + q for q in chunk)
            for r in sparql("SELECT ?x ?c WHERE { VALUES ?x { %s } ?x %s ?c }" % (vals, path)):
                lst = cities.setdefault(qid(r["x"]), [])
                if (tag, qid(r["c"])) not in lst:
                    lst.append((tag, qid(r["c"])))
    collect(vq, "wdt:P131", "v1")
    collect(qs, "wdt:P159", "hq")
    collect(vq, "wdt:P131/wdt:P131", "v2")
    cq = sorted({c for lst in cities.values() for _, c in lst})
    info = {}
    for chunk in batches(cq, 150):
        vals = " ".join("wd:" + q for q in chunk)
        for r in sparql("SELECT ?c ?cl ?ban ?img WHERE { VALUES ?c { %s } OPTIONAL{?c rdfs:label ?cl FILTER(lang(?cl)=\"en\")} OPTIONAL{?c wdt:P948 ?ban} OPTIONAL{?c wdt:P18 ?img} }" % vals):
            d = info.setdefault(qid(r["c"]), {"label": "", "ban": [], "img": []})
            d["label"] = d["label"] or r.get("cl", "")
            if r.get("ban"):
                d["ban"].append(file_title_from_url(r["ban"]))
            if r.get("img"):
                d["img"].append(file_title_from_url(r["img"]))
    return venues, cities, info


def choose_city(club_q, venue_q, cities, info):
    order = []
    for key in (venue_q, club_q):
        pass
    cand = [c for t, c in cities.get(venue_q, []) if t == "v1"] + [c for t, c in cities.get(club_q, []) if t == "hq"] + [c for t, c in cities.get(venue_q, []) if t == "v2"]
    for c in cand:
        d = info.get(c)
        if d and d["label"] and (d["ban"] or d["img"]):
            return c, d["label"], (sorted(d["ban"]) or sorted(d["img"]))[0]
    return None


# ---------------------------------------------------------------- Commons
def commons_meta(titles, width):
    meta = {}
    titles = sorted(set(titles))
    for chunk in batches(titles, 40):
        t = "|".join("File:" + n for n in chunk)
        body = cached("commons%d|%s" % (width, t), lambda: (time.sleep(0.4), http(COMMONS, urllib.parse.urlencode({
            "action": "query", "titles": t, "prop": "imageinfo", "iiprop": "extmetadata|mime|size|url", "iiurlwidth": width, "format": "json", "redirects": 1}).encode())))[1])
        if not body:
            continue
        js = json.loads(body).get("query", {})
        back = {}
        for k in js.get("normalized", []) + js.get("redirects", []):
            back[k["to"]] = k["from"]
        for pg in js.get("pages", {}).values():
            ii = pg.get("imageinfo")
            if not ii:
                continue
            ii = ii[0]
            x = ii.get("extmetadata", {})
            if ii.get("mime") not in ("image/jpeg", "image/png"):
                continue
            nonfree = str(x.get("NonFree", {}).get("value", "")).lower() in ("true", "1", "yes")
            lic = x.get("LicenseShortName", {}).get("value", "")
            if not license_ok(lic, nonfree):
                continue
            title = pg["title"]
            orig = back.get(title, title)
            orig = back.get(orig, orig)
            rec = {"title": title[5:], "license": lic.replace("\t", " ")[:40], "author": clean_author(x.get("Artist", {}).get("value", "")),
                   "thumb": ii.get("thumburl"), "w": ii.get("width", 0), "h": ii.get("height", 0)}
            meta[orig[5:]] = rec
            meta[title[5:]] = rec
    return meta


def make_jpeg(data, kind):
    from PIL import Image
    im = Image.open(io.BytesIO(data))
    im.load()
    if im.mode in ("RGBA", "LA", "P"):
        im = im.convert("RGBA")
        bg = Image.new("RGB", im.size, (255, 255, 255))
        bg.paste(im, mask=im.split()[-1])
        im = bg
    else:
        im = im.convert("RGB")
    w, h = im.size
    if kind == "p":
        box = square_box(w, h)
        side = box[2] - box[0]
        if side < MIN_PLAYER_SIDE:
            return None
        im = im.crop(box).resize((PLAYER_SIDE, PLAYER_SIDE), Image.LANCZOS)
        q = PLAYER_QUALITY
    else:
        if w < MIN_VENUE_WIDTH or w < h:
            return None  # un stade ou une ville en portrait ne fait pas un bandeau
        im = im.crop(cover_box(w, h, VENUE_SIZE[0] / VENUE_SIZE[1])).resize(VENUE_SIZE, Image.LANCZOS)
        q = VENUE_QUALITY
    out = io.BytesIO()
    im.save(out, "JPEG", quality=q, optimize=True)
    return out.getvalue()


def thumb_jpeg(rec, kind):
    url = rec.get("thumb")
    if not url:
        return None
    def go():
        time.sleep(0.25)
        data = http(url)
        if not data:
            return None
        try:
            return make_jpeg(data, kind)
        except Exception as e:
            log("image illisible", rec["title"], repr(e))
            return None
    return cached("jpg%s|%s" % (kind, url), go)


class Blobs:
    def __init__(self, out, prefix):
        self.out, self.prefix, self.n, self.size, self.fh, self.names, self.seen = out, prefix, 0, 0, None, [], {}
    def add(self, key, data):
        if key in self.seen:
            return self.seen[key]
        if self.fh is None or self.size + len(data) > BLOB_LIMIT:
            if self.fh:
                self.fh.close()
            self.n += 1
            name = "%s-%d.bin" % (self.prefix, self.n)
            self.names.append(name)
            self.fh = open(os.path.join(self.out, name), "wb")
            self.size = 0
        ref = (self.names[-1], self.size, len(data))
        self.fh.write(data)
        self.size += len(data)
        self.seen[key] = ref
        return ref
    def close(self):
        if self.fh:
            self.fh.close()


def main(dbpath, open_dir, out, max_minutes=None):
    global DEADLINE
    if max_minutes:
        DEADLINE = START + max_minutes * 60
    os.makedirs(out, exist_ok=True)
    db = json.load(open(dbpath, encoding="utf-8"))
    players, clubs = db["players"], db["clubs"]
    tier = {l["id"]: l.get("tier", 9) for l in db["leagues"]}
    prop = property_by_label("Transfermarkt player ID")
    # 1. joueurs
    pl = players_by_tm(players, prop)
    for k, v in players_by_wp(players, set(pl)).items():
        pl.setdefault(k, v)
    for k, v in players_by_name(players, set(pl)).items():
        pl.setdefault(k, v)
    # 2. clubs
    club_q, how = match_clubs(clubs, open_dir)
    venues, cities, cinfo = venue_and_city(club_q)
    club_photos = {}
    for c in clubs:
        q = club_q.get(c["id"])
        if not q:
            continue
        entry = {}
        vs = venues.get(q, {})
        vimg = None
        for vq in sorted(vs, key=lambda v: (not vs[v]["imgs"], v)):
            if vs[vq]["imgs"]:
                vimg = (vq, vs[vq]["label"], sorted(vs[vq]["imgs"])[0]); break
        if vimg:
            entry["s"] = vimg
        first_vq = next(iter(sorted(vs)), None) if vs else None
        city = choose_city(q, vimg[0] if vimg else first_vq, cities, cinfo) if (vimg or first_vq or cities.get(q)) else None
        if city:
            entry["c"] = city
        if entry:
            club_photos[c["id"]] = entry
    json.dump({"players": pl, "clubs": club_q, "how": how, "clubPhotos": club_photos}, open(os.path.join(out, "entities.json"), "w"), ensure_ascii=False)
    log("entites : joueurs", len(pl), "clubs avec photo", len(club_photos))
    # 3. Commons
    pmeta = commons_meta([t for _, t in pl.values()], PLAYER_FETCH_WIDTH)
    vtitles = [e["s"][2] for e in club_photos.values() if "s" in e] + [e["c"][2] for e in club_photos.values() if "c" in e]
    vmeta = commons_meta(vtitles, VENUE_FETCH_WIDTH)
    log("licences libres : joueurs", len({t for _, t in pl.values() if t in pmeta}), "sur", len({t for _, t in pl.values()}), "; lieux", len({t for t in vtitles if t in vmeta}), "sur", len(set(vtitles)))
    # 4. images et blobs, par priorite de championnat
    def club_rank(cid):
        c = next(x for x in clubs if x["id"] == cid)
        return (tier.get(c["league"], 9), not c.get("playable"), cid)
    pb, vb = Blobs(out, "players"), Blobs(out, "venues")
    lines, stats = [], {"p": 0, "s": 0, "c": 0, "pbytes": 0, "vbytes": 0}
    timed_out = False
    try:
        order = sorted(pl.items(), key=lambda kv: kv[0])
        # joueurs : clubs des grands championnats d'abord
        team = {p["id"]: p["team"] for p in players}
        cl = {c["id"]: c for c in clubs}
        order.sort(key=lambda kv: (tier.get(cl.get(team.get(kv[0]), {}).get("league"), 9), kv[0]))
        for pid, (q, title) in order:
            rec = pmeta.get(title)
            if not rec:
                continue
            data = thumb_jpeg(rec, "p")
            if not data:
                continue
            ref = pb.add("p" + q, data)
            lines.append("P\t%s\t%s\t%s\t%d\t%d\t%s\t%s\t%s" % ((pid, q) + ref + (rec["author"], rec["license"], rec["title"])))
            stats["p"] += 1
        for cid in sorted(club_photos, key=club_rank):
            e = club_photos[cid]
            for tag, key in (("s", "s"), ("c", "c")):
                if key not in e:
                    continue
                if tag == "s":
                    vq, label, title = e["s"]
                else:
                    vq, label, title = e["c"]
                rec = vmeta.get(title)
                if not rec:
                    continue
                data = thumb_jpeg(rec, "v")
                if not data:
                    continue
                ref = vb.add(tag + vq, data)
                lines.append("%s\t%s\t%s\t%s\t%d\t%d\t%s\t%s\t%s\t%s" % ((tag.upper(), cid, vq) + ref + (rec["author"], rec["license"], rec["title"], label.replace("\t", " "))))
                stats[tag] += 1
    except TimeoutError:
        timed_out = True
        log("budget de temps atteint : sortie partielle")
    pb.close(); vb.close()
    stats["pbytes"] = sum(os.path.getsize(os.path.join(out, n)) for n in pb.names)
    stats["vbytes"] = sum(os.path.getsize(os.path.join(out, n)) for n in vb.names)
    with open(os.path.join(out, "photos-index.txt"), "w", encoding="utf-8", newline="\n") as f:
        f.write("#touchline-photos\t1\n")
        for n in pb.names + vb.names:
            f.write("B\t%s\t%d\n" % (n, os.path.getsize(os.path.join(out, n))))
        for l in lines:
            f.write(l + "\n")
    with open(os.path.join(out, "report.md"), "w", encoding="utf-8") as f:
        f.write("# Photos : rapport\n\n- joueurs avec photo : %d sur %d (%.1f Mo)\n- stades : %d, villes : %d (%.1f Mo)\n- clubs apparies a Wikidata : %d sur %d\n- sortie partielle (temps) : %s\n"
                % (stats["p"], len(players), stats["pbytes"] / 1e6, stats["s"], stats["c"], stats["vbytes"] / 1e6, len(club_q), len(clubs), timed_out))
    log(open(os.path.join(out, "report.md")).read())


if __name__ == "__main__":
    a = [x for x in sys.argv[1:] if not x.startswith("--")]
    mm = None
    if "--max-minutes" in sys.argv:
        mm = float(sys.argv[sys.argv.index("--max-minutes") + 1])
        a = [x for x in a if x != str(sys.argv[sys.argv.index("--max-minutes") + 1])]
    main(a[0], a[1], a[2], mm)
