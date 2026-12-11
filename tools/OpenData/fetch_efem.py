#!/usr/bin/env python3
"""Recupere les notes EFEM.club (accord de l'auteur du site, dec. 2026) pour les joueurs des ligues du jeu.
Respecte robots.txt (pas de /api/), 1 requete/s max, cache disque (reprise possible).
Usage : fetch_efem.py database.json out_dir [budget_minutes]"""
import json, sys, os, re, time, html, hashlib, unicodedata, urllib.request, urllib.parse, urllib.error
UA = "TouchlineOpenData/0.1 (https://github.com/TheNaldoX/touchline; permission granted by site author) python-urllib"
SEARCH = "https://efem.club/.well-known/search?q="
CACHE = os.environ.get("EFEM_CACHE", "cache-efem")
LEAGUE_ORDER = ["eng.1", "esp.1", "ger.1", "ita.1", "fra.1", "por.1", "ned.1", "bel.1", "tur.1", "sco.1", "eng.2", "fra.2", "esp.2", "ger.2", "ita.2"]
STOP = {"fc", "afc", "cf", "ac", "as", "sc", "ss", "us", "rc", "sv", "vfl", "fsv", "sk", "club", "de", "the", "of", "1", "ssc", "ud", "cd", "sd", "ca"}
last = [0.0]
interval = [1.2]
ok_run = [0]
def log(*a): print(*a, flush=True)
def norm(s):
    s = unicodedata.normalize("NFKD", html.unescape(s).replace(".", "")).encode("ascii", "ignore").decode().lower()
    return " ".join(t for t in re.sub(r"[^a-z0-9 ]", " ", s).split() if t not in STOP)
def get(url):
    f = os.path.join(CACHE, hashlib.sha1(url.encode()).hexdigest())
    if os.path.exists(f): return open(f, encoding="utf-8").read()
    for i in range(8):
        wait = interval[0] - (time.time() - last[0])
        if wait > 0: time.sleep(wait)
        last[0] = time.time()
        try:
            req = urllib.request.Request(url, headers={"User-Agent": UA})
            with urllib.request.urlopen(req, timeout=60) as r: body = r.read().decode("utf-8", "ignore")
            os.makedirs(CACHE, exist_ok=True); open(f, "w", encoding="utf-8").write(body)
            ok_run[0] += 1
            if ok_run[0] % 20 == 0: interval[0] = max(1.2, interval[0] * .9)
            return body
        except urllib.error.HTTPError as e:
            if e.code == 404: return ""
            if e.code == 429:
                ok_run[0] = 0; interval[0] = min(10.0, interval[0] * 1.6)
                log("429, interval now", round(interval[0], 1)); time.sleep(int(e.headers.get("Retry-After", "10") or 10) + interval[0]); continue
            log("HTTP", e.code, url[:90]); time.sleep(15 * (i + 1))
        except Exception as ex:
            log("ERR", repr(ex)[:120], url[:90]); time.sleep(15 * (i + 1))
    return None
ROW = re.compile(r'\[([^\]]*)\]\((https://efem\.club/players/(\d+)-[^ )]*)(?: "([^"]*)")?\)\s*\|\s*\[([^\]]*)\]\([^)]*\)\s*\|\s*(\d+)')
def candidates(text):
    c = {}
    for m in ROW.finditer(text):
        c[m.group(3)] = {"url": m.group(2), "name": html.unescape(m.group(4) or m.group(1)), "club": html.unescape(m.group(5)), "age": int(m.group(6))}
    for m in re.finditer(r"https://efem\.club/players/(\d+)-[^\s)\"]*", text):
        c.setdefault(m.group(1), {"url": m.group(0), "name": None, "club": None, "age": None})
    return c
def sim_name(a, b):
    a, b = norm(a), norm(b)
    if a == b: return True
    ta, tb = a.split(), b.split()
    return bool(ta and tb and ta[-1] == tb[-1] and ta[0][0] == tb[0][0])
def club_ok(a, b):
    a, b = set(norm(a).split()), set(norm(b).split())
    return bool(a and b and (a <= b or b <= a or len(a & b) >= max(1, min(len(a), len(b)) - 0) and len(a & b) / max(len(a), len(b)) >= .5))
