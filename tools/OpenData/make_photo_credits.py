#!/usr/bin/env python3
"""Genere docs/PHOTO_CREDITS.md (auteur, licence, page Commons de chaque photo) depuis photos-index.txt.
Usage : make_photo_credits.py <photos-index.txt> <docs/PHOTO_CREDITS.md>"""
import sys, urllib.parse


def main(index, out):
    seen, rows = set(), []
    for line in open(index, encoding="utf-8"):
        f = line.rstrip("\n").split("\t")
        if f[0] not in ("P", "S", "C") or len(f) < 9 or f[8] in seen:
            continue
        seen.add(f[8])
        label = f[9] if len(f) > 9 else ""
        rows.append((f[6].lower(), f[8], f[6], f[7], label))
    rows.sort()
    with open(out, "w", encoding="utf-8", newline="\n") as o:
        o.write("# Credits des photos\n\nPhotos de Wikimedia Commons, licences libres (CC0, domaine public, CC BY, CC BY-SA), redimensionnees et recadrees. "
                "Genere par `tools/OpenData/make_photo_credits.py` depuis `Resources/Data/photos-index.txt`.\n\n| Auteur | Licence | Fichier | Lieu |\n|---|---|---|---|\n")
        for _, title, author, lic, label in rows:
            url = "https://commons.wikimedia.org/wiki/File:" + urllib.parse.quote(title.replace(" ", "_"), safe="")
            o.write("| %s | %s | [%s](%s) | %s |\n" % (author.replace("|", "/"), lic, title.replace("|", "/").replace("[", "(").replace("]", ")"), url, label.replace("|", "/")))
    print(len(rows), "credits")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
