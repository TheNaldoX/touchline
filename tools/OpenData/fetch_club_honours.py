#!/usr/bin/env python3
"""Palmares reel des clubs du jeu depuis Wikidata (CC0).
1. Chaque club de database.json est cherche sur Wikidata (recherche plein texte limitee aux clubs de football, P31 = Q476028),
   puis valide : nom proche du libelle ou d'un alias, meme pays (P17). Un club non reconnu avec certitude n'a pas de palmares.
2. Pour les clubs reconnus : saisons de competition (P3450) dont le vainqueur (P1346) est le club.
Aucune donnee inventee : une saison absente de Wikidata est absente du jeu. Aucune donnee EA, Transfermarkt ou Football Manager.
Usage : fetch_club_honours.py database.json out.tsv matches.tsv [--limit N]
Sortie out.tsv : clubId <TAB> QID du club <TAB> QID de la competition <TAB> nom francais <TAB> nom anglais <TAB> saisons separees par des virgules."""
import json, re, sys, time, unicodedata, urllib.request, urllib.parse, urllib.error

UA = "TouchlineOpenData/0.1 (https://github.com/TheNaldoX/touchline; personal offline football manager game) python-urllib"
API = "https://www.wikidata.org/w/api.php"
SPARQL = "https://query.wikidata.org/sparql"
FOOTBALL_CLUB = "Q476028"     # association football club
FOOTBALL = "Q2736"            # association football
LANGS = ["fr", "en", "de", "es", "it", "pt", "nl", "tr", "pl", "sv", "da", "nb", "cs", "el", "ro", "hu", "hr", "ja", "ko"]
MIN_SCORE = 0.85              # ressemblance minimale du nom (0-1)
STOP = set("fc cf sc ac as afc ca cd ud sd sv fk ssc us club de the calcio fsv tsv vfl vfb sk if bk ik ff og gd cs cr rc 1 and y e la le el il do da du of football futbol futebol".split())
# Pays du jeu -> libelles francais acceptes pour le pays (P17) du club sur Wikidata, sans accents ni majuscules.
COUNTRY = {"angleterre": ["royaume-uni"], "ecosse": ["royaume-uni"], "etats-unis / canada": ["etats-unis", "canada"],
           "australie / nouvelle-zelande": ["australie", "nouvelle-zelande"], "chine": ["republique populaire de chine", "chine"],
           "tchequie": ["tchequie", "republique tcheque"], "irlande": ["irlande", "republique d'irlande"], "pays-bas": ["pays-bas", "royaume des pays-bas"]}
NOT_SENIOR = re.compile(r"\b(women|ladies|femen|f[ée]minin|femminile|frauen|vrouwen|youth|juvenil|reserve|academy|u-?\d\d|under[- ]\d\d|b team|futsal|beach|e-?sports?)\b", re.I)

def norm(s):
    s = unicodedata.normalize("NFKD", s or "").encode("ascii", "ignore").decode().lower()
    return re.sub(r"[^a-z0-9]+", " ", s).strip()

def tokens(name):
    all_ = norm(name).split(); kept = [t for t in all_ if t not in STOP]
    return kept or all_

def tok(a, b): return a == b or (len(a) >= 3 and b.startswith(a)) or (len(b) >= 3 and a.startswith(b))

def similarity(a, b):
    ta, tb = tokens(a), tokens(b)
    if not ta or not tb: return 0.0
    small, big = (ta, tb) if len(ta) <= len(tb) else (tb, ta)
    hit = sum(1 for s in small if any(tok(s, x) for x in big))
    return 0.75 * hit / len(small) + 0.25 * hit / len(big)

def fetch(url, data=None, accept="application/json"):
    for i in range(6):
        req = urllib.request.Request(url, data=data, headers={"User-Agent": UA, "Accept": accept})
        try:
            with urllib.request.urlopen(req, timeout=120) as r: return json.loads(r.read())
        except urllib.error.HTTPError as e:
            wait = int(e.headers.get("Retry-After", "0") or 0) or 15 * (i + 1); print("retry", e.code, wait, flush=True); time.sleep(min(wait, 120))
        except Exception as e:
            print("retry", e, flush=True); time.sleep(15 * (i + 1))
    return None

