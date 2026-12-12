#!/usr/bin/env python3
"""Reduit transfer_history.csv et player_performances.csv (Transfermarkt, salimt/football-datasets) aux joueurs du jeu.

Usage : build_career_history.py <database.json> <transfer_history.csv> <player_performances.csv> <sortie.json.gz>

Sortie (gzip, JSON compact) :
  {"v":1,"source":...,"players":{"<tmId>":{"t":[[date,de,vers,frais,type],...],"s":[[saison,club,matchs,buts,passes,minutes],...]}}}
- t : transferts triés par date (frais en euros, 0 = libre ou inconnu ; type : Transfer, Loan, ...).
- s : une ligne par saison et club (toutes compétitions cumulées) ; matchs = apparitions sur le terrain (nb_on_pitch).
  Les lignes d'équipes nationales sont écartées : seuls les clubs présents dans les transferts du joueur sont gardés
  (tous les clubs si le joueur n'a aucun transfert).
"""
import csv, gzip, json, sys, datetime

def ids_in_game(path):
    with open(path, encoding="utf-8") as f:
        db = json.load(f)
    return {p["tmId"] for p in db["players"] if p.get("tmId")}

def num(v):
    try:
        return int(float(v))
    except (TypeError, ValueError):
        return 0

def main(db, tf, pf, out):
    ids = ids_in_game(db)
    print("joueurs du jeu avec identifiant Transfermarkt :", len(ids))
    players = {}
    allowed = {}
    with open(tf, encoding="utf-8", newline="") as f:
        r = csv.DictReader(f)
        need = {"player_id", "transfer_date", "from_team_id", "from_team_name", "to_team_id", "to_team_name", "transfer_type", "transfer_fee"}
        if not need <= set(r.fieldnames or []):
            sys.exit("colonnes inattendues dans transfer_history : %s" % r.fieldnames)
        n = 0
        for d in r:
            pid = d["player_id"]
            if pid not in ids:
                continue
            n += 1
            players.setdefault(pid, {"t": [], "s": []})["t"].append([d["transfer_date"], d["from_team_name"], d["to_team_name"], num(d["transfer_fee"]), d["transfer_type"]])
            allowed.setdefault(pid, set()).update((d["from_team_id"], d["to_team_id"]))
    print("transferts gardés :", n)
    agg = {}
    with open(pf, encoding="utf-8", newline="") as f:
        r = csv.DictReader(f)
        need = {"player_id", "season_name", "team_id", "team_name", "nb_on_pitch", "goals", "assists", "minutes_played"}
        if not need <= set(r.fieldnames or []):
            sys.exit("colonnes inattendues dans player_performances : %s" % r.fieldnames)
        n = 0
        for d in r:
            pid = d["player_id"]
            if pid not in ids:
                continue
            ok = allowed.get(pid)
            if ok and d["team_id"] not in ok:
                continue
            n += 1
            k = (pid, d["season_name"], d["team_id"])
            a = agg.setdefault(k, [d["team_name"], 0, 0, 0, 0])
            a[1] += num(d["nb_on_pitch"]); a[2] += num(d["goals"]); a[3] += num(d["assists"]); a[4] += num(d["minutes_played"])
    print("lignes de performances gardées :", n, "-> saisons-clubs", len(agg))
    for (pid, season, _), a in agg.items():
        players.setdefault(pid, {"t": [], "s": []})["s"].append([season, a[0], a[1], a[2], a[3], a[4]])
    def season_key(s):
        y = int(s[:2]) if s[:2].isdigit() else 0
        return (y + 1900) if y >= 50 else (y + 2000)
    for p in players.values():
        p["t"].sort(key=lambda x: x[0])
        p["s"].sort(key=lambda x: (season_key(x[0]), x[1]))
    doc = {"v": 1, "source": "Transfermarkt (jeu de données salimt/football-datasets)", "generated": datetime.date.today().isoformat(), "players": players}
    with gzip.open(out, "wt", encoding="utf-8", compresslevel=9) as f:
        json.dump(doc, f, ensure_ascii=False, separators=(",", ":"))
    print("joueurs avec historique :", len(players))

if __name__ == "__main__":
    main(*sys.argv[1:5])
