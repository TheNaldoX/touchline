#!/usr/bin/env python3
"""Effectifs actuels des clubs depuis Wikipedia (CC BY-SA 4.0), via l'API MediaWiki.

Usage : fetch_wikipedia_squads.py <sortie.json> [ligue ...]
Pour chaque championnat : article de saison (liste des clubs), puis article de chaque club :
section « Current squad » (modeles {{Football squad player}} de l'article ou des modeles transclus).
Une requete a la fois, pause entre requetes, agent explicite (politique d'usage de l'API Wikimedia).
"""
import json, os, re, signal, sys, time, datetime, urllib.parse, urllib.request

UA = "TouchlineSquadFetcher/1.0 (https://github.com/TheNaldoX/touchline; projet personnel non commercial, lecture seule)"
PAUSE = 0.4
SEASON = "2026–27"
LEAGUES = {  # id du jeu -> titre de l'article de saison (Wikipedia anglais)
    "fra.1": "Ligue 1", "eng.1": "Premier League", "esp.1": "La Liga", "ger.1": "Bundesliga", "ita.1": "Serie A",
    "fra.2": "Ligue 2", "eng.2": "EFL Championship", "esp.2": "Segunda División", "ger.2": "2. Bundesliga", "ita.2": "Serie B",
    # feat/bdd-extension : titres sans millesime = saison SEASON ; titre commencant par un millesime = article utilise tel quel (saisons calendaires d'Amerique du Sud)
    "fra.3": "2025\u201326 Championnat National", "sui.2": "Swiss Challenge League", "uae.1": "UAE Pro League", "tha.1": "Thai League 1", "qat.1": "Qatar Stars League",
    "gre.1": "Super League Greece", "cze.1": "Czech First League", "cro.1": "Croatian Football League", "srb.1": "Serbian SuperLiga", "ukr.1": "Ukrainian Premier League",
    "isr.1": "Israeli Premier League", "cyp.1": "Cypriot First Division", "hun.1": "Nemzeti Bajnoks\u00e1g I", "mar.1": "Botola Pro", "alg.1": "Algerian Ligue Professionnelle 1",
    "tun.1": "Tunisian Ligue Professionnelle 1", "egy.1": "Egyptian Premier League", "par.1": "2025 Paraguayan Primera Divisi\u00f3n season", "bol.1": "2025 Bolivian Primera Divisi\u00f3n season",
    "ven.1": "2025 Venezuelan Primera Divisi\u00f3n season", "ita.3": "Serie C", "esp.3": "Primera Federaci\u00f3n",
    "por.1": "Primeira Liga", "ned.1": "Eredivisie", "bel.1": "Belgian Pro League", "tur.1": "Süper Lig", "sco.1": "Scottish Premiership",
}
CLUB_HINTS = {  # ville (premier lien du tableau de saison) -> article du club
    "Frosinone": "Frosinone Calcio", "Monza": "AC Monza", "Venice": "Venezia FC", "Arezzo": "SS Arezzo", "Ascoli Piceno": "Ascoli Calcio 1898 FC",
    "Avellino": "US Avellino 1912", "Catanzaro": "US Catanzaro 1929", "Cesena": "Cesena FC", "Cremona": "US Cremonese", "Padua": "Calcio Padova",
    "Palermo": "Palermo FC", "Bolzano": "FC S\u00fcdtirol", "Spiesen-Elversberg": "SV Elversberg", "Wolfsburg": "VfL Wolfsburg", "Osnabr\u00fcck": "VfL Osnabr\u00fcck",
    "Gelsenkirchen": "FC Schalke 04", "Arouca, Portugal": "F.C. Arouca", "Funchal": "C.S. Mar\u00edtimo", "The Hague": "ADO Den Haag",
}
ES_FALLBACK = {"par", "bol", "ven"}   # dette-3 : pays dont l'article anglais du club n'a parfois pas de liste de joueurs
DIRECT = {  # dette-3 : clubs sans article de saison dans LEAGUES (vivier non jouable "europe") ; une liste de titres candidats par club, essayes dans l'ordre
    "europe": [["HJK Helsinki"], ["Qaraba\u011f FK"], ["PFC Ludogorets Razgrad"]],
}
API = "https://en.wikipedia.org/w/api.php"
WD = "https://www.wikidata.org/w/api.php"
CACHE_PATH = os.environ.get("SQUAD_CACHE", "cache/squads-cache.json")   # reprise : un club deja lu aujourd'hui n'est pas relu
BUDGET = float(os.environ.get("BUDGET_MIN", "32")) * 60   # le lot s'arrete proprement (resultat partiel + cache) avant la limite du job
START = time.time()
cache = {}

