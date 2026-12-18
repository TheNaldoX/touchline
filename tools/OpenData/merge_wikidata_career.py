#!/usr/bin/env python3
"""Ajoute les blocs « wd:<id> » de fetch_wikidata_players.py a career-history.bytes (gzip, texte tabule).

Usage : merge_wikidata_career.py <career-history.bytes> <wikidata.txt.gz> <sortie.bytes>
Une cle deja presente (tmId ou wd:) n'est jamais remplacee. Sans effet sur database.json (pas de DbCompact)."""
import gzip, sys

def read(path):
    with gzip.open(path, "rt", encoding="utf-8") as f:
        return f.read()

def keys(text):
    return {l.split("\t", 1)[1] for l in text.split("\n") if l.startswith("P\t") and "\t" in l}

def merge(base, extra):
    have = keys(base)
    blocks, current, key = [], [], None
    for line in extra.split("\n"):
        if line.startswith("P\t"):
            if current and key not in have:
                blocks.append("\n".join(current))
            current, key = [line], line.split("\t", 1)[1]
        elif line and current:
            current.append(line)
    if current and key not in have:
        blocks.append("\n".join(current))
    return base.rstrip("\n") + "\n" + "\n".join(blocks) + ("\n" if blocks else ""), len(blocks)

if __name__ == "__main__":
    base, extra = read(sys.argv[1]), read(sys.argv[2])
    merged, added = merge(base, extra)
    with gzip.open(sys.argv[3], "wt", encoding="utf-8") as f:
        f.write(merged)
    print("blocs ajoutes :", added)
