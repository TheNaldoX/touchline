#!/usr/bin/env python3
"""Corrections verifiees a la main, apres SquadSync (idempotent).
Usage : apply_manual_fixes.py <database.json> <data-provenance.json> <manual-moves-undo.json>
1. manual-moves-undo.json : {"<id joueur>": {"team": "<club d'origine>", ...}} remet le joueur dans son club d'origine
   (un depart se decide sur deux sources ; un deplacement fonde sur une seule liste, contredit par la liste du club d'origine, est annule).
2. Retire les joueurs crees depuis Wikipedia (id wp-*) sans date de naissance dans les clubs de recrutement seul :
   la base exige une date de naissance sourcee pour ces joueurs, et aucune date n'est inventee."""
import json, sys
db_path, prov_path, undo_path = sys.argv[1:4]
db = json.load(open(db_path, encoding="utf-8"))
undo = json.load(open(undo_path, encoding="utf-8"))
clubs = {c["id"] for c in db["clubs"]}
byid = {p["id"]: p for p in db["players"]}
for pid, m in undo.items():
    p = byid.get(pid)
    if p is None: print("absent :", pid); continue
    if m["team"] not in clubs: sys.exit("club d'origine inconnu : " + m["team"])
    if p["team"] != m["team"]: print("deplacement annule : %s %s -> %s" % (p["name"], p["team"], m["team"])); p["team"] = m["team"]
scouting = {l["id"] for l in db["leagues"] if l.get("scoutingOnly")}
world = {c["id"] for c in db["clubs"] if c["league"] in scouting}
drop = {p["id"] for p in db["players"] if p["id"].startswith("wp-") and p["team"] in world and not p.get("birthDate")}
print("sans date de naissance, retires :", len(drop))
if drop:
    db["players"] = [p for p in db["players"] if p["id"] not in drop]
    prov = json.load(open(prov_path, encoding="utf-8"))
    prov["players"] = [x for x in prov["players"] if x.get("id") not in drop]
    json.dump(prov, open(prov_path, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
json.dump(db, open(db_path, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