class Hang(BaseException): pass
def _timeout(*a): raise Hang()
signal.signal(signal.SIGALRM, _timeout)
last = [0.0]
RESOLVED = {}

def api(lang): return "https://%s.wikipedia.org/w/api.php" % lang

def call(url, **params):
    params.update(format="json", formatversion="2", maxlag="5")
    wait = PAUSE - (time.time() - last[0])
    if wait > 0: time.sleep(wait)
    req = urllib.request.Request(url + "?" + urllib.parse.urlencode(params), headers={"User-Agent": UA, "Accept-Encoding": "identity"})
    for attempt in range(5):
        try:
            with urllib.request.urlopen(req, timeout=60) as r:
                last[0] = time.time()
                d = json.load(r)
            if "error" in d and d["error"].get("code") == "maxlag":
                time.sleep(5); continue
            return d
        except Exception as e:
            ra = getattr(getattr(e, "headers", None), "get", lambda *_: None)("Retry-After")
            sys.stderr.write("retry %s: %s\n" % (attempt, e))
            time.sleep(min(90, int(ra)) if ra and str(ra).isdigit() else 3 * (attempt + 1) * (4 if "429" in str(e) else 1))
    return {"_failed": True}

def wikitext(title):
    d = call(API, action="query", prop="revisions", rvprop="content|ids|timestamp", rvslots="main", titles=title, redirects="1")
    pages = d.get("query", {}).get("pages", [])
    if not pages or "revisions" not in pages[0]: return None, None, None
    rev = pages[0]["revisions"][0]
    RESOLVED[title] = pages[0]["title"]
    return rev["slots"]["main"]["content"], rev.get("revid"), rev.get("timestamp")

def templates(title):
    out, cont = [], {}
    while True:
        d = call(API, action="query", prop="templates", tllimit="max", titles=title, redirects="1", **cont)
        for p in d.get("query", {}).get("pages", []): out += [t["title"] for t in p.get("templates", [])]
        if "continue" in d: cont = d["continue"]
        else: return out

def split_top(s):
    """Decoupe une invocation de modele sur les | de premier niveau."""
    parts, depth, cur, i = [], 0, [], 0
    while i < len(s):
        two = s[i:i + 2]
        if two in ("{{", "[["): depth += 1; cur.append(two); i += 2; continue
        if two in ("}}", "]]"): depth -= 1; cur.append(two); i += 2; continue
        if s[i] == "|" and depth == 0: parts.append("".join(cur)); cur = []
        else: cur.append(s[i])
        i += 1
    parts.append("".join(cur)); return parts

def templates_in(text):
    """Genere (nom, [params]) pour chaque {{...}} de premier niveau."""
    i = 0
    while True:
        i = text.find("{{", i)
        if i < 0: return
        depth, j = 0, i
        while j < len(text):
            if text[j:j + 2] == "{{": depth += 1; j += 2
            elif text[j:j + 2] == "}}":
                depth -= 1; j += 2
                if depth == 0: break
            else: j += 1
        parts = split_top(text[i + 2:j - 2])
        yield parts[0].strip(), parts[1:], i
        i = j

def params_of(parts):
    named, pos = {}, []
    for p in parts:
        m = re.match(r"\s*([A-Za-z0-9_ ]+?)\s*=(.*)$", p, re.S)
        if m: named[m.group(1).lower()] = m.group(2).strip()
        else: pos.append(p.strip())
    return named, pos

