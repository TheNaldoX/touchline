#!/usr/bin/env python3
"""Fusionne les lots de wikipedia-squads (un fichier par lot) : merge_squads.py <sortie.json> <lot.json> ..."""
import json, sys
out = {"leagues": {}, "clubs": [], "problems": [], "incomplete": []}
for f in sys.argv[2:]:
    d = json.load(open(f, encoding="utf-8"))
    for k in ("source", "license", "fetchedAt"): out.setdefault(k, d.get(k))
    out["leagues"].update(d.get("leagues", {})); out["clubs"] += d.get("clubs", [])
    out["problems"] += d.get("problems", []); out["incomplete"] += d.get("incomplete", [])
json.dump(out, open(sys.argv[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(len(out["clubs"]), "clubs,", len(out["problems"]), "problemes,", len(out["incomplete"]), "incomplets")
