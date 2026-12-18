#!/usr/bin/env python3
"""Audit des effectifs de la base contre Wikidata (CC0, propriete P54 « membre de l'equipe de sport »).

Usage : audit_squads.py <database.json> <resolved.json> [<resolved2.json>] -o <audit.json> [-r <rapport.md>] [--as-of AAAA-MM-JJ] [--limit N]

resolved*.json (data/open-data:squads/) donnent l'identifiant Wikidata (qid) de chaque joueur du jeu retrouve ; le QID d'un club du jeu est le
P54 le plus frequent (>= 3 joueurs) parmi ses joueurs. Pour chaque joueur, les appartenances P54 actuelles (sans fin, ou fin posterieure a la date du
releve ; equipes nationales et de jeunes ecartees) sont comparees au club de la base :
  ok       le club de la base fait partie des clubs actuels ;
  moved    un autre club du jeu est actuel (et plus recent) : transfert reel a appliquer ;
  free     toutes les appartenances sont terminees (libre) ;
  abroad   le joueur est actuellement dans un club hors du jeu (signale, non applique) ;
  unknown  aucune appartenance P54.
Rien n'est invente : seuls les verdicts « moved » (club du jeu atteste, debut >= --moved-since) et « free » (fin explicite du club de la base) sont appliques."""
import argparse, collections, datetime, json, re, sys, time, urllib.parse, urllib.request

ENDPOINT = "https://query.wikidata.org/sparql"
UA = "TouchlineOpenData/1.0 (personal project; https://github.com/TheNaldoX/touchline)"
SKIP_TEAM = re.compile(r"national|olympic|\bU-?\d{2}\b|under-?\d{2}|youth|\bselection\b|selecci", re.I)
BATCH = 120
PAUSE = 1.2

def build_query(qids):
    return """SELECT ?q ?club ?clubLabel ?start ?end WHERE {
  VALUES ?q { %s }
  ?q p:P54 ?m. ?m ps:P54 ?club.
  OPTIONAL { ?m pq:P580 ?start } OPTIONAL { ?m pq:P582 ?end }
  SERVICE wikibase:label { bd:serviceParam wikibase:language "en". }
}""" % " ".join("wd:" + q for q in qids)

def qid_of(uri):
    return uri.rsplit("/", 1)[-1] if uri else ""

def parse_bindings(bindings):
    """-> {qid: [ {club, label, start, end} ]}"""
    out = collections.defaultdict(list)
    for b in bindings:
        q = qid_of(b.get("q", {}).get("value", ""))
        club = qid_of(b.get("club", {}).get("value", ""))
        label = b.get("clubLabel", {}).get("value", "")
        if not q or not club or SKIP_TEAM.search(label):
            continue
        out[q].append({"club": club, "label": label, "start": b.get("start", {}).get("value", "")[:10], "end": b.get("end", {}).get("value", "")[:10]})
    return out

def current(memberships, as_of):
    """Appartenances actuelles : sans fin, ou fin posterieure a la date du releve."""
    return [m for m in memberships if not m["end"] or m["end"] > as_of]

def club_qids(players, qid_by_player):
    votes = collections.defaultdict(collections.Counter)
    for p in players:
        info = qid_by_player.get(p["id"])
        if info and info.get("p54Qid"):
            votes[p["team"]][info["p54Qid"]] += 1
    return {team: c.most_common(1)[0][0] for team, c in votes.items() if c.most_common(1)[0][1] >= 3}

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
    if now:
        targets = sorted((m for m in now if m["club"] in game_clubs), key=lambda m: m["start"] or "0000", reverse=True)
        if targets:
            m = targets[0]
            if m["start"] >= moved_since:
                return "moved", game_clubs[m["club"]], m["label"] + " depuis " + (m["start"] or "?")
            return "conflict", game_clubs[m["club"]], "debut ancien : " + m["label"]
        return "abroad", None, ", ".join(sorted({m["label"] for m in now}))
    ended = [m for m in memberships if own and m["club"] == own and m["end"]]
    if ended:
        return "free", None, "fin " + max(m["end"] for m in ended)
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
    ap = argparse.ArgumentParser();ap.add_argument("db");ap.add_argument("resolved", nargs="+")
    ap.add_argument("-o", required=True);ap.add_argument("-r");ap.add_argument("--as-of", default=datetime.date.today().isoformat())
    ap.add_argument("--moved-since", default="2025-06-01");ap.add_argument("--limit", type=int, default=0)
    a = ap.parse_args()
    db = json.load(open(a.db, encoding="utf-8"))
    info = {}
    for path in a.resolved:
        for k, v in json.load(open(path, encoding="utf-8")).items():
            if v.get("status") == "found" and v.get("qid"):
                info[k] = v
    players = [p for p in db["players"] if p["id"] in info and p["team"] not in ("free", "retired") and not p["team"].startswith("academy-")]
    if a.limit:
        players = players[:a.limit]
    game = {q: t for t, q in club_qids(db["players"], info).items()}
    print("joueurs avec QID :", len(players), "clubs identifies :", len(game), flush=True)
    failures, memberships = [], collections.defaultdict(list)
    qids = sorted({info[p["id"]]["qid"] for p in players})
    for i in range(0, len(qids), BATCH):
        for q, ms in parse_bindings(run_query(build_query(qids[i:i + BATCH]), failures)).items():
            memberships[q].extend(ms)
        if (i // BATCH) % 10 == 0:
            print("lot", i // BATCH, "/", len(qids) // BATCH, "echecs", len(failures), flush=True)
        time.sleep(PAUSE)
    result = []
    for p in players:
        v, target, detail = verdict(p, memberships.get(info[p["id"]]["qid"], []), game, a.as_of, a.moved_since)
        result.append({"id": p["id"], "name": p["name"], "team": p["team"], "verdict": v, "target": target, "detail": detail})
    json.dump({"asOf": a.as_of, "failures": len(failures), "results": result}, open(a.o, "w", encoding="utf-8"), ensure_ascii=False)
    count = collections.Counter(r["verdict"] for r in result)
    lines = ["# Audit des effectifs (Wikidata P54, CC0) au " + a.as_of, "", "Verdicts : " + ", ".join("%s %d" % kv for kv in sorted(count.items())), "Appels echoues : %d" % len(failures), ""]
    clubs = {c["id"]: c["name"] for c in db["clubs"]}
    for kind in ("moved", "free", "abroad", "conflict", "unclear", "noclub"):
        rows = [r for r in result if r["verdict"] == kind]
        lines += ["## " + kind + " (%d)" % len(rows), ""] + ["- %s (%s) -> %s %s" % (r["name"], clubs.get(r["team"], r["team"]), clubs.get(r["target"], r["target"] or ""), r["detail"]) for r in rows[:400]] + [""]
    text = "\n".join(lines)
    if a.r:
        open(a.r, "w", encoding="utf-8").write(text)
    print(text[:3000])

if __name__ == "__main__":
    main()
