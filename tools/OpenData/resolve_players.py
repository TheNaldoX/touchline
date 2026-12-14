#!/usr/bin/env python3
"""Ou joue maintenant chaque joueur absent des listes ? resolve_players.py <entree.json> <sortie.json>
Entree : [{"id","name","birthDate","club"}]. Wikipedia anglais (recherche, infobox : currentclub) + Wikidata (P54 sans date de fin, debut le plus recent).
Un joueur n'est identifie que si sa date de naissance Wikidata correspond (jour complet, sinon annee). CC BY-SA / CC0."""
import json, os, re, sys, time
sys.path.insert(0, os.path.dirname(__file__))
import fetch_wikipedia_squads as F

def infobox(text):
    out = {}
    for key in ("currentclub", "clubs"):
        m = re.search(r"\|\s*%s\s*=\s*([^\n]*)" % key, text or "", re.I)
        if m: out[key] = m.group(1).strip()
    return out

def main():
    items = json.load(open(sys.argv[1], encoding="utf-8")); res = {}
    seed = {}
    if len(sys.argv) > 3 and os.path.exists(sys.argv[3]):
        seed = {k: v for k, v in json.load(open(sys.argv[3], encoding="utf-8")).items() if v.get("status") in ("found", "notfound")}
    budget = float(os.environ.get("BUDGET_MIN", "34")) * 60
    for n, it in enumerate(items):
        if it["id"] in seed: res[it["id"]] = seed[it["id"]]; continue
        if time.time() - F.START > budget: res[it["id"]] = {"status": "budget"}; continue
        try:
            d = F.call(F.API, action="query", list="search", srsearch="%s footballer" % it["name"], srlimit="4", srnamespace="0")
            if d.get("_failed"): raise RuntimeError("recherche indisponible")
            hits = [h["title"] for h in d.get("query", {}).get("search", [])]
            r = {"status": "notfound"}
            if hits:
                d = F.call(F.API, action="query", prop="pageprops", ppprop="wikibase_item", titles="|".join(hits), redirects="1")
                cand = [(p["title"], p.get("pageprops", {}).get("wikibase_item")) for p in d.get("query", {}).get("pages", [])]
                cand = [c for c in cand if c[1]]
                if cand:
                    e = F.call(F.WD, action="wbgetentities", ids="|".join(q for _, q in cand), props="claims")
                    for title, q in cand:
                        ent = (e.get("entities") or {}).get(q) or {}
                        v = F.claim_value(ent, "P569")
                        if not v: continue
                        b = v["time"][1:11]; db = it.get("birthDate") or ""
                        ok = (b == db) if len(db) == 10 and not db.endswith("-00") else (b[:4] == db[:4] and len(db) >= 4)
                        if not ok: continue
                        open_st = []
                        for c in (ent.get("claims") or {}).get("P54", []):
                            if c.get("rank") == "deprecated": continue
                            qs = c.get("qualifiers") or {}
                            if "P582" in qs: continue
                            tq = ((c.get("mainsnak") or {}).get("datavalue") or {}).get("value", {}).get("id")
                            st = ((qs.get("P580") or [{}])[0].get("datavalue") or {}).get("value", {}).get("time", "+0000")[1:11]
                            if tq: open_st.append((st, tq))
                        open_st.sort(reverse=True)
                        txt, _, _ = F.wikitext(title)
                        ib = infobox(txt)
                        cur = ib.get("currentclub", "")
                        link, disp = F.link_title(cur)
                        r = {"status": "found", "qid": q, "title": title, "currentClubRaw": cur[:160], "currentClub": link or re.sub(r"[^\w .'-]", "", disp or "").strip(),
                             "loan": bool(re.search(r"loan|→", cur + ib.get("clubs", "")[-80:], re.I)), "retired": bool(re.search(r"retire", cur, re.I)),
                             "p54Qid": open_st[0][1] if open_st else None, "p54Start": open_st[0][0] if open_st else None}
                        break
            res[it["id"]] = r
        except F.Hang: res[it["id"]] = {"status": "error"}
        except Exception as ex: res[it["id"]] = {"status": "error", "error": str(ex)[:80]}
        if n % 25 == 0: sys.stderr.write("%d/%d\n" % (n, len(items)))
    qs = sorted({r["p54Qid"] for r in res.values() if r.get("p54Qid")})
    lab = {}
    for i in range(0, len(qs), 50):
        d = F.call(F.WD, action="wbgetentities", ids="|".join(qs[i:i + 50]), props="labels", languages="en")
        for k, e in (d.get("entities") or {}).items(): lab[k] = ((e.get("labels") or {}).get("en") or {}).get("value", "")
    for r in res.values():
        if r.get("p54Qid"): r["p54Club"] = lab.get(r["p54Qid"], "")
    json.dump(res, open(sys.argv[2], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    sys.stderr.write("%d resolus sur %d\n" % (sum(1 for r in res.values() if r.get("status") == "found"), len(items)))
main()