PLAYER = re.compile(r"^(football squad player|fs player|football squad2 player|fs2 player|football squad3 player|fs3 player)$", re.I)
WRAPPER = re.compile(r"^(fs2?|fs3|football squad2?|football squad3)$", re.I)
SECTION = re.compile(r"^(football squad (start|mid|end|2 start|2 mid|2 end)|football squad(2|3)? (start|mid|end)|fs (start|mid|end)|fs2 (start|mid|end))$", re.I)

def link_title(s):
    m = re.search(r"\[\[([^\]|#]+)(?:#[^\]|]*)?(?:\|([^\]]*))?\]\]", s)
    if m: return m.group(1).strip(), (m.group(2) or m.group(1)).strip()
    t = re.sub(r"<[^>]+>|''+|\{\{[^}]*\}\}", "", s).strip()
    return None, t

def clean(s):
    s = re.sub(r"<ref[^>]*?/>|<ref[^>]*>.*?</ref>|<!--.*?-->", "", s, flags=re.S)
    s = re.sub(r"\{\{[^{}]*\}\}", lambda m: " " + (re.sub(r".*?\|", "", m.group(0)[2:-2]) if "|" in m.group(0) else "") + " ", s)
    s = re.sub(r"\[\[(?:[^\]|]*\|)?([^\]]*)\]\]", r"\1", s)
    return re.sub(r"\s+", " ", s).strip()

def headings(text):
    return [(m.start(), clean(m.group(2))) for m in re.finditer(r"^(={2,6})[ \t]*([^=\n][^\n]*?)[ \t]*\1[ \t]*$", text, re.M)]

def parse_squad(text, seen=None):
    players, section = [], ""
    hs = headings(text)
    for name, parts, pos in templates_in(text):
        low = name.lower()
        if seen is not None and not PLAYER.match(low) and re.search(r"squad|^fs|^fb|football|player", low):
            seen.append(name + "|" + "|".join(p.strip()[:60] for p in parts[:4]))
        if SECTION.match(low) or low.startswith("football squad") and "player" not in low:
            named, _ = params_of(parts)
            section = clean(named.get("title", "")) if named.get("title") else ""
            continue
        if WRAPPER.match(low):   # {{Fs2 | ... | list = {{Fs2 start}} {{Fs2 player}} ... }} : les joueurs sont dans le parametre list
            named, _ = params_of(parts)
            if named.get("list"): players += parse_squad(named["list"], seen)
            continue
        if PLAYER.match(low):
            named, _ = params_of(parts)
            title, display = link_title(named.get("name", ""))
            if not display: continue
            head = ""
            for hp, ht in hs:
                if hp < pos: head = ht
                else: break
            players.append({"name": display, "wikiTitle": title, "number": re.sub(r"\D", "", named.get("no", "")) or None,
                            "pos": clean(named.get("pos", "")), "nat": clean(named.get("nat", "")), "section": section or head or "squad",
                            "other": clean(named.get("other", "")), "otherRaw": named.get("other", "").strip()[:200], "captain": "captain" in named.get("other", "").lower()})
    return players

def club_squad(title):
    key = title + "|" + datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%d")
    if key in cache: return cache[key]
    signal.alarm(150)   # un article qui bloque (analyse ou reseau) ne doit pas bloquer le lot
    try: r = club_squad_uncached(title)
    except Hang:
        sys.stderr.write("delai depasse : %s\n" % title); r = None
    finally: signal.alarm(0)
    if r and r["players"]: cache[key] = r
    return r

def club_squad_uncached(title):
    text, revid, ts = wikitext(title)
    if text is None: return None
    texts = [text]
    if "football squad player" not in text.lower() and "fs player" not in text.lower():
        for t in templates(title):
            if re.search(r"squad|effectif", t, re.I) and not re.search(r"^Template:(Football squad|Fs )", t, re.I):
                tt, _, _ = wikitext(t)
                if tt: texts.append(tt); sys.stderr.write("  modele transclus %s : %d car., debut : %s\n" % (t, len(tt), re.sub(r"\s+", " ", tt[:260])))
    for tx in texts:
        seen = []
        pl = parse_squad(tx, seen)
        if pl: return {"title": title, "revid": revid, "timestamp": ts, "players": pl, "templates": seen[:40]}
    sys.stderr.write("  aucun joueur lu dans %s (revid %s) ; modeles vus : %s\n" % (title, revid, seen[:8] if texts else []))
    return {"title": title, "revid": revid, "timestamp": ts, "players": []}

