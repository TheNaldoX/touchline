#!/usr/bin/env python3
"""Palmares reel des clubs du jeu depuis Wikidata (CC0).
1. Chaque club de database.json est cherche sur Wikidata (recherche plein texte limitee aux clubs de football, P31 = Q476028),
   puis valide : meme pays (P17) et nom identique a un libelle ou a un alias, ou memes mots hors sigles, ou nom du jeu contenu
   dans celui d'un club nettement plus connu que ses homonymes (liens de sites). Un club non reconnu avec certitude n'a pas de palmares.
2. Pour les clubs reconnus : saisons de competition (P3450) dont le vainqueur (P1346) est le club. Ne sont gardees que les
   competitions officielles reconnaissables a leur nom (championnats, coupes nationales, coupes de la ligue, supercoupes, coupes
   continentales et mondiales) ; une competition nationale doit etre du pays du club. Tournois amicaux, jeunes, reserves et
   lignes incoherentes de Wikidata sont ecartes (liste dans le journal).
Aucune donnee inventee : une saison absente de Wikidata est absente du jeu. Aucune donnee EA, Transfermarkt ou Football Manager.
Usage : fetch_club_honours.py database.json out.tsv matches.tsv [--limit N]
Sortie out.tsv : clubId <TAB> QID du club <TAB> QID de la competition <TAB> nom francais <TAB> nom anglais <TAB> saisons separees par des virgules."""
import json, re, sys, time, unicodedata, urllib.request, urllib.parse, urllib.error

UA = "TouchlineOpenData/0.1 (https://github.com/TheNaldoX/touchline; personal offline football manager game) python-urllib"
API = "https://www.wikidata.org/w/api.php"
SPARQL = "https://query.wikidata.org/sparql"
FOOTBALL_CLUB = "Q476028"     # association football club
FOOTBALL = "Q2736"            # association football
LANGS = ["fr", "en", "de", "es", "it", "pt", "nl", "tr", "pl", "sv", "da", "nb", "cs", "el", "ro", "hu", "hr", "ja", "ko"]
MIN_SITELINKS = 12            # liens de sites minimaux d'un club reconnu par inclusion du nom (un homonyme local en a peu)
SITELINK_MARGIN = 1.5         # et il doit en avoir 1,5 fois plus que le suivant
STOP = set("fc cf sc ac as afc ca cd ud sd sv fk ssc us club de the calcio fsv tsv vfl vfb sk if bk ik ff og gd cs cr rc 1 and y e la le el il do da du of football futbol futebol".split())
# Pays du jeu -> libelles francais acceptes pour le pays (P17) du club sur Wikidata, sans accents ni majuscules.
COUNTRY_RAW = {"Angleterre": ["Royaume-Uni"], "Écosse": ["Royaume-Uni"], "États-Unis / Canada": ["États-Unis", "Canada"],
               "Australie / Nouvelle-Zélande": ["Australie", "Nouvelle-Zélande"], "Chine": ["République populaire de Chine", "Chine"],
               "Tchéquie": ["Tchéquie", "République tchèque"], "Irlande": ["Irlande", "République d'Irlande"], "Pays-Bas": ["Pays-Bas", "Royaume des Pays-Bas"],
               "France": ["France", "Monaco"], "Suisse": ["Suisse", "Liechtenstein"], "Espagne": ["Espagne", "Andorre"]}