def api(**params):
    params.update(format="json", formatversion="2")
    return fetch(API + "?" + urllib.parse.urlencode(params))

def sparql(q):
    d = fetch(SPARQL, urllib.parse.urlencode({"query": q, "format": "json"}).encode(), "application/sparql-results+json")
    return None if d is None else d["results"]["bindings"]

def search(name):
    d = api(action="query", list="search", srsearch='%s haswbstatement:P31=%s' % (name.replace('"', " "), FOOTBALL_CLUB), srnamespace="0", srlimit="8")
    return [r["title"] for r in (d or {}).get("query", {}).get("search", []) if re.fullmatch(r"Q\d+", r.get("title", ""))]

def entities(qids, props="labels|aliases|claims|sitelinks"):
    out = {}
    for i in range(0, len(qids), 45):
        d = api(action="wbgetentities", ids="|".join(qids[i:i + 45]), props=props, languages="|".join(LANGS))
        out.update((d or {}).get("entities", {})); time.sleep(0.3)
    return out

def claim_ids(e, prop):
    out = []
    for c in (e.get("claims") or {}).get(prop, []):
        if c.get("rank") == "deprecated": continue
        v = ((c.get("mainsnak") or {}).get("datavalue") or {}).get("value")
        if isinstance(v, dict) and v.get("id"): out.append(v["id"])
    return out

def names(e):
    out = [v["value"] for v in (e.get("labels") or {}).values()]
    for lst in (e.get("aliases") or {}).values(): out += [v["value"] for v in lst]
    return out

def season_text(label, start, end, pit):
    m = re.search(r"\b(1[89]\d\d|20\d\d)(?:\s*[-–/]\s*(\d{2,4}))?", label or "")
    if m:
        first = int(m.group(1))
        if m.group(2):
            second = m.group(2); second = int(second) if len(second) == 4 else first // 100 * 100 + int(second)
            if second < first: second += 100
            if second - first == 1: return "%d-%02d" % (first, second % 100)
        return str(first)
    ys = [int(x[:4]) for x in (start, end) if x and re.match(r"\d{4}", x)]
    if len(ys) == 2 and ys[1] - ys[0] == 1: return "%d-%02d" % (ys[0], ys[1] % 100)
    if ys: return str(ys[-1])
    return pit[:4] if pit and re.match(r"\d{4}", pit) else None

