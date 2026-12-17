#!/usr/bin/env python3
"""Reprend l'enrichissement Wikidata (naissance P569, nationalite, poste, taille) d'un fichier wikipedia-squads : enrich_birthdates.py <entree.json> <sortie.json>.
Relance par paquets avec reprises ; compte les appels echoues (429...) pour que le manque de dates ne soit plus silencieux."""
import json, sys
sys.argv = [sys.argv[0]] + sys.argv[1:]
import fetch_wikipedia_squads as f
src, dst = sys.argv[1], sys.argv[2]
d = json.load(open(src, encoding="utf-8"))
def n_birth(): return sum(1 for c in d["clubs"] for p in c["players"] if p.get("birthDate"))
print("avant :", n_birth(), "dates sur", sum(len(c["players"]) for c in d["clubs"]), "joueurs", flush=True)
f.PAUSE = 0.25
for rnd in range(3):
    f.enrich(d["clubs"])
    print("passe", rnd, ":", n_birth(), "dates", flush=True)
json.dump(d, open(dst, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