def parse_page(page):
    s = page.replace('\\"', '"').replace("\\\\", "\\")
    ld = re.search(r'\{"@context":"https://schema.org","@type":"Person".*?\}\s*</script>', page, re.S)
    out = {}
    if ld:
        try:
            j = json.loads(re.sub(r"</script>$", "", ld.group(0)))
            out["name"] = j.get("name"); out["club"] = (j.get("memberOf") or {}).get("name"); out["height"] = j.get("height")
            m = re.search(r"is a (\d+)-year-old", j.get("description", "")); out["age"] = int(m.group(1)) if m else None
            for p in j.get("additionalProperty", []): out[p["name"]] = p["value"]
        except Exception: pass
    i = s.find('"currentAbility"')
    if i < 0: return None
    w = s[max(0, i - 800): i + 5200]
    sc = {}
    for m in re.finditer(r'"(\w+)":(-?\d+(?:\.\d+)?)(?=[,}])', w): sc.setdefault(m.group(1), float(m.group(2)))
    groups = {g: {k: float(v) for k, v in re.findall(r'"(\w+)":(-?\d+(?:\.\d+)?)', body)} for g, body in re.findall(r'"(\w+Attribute)":\{([^{}]*)\}', w)}
    out.update(scalars=sc, groups=groups, raw=w if len(w) < 7000 else None)
    return out
def main(dbpath, outdir, budget_min=290):
    t0 = time.time(); os.makedirs(outdir, exist_ok=True)
    db = json.load(open(dbpath, encoding="utf-8")); clubs = {c["id"]: c for c in db["clubs"]}
    order = {l: i for i, l in enumerate(LEAGUE_ORDER)}
    todo = [p for p in db["players"] if p["team"] in clubs and clubs[p["team"]]["league"] in order]
    # Priorite : 5 grands championnats d'abord, et dans chaque club les 22 meilleurs (premiere equipe) avant les autres.
    rank = {}
    for t in sorted({p["team"] for p in todo}):
        for i, p in enumerate(sorted([q for q in todo if q["team"] == t], key=lambda q: -q.get("rating", 0))): rank[p["id"]] = i
    big5 = {"eng.1", "esp.1", "ger.1", "ita.1", "fra.1"}
    todo.sort(key=lambda p: (0 if clubs[p["team"]]["league"] in big5 and rank[p["id"]] < 22 else 1 if rank[p["id"]] < 22 else 2 if clubs[p["team"]]["league"] in big5 else 3, order[clubs[p["team"]]["league"]], p["team"], rank[p["id"]]))
    res = {}; miss = []; nraw = 0
    prior = os.path.join(outdir, "prior.json")
    if os.path.exists(prior):
        old = json.load(open(prior, encoding="utf-8")); res = old.get("players", {}); miss = old.get("unmatched", [])
        for d in res.values(): d["raw"] = None
    done = set(res) | set(miss)
    todo = [p for p in todo if p["id"] not in done]
    log("players to look up", len(todo), "already done", len(done))
    outf = os.path.join(outdir, "efem-players.json")
    def save(): json.dump({"source": "EFEM.club (avec autorisation de l'auteur)", "players": res, "unmatched": miss}, open(outf, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    for n, p in enumerate(todo):
        if time.time() - t0 > budget_min * 60: log("budget reached at", n); break
        club = clubs[p["team"]]["name"]; found = None; failed = False
        for q in (p["name"], p["name"] + " " + club):
            txt = get(SEARCH + urllib.parse.quote(q))
            if txt is None: failed = True; break
            cands = candidates(txt)
            ok = [(k, c) for k, c in cands.items() if c["name"] and c["club"] and sim_name(c["name"], p["name"]) and club_ok(c["club"], club) and c["age"] and abs(c["age"] - p["age"]) <= 1]
            if ok: found = ok[0]; break
            for k, c in [(k, c) for k, c in cands.items() if not c["club"]][:2]:
                slug = urllib.parse.unquote(c["url"].rsplit("/", 1)[-1].split("-", 1)[-1]).replace("-", " ")
                if not sim_name(slug, p["name"]): continue
                pg = get(c["url"]); d0 = parse_page(pg) if pg else None
                if d0 and d0.get("club") and club_ok(d0["club"], club) and d0.get("age") and abs(d0["age"] - p["age"]) <= 1: found = (k, c); break
            if found: break
        if failed: continue
        if not found: miss.append(p["id"]); continue
        k, c = found; page = get(c["url"]); d = parse_page(page) if page else None
        if not d or not d["scalars"].get("currentAbility") and not d.get("Current Ability"): miss.append(p["id"]); continue
        if nraw >= 40: d["raw"] = None
        else: nraw += 1
        d["efemId"] = k; res[p["id"]] = d
        if n % 200 == 0: log(n, "matched", len(res), "unmatched", len(miss), int(time.time() - t0), "s"); save()
    save(); log("done matched", len(res), "unmatched", len(miss))
if __name__ == "__main__": main(sys.argv[1], sys.argv[2], float(sys.argv[3]) if len(sys.argv) > 3 else 290)