NOT_SENIOR = re.compile(r"\b(women|ladies|femen\w*|f[ée]minin\w*|feminino|femminile|frauen|damen|vrouwen|kvinner|w\.?f\.?c\.?|youth|juvenil\w*|j[uú]nior\w*|juniors?|reserves?|reserva|academy|amateurs?|u-?\d\d|under[- ]\d\d|b team|futsal|beach|indoor|hallen\w*|e-?sports?|gambardella|viareggio)\b", re.I)
# Competitions officielles reconnues a leur nom francais (ou anglais quand le francais manque).
INTERNATIONAL = re.compile(r"uefa|conmebol|concacaf|\bafc\b|\bcaf\b|libertadores|sudamericana|intercontinentale|coupe du monde des clubs|ligue des champions|ligue europa|vainqueurs de coupe|intertoto|villes de foires|mercosur|merconorte|coupe mitropa|coupe latine|european cup|champions league|europa league|cup winners|club world cup|intercontinental cup", re.I)
NATIONAL_FR = re.compile(r"^(championnat d(e|u|es)\b|championnat d['’]|championnat canadien$|coupe d(e|u|es)\b.* de (football|soccer)$|coupe d['’].* de (football|soccer)$|coupe de la ligue\b|coupe de la major league soccer$|supercoupe d|troph[ée]e des champions$|ligue d['’].*division$|serie [abcd]$|.*premier league$|.*bundesliga$|major league soccer$)", re.I)
NATIONAL_EN = re.compile(r"(football championship|premier division|(first|second|third|fourth) division|premier league|super league|superliga|football league|major league soccer|primera divisi[oó]n|segunda divisi[oó]n|bundesliga|eredivisie|eerste divisie|serie [abcd]|ligue [12]|efl championship|league one|league two|allsvenskan|eliteserien|ekstraklasa|league cup|fa cup|super cup|community shield)$", re.I)
NOT_A_TITLE = re.compile(r"play-?offs?|barrages?", re.I)
# Pays disparus : leurs competitions comptent pour les clubs des pays qui en sont issus.
HISTORIC_RAW = {"Tchéquie": ["Tchécoslovaquie"], "Slovaquie": ["Tchécoslovaquie"],
                "Serbie": ["Yougoslavie", "royaume de Yougoslavie", "République fédérative socialiste de Yougoslavie", "République fédérale de Yougoslavie", "Serbie-et-Monténégro"],
                "Croatie": ["Yougoslavie", "royaume de Yougoslavie", "République fédérative socialiste de Yougoslavie"], "Slovénie": ["Yougoslavie", "République fédérative socialiste de Yougoslavie"],
                "Bosnie-Herzégovine": ["Yougoslavie", "République fédérative socialiste de Yougoslavie"],
                "Ukraine": ["Union soviétique", "Union des républiques socialistes soviétiques"], "Géorgie": ["Union soviétique", "Union des républiques socialistes soviétiques"],
                "Arménie": ["Union soviétique", "Union des républiques socialistes soviétiques"], "Azerbaïdjan": ["Union soviétique", "Union des républiques socialistes soviétiques"],
                "Kazakhstan": ["Union soviétique", "Union des républiques socialistes soviétiques"], "Lettonie": ["Union soviétique"], "Lituanie": ["Union soviétique"],
                "Allemagne": ["République démocratique allemande", "Allemagne de l'Est"]}
# Titres retires par les instances et non reattribues, que Wikidata garde au nom du club : (nom du club dans le jeu, debut du nom francais de la competition, saison).
REVOKED = {("Marseille", "championnat de france de football", "1992-93"),   # titre retire par la FFF (affaire VA-OM), non attribue
           ("Juventus", "championnat d italie de football", "2004-05")}      # titre retire (Calciopoli), non attribue

def norm(s):
    """minuscules, sans accents, tout signe remplace par une espace"""
    s = unicodedata.normalize("NFKD", s or "").encode("ascii", "ignore").decode().lower()
    return re.sub(r"[^a-z0-9]+", " ", s).strip()

def tokens(name):
    all_ = norm(name).split(); kept = [t for t in all_ if t not in STOP and len(t) > 1]
    return kept or all_

COUNTRY = {norm(k): [norm(x) for x in v] for k, v in COUNTRY_RAW.items()}
HISTORIC = {norm(k): [norm(x) for x in v] for k, v in HISTORIC_RAW.items()}

def accepted_countries(game_country):
    want = norm(game_country or ""); return COUNTRY.get(want, [want])

def name_grade(game, candidate_names):
    """3 : nom identique ; 2 : memes mots hors sigles ; 1 : mots du jeu tous presents chez le candidat ; 0 : rien."""
    g = norm(game); gt = set(tokens(game)); best = 0
    for x in candidate_names:
        if norm(x) == g: best = 3; break
        ct = set(tokens(x))
        if ct == gt: best = max(best, 2)
        elif gt and gt <= ct: best = max(best, 1)
    return best

def tok(a, b): return a == b or (len(a) >= 3 and b.startswith(a)) or (len(b) >= 3 and a.startswith(b))

def similarity(a, b):
    ta, tb = tokens(a), tokens(b)
    if not ta or not tb: return 0.0
    small, big = (ta, tb) if len(ta) <= len(tb) else (tb, ta)
    hit = sum(1 for s in small if any(tok(s, x) for x in big))
    return 0.75 * hit / len(small) + 0.25 * hit / len(big)