def season_clubs(league_title):
    page = league_title if league_title[:2].isdigit() else SEASON + " " + league_title
    text, revid, ts = wikitext(page)
    if text is None: return page, [], {}
    # Source principale : tableau de classement ({{#invoke:Sports table}}), parametres name_XXX = [[Article|Nom]] : les clubs de la saison, dans l'ordre, par groupe.
    heads = [(x.start(), x.group(1)) for x in re.finditer(r"^=+\s*(?:Group|Girone|Grupo|Groupe)\s+([A-C]|I{1,3}|[1-3])\b", text, re.M | re.I)]
    out, groups, seen = [], {}, set()
    for x in re.finditer(r"^\s*\|?\s*name_\w+\s*=\s*[^\n\[]*\[\[([^\]|#\n]+)", text, re.M):
        t = x.group(1).strip()
        if not t or t.startswith(("File:", "Category:", "Image:")) or t in seen: continue
        seen.add(t); out.append([t])
        grp = ""
        for hp, hg in heads:
            if hp < x.start(): grp = hg.upper()
        groups[t] = grp
    if out: return page, out, groups
    # Repli : lignes du tableau des equipes (formats anciens)
    m = re.search(r"^={2,3}\s*(Teams|Clubs|Participating (?:teams|clubs)|Stadiums and locations|Stadia and locations|Locations|(?:Clubs|Teams) and (?:locations|stadiums|stadia))\s*={2,3}\s*$", text, re.M | re.I)
    body = text[m.end():] if m else text
    if m:
        e = re.search(r"^==[^=]", body, re.M)
        if e: body = body[:e.start()]
    pe = re.search(r"^=+\s*(Personnel|Managerial|Coaching|Kits?|Sponsor)", body, re.M | re.I)
    if pe: body = body[:pe.start()]
    for row in re.split(r"^\|-", body, flags=re.M)[1:120]:
        cands = []
        for cell in re.split(r"\n[|!]", row)[:4]:
            t, _ = link_title(cell)
            if t and not t.startswith(("File:", "Category:", "Image:")) and "stadium" not in t.lower() and t not in seen: cands.append(t)
        if cands:
            seen.update(cands); out.append(cands[:3]); groups[cands[0]] = ""
    return page, out, groups

from html.parser import HTMLParser
FR_EXTRA = {"mar", "alg", "tun", "sui"}   # pays hors NATIVE ou l'article francais est utile
NATIVE = {"fra": "fr", "ger": "de", "esp": "es", "ita": "it", "por": "pt", "ned": "nl", "tur": "tr", "bel": "nl", "sco": None, "eng": None}
SECTION_WORDS = re.compile(r"effectif|plantel|kader|plantilla|rosa\b|squadra|selectie|kadro|current squad|actual|aktuell|equipa|elenco|spelers|oyuncu", re.I)
LOAN_WORDS = re.compile(r"pr[eê]t|leih|cedid|prestit|empr[eé]stimo|emprestad|verhuur|kiral|loan", re.I)
FILE_PREFIX = ("file:", "fichier:", "datei:", "archivo:", "immagine:", "bestand:", "dosya:", "ficheiro:", "image:", "categor", "catégorie", "kategorie", "categoría", "categoria", "kategori")

