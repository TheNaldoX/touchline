#!/usr/bin/env python3
# Génère Resources/Data/kits-2026-27.json (tenues + partenaires réels 2026-27, texte seulement).
# Données factuelles : couleurs, motif, NOMS de l'équipementier et des sponsors (aucun logo, aucune police, aucune image).
# Sponsors et équipementiers : tableaux « Personnel and kits » de Wikipédia (consultés le 2026-12-14).
# Couleurs domicile : couleurs traditionnelles du club ("e" = estimées) ; extérieur et gardien : estimés par règle.
import json, sys, os
ASOF = "2026-12-14"
W = "https://en.wikipedia.org/wiki/2026%E2%80%9327_"
SRC = {"fra.1": W+"Ligue_1", "eng.1": W+"Premier_League", "esp.1": W+"La_Liga", "ita.1": W+"Serie_A", "ger.1": W+"Bundesliga",
       "fra.2": W+"Ligue_2", "eng.2": W+"EFL_Championship", "por.1": W+"Primeira_Liga", "ned.1": W+"Eredivisie"}
P = dict(W="#FFFFFF", K="#111111", R="#D0021B", CL="#7A263A", NV="#0B1F4B", B="#1E4FB5", SB="#6CABDD", Y="#FFD400",
         G="#1B7A3E", O="#F47A20", P="#5B2C83", GR="#8A8D91", GD="#C9A227", MB="#00529F", BR="#A50034")
