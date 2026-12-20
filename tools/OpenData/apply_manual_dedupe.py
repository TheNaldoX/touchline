#!/usr/bin/env python3
"""Retire de database.json (et de data-provenance.json) les doublons verifies a la main.
Usage : apply_manual_dedupe.py <database.json> <data-provenance.json> <manual-dedupe.json>
Format de manual-dedupe.json : {"<id retire>": {"keep": "<id garde>", "note": "...", "sources": ["url", ...]}}
Garde-fou : le joueur retire et le joueur garde doivent exister, avoir la meme date de naissance, et le joueur retire ne doit pas etre dans initialLoans.
Un identifiant deja absent est ignore (relance sans effet)."""
import json, sys

db_path, prov_path, man_path = sys.argv[1:4]
db = json.load(open(db_path, encoding="utf-8"))
man = json.load(open(man_path, encoding="utf-8"))
byid = {p["id"]: p for p in db["players"]}
drop = set()
for rid, m in man.items():
    if rid not in byid: print("deja absent :", rid); continue
    keep = byid.get(m["keep"])
    if keep is None: sys.exit("joueur garde introuvable : %s" % m["keep"])
    r = byid[rid]
    if r.get("birthDate") != keep.get("birthDate") or not r.get("birthDate"): sys.exit("dates de naissance differentes : %s / %s" % (rid, m["keep"]))
    if any(l.get("player") == rid for l in db.get("initialLoans", [])): sys.exit("le joueur retire a un pret initial : " + rid)
    drop.add(rid); print("retire %s (%s) au profit de %s (%s)" % (rid, r["name"], m["keep"], keep["name"]))
if drop:
    db["players"] = [p for p in db["players"] if p["id"] not in drop]
    json.dump(db, open(db_path, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    prov = json.load(open(prov_path, encoding="utf-8"))
    prov["players"] = [x for x in prov["players"] if x.get("id") not in drop]
    json.dump(prov, open(prov_path, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