class Rows(HTMLParser):
    """Extrait les lignes de tableaux (cellules, liens hors drapeaux, intertitre courant)."""
    def __init__(self):
        super().__init__(); self.rows = []; self.row = None; self.cell = None; self.head = ""; self.in_head = None; self.flag = 0; self.skip = []
    def handle_starttag(self, tag, attrs):
        a = dict(attrs); cls = a.get("class", "")
        if tag in ("h2", "h3", "h4"): self.in_head = ""
        if tag == "tr": self.row = {"cells": [], "links": [], "head": self.head}
        if tag in ("td", "th") and self.row is not None: self.cell = ""
        if "flagicon" in cls: self.flag += 1
        if tag == "a" and self.row is not None and not self.flag:
            t = a.get("title", ""); h = a.get("href", "")
            if t and h.startswith("/wiki/") and not t.lower().startswith(FILE_PREFIX) and "redlink" not in h:
                self.row["links"].append((t, len(self.row["cells"])))
    def handle_endtag(self, tag):
        if tag in ("h2", "h3", "h4") and self.in_head is not None: self.head = self.in_head.strip(); self.in_head = None
        if tag in ("td", "th") and self.row is not None and self.cell is not None: self.row["cells"].append(re.sub(r"\s+", " ", self.cell).strip()); self.cell = None
        if tag == "tr" and self.row is not None:
            if self.row["cells"]: self.rows.append(self.row)
            self.row = None
        if tag == "span" and self.flag: self.flag -= 1
    def handle_data(self, data):
        if self.in_head is not None: self.in_head += data
        if self.cell is not None: self.cell += data

NOT_PLAYER = re.compile(r"[ée]quipe|national|selecci|nazionale|sele[cç]|elftal|mannschaft|tak[ıi]m|olympi|moins de|football club|\bF\.?C\.?\b|\bC\.?F\.?\b|football$|voetbal|futbol|calcio|fu[sß]ball", re.I)

def in_cell(link, cells):
    """Le lien est celui du joueur : son titre (sans parenthese) est le texte de sa cellule (et non un club d'origine ou une selection)."""
    i = link[1]; c = (cells[i] if i < len(cells) else "").lower().strip(); b = link[0].split(" (")[0].lower().strip()
    return len(c) >= 3 and (b in c or c in b)

def pos_code(t):
    t = re.sub(r"[^A-Za-z]", "", t).upper()
    if t[:2] in ("GK", "GB", "TW", "PO", "TO", "KE") or t.startswith(("POR", "KEEP", "GOAL")): return "GK"
    if t[:1] == "D" or t.startswith(("VERD", "ZAG", "BAK")): return "DF"
    if t[:1] == "M" or t.startswith(("CEN", "ORT", "CC")): return "MF"
    if t[:2] in ("FW", "AT", "ST", "AV", "DE", "BU", "SA", "FO") or t[:1] in ("F", "A"): return "FW"
    return ""

def native_squad(en_title, lang):
    d = call(api("en"), action="query", prop="langlinks", lllang=lang, titles=en_title, redirects="1")
    pages = d.get("query", {}).get("pages", [])
    ll = pages[0].get("langlinks") if pages else None
    if not ll: return None
    t = ll[0]["title"]
    d = call(api(lang), action="parse", page=t, prop="sections|revid", redirects="1")
    secs = d.get("parse", {}).get("sections", [])
    idx = [s["index"] for s in secs if SECTION_WORDS.search(s.get("line", "")) and s.get("toclevel", 9) <= 2]
    if not idx: return None
    out = None
    for i in idx[:2]:
        h = call(api(lang), action="parse", page=t, prop="text", section=i, redirects="1")
        html = ((h.get("parse") or {}).get("text")) or ""
        rp = Rows(); rp.feed(html)
        players = []
        for r in rp.rows:
            cells = r["cells"]
            num = next((re.sub(r"\D", "", c) for c in cells[:2] if re.fullmatch(r"\d{1,2}", c.strip())), None)
            link = next((l for l in r["links"] if not re.search(r"\d{4}", l[0]) and len(l[0]) > 3 and not NOT_PLAYER.search(l[0]) and in_cell(l, cells)), None)
            if not link or (num is None and not any(pos_code(c) for c in cells[:4])): continue
            pos = next((pos_code(c) for c in cells[:5] if pos_code(c) and len(re.sub(r"[^A-Za-z]", "", c)) <= 4), "")
            raw = " ".join(cells)
            players.append({"name": link[0].split(" (")[0], "wikiTitle": link[0], "number": num, "pos": pos, "nat": "", "section": r["head"] or "squad",
                            "other": "", "otherRaw": ("on loan " + raw[:120]) if LOAN_WORDS.search(raw) else "", "captain": False})
        if len(players) >= 15: out = players; break
        out = out or players
    if not out: return None
    rv = call(api(lang), action="query", prop="revisions", rvprop="ids|timestamp", titles=t, redirects="1")
    rev = ((rv.get("query", {}).get("pages") or [{}])[0].get("revisions") or [{}])[0]
    return {"title": t, "lang": lang, "revid": rev.get("revid"), "timestamp": rev.get("timestamp"), "players": out}

