#!/usr/bin/env python3
"""Audit des effectifs de la base contre Wikidata (CC0, propriete P54 « membre de l'equipe de sport »).

Usage : audit_squads.py <database.json> -o <audit.json> [-r <rapport.md>] [--as-of AAAA-MM-JJ] [--limit N]

Chaque joueur avec date de naissance est retrouve dans Wikidata par libelle (ou alias) anglais et date de naissance exacts (footballeur, Q937857) ;
le QID d'un club du jeu est le club P54 actuel le plus frequent (>= 3 joueurs) parmi ses joueurs. Pour chaque joueur, les appartenances P54 actuelles (sans fin, ou fin posterieure a la date du
releve ; equipes nationales et de jeunes ecartees) sont comparees au club de la base :
  ok       le club de la base fait partie des clubs actuels ;
  moved    un autre club du jeu est actuel (et plus recent) : transfert reel a appliquer ;
  free     toutes les appartenances sont terminees (libre) ;
  abroad   le joueur est actuellement dans un club hors du jeu (applique : il quitte son club et rejoint les libres) ;
  unknown  aucune appartenance P54.
Rien n'est invente : « moved » (club du jeu atteste, debut >= --moved-since), « free » (fin explicite du club de la base) et « abroad » (club hors jeu atteste) sont appliques ; les autres verdicts sont seulement signales."""
import argparse, collections, datetime, json, re, sys, time, urllib.parse, urllib.request

ENDPOINT = "https://query.wikidata.org/sparql"
UA = "TouchlineOpenData/1.0 (personal project; https://github.com/TheNaldoX/touchline)"
SKIP_TEAM = re.compile(r"national|olympic|\bU-?\d{2}\b|under-?\d{2}|youth|\bselection\b|selecci", re.I)
BATCH = 40
PAUSE = 1.2

def esc(t):
    return t.replace("\\", "\\\\").replace('"', '\\"')

XSD = "<http://www.w3.org/2001/XMLSchema#date>"

def build_query(rows):
    """rows : [(id du jeu, nom, date de naissance AAAA-MM-JJ)] -> appartenances P54 des footballeurs de meme libelle (ou alias) et meme naissance."""
    values = " ".join('("%s" "%s"@en "%s"^^%s)' % (esc(pid), esc(name), dob, XSD) for pid, name, dob in rows)
    return """SELECT ?pid ?q ?club ?clubLabel ?start ?end WHERE {
  VALUES (?pid ?name ?dobv) { %s }
  ?q (rdfs:label|skos:altLabel) ?name; wdt:P569 ?dob; wdt:P106 wd:Q937857.
  FILTER(%s(?dob)=?dobv)
  ?q p:P54 ?m. ?m ps:P54 ?club.
  OPTIONAL { ?m pq:P580 ?start } OPTIONAL { ?m pq:P582 ?end }
  SERVICE wikibase:label { bd:serviceParam wikibase:language "en". }
}""" % (values, XSD)

def qid_of(uri):
    return uri.rsplit("/", 1)[-1] if uri else ""

def parse_bindings(bindings):
    """-> {id du jeu: [ {club, label, start, end} ]}"""
    out = collections.defaultdict(list)
    for b in bindings:
        q = b.get("pid", {}).get("value", "")
        club = qid_of(b.get("club", {}).get("value", ""))
        label = b.get("clubLabel", {}).get("value", "")
        if not q or not club or SKIP_TEAM.search(label):
            continue
        out[q].append({"club": club, "label": label, "start": b.get("start", {}).get("value", "")[:10], "end": b.get("end", {}).get("value", "")[:10]})
    return out

def current(memberships, as_of):
    """Appartenances actuelles : sans fin, ou fin posterieure a la date du releve."""
    return [m for m in memberships if not m["end"] or m["end"] > as_of]

def club_qids(players, memberships, as_of):
    """QID Wikidata de chaque club du jeu : club P54 le plus frequent parmi ses joueurs (appartenances sans fin, ou terminees depuis moins de 18 mois) ;
    un QID n'est attribue qu'au club du jeu qui le compte le plus."""
    cutoff = (datetime.date.fromisoformat(as_of) - datetime.timedelta(days=548)).isoformat()
    votes = collections.defaultdict(collections.Counter)
    for p in players:
        for m in memberships.get(p["id"], []):
            if not m["end"] or m["end"] >= cutoff:
                votes[p["team"]][m["club"]] += 1
    best = {}
    for team, c in votes.items():
        q, n = c.most_common(1)[0]
        if n >= 3 and (q not in best or n > best[q][1]):
            best[q] = (team, n)
    return {team: q for q, (team, n) in best.items()}

def verdict(player, memberships, game_clubs, as_of, moved_since):
    """game_clubs : {qid club Wikidata -> id club du jeu}. Renvoie (verdict, cible, detail)."""
    if not memberships:
        return "unknown", None, ""
    now = current(memberships, as_of)
    own = next((q for q, t in game_clubs.items() if t == player["team"]), None)
    if own is None:
        return "noclub", None, "club de la base sans identifiant Wikidata fiable"
    if own and any(m["club"] == own for m in now):
        return "ok", None, ""
    own_ended = any(m["club"] == own and m["end"] and m["end"] <= as_of for m in memberships)
    if now:
        targets = sorted((m for m in now if m["club"] in game_clubs), key=lambda m: m["start"] or "0000", reverse=True)
        if targets:
            m = targets[0]
            if m["start"] >= moved_since and (own_ended or not any(x["club"] == own for x in memberships)):
                return "moved", game_clubs[m["club"]], m["label"] + " depuis " + (m["start"] or "?")
            return "conflict", game_clubs[m["club"]], "debut ancien ou club d'origine non termine : " + m["label"]
        if own_ended:
            return "abroad", None, ", ".join(sorted({m["label"] for m in now}))
        return "unclear", None, "club actuel hors jeu mais appartenance au club de la base non terminee : " + ", ".join(sorted({m["label"] for m in now}))
    if own_ended:
        return "free", None, "fin " + max(m["end"] for m in memberships if m["club"] == own and m["end"])
    return "unclear", None, "toutes les appartenances sont terminees mais pas celle du club de la base"

