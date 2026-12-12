// Nouveaux championnats (clubs EA sans equivalent dans le jeu) : specifications, noms, couleurs et revenus.
// Calendrier : aucun fixture publie, le moteur genere un aller-retour (Career.ScheduleLeague).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Touchline.Core;

static class NewLeagues
{
    public sealed class Spec
    {
        public string id,name,country,format,eaLeague;
        public int tier;
        public double medianRevenueM;   // revenu median (millions d'euros) : echelle du niveau du championnat
        public bool outsideEurope;
    }
    // Niveau : medianes existantes du jeu (bel.1 20, por.1 19, aut.1 9, sco.1 7, ger.2 12, ita.2 8, eng.3 5, ned.2 3).
    public static readonly Spec[] Specs=
    {
        new Spec{id="ger.3",name="3. Liga",country="Allemagne",tier=3,format="double",eaLeague="3. Liga",medianRevenueM=6},
        new Spec{id="swe.1",name="Allsvenskan",country="Suède",tier=1,format="double",eaLeague="Allsvenskan",medianRevenueM=11},
        new Spec{id="nor.1",name="Eliteserien",country="Norvège",tier=1,format="double",eaLeague="Eliteserien",medianRevenueM=12},
        new Spec{id="pol.1",name="Ekstraklasa",country="Pologne",tier=1,format="double",eaLeague="Ekstraklasa",medianRevenueM=10},
        new Spec{id="den.1",name="Superliga",country="Danemark",tier=1,format="split22",eaLeague="Metropolitan Division",medianRevenueM=14},
        new Spec{id="rou.1",name="SuperLiga",country="Roumanie",tier=1,format="double",eaLeague="SUPERLIGA",medianRevenueM=8},
        new Spec{id="kor.1",name="K League 1",country="Corée du Sud",tier=1,format="split33",eaLeague="K League 1",medianRevenueM=12,outsideEurope=true},
        new Spec{id="ind.1",name="Indian Super League",country="Inde",tier=1,format="double",eaLeague="ISL",medianRevenueM=4,outsideEurope=true},
        new Spec{id="irl.1",name="Premier Division",country="Irlande",tier=1,format="quadruple",eaLeague="SSE Airtricity Men's Premier Division",medianRevenueM=2.5},
    };
    // Reserves (equipes II) : exclues des coupes et des promotions (Club.reserve).
    public static bool IsReserve(string eaClub)=>System.Text.RegularExpressions.Regex.IsMatch(eaClub,@"\bII$");
    static readonly Dictionary<string,string> NameFix=new Dictionary<string,string>
    {
        {"Aleman. Aachen","Alemannia Aachen"},{"Düsseldorf","Fortuna Düsseldorf"},{"Saarbrücken","1. FC Saarbrücken"},{"SV Waldhof","SV Waldhof Mannheim"},
        {"Wehen Wiesbaden","SV Wehen Wiesbaden"},{"St. Pats","St Patrick's Athletic"},{"Sandefjord","Sandefjord Fotball"},{"Raków","Raków Częstochowa"},
    };
    public static string DisplayName(string ea)=>NameFix.TryGetValue(ea,out var n)?n:ea;
    public static string Slug(string s)=>OpenDataImporter.Norm(s).Replace(' ','-');
    public static string Short(string name)
    {
        var t=OpenDataImporter.Norm(name).Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).Where(x=>x.Length>1&&!char.IsDigit(x[0])).ToArray();
        if(t.Length==0)return "CLB";
        string s=t.Length==1?t[0]:string.Concat(t.Take(3).Select(x=>x[0]));
        if(s.Length<3)s=(string.Concat(t)+"xxx").Substring(0,3);
        return s.Substring(0,Math.Min(4,s.Length)).ToUpperInvariant();
    }
    // Couleur deterministe (teinte issue de l'identifiant), sans pretendre reproduire les couleurs reelles.
    public static string Color(string id)
    {
        double h=OpenDataRatings.Unit(id,57)*360,s=.55,v=.7;double c=v*s,x=c*(1-Math.Abs(h/60%2-1)),m=v-c;
        double r,g,b;int k=(int)(h/60);
        switch(k){case 0:r=c;g=x;b=0;break;case 1:r=x;g=c;b=0;break;case 2:r=0;g=c;b=x;break;case 3:r=0;g=x;b=c;break;case 4:r=x;g=0;b=c;break;default:r=c;g=0;b=x;break;}
        return "#"+((int)((r+m)*255)).ToString("x2")+((int)((g+m)*255)).ToString("x2")+((int)((b+m)*255)).ToString("x2");
    }

    // Clubs EA sans equivalent dans le jeu qui ne forment pas un championnat jouable (docs/open-data.md, « Clubs isoles »).
    //  - europe : le vivier non jouable existant (clubs ESPN des coupes europeennes) : le club apparait aux transferts et au recrutement ;
    //  - ven.1 / par.1 / bol.1 / tha.1 / uae.1 : championnat « recrutement uniquement » (comme les 8 autres championnats CONMEBOL et saoudien du jeu), sans calendrier.
    public sealed class Home { public string key,league,country,name; }
    public static readonly Home[] Homes=
    {
        new Home{key="HJK Helsinki|Finnliiga",league="europe",country="Finlande",name="HJK Helsinki"},
        new Home{key="PAOK FC|Hellas Liga",league="europe",country="Grèce",name="PAOK FC"},
        new Home{key="Qarabağ FK|Liga Azerbaijan",league="europe",country="Azerbaïdjan",name="Qarabağ FK"},
        new Home{key="PFC Ludogorets|Liga Bulgaria",league="europe",country="Bulgarie",name="PFC Ludogorets"},
        new Home{key="APOEL FC|Liga Cyprus",league="europe",country="Chypre",name="APOEL FC"},
        new Home{key="Dynamo Kyiv|Ukrayina Liha",league="europe",country="Ukraine",name="Dynamo Kyiv"},
        new Home{key="Always Ready|CONMEBOL Libertadores",league="bol.1",country="Bolivie",name="Always Ready"},
        new Home{key="Bolívar|CONMEBOL Libertadores",league="bol.1",country="Bolivie",name="Bolívar"},
        new Home{key="Blooming|CONMEBOL Sudamericana",league="bol.1",country="Bolivie",name="Blooming"},
        new Home{key="Ind. Petrolero|CONMEBOL Sudamericana",league="bol.1",country="Bolivie",name="Independiente Petrolero"},
        new Home{key="Cerro Porteño|CONMEBOL Libertadores",league="par.1",country="Paraguay",name="Cerro Porteño"},
        new Home{key="Libertad|CONMEBOL Libertadores",league="par.1",country="Paraguay",name="Libertad"},
        new Home{key="Olimpia|CONMEBOL Sudamericana",league="par.1",country="Paraguay",name="Olimpia"},
        new Home{key="Recoleta|CONMEBOL Sudamericana",league="par.1",country="Paraguay",name="Recoleta"},
        new Home{key="Dep. La Guaira|CONMEBOL Libertadores",league="ven.1",country="Venezuela",name="Deportivo La Guaira"},
        new Home{key="UCV FC|CONMEBOL Libertadores",league="ven.1",country="Venezuela",name="UCV FC"},
        new Home{key="Carabobo FC|CONMEBOL Sudamericana",league="ven.1",country="Venezuela",name="Carabobo FC"},
        new Home{key="Caracas FC|CONMEBOL Sudamericana",league="ven.1",country="Venezuela",name="Caracas FC"},
        new Home{key="Puerto Cabello|CONMEBOL Sudamericana",league="ven.1",country="Venezuela",name="Academia Puerto Cabello"},
        new Home{key="Buriram United|Thailand League",league="tha.1",country="Thaïlande",name="Buriram United"},
        new Home{key="Al Ain FC|United Emirates League",league="uae.1",country="Émirats arabes unis",name="Al Ain FC"},
    };
    // Championnats « recrutement uniquement » ajoutes : id -> (nom, pays, revenu median en M euros). Repères : uru.1 2,5 ; per.1 6,5 ; chi.1 8 ; ecu.1 9 ; ksa.1 117 ; vivier europe 29,5.
    public static readonly Dictionary<string,(string name,string country,double medianRevenueM)> HomeLeagues=new Dictionary<string,(string,string,double)>
    {
        {"bol.1",("División Profesional","Bolivie",4)},{"par.1",("Primera División","Paraguay",6)},{"ven.1",("Liga FUTVE","Venezuela",3)},
        {"tha.1",("Thai League 1","Thaïlande",8)},{"uae.1",("UAE Pro League","Émirats arabes unis",40)},
    };
    public static double HomeMedianRevenueM(string league)=>league=="europe"?25:HomeLeagues[league].medianRevenueM;
    public static ClubData MakeHomeClub(Home h)
    {
        string id="ea-"+h.league.Split('.')[0]+"-"+Slug(h.name);
        return new ClubData{id=id,name=h.name,league=h.league,country=h.country,color=Color(id),logo="",playable=false,reserve=false,
            rosterSource="EA SPORTS FC 27 (jeu de données communautaire)",rosterAsOf="2026-09-12",sourceSeason="EA SPORTS FC 27 · instantané du 12/09/2026 · recrutement uniquement",
            stadium="Stade non documenté",stadiumSource="Non documenté dans les jeux de données EA et Transfermarkt",stadiumCapacity=0,capacitySource="Capacité non documentée"};
    }
    public static Dictionary<string,long> Revenues(Spec spec,List<(string id,float strength,bool reserve)> clubs)=>LeagueRevenueModel.Revenues(spec.medianRevenueM*1e6,clubs);
    public static ClubData MakeClub(Spec spec,string eaClub)
    {
        string name=DisplayName(eaClub);string id="ea-"+spec.id.Split('.')[0]+"-"+Slug(name);
        return new ClubData{id=id,name=name,league=spec.id,country=spec.country,color=Color(id),logo="",playable=true,reserve=IsReserve(eaClub),
            rosterSource="EA SPORTS FC 27 (jeu de données communautaire)",rosterAsOf="2026-09-12",sourceSeason="EA SPORTS FC 27 · instantané du 12/09/2026",
            stadium="Stade non documenté",stadiumSource="Non documenté dans les jeux de données EA et Transfermarkt",stadiumCapacity=0,capacitySource="Capacité non documentée"};
    }
}
