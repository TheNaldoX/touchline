#!/usr/bin/env python3
"""Deuxieme passe pour les joueurs absents des listes dont le club n'a pas pu etre determine.
resolve_more.py <sortie.json> <entree.json> [<entree2.json> ...]   (env SHARD, NSHARDS, BUDGET_MIN)
Entree : [{"id","name","birthDate","club","clubName"}].
Sources : Wikidata (recherche par nom, naissance identique exigee, P54 avec qualificatifs dont le pret, dernier club termine),
infobox du joueur dans les Wikipedia francais, allemand, espagnol, italien, portugais, neerlandais, turc (club actuel),
section « departs / prets » de l'article de saison du club (anglais puis langues natives). CC0 / CC BY-SA, API MediaWiki seule."""
import json, os, re, signal, sys, time, zlib
sys.path.insert(0, os.path.dirname(__file__))
import fetch_wikipedia_squads as F

LANGS = ["fr", "de", "es", "it", "pt", "nl", "tr"]
INFO_KEYS = r"currentclub|club actuel|club_actuel|clubactuel|club|verein|squadra|clube|huidige club|huidigeclub|kul[uü]p|takım|club-actual|equipo"
RETIRED = re.compile(r"retire|retrait|karriereende|retirad|ritirat|gestopt|emekli", re.I)
OUT_HEAD = re.compile(r"\bout\b|départ|depart|abg[aä]nge|salidas|bajas|cession|partenze|sa[ií]das|vertrek|ayr[iı]lan|giden|sold|loans? out|prêts? (sortants|à)|prestiti", re.I)
IN_HEAD = re.compile(r"\bin\b|arriv|zug[aä]nge|llegadas|altas|acquisti|entradas|aanwinsten|gelen|signings", re.I)
NOT_CLUB_LINK = re.compile(r"football|league|division|liga\b|ligue|serie|bundesliga|cup\b|season|national|transfer|loan|free agent|contract|release|\d{4}", re.I)
LOANWORD = re.compile(r"\bloan|prêt|prestito|cesi[oó]n|cedid|leih|empr[eé]st|huur|kiral[iı]k", re.I)


class Timeout(F.Hang): pass


def alarm(sig, frm): raise F.Hang()


def wd_entities(ids, props):
    out = {}
    for i in range(0, len(ids), 40):
        d = F.call(F.WD, action="wbgetentities", ids="|".join(ids[i:i + 40]), props=props, languages="en", languagefallback="1")
        out.update(d.get("entities") or {})
    return out


def find_entity(name, birth):
    """Entite Wikidata d'un humain dont la date de naissance est identique."""
    for q in [name, re.sub(r"\s+(Jr\.?|Junior)$", "", name)]:
        d = F.call(F.WD, action="wbsearchentities", search=q, language="en", type="item", limit="8")
        if d.get("_failed"): raise RuntimeError("recherche indisponible")
        ids = [h["id"] for h in d.get("search", [])]
        if not ids: continue
        ents = wd_entities(ids, "claims|sitelinks")
        for qid in ids:
            ent = ents.get(qid) or {}
            v = F.claim_value(ent, "P569")
            if not v: continue
            b = v["time"][1:11]
            ok = (b == birth) if len(birth) == 10 and not birth.endswith("-00") else (len(birth) >= 4 and b[:4] == birth[:4])
            if not ok: continue
            inst = [c.get("mainsnak", {}).get("datavalue", {}).get("value", {}).get("id") for c in (ent.get("claims") or {}).get("P31", [])]
            if "Q5" in inst: return qid, ent
    return None, None


def p54(ent):
    rows = []
    for c in (ent.get("claims") or {}).get("P54", []):
        if c.get("rank") == "deprecated": continue
        tq = ((c.get("mainsnak") or {}).get("datavalue") or {}).get("value", {}).get("id")
        if not tq: continue
        qs = c.get("qualifiers") or {}
        t = lambda p: ((qs.get(p) or [{}])[0].get("datavalue") or {}).get("value", {}).get("time", "")[1:11]
        quals = []
        for plist in qs.values():
            for s in plist:
                v = (s.get("datavalue") or {}).get("value")
                if isinstance(v, dict) and v.get("id"): quals.append(v["id"])
        rows.append({"club": tq, "start": t("P580") or "0000", "end": t("P582"), "quals": quals})
    return rows


INFO_RE = re.compile(r"\|\s*(?:%s)\s*=\s*((?:\[\[[^\]\n]*\]\]|[^\n|\[])*)" % INFO_KEYS, re.I)


def infobox_club(lang, title):
    d = F.call(F.api(lang), action="query", prop="revisions", rvprop="content", rvslots="main", titles=title, redirects="1")
    pg = d.get("query", {}).get("pages", [])
    if not pg or "revisions" not in pg[0]: return None, False
    text = pg[0]["revisions"][0]["slots"]["main"]["content"][:20000]
    for m in INFO_RE.finditer(text):
        raw = m.group(1).strip()
        if not raw: continue
        if RETIRED.search(raw): return None, True
        link, disp = F.link_title(raw)
        v = link or re.sub(r"[^\w .'&-]", "", disp or "").strip()
        if v and v != "?" and len(v) > 2: return v, False
    return None, False


season_cache = {}