def main():
    db_path, out_path, match_path = sys.argv[1:4]
    limit = int(sys.argv[sys.argv.index("--limit") + 1]) if "--limit" in sys.argv else 0
    db = json.load(open(db_path, encoding="utf-8"))
    clubs = [c for c in db["clubs"] if not c.get("reserve")]
    if limit: clubs = clubs[:limit]
    # 1. candidats par club
    cand = {}
    for n, c in enumerate(clubs):
        cand[c["id"]] = search(c["name"]); time.sleep(0.25)
        if n % 100 == 0: print("recherche", n, "/", len(clubs), flush=True)
    ent = entities(sorted({q for qs in cand.values() for q in qs}))
    country_ids = sorted({q for e in ent.values() for q in claim_ids(e, "P17")})
    country_fr = {q: norm(((e.get("labels") or {}).get("fr") or {}).get("value", "")) for q, e in entities(country_ids, "labels").items()}
    chosen, rows = {}, []
    for c in clubs:
        want = norm(c.get("country") or ""); accepted = COUNTRY.get(want, [want]); best = None
        for q in cand[c["id"]]:
            e = ent.get(q)
            if not e or FOOTBALL_CLUB not in claim_ids(e, "P31"): continue
            label = ((e.get("labels") or {}).get("en") or (e.get("labels") or {}).get("fr") or {}).get("value", "")
            if NOT_SENIOR.search(label): continue
            score = max([similarity(c["name"], x) for x in names(e)] or [0])
            exact = any(norm(x) == norm(c["name"]) for x in names(e))
            countries = [country_fr.get(x, "") for x in claim_ids(e, "P17")]
            same = any(a and a in countries for a in accepted)
            if countries and not same: continue
            if not countries and not exact: continue
            if score < MIN_SCORE: continue
            key = (exact, round(score, 3), len(e.get("sitelinks") or {}))
            if best is None or key > best[0]: best = (key, q, label)
        if best: rows.append((c, best))
        else: print("non reconnu :", c["id"], c["name"], "|", c.get("country"), "| candidats", len(cand[c["id"]]), flush=True)
    # un club Wikidata ne sert qu'a un club du jeu : le mieux note garde le lien
    for c, best in sorted(rows, key=lambda r: r[1][0], reverse=True):
        if best[1] in {v[1] for v in chosen.values()}: print("doublon ecarte :", c["id"], c["name"], best[1], flush=True); continue
        chosen[c["id"]] = (c, best[1], best[2], best[0])
    with open(match_path, "w", encoding="utf-8") as f:
        for cid, (c, q, label, key) in chosen.items(): f.write("\t".join([cid, c["name"], c.get("country") or "", q, label, "%.2f" % key[1], "exact" if key[0] else ""]) + "\n")
    print("clubs reconnus", len(chosen), "/", len(clubs), flush=True)
    # 2. palmares
    by_q = {q: cid for cid, (c, q, label, key) in chosen.items()}; qids = sorted(by_q); honours = {}; labels = {}; english = {}
    Q = """SELECT ?club ?season ?seasonLabel ?comp ?compFr ?compEn ?start ?end ?pit ?sport WHERE {
  VALUES ?club { %s }
  ?season wdt:P1346 ?club; wdt:P3450 ?comp.
  OPTIONAL { ?season wdt:P580 ?start } OPTIONAL { ?season wdt:P582 ?end } OPTIONAL { ?season wdt:P585 ?pit }
  OPTIONAL { ?comp wdt:P641 ?sport }
  OPTIONAL { ?comp rdfs:label ?compFr FILTER(lang(?compFr)="fr") }
  OPTIONAL { ?comp rdfs:label ?compEn FILTER(lang(?compEn)="en") }
  OPTIONAL { ?season rdfs:label ?seasonLabel FILTER(lang(?seasonLabel)="en") }
}"""
    failed = 0
    for i in range(0, len(qids), 60):
        res = sparql(Q % " ".join("wd:" + q for q in qids[i:i + 60])); time.sleep(1.5)
        if res is None: failed += 1; print("echec lot", i, flush=True); continue
        for r in res:
            g = lambda k: r.get(k, {}).get("value", "")
            sport = g("sport").rsplit("/", 1)[-1]
            if sport and sport != FOOTBALL: continue
            comp = g("comp").rsplit("/", 1)[-1]; name = g("compFr") or g("compEn")
            if not name or re.fullmatch(r"Q\d+", name) or NOT_SENIOR.search(name) or NOT_SENIOR.search(g("compEn")): continue
            english[comp] = g("compEn") or name
            season = season_text(g("seasonLabel"), g("start"), g("end"), g("pit"))
            if not season: continue
            labels[comp] = name; honours.setdefault((by_q[g("club").rsplit("/", 1)[-1]], comp), set()).add(season)
        print("palmares", min(i + 60, len(qids)), "/", len(qids), "lignes", len(honours), flush=True)
    with open(out_path, "w", encoding="utf-8") as f:
        for (cid, comp), seasons in sorted(honours.items(), key=lambda kv: (kv[0][0], -len(kv[1]), kv[0][1])):
            f.write("\t".join([cid, chosen[cid][1], comp, labels[comp].replace("\t", " "), english[comp].replace("\t", " "), ",".join(sorted(seasons))]) + "\n")
    print("clubs avec palmares", len({k[0] for k in honours}), "lignes", len(honours), "titres", sum(len(v) for v in honours.values()), "lots en echec", failed, flush=True)
    if failed: sys.exit(1)

if __name__ == "__main__": main()
