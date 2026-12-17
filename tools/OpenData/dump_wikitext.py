#!/usr/bin/env python3
"""Diagnostic : pour chaque article (separes par ;) liste les titres de section et les lignes name_XXX= des tableaux de classement ; si absent, recherche par prefixe."""
import json, re, sys, time, urllib.parse, urllib.request
UA = "TouchlineSquadFetcher/1.0 (https://github.com/TheNaldoX/touchline; projet personnel non commercial, lecture seule)"
def api(**p):
    p.update(format="json", formatversion="2")
    return json.load(urllib.request.urlopen(urllib.request.Request("https://en.wikipedia.org/w/api.php?" + urllib.parse.urlencode(p), headers={"User-Agent": UA}), timeout=60))
out = open(sys.argv[1], "w", encoding="utf-8")
for title in sys.argv[2].split(";"):
    title = title.strip(); time.sleep(1)
    d = api(action="query", prop="revisions", rvprop="content", rvslots="main", titles=title, redirects="1")
    pg = d["query"]["pages"][0]
    if "revisions" not in pg:
        hits = api(action="query", list="prefixsearch", pssearch=" ".join(title.split()[:3]), pslimit="8")["query"]["prefixsearch"]
        out.write("##### %s : ABSENT ; prefixes : %s\n\n" % (title, [h["title"] for h in hits])); continue
    t = pg["revisions"][0]["slots"]["main"]["content"]
    out.write("##### %s (%d car.) -> %s\n%s\n" % (title, len(t), pg["title"], re.sub(r"\s+", " ", t[:700])))
    for line in t.split("\n"):
        if re.match(r"^=+[^=].*=+\s*$", line) or re.match(r"^\s*\|?\s*(name|team)_[A-Za-z0-9]+\s*=", line) or "Sports table" in line or "#invoke:Sports" in line:
            out.write(line[:170] + "\n")
    out.write("\n")
