#!/usr/bin/env python3
"""Lieu de naissance, pays et clubs (Wikidata, CC0) des joueurs sans tmId.

Usage : fetch_wikidata_players.py <database.json> <sortie.txt.gz> [limite]

Pour chaque joueur sans tmId mais avec date de naissance, une requete SPARQL groupee cherche un footballeur (Q937857) de meme libelle anglais et de meme
date de naissance (P569). Sortie au format de career-history.bytes, avec la cle « wd:<id du jeu> » a la place du tmId :
  P<tab>wd:<id>  /  B<tab>lieu<tab>pays<tab>(club de formation, vide)  /  T<tab>date<tab>de<tab>vers<tab>0<tab>Transfer
Les T sont deduits de l'ordre des debuts d'appartenance (P54, P580) ; selections nationales, jeunes et Olympiques sont ecartees. Rien n'est invente :
sans correspondance exacte (libelle + date), le joueur est ignore. Les appels echoues (429, 5xx) sont rejoues puis comptes dans le journal."""
import gzip, json, re, sys, time, urllib.parse, urllib.request

ENDPOINT = "https://query.wikidata.org/sparql"
UA = "TouchlineOpenData/1.0 (personal project; https://github.com/TheNaldoX/touchline)"
BATCH = 40
PAUSE = 1.5
SKIP_TEAM = re.compile(r"national|olympic|\bU-?\d{2}\b|under-?\d{2}|youth|\bB team\b", re.I)
XSD_DATE = "<http://www.w3.org/2001/XMLSchema#date>"

def esc(s):
    return s.replace("\\", "\\\\").replace('"', '\\"')

def build_query(rows):
    values = " ".join('("%s" "%s"@en "%s"^^%s)' % (esc(pid), esc(name), dob, XSD_DATE) for pid, name, dob in rows)
    return """SELECT ?pid ?placeLabel ?countryLabel ?clubLabel ?start WHERE {
  VALUES (?pid ?name ?dobv) { %s }
  ?q rdfs:label ?name; wdt:P569 ?dob; wdt:P106 wd:Q937857.
  FILTER(%s(?dob)=?dobv)
  OPTIONAL { ?q wdt:P19 ?place. OPTIONAL { ?place wdt:P17 ?country } }
  OPTIONAL { ?q p:P54 ?m. ?m ps:P54 ?club. OPTIONAL { ?m pq:P580 ?start } }
  SERVICE wikibase:label { bd:serviceParam wikibase:language "en". }
}""" % (values, XSD_DATE)

def clean(s):
    return (s or "").replace("\t", " ").replace("\n", " ").replace("\r", " ").strip()

def label(binding, key):
    v = binding.get(key, {}).get("value", "")
    return "" if re.fullmatch(r"Q\d+", v) or v.startswith("http") else clean(v)

def rows_to_blocks(bindings):
    """bindings SPARQL -> {pid: {place, country, clubs: {club: start}}} ; premier lieu rencontre conserve."""
    people = {}
    for b in bindings:
        pid = b.get("pid", {}).get("value")
        if not pid:
            continue
        person = people.setdefault(pid, {"place": "", "country": "", "clubs": {}})
        person["place"] = person["place"] or label(b, "placeLabel")
        person["country"] = person["country"] or label(b, "countryLabel")
        club = label(b, "clubLabel")
        if club and not SKIP_TEAM.search(club):
            start = b.get("start", {}).get("value", "")[:10]
            if club not in person["clubs"] or (start and not person["clubs"][club]):
                person["clubs"][club] = start
    return people

def render(people):
    lines = []
    for pid in sorted(people):
        person = people[pid]
        clubs = sorted(person["clubs"].items(), key=lambda kv: (kv[1] == "", kv[1], kv[0]))
        if not person["place"] and not person["country"] and not clubs:
            continue
        lines.append("P\twd:" + pid)
        if person["place"] or person["country"]:
            lines.append("B\t%s\t%s\t" % (person["place"], person["country"]))
        for i in range(1, len(clubs)):
            if clubs[i][1]:
                lines.append("T\t%s\t%s\t%s\t0\tTransfer" % (clubs[i][1], clubs[i - 1][0], clubs[i][0]))
    return lines

def run_query(query, failures):
    data = urllib.parse.urlencode({"query": query}).encode()
    req = urllib.request.Request(ENDPOINT, data=data, headers={"User-Agent": UA, "Accept": "application/sparql-results+json"})
    for attempt in range(5):
        try:
            with urllib.request.urlopen(req, timeout=120) as r:
                return json.load(r)["results"]["bindings"]
        except Exception as e:
            failures.append(str(e)[:80])
            time.sleep(10 * (attempt + 1))
    return []

def main():
    src, dst = sys.argv[1], sys.argv[2]
    limit = int(sys.argv[3]) if len(sys.argv) > 3 else 0
    players = json.load(open(src, encoding="utf-8"))["players"]
    todo = [(p["id"], p["name"], p["birthDate"][:10]) for p in players
            if not p.get("tmId") and p.get("birthDate") and re.fullmatch(r"\d{4}-\d{2}-\d{2}", p["birthDate"][:10]) and p.get("name")]
    if limit:
        todo = todo[:limit]
    print("joueurs sans tmId avec date :", len(todo), flush=True)
    failures, people = [], {}
    for i in range(0, len(todo), BATCH):
        people.update(rows_to_blocks(run_query(build_query(todo[i:i + BATCH]), failures)))
        if (i // BATCH) % 10 == 0:
            print("lot", i // BATCH, ": trouves", len(people), "echecs", len(failures), flush=True)
        time.sleep(PAUSE)
    lines = render(people)
    with gzip.open(dst, "wt", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    print("joueurs complétés :", sum(1 for l in lines if l.startswith("P\t")), "appels echoues :", len(failures))

if __name__ == "__main__":
    main()
