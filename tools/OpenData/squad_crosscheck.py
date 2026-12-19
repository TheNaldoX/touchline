#!/usr/bin/env python3
"""Controle croise des effectifs de la base avec les pages d'effectif Wikipedia (en, fr et langue native), sans QID de club.

Usage : squad_crosscheck.py <database.json> <wikipedia-squads.json> -o <audit.json> [-r <rapport.md>] [--as-of AAAA-MM-JJ]

1. Chaque page de club est rattachee a un club du jeu par ses joueurs : le club de la base qui compte le plus de joueurs de la liste (>= 6 et >= 40 %).
2. Un joueur de la base est « liste » par une source si son nom normalise (ou nom de famille + prenom) ou sa date de naissance + nom de famille figure dans la liste.
3. Regle a deux sources : un joueur est retire de son club seulement si
   - il est absent de la liste d'une source plus recente que sa derniere mention ET figure dans les transferts 2026-27 du club (liens de la section
     « Transferts » de la page de saison), c.-a-d. deux sources concordantes (liste d'effectif + page de transferts) ; ou
   - il est absent de toutes les listes d'au moins deux langues du club (deux sources) alors qu'une autre liste de club du jeu le contient (transfert).
   Destination : le club du jeu dont une liste contient un joueur de meme nom de famille ET de meme date de naissance ; sinon libre.
4. Arrivants : joueur liste par au moins une source d'un club du jeu mais present dans la base dans un autre club (transfert) ou absent (a creer)."""
import argparse, collections, datetime, json, re, unicodedata

def norm(name):
    s = unicodedata.normalize("NFKD", name or "")
    s = "".join(c for c in s if not unicodedata.combining(c)).lower()
    s = re.sub(r"[^a-z0-9 ]+", " ", s.replace("-", " "))
    return " ".join(s.split())

def keys(name, birth=""):
    n = norm(name);toks = n.split()
    out = {n}
    if len(toks) >= 2:
        out.add(toks[0] + " " + toks[-1]);out.add(toks[-1] + " " + toks[0])
        if birth:
            out.add(toks[-1] + "|" + birth)
    elif toks:
        out.add(toks[0])
        if birth:
            out.add(toks[0] + "|" + birth)
    return out

def entry_keys(entry):
    ks = set()
    for p in entry.get("players", []):
        ks |= keys(p.get("name", ""), p.get("birthDate", ""))
    return ks

def player_keys(p):
    return keys(p["name"], p.get("birthDate", "")[:10] if p.get("birthDate") else "")

def attach(entries, players_by_team):
    """entree -> id de club du jeu (None si pas fiable)."""
    result = {}
    for i, e in enumerate(entries):
        ks = entry_keys(e);names = [p["name"] for p in e.get("players", [])]
        votes = collections.Counter()
        for team, plist in players_by_team.items():
            n = sum(1 for p in plist if player_keys(p) & ks)
            if n:
                votes[team] = n
        if votes:
            team, n = votes.most_common(1)[0]
            if n >= 6 and n >= 0.4 * len(names):
                result[i] = team
    return result

def transfer_links(entry):
    links = set()
    for s in entry.get("seasonLinks", []):
        if "transfer" in (s.get("section", "").lower()) or s.get("section") in ("In", "Out"):
            for l in s.get("links", []):
                links |= {norm(l)}
    return links

def crosscheck(db, wiki, as_of):
    players_by_team = collections.defaultdict(list)
    for p in db["players"]:
        players_by_team[p["team"]].append(p)
    entries = [e for e in wiki["clubs"] if e.get("players")]
    team_of = attach(entries, players_by_team)
    by_team = collections.defaultdict(list)
    for i, t in team_of.items():
        by_team[t].append(entries[i])
    where = collections.defaultdict(set)   # cle -> clubs du jeu dont une liste contient le joueur
    for t, es in by_team.items():
        for e in es:
            for k in entry_keys(e):
                where[k].add(t)
    results = []
    for team, es in by_team.items():
        langs = {e.get("lang", "en") for e in es}
        listed = set()
        for e in es:
            listed |= entry_keys(e)
        links = set()
        for e in es:
            links |= transfer_links(e)
        freshest = max(es, key=lambda e: e.get("timestamp", ""))
        fresh_keys = entry_keys(freshest)
        for p in players_by_team.get(team, []):
            pk = player_keys(p)
            if pk & fresh_keys and pk & listed:
                continue
            in_links = bool(keys(p["name"]) & links) or bool(pk & links)
            birth_keys = [k for k in pk if "|" in k]
            others = set().union(*[where[k] for k in birth_keys if k in where]) - {team} if any(k in where for k in birth_keys) else set()
            absent_all = not (pk & listed)
            reason = None
            if in_links and not (pk & fresh_keys):
                reason = "absent de la liste la plus recente et cite dans les transferts"
            elif absent_all and len(langs) >= 2 and others:
                reason = "absent de toutes les listes (%s) et liste par un autre club" % "/".join(sorted(langs))
            if not reason:
                continue
            target = sorted(others)[0] if others else None
            results.append({"id": p["id"], "name": p["name"], "team": team, "verdict": "moved" if target else "free", "target": target, "detail": reason})
    return {"asOf": as_of, "clubs": len(by_team), "results": results}

def main():
    ap = argparse.ArgumentParser();ap.add_argument("db");ap.add_argument("wiki");ap.add_argument("-o", required=True);ap.add_argument("-r")
    ap.add_argument("--as-of", default=datetime.date.today().isoformat());ap.add_argument("--debug-team", default="")
    a = ap.parse_args()
    db = json.load(open(a.db, encoding="utf-8"));wiki = json.load(open(a.wiki, encoding="utf-8"))
    out = crosscheck(db, wiki, a.as_of)
    json.dump(out, open(a.o, "w", encoding="utf-8"), ensure_ascii=False)
    clubs = {c["id"]: c["name"] for c in db["clubs"]}
    c = collections.Counter(r["verdict"] for r in out["results"])
    lines = ["# Controle croise des effectifs au " + a.as_of, "", "Clubs rattaches : %d. Verdicts : %s" % (out["clubs"], ", ".join("%s %d" % kv for kv in sorted(c.items()))), ""]
    per = collections.defaultdict(list)
    for r in out["results"]:
        per[r["team"]].append(r)
    for t in sorted(per, key=lambda t: clubs.get(t, t)):
        lines.append("## " + clubs.get(t, t))
        lines += ["- %s -> %s (%s)" % (r["name"], clubs.get(r["target"], r["target"] or "libre"), r["detail"]) for r in per[t]]
    text = "\n".join(lines)
    if a.r:
        open(a.r, "w", encoding="utf-8").write(text)
    print(text[:4000])

if __name__ == "__main__":
    main()