def fetch(url, data=None, accept="application/json"):
    for i in range(6):
        req = urllib.request.Request(url, data=data, headers={"User-Agent": UA, "Accept": accept})
        try:
            with urllib.request.urlopen(req, timeout=120) as r: return json.loads(r.read())
        except urllib.error.HTTPError as e:
            wait = int(e.headers.get("Retry-After", "0") or 0) or 15 * (i + 1); print("retry", e.code, wait, flush=True); time.sleep(min(wait, 120))
        except Exception as e:
            print("retry", e, flush=True); time.sleep(15 * (i + 1))
    return None

def api(**params):
    params.update(format="json", formatversion="2")
    return fetch(API + "?" + urllib.parse.urlencode(params))

def sparql(q):
    d = fetch(SPARQL, urllib.parse.urlencode({"query": q, "format": "json"}).encode(), "application/sparql-results+json")
    return None if d is None else d["results"]["bindings"]

def search(name):
    d = api(action="query", list="search", srsearch='%s haswbstatement:P31=%s' % (name.replace('"', " "), FOOTBALL_CLUB), srnamespace="0", srlimit="20")
    return [r["title"] for r in (d or {}).get("query", {}).get("search", []) if re.fullmatch(r"Q\d+", r.get("title", ""))]

def entities(qids, props="labels|aliases|claims|sitelinks"):
    out = {}
    for i in range(0, len(qids), 45):
        d = api(action="wbgetentities", ids="|".join(qids[i:i + 45]), props=props, languages="|".join(LANGS))
        out.update((d or {}).get("entities", {})); time.sleep(0.3)
    return out

def claim_ids(e, prop):
    out = []
    for c in (e.get("claims") or {}).get(prop, []):
        if c.get("rank") == "deprecated": continue
        v = ((c.get("mainsnak") or {}).get("datavalue") or {}).get("value")
        if isinstance(v, dict) and v.get("id"): out.append(v["id"])
    return out

def names(e):
    out = [v["value"] for v in (e.get("labels") or {}).values()]
    for lst in (e.get("aliases") or {}).values(): out += [v["value"] for v in lst]
    return out

def season_text(label, start, end, pit):
    m = re.search(r"\b(1[89]\d\d|20\d\d)(?:\s*[-–/]\s*(\d{2,4}))?", label or "")
    if m:
        first = int(m.group(1))
        if m.group(2):
            second = m.group(2); second = int(second) if len(second) == 4 else first // 100 * 100 + int(second)
            if second < first: second += 100
            if second - first == 1: return "%d-%02d" % (first, second % 100)
        return str(first)
    ys = [int(x[:4]) for x in (start, end) if x and re.match(r"\d{4}", x)]
    if len(ys) == 2 and ys[1] - ys[0] == 1: return "%d-%02d" % (ys[0], ys[1] % 100)
    if ys: return str(ys[-1])
    return pit[:4] if pit and re.match(r"\d{4}", pit) else None