# id: "ligue|motif|principale|secondaire|short|chaussettes|équipementier|sponsor maillot|sponsor manche|naming|e?"
CLUBS = """
172|fra.1|uni|W|B|W|W|Macron|X1 Xi Wang||
174|fra.1|diagonale|R|W|W|W|Mizuno|APM Monaco||
7868|fra.1|rayures|W|K|K|K|Nike|École Noir&Blanc||
6997|fra.1|uni|R|W|W|R|Adidas|Quéguiner Matériaux||
3236|fra.1|moitie|SB|NV|NV|NV|Hummel|Seafrigo||
2697|fra.1|uni|R|Y|R|R|Adidas|Hexaom|||e
175|fra.1|manches|Y|R|K|R|Adidas|Auchan||
166|fra.1|uni|R|NV|NV|R|New Balance|Boulanger||Decathlon
273|fra.1|uni|O|K|K|O|Joma|Jean Floc'h||
167|fra.1|uni|W|B|W|W|Adidas|Emirates||Groupama
176|fra.1|uni|W|SB|W|W|Puma|CMA CGM||
2502|fra.1|rayures|R|K|K|K|Kappa|Robinhood||Allianz
6851|fra.1|uni|NV|W|NV|NV|Adidas|Bahrain Victorious|||e
160|fra.1|uni|NV|R|NV|NV|Nike|Qatar Airways||
169|fra.1|uni|R|K|K|R|Puma|Samsic||
180|fra.1|uni|B|W|W|B|Adidas|Winamax||
179|fra.1|uni|P|W|W|P|Nike|Casadora||
170|fra.1|uni|B|W|W|B|Puma|Etihad Airways|||e
349|eng.1|rayures|R|K|K|K|Hummel|Vitality|MrQ|Vitality
359|eng.1|manches|R|W|W|W|Adidas|Emirates|Deel|Emirates
362|eng.1|manches|CL|SB|W|SB|Adidas|Visit Rwanda|Betano|
337|eng.1|rayures|R|W|K|R|Joma|Indeed|Cazoo|Gtech
331|eng.1|rayures|B|W|W|W|Nike|American Express|Experience Kissimmee|American Express
363|eng.1|uni|MB|W|MB|W|Nike|USDC|Sokin|
388|eng.1|uni|SB|W|W|SB|Hummel|Monzo|Geely|Coventry Building Society
384|eng.1|rayures|R|B|B|B|Macron|Temporal|CHEXX|
368|eng.1|uni|B|W|W|W|Castore|CMC Markets|Stake.com|Hill Dickinson
370|eng.1|uni|W|K|K|W|Adidas|Clickhouse|HiBob|
306|eng.1|uni|O|K|K|O|Oxen|Corendon Airlines|McVitie's|MKM
373|eng.1|uni|B|W|W|B|Umbro|Halo|Play|
357|eng.1|uni|W|Y|W|W|Adidas|Red Bull|KChat|
364|eng.1|uni|R|W|R|R|Adidas|Standard Chartered|Expedia|
382|eng.1|uni|SB|W|W|SB|Puma|Etihad Airways|OKX|Etihad
360|eng.1|uni|R|W|W|K|Adidas|Snapdragon|SumUp|
361|eng.1|rayures|K|W|K|K|Adidas|KNOX Hydrate|Noon|
393|eng.1|uni|R|W|W|R|Adidas|Marex|Bally's Intralot|
366|eng.1|rayures|R|W|K|R|Hummel||Shuffle|
367|eng.1|uni|W|NV|NV|W|Nike|AIA|Kraken|
96|esp.1|rayures|B|W|B|B|Macron|MK TIYU News|EBPay|
93|esp.1|rayures|R|W|K|K|Castore|Kutxabank||
1068|esp.1|rayures|R|W|B|R|Nike|Riyadh Air|Kraken|Riyadh Air
83|esp.1|rayures|MB|BR|MB|MB|Nike|Spotify|Midea|Spotify
85|esp.1|uni|SB|W|W|SB|Hummel|Estrella Galicia 0,0|JP Financial|
90|esp.1|rayures|B|W|B|B|Nike|Estrella Galicia 0,0||
3751|esp.1|uni|W|G|W|W|Nike|Flexicar|MGS Seguros|
88|esp.1|rayures|B|W|B|B|Kelme|Arctempus||
2922|esp.1|uni|MB|W|MB|MB|Joma|Tecnocasa|ODTY News|
1538|esp.1|rayures|BR|MB|MB|MB|Macron|Sesame HR||
99|esp.1|rayures|SB|W|B|B|Hummel|Sabor a Málaga|MGS Seguros|
97|esp.1|uni|R|NV|NV|NV|Macron|Kosner|Celer Light|
87|esp.1|uni|W|G|K|W|Austral|Eni Plenitude|MGS Seguros||e
101|esp.1|diagonale|W|R|W|W|Umbro|Digi|Griffin Core Solutions|
244|esp.1|rayures|G|W|W|G|Hummel|Gree|Drive REVEL|
86|esp.1|uni|W|GD|W|W|Adidas|Emirates|HP|
89|esp.1|rayures|B|W|W|B|Joma|Baghdadi Capital||Reale
243|esp.1|uni|W|R|W|W|Adidas|Fundación 1890||
94|esp.1|uni|W|K|K|K|Puma|TM Real Estate Group|Divina Seguros|
102|esp.1|uni|Y|B|Y|Y|Joma|Pamesa Cerámica||
105|ita.1|rayures|K|B|K|K|New Balance|Lete||New Balance
107|ita.1|rayures|BR|NV|NV|NV|Macron|Saputo|Lavoropiù|
2925|ita.1|moitie|R|NV|NV|NV|EYE Sport|Sardegna Turismo|Bet365 Scores|Unipol
2572|ita.1|uni|MB|W|W|MB|Adidas|Revolut|PokerStars News|
109|ita.1|uni|P|W|W|P|Joma|Mediacom|Bet365 Scores|
4057|ita.1|uni|Y|B|B|Y|Zeus|Banca Popolare del Frusinate|||e
3263|ita.1|moitie|BR|NV|NV|NV|Kappa|Pulsee Luce e Gas|Bet365 Scores|
110|ita.1|rayures|MB|K|K|K|Nike|Betsson.sport|BBVA|
111|ita.1|rayures|W|K|W|W|Adidas|Jeep|WhiteBIT|Allianz
112|ita.1|uni|SB|W|W|SB|Mizuno||kaiyunsports.news|
113|ita.1|rayures|Y|R|R|R|Adidas|DEGHI|Banca Popolare Pugliese||e
4007|ita.1|uni|R|W|W|R|Nike|DAZN Bet Club|ZeroPlayer|U-Power
114|ita.1|uni|SB|W|W|SB|EA7|MSC Cruises|Dongfeng|
115|ita.1|uni|W|K|W|W|Puma|Prometeon|Crédit Agricole Italia|
3997|ita.1|rayures|G|K|K|K|Puma|Mapei||Mapei
239|ita.1|uni|CL|W|W|CL|Joma|Suzuki|Fratelli Beretta|
118|ita.1|rayures|W|K|K|K|Macron|Io sono Friuli-Venezia Giulia|Bet365 Scores|Bluenergy
17530|ita.1|uni|K|O|K|K|Nocta|Cynar Spritz|PokerStars News|
103|ita.1|rayures|R|K|W|K|Puma|Emirates|MSC Cruises|
104|ita.1|uni|CL|Y|W|K|Adidas|Eurobet.live|Wizz Air|
598|ger.1|uni|R|W|W|R|Adidas|Raisin Bank|Kermi|
131|ger.1|uni|R|K|K|R|New Balance|BarmeniaGothaer|Niedax||e
132|ger.1|uni|R|W|R|R|Adidas|Telekom|Allianz|Allianz
124|ger.1|uni|Y|K|K|Y|Puma|Vodafone|Polestar|Signal Iduna
268|ger.1|uni|W|K|W|W|Puma|Reuter Gruppe|Sonepar|
125|ger.1|uni|K|R|K|K|Adidas|Indeed|Deutsche Vermögensberatung|Deutsche Bank|e
3841|ger.1|uni|W|R|W|W|Mizuno|WWK|Siegmund|WWK
122|ger.1|uni|W|R|W|W|Adidas|REWE|DEVK|RheinEnergie
127|ger.1|uni|W|R|R|NV|Adidas|HanseMerkur|Plan International|
11420|ger.1|uni|W|R|W|W|Puma|Red Bull|IC Markets|Red Bull
126|ger.1|uni|R|W|W|R|Nike|Lexware|Edeka Herzstücke|Europa-Park|e
3307|ger.1|uni|B|K|K|B|Hummel|C. Hedenkamp|Mediacom|Home Deluxe|e
10388|ger.1|uni|K|W|K|K|Nike|HYLO|Pure Steel|URSAPHARM|e
133|ger.1|uni|B|W|W|B|Adidas|Beumer Group|Blåkläder|Veltins
7911|ger.1|uni|B|W|B|B|Macron|SAP|ProMinent|PreZero
134|ger.1|uni|W|R|W|W|Jako|LBBW||MHP
137|ger.1|uni|G|W|W|G|Hummel|Matthäi|Ammerländer|
2950|ger.1|uni|R|W|W|R|Jako|Kömmerling|iDM Wärmepumpen|MEWA
3267|fra.2|uni|R|W|W|R|Decathlon|Hyundai|||e
18066|fra.2|uni|R|W|W|R|Adidas|MSC Cruises|Tissier Technique||e
7869|fra.2|uni|R|K|K|R|Jako||||e
3171|fra.2|uni|BR|NV|NV|NV|Kappa||||e
3170|fra.2|uni|R|W|W|R|Nike||||e
7732|fra.2|uni|B|W|W|B|Hummel|Intersport|||e
6994|fra.2|uni|B|W|W|B|Nike|Vinci Immobilier|||e
171|fra.2|uni|R|K|K|R|Kappa|Breizh Cola|Cafés Coïc|
3266|fra.2|uni|O|K|K|O|Kappa|Lactel|Groupe Actual|
177|fra.2|uni|CL|W|CL|CL|Kappa|Car Avenue|Eurométropole de Metz|
274|fra.2|uni|NV|O|NV|NV|Nike|Swile|FAUN-Environnement|
165|fra.2|uni|Y|G|Y|Y|Macron|Synergie|LNA Santé|
10678|fra.2|uni|B|Y|B|B|Joma|Pau|Bullux Services||e
11884|fra.2|uni|G|W|W|G|Kappa|TRUST'iT|||e
3243|fra.2|manches|R|W|W|R|Puma|Yasuda||
7719|fra.2|uni|BR|Y|BR|BR|Adidas|E.Leclerc|aveyron.fr||e
178|fra.2|uni|G|W|W|G|Hummel|Loire||
272|fra.2|uni|Y|NV|NV|Y|Eldera||||e
392|eng.2|uni|B|W|W|B|Nike|Coral||
365|eng.2|moitie|B|W|W|W|Umbro|Watson Ramsbottom|Venky's|
358|eng.2|uni|W|NV|NV|W|Macron|Victorian Plumbing|Whites Beaconsfield|Toughsheet
333|eng.2|uni|R|W|W|R|O'Neills|Victorian Plumbing|Exacta Technologies|
379|eng.2|manches|CL|SB|W|W|Castore|Vertu Motors||
347|eng.2|uni|B|W|W|B|Castore|Visit Malaysia|Affluent Time|
372|eng.2|uni|R|W|W|R|Reebok|RSK Group|Christopher Ward|
374|eng.2|uni|W|K|K|W|Puma|Loaded|Tonic Weight Loss Surgery|
314|eng.2|rayures|R|W|K|R|Oxen|Branston|Easy Heat Pumps|LNER
369|eng.2|uni|R|W|W|R|Castore|Midnite|Telcoss|
391|eng.2|uni|NV|W|W|NV|Erreà|Wiggett Group|FXD Capital|
381|eng.2|uni|Y|G|G|Y|Joma|Blakely Clothing|Willy's Pies|
385|eng.2|uni|B|W|W|R|Nike|University of Portsmouth|BeeBu|
394|eng.2|uni|W|NV|NV|W|Castore|SpudBros|CPC|
334|eng.2|cerceaux|B|W|W|W|Erreà|MrQ|Cubefunder|MATRADE
398|eng.2|rayures|R|W|K|R|Adidas|Midnite|Village Hotel Club|
376|eng.2|rayures|R|W|K|W|Puma|P&O Cruises|Garmin|
336|eng.2|rayures|R|W|W|W|Macron|bet365|Stoke City Foundation|bet365
318|eng.2|uni|W|K|W|W|Joma|AG1|ASI:One|Swansea.com
395|eng.2|uni|Y|K|K|Y|Kelme|BOXT|University of Hertfordshire|
383|eng.2|rayures|NV|W|W|W|Macron|Ideal Heating|BarberBoss|
371|eng.2|manches|CL|SB|W|W|New Balance|BoyleSports|Lilley Plummer Risks|
380|eng.2|uni|GD|K|K|GD|Sudu|Midnite|Wolf Competitions|
352|eng.2|uni|R|W|W|R|Macron|Firefox|Nex Playground|STōK
437|por.1|rayures|MB|W|MB|MB|New Balance|Betano|XTB|
2250|por.1|cerceaux|G|W|K|G|Nike|Betano|Super Bock|
1929|por.1|uni|R|W|W|R|Adidas|Emirates|Betano|
2994|por.1|manches|R|W|W|R|Puma|Solverde.pt|Tek4life|
21607|por.1|uni|K|W|K|K|Joma|Visabeira|DAZN||e
21613|por.1|uni|B|W|W|B|Nike|Placard.pt|DAZN||e
15784|por.1|uni|Y|B|B|Y|Skita|bwin|Hospital da Luz|
3472|por.1|rayures|K|W|K|K|Kappa|Coral Cerveja|||e
21581|por.1|uni|K|W|K|K|Adidas|bwin|Silogia||e
12216|por.1|uni|Y|B|B|Y|Reebok|Solverde.pt||
21610|por.1|uni|R|G|W|R|Adidas|Lebull|Hospital da Luz||e
12698|por.1|uni|W|B|B|W|Puma|bwin|Chanceplus||e
3699|por.1|uni|R|B|B|R|Joma|Goldenpark Casino|Lusíadas||e
552|por.1|rayures|G|R|W|G|Hummel|bwin|Alberto Oculista||e
3696|por.1|uni|G|W|W|G|CDT|Placard.pt|Lusíadas||e
3822|por.1|rayures|G|W|W|G|Adidas|Lebull|San Miguel|
12215|por.1|uni|R|W|W|R|Umbro|Lebull|Ilha Verde Rent a Car|
5309|por.1|uni|W|K|K|W|Hummel|Placard.pt|FiniConde|
142|ned.1|moitie|R|W|K|K|Castore|MediaMarkt|TOTO|
148|ned.1|rayures|R|W|K|R|Puma|Brainport Eindhoven|TOTO|Philips
140|ned.1|uni|R|W|W|R|Nike|AFAS Software|Cavallaro Napoli|AFAS
147|ned.1|rayures|R|G|K|K|Robey|Nexperia|NasWerkt||e
139|ned.1|uni|W|R|W|W|Adidas|Ziggo|Team Rockstars|
152|ned.1|uni|R|W|W|R|Castore|ThermoSolutions|TOTO|Grolsch
2726|ned.1|moitie|Y|G|G|Y|Erreà||Biersteker||e
2566|ned.1|rayures|R|K|K|K|Robey|DSW|Caru Containers||e
145|ned.1|uni|W|G|G|W|Robey|OG Clean Fuels|TOTO||e
153|ned.1|uni|R|W|W|R|Castore|Indeed|Indeed|
143|ned.1|uni|Y|G|G|Y|Robey|Fortuna Verbindt|||e
3706|ned.1|moitie|R|Y|R|R|Stanno|Retro Bridge|LoooX||e
146|ned.1|rayures|B|W|W|B|Macron|Wolkom Onbegrensd Fryslân|TOTO||e
2565|ned.1|uni|B|W|W|B|Adidas|Zonneplan|VDK Groep|MAC³PARK|e
3736|ned.1|uni|Y|B|B|Y|Adidas|Bouwgroep Dijkstra Draisma|TanQyou||e
151|ned.1|rayures|R|W|K|R|Robey|De Goudse|TOTO||
3735|ned.1|uni|W|R|W|W|Robey|BUKO|Nederlof Fish||e
156|ned.1|rayures|R|W|B|B|Robey||||e
"""
# Ligue 1 / Brest : Quéguiner Matériaux à domicile, Yaourt Malo à l'extérieur (source Wikipédia).
AWAY_SPONSOR = {"6997": "Yaourt Malo", "6994": "Carrefour Market", "314": "Nana Tate"}