def season_pages(club_name):
    """Articles de saison du club (anglais puis langues natives par liens inter-langues) : [(lang, titre, wikitext)]."""
    if club_name in season_cache: return season_cache[club_name]
    pages = []
    d = F.call(F.API, action="query", list="search", srsearch="2026–27 %s season" % club_name, srlimit="3", srnamespace="0")
    en = next((h["title"] for h in d.get("query", {}).get("search", []) if "2026" in h["title"] and "season" in h["title"].lower()), None)
    if en:
        titles = {"en": en}
        ll = F.call(F.API, action="query", prop="langlinks", lllimit="max", titles=en, redirects="1")
        for p in ll.get("query", {}).get("pages", []):
            for l in p.get("langlinks", []):
                if l["lang"] in LANGS: titles[l["lang"]] = l["title"]
        for lang, t in titles.items():
            r = F.call(F.api(lang), action="query", prop="revisions", rvprop="content", rvslots="main", titles=t, redirects="1")
            pg = r.get("query", {}).get("pages", [])
            if pg and "revisions" in pg[0]: pages.append((lang, t, pg[0]["revisions"][0]["slots"]["main"]["content"]))
    season_cache[club_name] = pages
    return pages


def season_clue(name, club_name):
    """Clubs cites dans la ligne du joueur d'une section de departs / prets ; (liens, pret)."""
    surname = name.split()[-1].lower() if name.split() else name.lower()
    links, loan = [], False
    for lang, t, text in season_pages(club_name):
        hs = F.headings(text) + [(len(text), "")]
        for (a, h), (b, _) in zip(hs, hs[1:]):
            if not OUT_HEAD.search(h) or (IN_HEAD.search(h) and not OUT_HEAD.search(h)): continue
            body = text[a:b]
            for chunk in re.split(r"\n\|-|\n(?=\*)|\{\{(?:transfers? (?:out|in)|Transfer)", body):
                if len(chunk) > 2500 or not re.search(r"\b" + re.escape(surname) + r"\b", chunk.lower()): continue
                for m in re.finditer(r"\[\[([^\]|#]+)", chunk):
                    tt = m.group(1).strip()
                    if tt.lower().startswith(F.FILE_PREFIX) or tt.lower() == club_name.lower() or surname in tt.lower() or NOT_CLUB_LINK.search(tt): continue
                    links.append(tt)
                if LOANWORD.search(chunk) or LOANWORD.search(h): loan = True
    seen = []
    for l in links:
        if l not in seen: seen.append(l)
    return seen[:8], loan


def resolve(it):
    name, birth = it["name"], it.get("birthDate") or ""
    r = {"status": "notfound"}
    qid, ent = find_entity(name, birth)
    infos, retired = [], False
    if ent:
        rows = p54(ent)
        qs = {x["club"] for x in rows} | {q for x in rows for q in x["quals"]}
        lab = {k: ((e.get("labels") or {}).get("en") or {}).get("value", "") for k, e in wd_entities(sorted(qs), "labels").items()} if qs else {}
        open_rows = sorted([x for x in rows if not x["end"]], key=lambda x: x["start"], reverse=True)
        ended = sorted([x for x in rows if x["end"]], key=lambda x: x["end"], reverse=True)
        r = {"status": "found", "qid": qid, "title": name, "currentClub": "", "loan": False, "retired": False}
        if open_rows:
            o = open_rows[0]; r.update(p54Qid=o["club"], p54Start=o["start"], p54Club=lab.get(o["club"], ""), loan=any(LOANWORD.search(lab.get(q, "")) for q in o["quals"]))
        if ended: r.update(lastClub=lab.get(ended[0]["club"], ""), lastEnd=ended[0]["end"])
        sl = ent.get("sitelinks") or {}
        for lang in LANGS:
            t = (sl.get(lang + "wiki") or {}).get("title")
            if not t or len(infos) >= 3: continue
            v, ret = infobox_club(lang, t)
            if ret: retired = True
            elif v: infos.append("%s:%s" % (lang, v))
        r["infoClubs"] = infos; r["retired"] = retired
    clubs, loan = season_clue(name, it.get("clubName") or "") if it.get("clubName") else ([], False)
    if clubs:
        if r["status"] != "found": r = {"status": "found", "qid": qid, "title": name, "currentClub": "", "loan": False, "retired": False}
        r["seasonClubs"] = clubs; r["seasonLoan"] = loan
    return r


def main():
    out_path = sys.argv[1]; items = []
    for p in sys.argv[2:]: items += json.load(open(p, encoding="utf-8"))
    nsh, sh = int(os.environ.get("NSHARDS", "1")), int(os.environ.get("SHARD", "0"))
    items = [i for i in items if zlib.crc32((i.get("club") or "").encode()) % nsh == sh]       # un club = un lot (cache des articles de saison)
    items.sort(key=lambda i: (i.get("club") or "", i["id"]))
    budget = float(os.environ.get("BUDGET_MIN", "36")) * 60; res = {}
    seed = {}
    if os.environ.get("SEED") and os.path.exists(os.environ["SEED"]):
        seed = {k: v for k, v in json.load(open(os.environ["SEED"], encoding="utf-8")).items() if v.get("status") in ("found", "notfound")}
    signal.signal(signal.SIGALRM, alarm)
    for n, it in enumerate(items):
        if it["id"] in seed: res[it["id"]] = seed[it["id"]]; continue
        if time.time() - F.START > budget: res[it["id"]] = {"status": "budget"}; continue
        signal.alarm(150)
        try: res[it["id"]] = resolve(it)
        except F.Hang: res[it["id"]] = {"status": "error"}
        except Exception as ex: res[it["id"]] = {"status": "error", "error": str(ex)[:80]}
        finally: signal.alarm(0)
        if n % 20 == 0:
            sys.stderr.write("%d/%d\n" % (n, len(items))); json.dump(res, open(out_path, "w", encoding="utf-8"), ensure_ascii=False)
    json.dump(res, open(out_path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    sys.stderr.write("%d trouves sur %d\n" % (sum(1 for r in res.values() if r.get("status") == "found"), len(items)))


main()