SEASON_PAGES = {"Olympique de Marseille": [("en", "2026\u201327 Olympique de Marseille season"), ("fr", "Saison 2026-2027 de l'Olympique de Marseille")]}
TRANSFER_HEADS = re.compile(r"transfer|arriv|mercato|incoming|signing|d[eé]part|in\b|out\b", re.I)

def season_links(club_title):
    """Liens des sections de transferts de l'article de saison du club (verification des arrivees, jamais ajoutes automatiquement)."""
    out = []
    for lang, page in SEASON_PAGES.get(club_title, []):
        d = call(api(lang), action="query", prop="revisions", rvprop="content|timestamp", rvslots="main", titles=page, redirects="1")
        pg = d.get("query", {}).get("pages", [])
        if not pg or "revisions" not in pg[0]: out.append({"lang": lang, "page": page, "missing": True}); continue
        text = pg[0]["revisions"][0]["slots"]["main"]["content"]; hs = headings(text) + [(len(text), "")]
        for (a, h), (b, _) in zip(hs, hs[1:]):
            if TRANSFER_HEADS.search(h):
                links = sorted({m.group(1).strip() for m in re.finditer(r"\[\[([^\]|#]+)", text[a:b]) if not m.group(1).lower().startswith(FILE_PREFIX)})
                out.append({"lang": lang, "page": page, "section": h, "timestamp": pg[0]["revisions"][0].get("timestamp"), "links": links[:120]})
    return out

SINCE = os.environ.get("ARRIVALS_SINCE", "2026-05-01")   # arrivees Wikidata depuis cette date ("" = desactive)
SPARQL = "https://query.wikidata.org/sparql"
def recent_arrivals(club_qid, since):
    """Joueurs dont la fonction de membre de l'equipe (P54) a commence depuis `since` et n'a pas de fin."""
    q = """SELECT ?p ?pl ?birth ?start WHERE { ?p p:P54 ?s. ?s ps:P54 wd:%s; pq:P580 ?start. FILTER NOT EXISTS { ?s pq:P582 ?e }
      FILTER(?start >= "%sT00:00:00Z"^^xsd:dateTime) ?p wdt:P31 wd:Q5; wdt:P569 ?birth. OPTIONAL { ?p rdfs:label ?pl FILTER(lang(?pl)="en") } }""" % (club_qid, since)
    wait = 1.2 - (time.time() - last[0])
    if wait > 0: time.sleep(wait)
    req = urllib.request.Request(SPARQL + "?" + urllib.parse.urlencode({"query": q, "format": "json"}), headers={"User-Agent": UA, "Accept": "application/sparql-results+json"})
    d = None
    for attempt in range(4):
        try:
            with urllib.request.urlopen(req, timeout=60) as r: d = json.load(r)
            break
        except Exception as e:
            sys.stderr.write("sparql %s (essai %d): %s\n" % (club_qid, attempt, e)); time.sleep(8 * (attempt + 1))
    if d is None: return []
    last[0] = time.time(); out = []
    for b in d.get("results", {}).get("bindings", []):
        out.append({"name": b.get("pl", {}).get("value", ""), "wikiTitle": None, "qid": b["p"]["value"].rsplit("/", 1)[1], "birthDate": b["birth"]["value"][:10],
                    "number": None, "pos": "", "nat": "", "section": "Wikidata (depuis %s)" % since, "other": "", "otherRaw": "", "captain": False})
    return [p for p in out if p["name"] and not re.fullmatch(r"Q\d+", p["name"])]

