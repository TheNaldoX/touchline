#!/usr/bin/env python3
"""Stades des clubs depuis Wikidata (CC0) : club (P31 club de football) -> stade actuel (P115, sans date de fin) -> capacite (P1083).
Une requete par pays (resolu par son libelle anglais). Sortie : un JSON {pays: [{club, label, aliases, venue, venueLabel, cap}]}.
Aucune donnee EA, Transfermarkt ou Football Manager. Usage : fetch_stadiums.py out.json"""
import json, sys, time, urllib.request, urllib.parse, urllib.error
UA = "TouchlineOpenData/0.1 (https://github.com/TheNaldoX/touchline; personal offline football manager game) python-urllib"
SPARQL = "https://query.wikidata.org/sparql"
# Pays des championnats du jeu sans stade documente, et des clubs ajoutes (docs/open-data.md).
COUNTRIES = ["Germany", "Sweden", "Norway", "Poland", "Denmark", "Romania", "South Korea", "India", "Ireland", "Greece", "Bulgaria", "Ukraine",
             "Azerbaijan", "Finland", "Cyprus", "Thailand", "United Arab Emirates", "Bolivia", "Paraguay", "Venezuela", "United States", "Argentina",
             "Brazil", "Colombia", "Mexico", "Saudi Arabia", "Peru", "Chile", "Uruguay", "Ecuador", "South Africa", "People's Republic of China", "Japan", "Australia", "Switzerland"]
def sparql(q):
    for i in range(6):
        req = urllib.request.Request(SPARQL, data=urllib.parse.urlencode({"query": q, "format": "json"}).encode(),
                                     headers={"User-Agent": UA, "Accept": "application/sparql-results+json"})
        try:
            with urllib.request.urlopen(req, timeout=120) as r: return json.loads(r.read())["results"]["bindings"]
        except urllib.error.HTTPError as e:
            wait = int(e.headers.get("Retry-After", "0") or 0) or 15 * (i + 1); print("retry", e.code, wait, flush=True); time.sleep(wait)
        except Exception as e:
            print("retry", e, flush=True); time.sleep(15 * (i + 1))
    return None
Q = """SELECT ?club ?label ?venue ?venueLabel ?cap (GROUP_CONCAT(DISTINCT ?alt; separator="|") AS ?aliases) WHERE {
  ?country wdt:P31 ?ctype; rdfs:label "%s"@en. FILTER(?ctype IN (wd:Q3624078, wd:Q6256))
  ?club wdt:P31 wd:Q476028; wdt:P17 ?country; p:P115 ?st. ?st ps:P115 ?venue. FILTER NOT EXISTS { ?st pq:P582 ?end }
  ?club rdfs:label ?label FILTER(lang(?label)="en")
  ?venue rdfs:label ?venueLabel FILTER(lang(?venueLabel)="en")
  OPTIONAL { ?venue wdt:P1083 ?cap }
  OPTIONAL { { ?club skos:altLabel ?alt } UNION { ?club rdfs:label ?alt } FILTER(lang(?alt) IN ("en","fr","de","es","pt","pl","sv","da","nb","ro","fi","el","bg","uk","az","th","ko","ja")) }
} GROUP BY ?club ?label ?venue ?venueLabel ?cap"""
out = {}
for c in COUNTRIES:
    rows = sparql(Q % c)
    if rows is None: print("echec", c, flush=True); continue
    out[c] = [{"club": r["club"]["value"].rsplit("/", 1)[-1], "label": r["label"]["value"], "aliases": "|".join(sorted(set(a for a in r.get("aliases", {}).get("value", "").split("|") if a and a != r["label"]["value"]))),
               "venue": r["venue"]["value"].rsplit("/", 1)[-1], "venueLabel": r["venueLabel"]["value"], "cap": int(float(r["cap"]["value"])) if "cap" in r else 0} for r in rows]
    print(c, len(rows), "lignes", sum(1 for x in out[c] if x["cap"] > 0), "avec capacite", flush=True)
    time.sleep(2)
json.dump(out, open(sys.argv[1], "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
