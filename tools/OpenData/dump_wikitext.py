#!/usr/bin/env python3
"""Diagnostic : ecrit le wikitext (sections Teams/Clubs, 120 premieres lignes) des articles donnes (separes par ;)."""
import json, re, sys, time, urllib.parse, urllib.request
UA = "TouchlineSquadFetcher/1.0 (https://github.com/TheNaldoX/touchline; projet personnel non commercial, lecture seule)"
out = open(sys.argv[1], "w", encoding="utf-8")
for title in sys.argv[2].split(";"):
    url = "https://en.wikipedia.org/w/api.php?" + urllib.parse.urlencode(dict(action="query", prop="revisions", rvprop="content", rvslots="main", titles=title.strip(), redirects="1", format="json", formatversion="2"))
    d = json.load(urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": UA}), timeout=60))
    pg = d["query"]["pages"][0]
    if "revisions" not in pg:
        out.write("##### %s : ABSENT\n\n" % title); continue
    t = pg["revisions"][0]["slots"]["main"]["content"]
    m = re.search(r"^={2,3}\s*(Teams|Clubs|Participating|Stadiums|Locations|Team)", t, re.M | re.I)
    s = t[m.start():] if m else t
    out.write("##### %s (%d car.) match=%s\n%s\n\n" % (title, len(t), bool(m), "\n".join(s.split("\n")[:130])))
    time.sleep(1)