def club_qid(title):
    d = call(api("en"), action="query", prop="pageprops", ppprop="wikibase_item", titles=title, redirects="1")
    pg = d.get("query", {}).get("pages", [])
    return (pg[0].get("pageprops", {}) if pg else {}).get("wikibase_item")

def claim_value(e, prop):
    for c in sorted((e.get("claims") or {}).get(prop, []), key=lambda c: {"preferred": 0, "normal": 1}.get(c.get("rank"), 2)):
        if c.get("rank") == "deprecated": continue
        v = ((c.get("mainsnak") or {}).get("datavalue") or {}).get("value")
        if v: return v
    return None

def enrich(clubs):
    """Identifiant Wikidata, naissance, nationalite, poste, taille et pied de chaque joueur lie (par langue de l'article)."""
    qid = {}
    for lang in sorted({c.get("lang", "en") for c in clubs}):
        titles = sorted({p["wikiTitle"] for c in clubs if c.get("lang", "en") == lang for p in c["players"] if p.get("wikiTitle")})
        for i in range(0, len(titles), 50):
            d = call(api(lang), action="query", prop="pageprops", ppprop="wikibase_item", titles="|".join(titles[i:i + 50]), redirects="1")
            q = d.get("query", {}); mp = {}
            for n in q.get("normalized", []) + q.get("redirects", []): mp[n["from"]] = n["to"]
            got = {p["title"]: p.get("pageprops", {}).get("wikibase_item") for p in q.get("pages", [])}
            for t in titles[i:i + 50]:
                t2 = t
                for _ in range(2): t2 = mp.get(t2, t2)
                if got.get(t2): qid[(lang, t)] = got[t2]
    for c in clubs:
        for p in c["players"]:
            q = qid.get((c.get("lang", "en"), p.get("wikiTitle")))
            if q and not p.get("qid"): p["qid"] = q
    ids = sorted({p["qid"] for c in clubs for p in c["players"] if p.get("qid")})
    info, refs = {}, set()
    for i in range(0, len(ids), 50):
        d = call(WD, action="wbgetentities", ids="|".join(ids[i:i + 50]), props="claims")
        for k, e in (d.get("entities") or {}).items():
            v = claim_value(e, "P569"); r = {}
            if v: r["birthDate"] = v["time"][1:11]
            for prop, key in (("P27", "natQ"), ("P413", "posQ"), ("P423", "footQ")):
                v = claim_value(e, prop)
                if v and "id" in v: r[key] = v["id"]; refs.add(v["id"])
            v = claim_value(e, "P2048")
            if v and "amount" in v:
                a = float(v["amount"]); r["heightCm"] = int(round(a * 100 if a < 3 else a))
            info[k] = r
    labels, refl = {}, sorted(refs)
    for i in range(0, len(refl), 50):
        d = call(WD, action="wbgetentities", ids="|".join(refl[i:i + 50]), props="labels", languages="en")
        for k, e in (d.get("entities") or {}).items(): labels[k] = ((e.get("labels") or {}).get("en") or {}).get("value", "")
    for c in clubs:
        for p in c["players"]:
            r = info.get(p.get("qid"))
            if not r: continue
            if r.get("birthDate"): p["birthDate"] = r["birthDate"]
            if r.get("natQ"): p["natName"] = labels.get(r["natQ"], "")
            if r.get("posQ"): p["posName"] = labels.get(r["posQ"], "")
            if r.get("footQ"): p["footName"] = labels.get(r["footQ"], "")
            if r.get("heightCm") and 140 <= r["heightCm"] <= 215: p["heightCm"] = r["heightCm"]

