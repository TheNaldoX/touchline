#!/usr/bin/env python3
"""Recupere joueurs et miniatures depuis Wikidata (CC0) et Wikimedia Commons (licences libres).
Aucune donnee EA, SoFIFA, Transfermarkt ou Football Manager. Usage : fetch_open_data.py database.json out_dir"""
import json, sys, os, re, time, html, difflib, unicodedata, urllib.request, urllib.parse, urllib.error
UA = "TouchlineOpenData/0.1 (https://github.com/TheNaldoX/touchline; personal offline football manager game) python-urllib"
SPARQL = "https://query.wikidata.org/sparql"
COMMONS = "https://commons.wikimedia.org/w/api.php"
# Ligues retenues -> pays Wikidata (P17). Les clubs anglais et ecossais ont le Royaume-Uni.
LEAGUES = {"fra.1": "Q142", "fra.2": "Q142", "eng.1": "Q145", "eng.2": "Q145", "esp.1": "Q29", "esp.2": "Q29",
           "ger.1": "Q183", "ger.2": "Q183", "ita.1": "Q38", "ita.2": "Q38", "por.1": "Q45", "ned.1": "Q55",
           "bel.1": "Q31", "tur.1": "Q43", "sco.1": "Q145"}
MAX_THUMB_BYTES = 30 * 1024 * 1024
THUMB_WIDTH = 128
FREE = [r"^CC0", r"^Public domain", r"^PD\b", r"^CC[ -]BY[ -]\d", r"^CC[ -]BY[ -]SA[ -]\d", r"^Attribution\b", r"^Copyrighted free use"]
def log(*a): print(*a, flush=True)
def http(url, data=None, tries=6, accept=None):
    for i in range(tries):
        req = urllib.request.Request(url, data=data, headers={"User-Agent": UA, **({"Accept": accept} if accept else {})})
        try:
            with urllib.request.urlopen(req, timeout=120) as r: return r.read(), r.headers.get("Content-Type", "")
        except urllib.error.HTTPError as e:
            if e.code in (429, 500, 502, 503, 504):
                wait = int(e.headers.get("Retry-After", "0") or 0) or 10 * (i + 1); log("retry", e.code, wait); time.sleep(wait); continue
            if e.code == 404: return None, ""
            raise
        except Exception as e:
            log("retry", e); time.sleep(10 * (i + 1))
    return None, ""
import hashlib
CACHE = os.environ.get("OPEN_DATA_CACHE", "cache")
def cached(key, fn):
    os.makedirs(CACHE, exist_ok=True); f = os.path.join(CACHE, hashlib.sha1(key.encode()).hexdigest())
    if os.path.exists(f): return open(f, "rb").read()
    body = fn()
    if body: open(f, "wb").write(body)
    return body
def sparql(q):
    def go():
        time.sleep(1.5)
        return http(SPARQL, urllib.parse.urlencode({"query": q, "format": "json"}).encode(), accept="application/sparql-results+json")[0]
    body = cached("sparql" + q, go)
    if body is None: return []
    return [{k: v["value"] for k, v in b.items()} for b in json.loads(body)["results"]["bindings"]]
def qid(u): return u.rsplit("/", 1)[-1]
STOP = {"fc", "afc", "cf", "ac", "as", "sc", "ss", "us", "rc", "sv", "vfl", "fsv", "sk", "kv", "kaa", "krc", "fk", "bk", "club", "football", "futbol", "calcio", "de", "the", "of", "1", "ssc", "ud", "cd", "sd", "ca", "olympique", "real", "associazione", "sporting"}
def norm(s):
    s = s.replace(".", "")
    s = unicodedata.normalize("NFKD", s).encode("ascii", "ignore").decode().lower()
    return " ".join(t for t in re.sub(r"[^a-z0-9 ]", " ", s).split() if t not in STOP)
