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
    public static Dictionary<string,long> Revenues(Spec spec,List<(string id,float strength,bool reserve)> clubs)=>LeagueRevenueModel.Revenues(spec.medianRevenueM*1e6,clubs);
    public static ClubData MakeClub(Spec spec,string eaClub)
    {
        string name=DisplayName(eaClub);string id="ea-"+spec.id.Split('.')[0]+"-"+Slug(name);
        return new ClubData{id=id,name=name,league=spec.id,country=spec.country,color=Color(id),logo="",playable=true,reserve=IsReserve(eaClub),
            rosterSource="EA SPORTS FC 27 (jeu de données communautaire)",rosterAsOf="2026-09-12",sourceSeason="EA SPORTS FC 27 · instantané du 12/09/2026",
            stadium="Stade non documenté",stadiumSource="Non documenté dans les jeux de données EA et Transfermarkt",stadiumCapacity=0,capacitySource="Capacité non documentée"};
    }
}
