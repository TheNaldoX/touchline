#!/usr/bin/env python3
"""Verification ponctuelle d'un joueur : check_player.py <QID> ["en:Titre;fr:Titre"].
Affiche les clubs Wikidata (P54) avec dates de debut et de fin, puis le debut des articles Wikipedia indiques (infobox du club actuel).
Lecture seule, une requete a la fois, agent explicite (politique d'usage des API Wikimedia)."""
import json, re, sys, time, urllib.parse, urllib.request

UA = "TouchlineSquadFetcher/1.0 (https://github.com/TheNaldoX/touchline; projet personnel non commercial, lecture seule)"

def get(url):
    time.sleep(0.5)
    req = urllib.request.Request(url, headers={"User-Agent": UA, "Accept": "application/json"})
    with urllib.request.urlopen(req, timeout=60) as r: return json.load(r)

def label(qid, cache={}):
    if qid not in cache:
        d = get("https://www.wikidata.org/w/api.php?action=wbgetentities&format=json&props=labels&languages=en&ids=" + qid)
        cache[qid] = d["entities"][qid].get("labels", {}).get("en", {}).get("value", qid)
    return cache[qid]

def time_of(q):
    v = q[0]["datavalue"]["value"]["time"] if q else ""
    return v.lstrip("+")[:10]

def main():
    qid = sys.argv[1]
    d = get("https://www.wikidata.org/w/api.php?action=wbgetentities&format=json&props=claims|labels|descriptions&ids=" + qid)["entities"][qid]
    print("== Wikidata", qid, d.get("labels", {}).get("en", {}).get("value"), "|", d.get("descriptions", {}).get("en", {}).get("value"))
    rows = []
    for c in d.get("claims", {}).get("P54", []):
        q = c.get("qualifiers", {})
        club = c["mainsnak"].get("datavalue", {}).get("value", {}).get("id")
        if club: rows.append((time_of(q.get("P580")), time_of(q.get("P582")), label(club), c.get("rank")))
    for r in sorted(rows): print("P54 debut=%s fin=%s club=%s rang=%s" % r)
    for item in [t for t in (sys.argv[2] if len(sys.argv) > 2 else "").split(";") if t.strip()]:
        lang, title = item.split(":", 1)
        j = get("https://%s.wikipedia.org/w/api.php?action=query&prop=revisions&rvprop=content|timestamp&rvslots=main&format=json&formatversion=2&redirects=1&titles=%s" % (lang, urllib.parse.quote(title)))
        pg = j["query"]["pages"][0]
        if "revisions" not in pg: print("== %s:%s absent" % (lang, title)); continue
        rev = pg["revisions"][0]; text = rev["slots"]["main"]["content"]
        print("== %s:%s revision du %s" % (lang, pg["title"], rev["timestamp"]))
        for m in re.finditer(r"^\|\s*(currentclub|clubs?\d*|years\d*|caps\d*|clubnumber|current club|club_actuel|clubactuel|numero|numéro)\s*=\s*(.*)$", text, re.M | re.I):
            print("  ", m.group(0)[:200])
        print("  intro :", re.sub(r"\s+", " ", re.sub(r"\{\{[^{}]*\}\}|<ref[^>]*>.*?</ref>|<[^>]+>|\[\[(?:[^|\]]*\|)?([^\]]*)\]\]", r"\1", text.split("\n==")[0]))[-900:])

main()