def hexrgb(h): return tuple(int(h[i:i+2], 16) for i in (1, 3, 5))
def lum(h):
    r, g, b = hexrgb(h); return (.299*r+.587*g+.114*b)/255
def contrast(h): return "#111111" if lum(h) > .55 else "#FFFFFF"
def dist(a, b): return sum(abs(x-y) for x, y in zip(hexrgb(a), hexrgb(b)))

def kit(pattern, prim, sec, shorts, socks, sponsor, sleeve):
    return dict(pattern=pattern, primary=prim, secondary=sec, accent=sec, shorts=shorts, socks=socks,
                numberColor=contrast(prim), sponsorText=sponsor, sponsorTextColor=contrast(prim), sleeveSponsorText=sleeve)

def build():
    kits, facts = [], []
    for line in CLUBS.strip().splitlines():
        f = line.split("|") + [""] * 12
        cid, lg, pat, p, s, sh, so, maker, spon, sleeve, naming, est = f[:12]
        prim, sec, shorts, socks = P[p], P[s], P[sh], P[so]
        home = kit(pat, prim, sec, shorts, socks, spon, sleeve)
        # Extérieur estimé : tenue claire pour un club sombre, foncée (couleur secondaire ou marine) pour un club clair.
        if lum(prim) > .6:
            dark = sec if lum(sec) < .45 else P["NV"]
            away = kit("uni", dark, prim, dark, dark, AWAY_SPONSOR.get(cid, spon), sleeve)
        else:
            away = kit("uni", P["W"], prim, prim if lum(prim) < .45 else P["W"], P["W"], AWAY_SPONSOR.get(cid, spon), sleeve)
        gk_choices = [P["G"], P["Y"], P["K"], P["O"], "#7D3C98"]
        gk = max(gk_choices, key=lambda c: min(dist(c, prim), dist(c, away["primary"])))
        goal = kit("uni", gk, contrast(gk), gk, gk, spon, sleeve)
        url = SRC[lg]
        src = ("Partenaires : %s (consulté %s) ; domicile : %s ; extérieur et gardien : estimé"
               % (url, ASOF, "couleurs estimées d'après le club" if est.strip() == "e" else "couleurs traditionnelles du club"))
        kits.append(dict(clubId=cid, season="2026-27", source=src, home=home, away=away, goalkeeper=goal))
        facts.append(dict(clubId=cid, manufacturer=maker, shirtSponsor=spon, sleeveSponsor=sleeve, namingSponsor=naming,
                          source=url, asOf=ASOF))
    return dict(season="2026-27", retrieved=ASOF,
                note="Texte et couleurs seulement : aucun logo, blason, police ou visuel officiel.", kits=kits, facts=facts)

if __name__ == "__main__":
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "../../unity/Touchline/Assets/Touchline/Resources/Data/kits-2026-27.json")
    data = build()
    with open(out, "w", encoding="utf-8") as fh: json.dump(data, fh, ensure_ascii=False, indent=1)
    print(len(data["kits"]), "clubs ->", out)