def main():
    out = sys.argv[1]
    want = sys.argv[2:] or list(LEAGUES)
    result = {"source": "Wikipedia (anglais), sections « Current squad », licence CC BY-SA 4.0", "license": "CC BY-SA 4.0",
              "fetchedAt": datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%d"), "leagues": {}, "clubs": [], "problems": []}
    global cache
    try: cache = json.load(open(CACHE_PATH, encoding="utf-8"))
    except Exception: cache = {}
    result["incomplete"] = []
    for lg in want:
        page, titles, groups = ("clubs directs", DIRECT[lg], {}) if lg in DIRECT else season_clubs(LEAGUES[lg])
        result["leagues"][lg] = {"seasonPage": page, "clubPages": [c[0] for c in titles]}
        sys.stderr.write("%s : %s -> %d clubs\n" % (lg, page, len(titles)))
        if not titles: result["problems"].append("%s : aucun club lu dans %s" % (lg, page))
        for cands in titles:
            if time.time() - START > BUDGET:
                result["incomplete"].append("%s : budget de temps atteint avant %s" % (lg, cands[0])); continue
            sq = None
            for t in cands:
                sq = club_squad(t)
                if sq and sq["players"]: break
            if not sq or not sq["players"]:
                for t in [CLUB_HINTS[c] for c in cands if c in CLUB_HINTS]:   # la ligne ne donne que la ville : titre connu de l'article du club
                    sq = club_squad(t)
                    if sq and sq["players"]: break
            if (not sq or not sq["players"]) and lg.split(".")[0] in ES_FALLBACK:   # article anglais sans effectif : liste de l'article espagnol, en entree anglaise unique (une seule source)
                try: nat = native_squad(cands[0], "es")
                except Exception as e: nat = None; sys.stderr.write("fallback es %s : %s\n" % (cands[0], e))
                if nat and nat["players"]:
                    sq = {"title": cands[0], "revid": nat.get("revid"), "timestamp": nat.get("timestamp"), "players": nat["players"], "note": "liste de Wikipedia en espagnol (l'article anglais n'a pas d'effectif)"}
                    t = cands[0]; RESOLVED[t] = t
            if sq: sq["title"] = RESOLVED.get(t, t)
            if sq and any(c["title"] == sq["title"] for c in result["clubs"]): continue
            if not sq or not sq["players"]:
                result["problems"].append("%s : pas d'effectif lu pour %s" % (lg, "/".join(cands))); continue
            sq["league"] = lg; sq["group"] = groups.get(cands[0], ""); result["clubs"].append(sq)
            sys.stderr.write("  %s : %d joueurs\n" % (t, len(sq["players"])))
            signal.alarm(300)
            try:
                qc = club_qid(sq["title"]); sq["clubQid"] = qc
                sl = season_links(sq["title"])
                if sl: sq["seasonLinks"] = sl
                if qc and SINCE:
                    arr = recent_arrivals(qc, SINCE)
                    if arr: sq["players"] = sq["players"] + arr; sys.stderr.write("    arrivees Wikidata : %d\n" % len(arr))
                for lang in sorted({l for l in (NATIVE.get(lg.split(".")[0]), "fr" if lg.split(".")[0] in NATIVE or lg.split(".")[0] in FR_EXTRA else None) if l}):
                    nat = native_squad(sq["title"], lang)
                    if nat and nat["players"]:
                        nat.update(league=lg, sourceOf=sq["title"]); result["clubs"].append(nat)
                        sys.stderr.write("    %s : %s (%d)\n" % (lang, nat["title"], len(nat["players"])))
            except Hang: sys.stderr.write("delai depasse (extras) : %s\n" % sq["title"])
            except Exception as e: sys.stderr.write("extras %s : %s\n" % (sq["title"], e))
            finally: signal.alarm(0)
    os.makedirs(os.path.dirname(CACHE_PATH) or ".", exist_ok=True)
    json.dump(cache, open(CACHE_PATH, "w", encoding="utf-8"))
    enrich(result["clubs"])
    with open(out, "w", encoding="utf-8") as f: json.dump(result, f, ensure_ascii=False, indent=1)
    for pr in result["problems"]: sys.stderr.write("PROBLEME " + pr + "\n")
    sys.stderr.write("%d clubs, %d problemes\n" % (len(result["clubs"]), len(result["problems"])))

if __name__ == "__main__": main()