def main(dbpath, out):
    os.makedirs(out + "/thumbs", exist_ok=True)
    db = json.load(open(dbpath, encoding="utf-8"))
    clubs = [c for c in db["clubs"] if c["league"] in LEAGUES]
    tier = {l["id"]: l.get("tier", 1) for l in db["leagues"]}
    log("game clubs targeted", len(clubs))
    # 1. clubs Wikidata par pays
    cand = {}
    for country in sorted(set(LEAGUES.values())):
        rows = sparql('SELECT ?c ?l ?f ?a WHERE { ?c wdt:P31 wd:Q476028; wdt:P17 wd:%s; wdt:P118 ?lg. ?c rdfs:label ?l FILTER(lang(?l)="en") OPTIONAL{?c rdfs:label ?f FILTER(lang(?f)="fr")} OPTIONAL{?c skos:altLabel ?a FILTER(lang(?a)="en")} }' % country)
        log("wd clubs", country, len(rows))
        for r in rows:
            e = cand.setdefault(qid(r["c"]), {"country": country, "names": set()})
            e["names"].add(norm(r["l"]));
            if "f" in r: e["names"].add(norm(r["f"]))
            if "a" in r: e["names"].add(norm(r["a"]))
    match, unmatched = {}, []
    for c in clubs:
        n = norm(c["name"]); best, score = None, 0
        for q, e in cand.items():
            if e["country"] != LEAGUES[c["league"]]: continue
            for m in e["names"]:
                if m == n: s = 1.0
                elif n and m and (set(n.split()) <= set(m.split()) or set(m.split()) <= set(n.split())) and min(len(n), len(m)) >= 4: s = 0.93
                else: s = difflib.SequenceMatcher(None, m, n).ratio()
                if s > score: best, score = q, s
        if best and score >= 0.88 and best not in match: match[best] = c
        else: unmatched.append((c["name"], round(score, 2)))
    log("matched clubs", len(match), "unmatched", len(unmatched), unmatched[:40])
    # 2. joueurs
    players = {}
    qs = list(match)
    for i in range(0, len(qs), 12):
        vals = " ".join("wd:" + q for q in qs[i:i + 12])
        rows = sparql("""SELECT ?p ?pl ?club ?birth ?posl ?natl ?h ?img WHERE { VALUES ?club { %s } ?p p:P54 ?st. ?st ps:P54 ?club. FILTER NOT EXISTS { ?st pq:P582 ?e }
          ?p wdt:P31 wd:Q5. ?p rdfs:label ?pl FILTER(lang(?pl)="en")
          OPTIONAL{?p wdt:P569 ?birth} OPTIONAL{?p wdt:P413 ?pos. ?pos rdfs:label ?posl FILTER(lang(?posl)="en")}
          OPTIONAL{?p wdt:P27 ?nat. ?nat rdfs:label ?natl FILTER(lang(?natl)="en")}
          OPTIONAL{?p p:P2048/psn:P2048/wikibase:quantityAmount ?h} OPTIONAL{?p wdt:P18 ?img} }""" % vals)
        for r in rows:
            q = qid(r["p"]); e = players.setdefault(q, {"qid": q, "name": r["pl"], "clubs": set(), "positions": set(), "nats": []})
            e["clubs"].add(qid(r["club"]))
            if "birth" in r: e["birth"] = r["birth"][:10]
            if "posl" in r: e["positions"].add(r["posl"])
            if "natl" in r and r["natl"] not in e["nats"]: e["nats"].append(r["natl"])
            if "h" in r:
                try: e["heightCm"] = round(float(r["h"]) * 100)
                except ValueError: pass
            if "img" in r: e["img"] = r["img"]
        log("players so far", len(players), "batch", i // 12 + 1, "/", (len(qs) + 11) // 12)
    # 3. carriere (caps, clubs)
    top = {q for q, c in match.items() if tier.get(c["league"], 9) == 1}
    pl = list(players)
    for i in range(0, len(pl), 80):
        vals = " ".join("wd:" + q for q in pl[i:i + 80])
        rows = sparql("""SELECT ?p ?c ?m ?nt WHERE { VALUES ?p { %s } ?p p:P54 ?s. ?s ps:P54 ?c. OPTIONAL{?s pq:P1350 ?m} BIND(EXISTS{?c wdt:P31 wd:Q6979593} AS ?nt) }""" % vals)
        agg = {}
        for r in rows:
            a = agg.setdefault(qid(r["p"]), {"c": set(), "caps": 0, "tc": set()})
            if r.get("nt") == "true":
                if "m" in r: a["caps"] = max(a["caps"], int(float(r["m"])))
            else:
                a["c"].add(qid(r["c"]))
                if qid(r["c"]) in top: a["tc"].add(qid(r["c"]))
        for q, a in agg.items(): players[q].update(careerClubs=len(a["c"]), topClubs=len(a["tc"]), caps=a["caps"])
    log("career done")
    # 4. Commons
    files = {}
    for q, e in players.items():
        if "img" in e: files[urllib.parse.unquote(e["img"].rsplit("/", 1)[-1]).replace("_", " ")] = q
    names = list(files); meta = {}
    for i in range(0, len(names), 40):
        titles = "|".join("File:" + n for n in names[i:i + 40]); time.sleep(0.5)
        body = cached("commons" + titles, lambda: http(COMMONS + "?" + urllib.parse.urlencode({"action": "query", "titles": titles, "prop": "imageinfo", "iiprop": "extmetadata|mime|url", "iiurlwidth": THUMB_WIDTH, "format": "json", "redirects": 1}))[0])
        if not body: continue
        js = json.loads(body)["query"]; back = {}
        for k in js.get("normalized", []) + js.get("redirects", []): back[k["to"]] = k["from"]
        for pg in js["pages"].values():
            ii = pg.get("imageinfo"); 
            if not ii: continue
            t = pg["title"]; orig = back.get(t, t); orig = back.get(orig, orig)
            x = ii[0].get("extmetadata", {}); lic = x.get("LicenseShortName", {}).get("value", "")
            if ii[0].get("mime") not in ("image/jpeg", "image/png"): continue
            if not any(re.search(p, lic, re.I) for p in FREE) or re.search(r"\b(NC|ND)\b", lic): continue
            artist = html.unescape(re.sub(r"<[^>]+>", "", x.get("Artist", {}).get("value", ""))).strip() or "Inconnu"
            meta[orig[5:]] = {"title": t[5:], "license": lic, "author": artist[:120], "mime": ii[0]["mime"], "thumb": ii[0].get("thumburl"), "url": "https://commons.wikimedia.org/wiki/" + urllib.parse.quote(t.replace(" ", "_"))}
    log("free-licence images", len(meta), "of", len(names))
    size = 0; kept = 0
    order = []
    for n, m in meta.items():
        q = files.get(n) or files.get(m["title"])
        if q is None or not m.get("thumb") or players[q].get("birth", "9")[:4] < "1975": continue
        ts = [tier.get(match[c]["league"], 9) for c in players[q]["clubs"] if c in match]
        order.append((min(ts) if ts else 9, q, n, m))
    for _, q, n, m in sorted(order, key=lambda t: (t[0], t[1])):
        if size > MAX_THUMB_BYTES: log("size cap reached"); break
        def dl():
            time.sleep(0.4); return http(m["thumb"])[0]
        data = cached("thumb" + m["thumb"], dl)
        if not data or len(data) > 40000: continue
        fn = q + (".png" if m["mime"] == "image/png" else ".jpg"); open(out + "/thumbs/" + fn, "wb").write(data)
        size += len(data); kept += 1; players[q]["photo"] = {"file": fn, **m}
    log("thumbs", kept, "bytes", size)
    res = []
    for q, e in players.items():
        e["clubs"] = sorted(match[c]["id"] for c in e["clubs"] if c in match); e["positions"] = sorted(e["positions"]); e.pop("img", None); res.append(e)
    json.dump({"source": "Wikidata (CC0) + Wikimedia Commons", "generatedAt": time.strftime("%Y-%m-%d"), "clubs": {match[q]["id"]: q for q in match}, "players": res},
              open(out + "/open-players.json", "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    with open(out + "/ATTRIBUTIONS.md", "w", encoding="utf-8") as f:
        f.write("# Attributions des photos\n\nMiniatures issues de Wikimedia Commons, licences libres. Donnees : Wikidata (CC0).\n\n| Joueur | Auteur | Licence | Fichier |\n|---|---|---|---|\n")
        for e in sorted(res, key=lambda e: e["name"]):
            p = e.get("photo")
            if p: f.write("| %s | %s | %s | [%s](%s) |\n" % (e["name"], p["author"].replace("|", "/").replace("\n", " "), p["license"], p["title"].replace("|", "/"), p["url"]))
if __name__ == "__main__": main(sys.argv[1], sys.argv[2])
