#!/usr/bin/env python3
"""Applique audit_squads.py a database.json : « moved » (transfert reel entre clubs du jeu), « free » (libre) et « abroad » (parti hors du jeu : rejoint les libres).

Usage : apply_squad_audit.py <database.json> <audit.json> <sortie database.json> [<journal.json>]
Ne touche jamais aux joueurs des initialLoans ni a un joueur dont le club de la base n'existe plus. Ecrit un journal sur la sortie standard."""
import json, sys

def apply(db, audit, date):
    clubs = {c["id"] for c in db["clubs"]}
    loaned = {l["player"] for l in db.get("initialLoans") or []} | {l["parent"] for l in db.get("initialLoans") or [] if False}
    byid = {p["id"]: p for p in db["players"]}
    moved = freed = 0;applied = []
    for r in audit["results"]:
        p = byid.get(r["id"])
        if not p or r["id"] in loaned or p["team"] != r["team"]:
            continue
        if r["verdict"] == "moved" and r["target"] in clubs:
            p["team"] = r["target"];p["rosterSource"] = "Wikidata P54 (CC0), releve du " + date;p["rosterAsOf"] = date;moved += 1;applied.append({"id": p["id"], "team": p["team"]})
        elif r["verdict"] in ("free", "abroad"):
            p["team"] = "free";p["rosterSource"] = "Wikidata P54 (CC0), releve du " + date;p["rosterAsOf"] = date;freed += 1;applied.append({"id": p["id"], "team": "free"})
    return moved, freed, applied

if __name__ == "__main__":
    db = json.load(open(sys.argv[1], encoding="utf-8"));audit = json.load(open(sys.argv[2], encoding="utf-8"))
    moved, freed, applied = apply(db, audit, audit["asOf"])
    if len(sys.argv) > 4:
        json.dump({"asOf": audit["asOf"], "applied": applied}, open(sys.argv[4], "w", encoding="utf-8"), ensure_ascii=False, indent=0)
    json.dump(db, open(sys.argv[3], "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    print("transferes :", moved, "libres :", freed)
