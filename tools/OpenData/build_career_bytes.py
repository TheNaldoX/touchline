#!/usr/bin/env python3
"""Genere Resources/Data/career-history.bytes (format v2) a partir de Transfermarkt (jeu de donnees salimt/football-datasets).

Usage : build_career_bytes.py <database.json> <player_profiles.csv> <transfer_history.csv> <player_performances.csv> <sortie.bytes>
(les CSV volumineux sont des fichiers Git LFS : https://media.githubusercontent.com/media/salimt/football-datasets/main/datalake/transfermarkt/<table>/<table>.csv ; ne jamais les committer)

Texte tabule gzip, une ligne par fait, regroupe par joueur (identifiant Transfermarkt `tmId`) :
  P<tab>tmId
  B<tab>lieu de naissance<tab>pays de naissance<tab>club de formation      (champ vide = non documente par la source ; ligne absente si les trois sont vides)
  T<tab>date<tab>de<tab>vers<tab>frais<tab>type
  S<tab>saison<tab>club<tab>matchs<tab>buts<tab>passes<tab>minutes<tab>jaunes<tab>rouges   (rouges = directs + doubles jaunes)
Les lignes d'equipes nationales sont ecartees (seuls les clubs presents dans les transferts du joueur sont gardes).

Club de formation (regle, rien d'invente) :
  1. chaine des equipes du joueur par date = [equipe de depart du premier transfert] + [equipe d'arrivee de chaque transfert] ;
     « Without Club », « Retired », « Career break », « Unknown » sont ignores ;
  2. on parcourt la chaine depuis le debut : on retient la derniere equipe de jeunes (U12-U23, Sub-15..23, Youth, Jugend, Juvenil, Junior(s), Primavera, Academy, Jeunes, Next Gen, et les abreviations tronquees de Transfermarkt : Yth., Jgd., Acad., Gio., Y, You...)
     rencontree avant la premiere equipe adulte ; le suffixe jeunes est retire (« Real Madrid U19 » -> « Real Madrid ») ;
  3. sans equipe de jeunes : l'equipe de depart du premier transfert si ce transfert a lieu a 19 ans ou moins (date de naissance du profil), sinon vide.
Les equipes reserves (« B », « II ») sont des equipes adultes : jamais retenues comme club de formation.
"""
import csv, gzip, json, re, sys, datetime

YOUTH = re.compile(r"\s*\b(U ?(1[0-9]|2[0-3])|Sub-?(1[0-9]|2[0-3])|Youth|Jugend|Juvenil|Juniors?|Primavera|Academy|Jeunes|Next Gen)\b\.?\s*$|\s+(Yth|Jgd|Acad|Gio|Giov|Y|Yo|You|Yout|J|Jug)\.?\s*$", re.I)
IGNORED = {"without club", "retired", "career break", "unknown", ""}

def num(v):
    try:
        return int(float(v))
    except (TypeError, ValueError):
        return 0

def clean(s):
    return (s or "").replace("\t", " ").replace("\n", " ").replace("\r", " ").strip()

def is_youth(n):
    return bool(YOUTH.search(n))

def strip_youth(n):
    return YOUTH.sub("", n).strip()

def season_key(s):
    y = int(s[:2]) if s[:2].isdigit() else 0
    return (y + 1900) if y >= 50 else (y + 2000)

def formation(transfers, dob):
    """transfers : [(date, from, to)] tries par date."""
    if not transfers:
        return ""
    chain = [transfers[0][1]] + [t[2] for t in transfers]
    last = None
    for team in chain:
        if team.strip().lower() in IGNORED:
            continue
        if is_youth(team):
            last = team
        else:
            break
    if last:
        return strip_youth(last)
    first = transfers[0][1]
    if first.strip().lower() in IGNORED or not dob:
        return ""
    try:
        b = datetime.date.fromisoformat(dob[:10]); t = datetime.date.fromisoformat(transfers[0][0][:10])
    except ValueError:
        return ""
    age = t.year - b.year - ((t.month, t.day) < (b.month, b.day))
    return first if age <= 19 else ""

def main(db, prof, tf, pf, out):
    with open(db, encoding="utf-8") as f:
        ids = {p["tmId"] for p in json.load(f)["players"] if p.get("tmId")}
    print("joueurs du jeu avec tmId :", len(ids))
    info = {}
    with open(prof, encoding="utf-8", newline="") as f:
        for d in csv.DictReader(f):
            if d["player_id"] in ids:
                info[d["player_id"]] = (clean(d["place_of_birth"]), clean(d["country_of_birth"]), d["date_of_birth"])
    trans = {}; allowed = {}
    with open(tf, encoding="utf-8", newline="") as f:
        for d in csv.DictReader(f):
            pid = d["player_id"]
            if pid not in ids:
                continue
            trans.setdefault(pid, []).append((d["transfer_date"], clean(d["from_team_name"]), clean(d["to_team_name"]), num(d["transfer_fee"]), clean(d["transfer_type"])))
            allowed.setdefault(pid, set()).update((d["from_team_id"], d["to_team_id"]))
    agg = {}
    with open(pf, encoding="utf-8", newline="") as f:
        for d in csv.DictReader(f):
            pid = d["player_id"]
            if pid not in ids:
                continue
            ok = allowed.get(pid)
            if ok and d["team_id"] not in ok:
                continue
            a = agg.setdefault((pid, d["season_name"], d["team_id"]), [clean(d["team_name"]), 0, 0, 0, 0, 0, 0])
            a[1] += num(d["nb_on_pitch"]); a[2] += num(d["goals"]); a[3] += num(d["assists"]); a[4] += num(d["minutes_played"])
            a[5] += num(d["yellow_cards"]); a[6] += num(d["second_yellow_cards"]) + num(d["direct_red_cards"])
    seas = {}
    for (pid, season, _), a in agg.items():
        seas.setdefault(pid, []).append((season, a))
    n_b = n_f = n_s = n_t = 0
    lines = []
    for pid in sorted(ids, key=lambda x: int(x) if x.isdigit() else 0):
        if pid not in info and pid not in trans and pid not in seas:
            continue
        place, country, dob = info.get(pid, ("", "", ""))
        ts = sorted(trans.get(pid, []), key=lambda t: t[0])
        form = formation([(t[0], t[1], t[2]) for t in ts], dob)
        lines.append("P\t" + pid)
        if place or country or form:
            lines.append("B\t%s\t%s\t%s" % (place, country, clean(form)))
            n_b += bool(place); n_f += bool(form)
        for t in ts:
            lines.append("T\t%s\t%s\t%s\t%d\t%s" % t); n_t += 1
        for season, a in sorted(seas.get(pid, []), key=lambda x: (season_key(x[0]), x[1][0])):
            lines.append("S\t%s\t%s\t%d\t%d\t%d\t%d\t%d\t%d" % (clean(season), a[0], a[1], a[2], a[3], a[4], a[5], a[6])); n_s += 1
    with gzip.open(out, "wt", encoding="utf-8", compresslevel=9, newline="\n") as f:
        f.write("\n".join(lines) + "\n")
    print("lieu de naissance : %d, club de formation : %d, transferts : %d, saisons-clubs : %d" % (n_b, n_f, n_t, n_s))

if __name__ == "__main__":
    main(*sys.argv[1:6])