def main():
    db_path, out_path, match_path = sys.argv[1:4]
    limit = int(sys.argv[sys.argv.index("--limit") + 1]) if "--limit" in sys.argv else 0
    db = json.load(open(db_path, encoding="utf-8"))
    clubs = [c for c in db["clubs"] if not c.get("reserve")]
    if limit: clubs = clubs[:limit]
    # 1. candidats par club
    cand = {}
    for n, c in enumerate(clubs):
        cand[c["id"]] = search(c["name"]); time.sleep(0.25)
        if n % 100 == 0: print("recherche", n, "/", len(clubs), flush=True)
    ent = entities(sorted({q for qs in cand.values() for q in qs}))
    country_ids = sorted({q for e in ent.values() for q in claim_ids(e, "P17")})
    country_fr = {q: norm(((e.get("labels") or {}).get("fr") or {}).get("value", "")) for q, e in entities(country_ids, "labels").items()}
    chosen, rows = {}, []; club_countries = {}
    for c in clubs:
        accepted = accepted_countries(c.get("country")); graded = []
        for q in cand[c["id"]]:
            e = ent.get(q)
            if not e or FOOTBALL_CLUB not in claim_ids(e, "P31"): continue
            label = ((e.get("labels") or {}).get("en") or (e.get("labels") or {}).get("fr") or {}).get("value", "")
            if any(NOT_SENIOR.search(x) for x in names(e)): continue
            countries = [country_fr.get(x, "") for x in claim_ids(e, "P17")]
            if not any(a and a in countries for a in accepted): continue   # pays absent ou different : jamais retenu
            grade = name_grade(c["name"], names(e))
            # a nom egal, le club dont le libelle (et non un simple alias) porte les memes mots passe devant : « Rangers » est Rangers F.C., pas Queens Park Rangers
            own = any(set(tokens(v["value"])) == set(tokens(c["name"])) for v in (e.get("labels") or {}).values())
            if grade: graded.append((grade, own, len(e.get("sitelinks") or {}), q, label))
        graded.sort(reverse=True); best = None
        if graded:
            top = graded[0]; same = [g for g in graded if g[:2] == top[:2]]
            clear = len(same) == 1 or same[0][2] >= SITELINK_MARGIN * max(1, same[1][2])
            if top[0] >= 2: best = top if clear else None
            elif top[2] >= MIN_SITELINKS and clear: best = top
        if best: rows.append((c, ((best[0], best[2]), best[3], best[4])))
        else: print("non reconnu :", c["id"], c["name"], "|", c.get("country"), "| candidats", len(cand[c["id"]]), "| proches", [(g[4], g[0], g[2]) for g in graded[:3]], flush=True)
    # un club Wikidata ne sert qu'a un club du jeu : le mieux note garde le lien
    for c, best in sorted(rows, key=lambda r: r[1][0], reverse=True):
        if best[1] in {v[1] for v in chosen.values()}: print("doublon ecarte :", c["id"], c["name"], best[1], flush=True); continue
        chosen[c["id"]] = (c, best[1], best[2], best[0])
    with open(match_path, "w", encoding="utf-8") as f:
        for cid, (c, q, label, key) in chosen.items(): f.write("\t".join([cid, c["name"], c.get("country") or "", q, label, ["", "inclus", "memes mots", "identique"][key[0]], str(key[1])]) + "\n")
    print("clubs reconnus", len(chosen), "/", len(clubs), flush=True)
    # 2. palmares
    by_q = {q: cid for cid, (c, q, label, key) in chosen.items()}; qids = sorted(by_q); honours = {}; labels = {}; english = {}
    Q = """SELECT ?club ?season ?seasonLabel ?comp ?compFr ?compEn ?start ?end ?pit ?sport ?compCountry ?finalLabel WHERE {
  VALUES ?club { %s }
  { ?season wdt:P1346 ?club; wdt:P3450 ?comp. }
  UNION
  { ?final wdt:P1346 ?club; wdt:P361 ?season. ?season wdt:P3450 ?comp. ?final rdfs:label ?finalLabel FILTER(lang(?finalLabel)="en") }
  OPTIONAL { ?season wdt:P580 ?start } OPTIONAL { ?season wdt:P582 ?end } OPTIONAL { ?season wdt:P585 ?pit }
  OPTIONAL { ?comp wdt:P641 ?sport }
  OPTIONAL { ?comp wdt:P17 ?compCountry }
  OPTIONAL { ?comp rdfs:label ?compFr FILTER(lang(?compFr)="fr") }
  OPTIONAL { ?comp rdfs:label ?compEn FILTER(lang(?compEn)="en") }
  OPTIONAL { ?season rdfs:label ?seasonLabel FILTER(lang(?seasonLabel)="en") }
}"""
    failed = 0; dropped = {}; seen_country = {}; national_comps = set()
    club_country = {q: set(claim_ids(ent[q], "P17")) for q in qids}
    # pays equivalents (Monaco en France, Canada en MLS...) : libelles francais acceptes du pays du jeu
    def same_country(cid, comp_countries, fr_label):
        game = norm(chosen[cid][0].get("country")); accepted = accepted_countries(game) + HISTORIC.get(game, [])
        if any(country_fr.get(x, "") in accepted for x in comp_countries): return True
        # pays d'accueil d'une finale ou pays absent : le nom francais de la competition nomme le pays (« Supercoupe d'Espagne de football »)
        return any(a and (" " + a + " ") in (" " + norm(fr_label) + " ") for a in accepted)
    for i in range(0, len(qids), 60):
        res = sparql(Q % " ".join("wd:" + q for q in qids[i:i + 60])); time.sleep(1.5)
        if res is None: failed += 1; print("echec lot", i, flush=True); continue
        rows_by = {}
        for r in res:
            g = lambda k: r.get(k, {}).get("value", "")
            if g("finalLabel") and (not re.search(r"\bfinals?\b", g("finalLabel"), re.I) or re.search(r"semi|quarter|play-?off|leg\b|round", g("finalLabel"), re.I)): continue   # seule la finale designe le vainqueur
            key = (g("club").rsplit("/", 1)[-1], g("season")); row = rows_by.setdefault(key, {"r": r, "countries": set(), "sports": set()})
            if g("compCountry"): row["countries"].add(g("compCountry").rsplit("/", 1)[-1])
            if g("sport"): row["sports"].add(g("sport").rsplit("/", 1)[-1])
        missing = sorted({x for row in rows_by.values() for x in row["countries"]} - set(country_fr))
        if missing: country_fr.update({q: norm(((e.get("labels") or {}).get("fr") or {}).get("value", "")) for q, e in entities(missing, "labels").items()})
        for (club_q, _), row in rows_by.items():
            r = row["r"]; g = lambda k: r.get(k, {}).get("value", ""); cid = by_q[club_q]
            comp = g("comp").rsplit("/", 1)[-1]; fr = g("compFr"); en = g("compEn"); name = fr or en
            def drop(why): dropped[(why, name or comp)] = dropped.get((why, name or comp), 0) + 1
            if not name or re.fullmatch(r"Q\d+", name): drop("sans nom"); continue
            # le nom fait foi quand il dit « football » (la Coupe de France porte un autre sport sur Wikidata)
            if row["sports"] and FOOTBALL not in row["sports"] and not re.search(r"football|soccer", fr + " " + en, re.I): drop("autre sport"); continue
            if NOT_SENIOR.search(fr) or NOT_SENIOR.search(en): drop("jeunes, reserve ou feminines"); continue
            if re.search(r"\bpetite\b", fr, re.I): drop("tournoi amical"); continue
            national = False
            if INTERNATIONAL.search(fr) or (not fr and INTERNATIONAL.search(en)): pass
            elif NOT_A_TITLE.search(fr) or NOT_A_TITLE.search(en): drop("barrages"); continue
            elif NATIONAL_FR.search(fr) or NATIONAL_EN.search(en):
                if not same_country(cid, row["countries"], fr): drop("competition d'un autre pays ou de pays inconnu"); continue
                national = True
            else: drop("competition non reconnue"); continue
            season = season_text(g("seasonLabel"), g("start"), g("end"), g("pit"))
            if not season: drop("saison sans annee"); continue
            if any(chosen[cid][0]["name"] == club_name and norm(name).startswith(start) and season == year for club_name, start, year in REVOKED): drop("titre retire"); continue
            labels[comp] = name; english[comp] = en or name; honours.setdefault((cid, comp), set()).add(season)
            if national: national_comps.add(comp)
        print("palmares", min(i + 60, len(qids)), "/", len(qids), "lignes", len(honours), flush=True)
    # Un club ne gagne qu'un championnat par saison : quand Wikidata range le meme titre sous deux competitions
    # (« Football League » et « Football League First Division »), la saison n'est gardee que sous une seule.
    CUP = re.compile(r"coupe|cup|copa|coppa|pokal|ta[cç]a|beker|puchar|troph|shield|super", re.I)
    def rank(key):
        name = labels[key[1]]; return (norm(name).startswith("championnat"), "division" in norm(name), len(honours[key]), key[1])
    by_club = {}
    for key in honours:
        # championnats nationaux seulement : une coupe d'Europe se gagne la meme saison qu'un championnat
        if key[1] in national_comps and not CUP.search(labels[key[1]]) and not CUP.search(english[key[1]]): by_club.setdefault(key[0], []).append(key)
    removed = 0
    for cid, keys in by_club.items():
        keys.sort(key=rank, reverse=True); taken = set()
        for key in keys:
            twice = honours[key] & taken; removed += len(twice); honours[key] -= twice; taken |= honours[key]
    for key in [k for k, v in honours.items() if not v]: del honours[key]
    print("saisons de championnat comptees deux fois, retirees :", removed, flush=True)
    with open(out_path, "w", encoding="utf-8") as f:
        for (cid, comp), seasons in sorted(honours.items(), key=lambda kv: (kv[0][0], -len(kv[1]), kv[0][1])):
            f.write("\t".join([cid, chosen[cid][1], comp, labels[comp].replace("\t", " "), english[comp].replace("\t", " "), ",".join(sorted(seasons))]) + "\n")
    for (why, name), n in sorted(dropped.items(), key=lambda kv: (kv[0][0], -kv[1])): print("ecarte :", why, "|", name, "|", n, flush=True)
    print("clubs avec palmares", len({k[0] for k in honours}), "lignes", len(honours), "titres", sum(len(v) for v in honours.values()), "lots en echec", failed, flush=True)
    if failed: sys.exit(1)

if __name__ == "__main__": main()