def run_query(query, failures):
    req = urllib.request.Request(ENDPOINT, data=urllib.parse.urlencode({"query": query}).encode(), headers={"User-Agent": UA, "Accept": "application/sparql-results+json"})
    for attempt in range(5):
        try:
            with urllib.request.urlopen(req, timeout=120) as r:
                return json.load(r)["results"]["bindings"]
        except Exception as e:
            failures.append(str(e)[:80]);time.sleep(10 * (attempt + 1))
    return []

def main():
    ap = argparse.ArgumentParser();ap.add_argument("db")
    ap.add_argument("-o", required=True);ap.add_argument("-r");ap.add_argument("--as-of", default=datetime.date.today().isoformat())
    ap.add_argument("--debug-team", default="", help="ids de clubs du jeu dont les appartenances sont detaillees dans le rapport (separes par des virgules)")
    ap.add_argument("--moved-since", default="2025-06-01");ap.add_argument("--limit", type=int, default=0)
    a = ap.parse_args()
    db = json.load(open(a.db, encoding="utf-8"))
    players = [p for p in db["players"] if p.get("birthDate") and p.get("name") and re.fullmatch(r"\d{4}-\d{2}-\d{2}", p["birthDate"][:10])
               and p["team"] not in ("free", "retired") and not p["team"].startswith("academy-")]
    if a.limit:
        players = players[:a.limit]
    print("joueurs interroges :", len(players), flush=True)
    failures, memberships = [], collections.defaultdict(list)
    rows = [(p["id"], p["name"], p["birthDate"][:10]) for p in players]
    for i in range(0, len(rows), BATCH):
        for pid, ms in parse_bindings(run_query(build_query(rows[i:i + BATCH]), failures)).items():
            memberships[pid].extend(ms)
        if (i // BATCH) % 10 == 0:
            print("lot", i // BATCH, "/", len(rows) // BATCH, "trouves", len(memberships), "echecs", len(failures), flush=True)
        time.sleep(PAUSE)
    game = {q: t for t, q in club_qids(players, memberships, a.as_of).items()}
    print("joueurs retrouves :", len(memberships), "clubs identifies :", len(game), flush=True)
    result = []
    for p in players:
        ms = memberships.get(p["id"], [])
        v, target, detail = verdict(p, ms, game, a.as_of, a.moved_since)
        if v != "unknown":
            result.append({"id": p["id"], "name": p["name"], "team": p["team"], "verdict": v, "target": target, "detail": detail})
    json.dump({"asOf": a.as_of, "failures": len(failures), "matched": len(memberships), "results": result}, open(a.o, "w", encoding="utf-8"), ensure_ascii=False)
    count = collections.Counter(r["verdict"] for r in result)
    lines = ["# Audit des effectifs (Wikidata P54, CC0) au " + a.as_of, "", "Joueurs interroges %d, retrouves %d." % (len(players), len(memberships)),
             "Verdicts : " + ", ".join("%s %d" % kv for kv in sorted(count.items())), "Appels echoues : %d" % len(failures), ""]
    clubs = {c["id"]: c["name"] for c in db["clubs"]}
    known = set(game.values());sizes = collections.Counter(p["team"] for p in players)
    lines += ["## Clubs sans QID fiable (%d clubs de >= 11 joueurs)" % sum(1 for t, n in sizes.items() if n >= 11 and t not in known), ""]
    lines += ["- %s (%d joueurs)" % (clubs.get(t, t), n) for t, n in sizes.most_common() if n >= 11 and t not in known][:300] + [""]
    for t in [x for x in a.debug_team.split(",") if x]:
        lines += ["## Detail " + clubs.get(t, t), ""]
        votes = collections.Counter(m["club"] + " " + m["label"] for p in players if p["team"] == t for m in memberships.get(p["id"], []) if not m["end"] or m["end"] >= "2025-07-01")
        lines += ["Clubs les plus frequents : " + "; ".join("%s x%d" % kv for kv in votes.most_common(5)), ""]
        for p in players:
            if p["team"] == t:
                lines.append("- %s : %s" % (p["name"], " | ".join("%s %s>%s" % (m["label"], m["start"], m["end"]) for m in memberships.get(p["id"], [])) or "aucune correspondance"))
        lines.append("")
    for kind in ("moved", "free", "abroad", "conflict", "unclear", "noclub"):
        rows_k = [r for r in result if r["verdict"] == kind]
        lines += ["## " + kind + " (%d)" % len(rows_k), ""] + ["- %s (%s) -> %s %s" % (r["name"], clubs.get(r["team"], r["team"]), clubs.get(r["target"], r["target"] or ""), r["detail"]) for r in rows_k[:600]] + [""]
    text = "\n".join(lines)
    if a.r:
        open(a.r, "w", encoding="utf-8").write(text)
    print(text[:3000])

if __name__ == "__main__":
    main()
