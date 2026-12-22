using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Parcours d'un joueur saison par saison : saisons reelles (Transfermarkt, avant la carriere) puis saisons du jeu (moteur ou estimees), regroupees par club.
    // Lecture seule : ne modifie ni statistiques ni sauvegarde.
    public sealed class CareerRow
    {
        public int startYear;public string season,club;public int apps,minutes,goals,assists,yellows,reds;
        public float ratingSum;public bool real,estimated;   // real = Transfermarkt ; la note moyenne n'existe que pour les saisons du jeu
        public float Rating=>ratingSum>0&&apps>0?ratingSum/apps:0;
        public void Add(CareerRow o){apps+=o.apps;minutes+=o.minutes;goals+=o.goals;assists+=o.assists;yellows+=o.yellows;reds+=o.reds;ratingSum+=o.ratingSum;}
    }
    public sealed class CareerClubBlock { public string club;public readonly List<CareerRow> rows=new List<CareerRow>();public CareerRow total=new CareerRow();public int firstYear,lastYear; }
    public static class PlayerCareerTable
    {
        // real : lignes SeasonRows (deja limitees a avant la premiere saison du jeu) ; game : lignes PlayerStatHistory ; clubName : identifiant du jeu -> nom affiche.
        public static List<CareerClubBlock> Build(IEnumerable<RealSeason> real,IEnumerable<PlayerStatLine> game,Func<string,string> clubName,out CareerRow total)
        {
            var rows=new List<CareerRow>();
            foreach(var s in real??new RealSeason[0]){
                int y=RealCareerHistory.StartYear(s.season);if(y<=0)continue;
                rows.Add(new CareerRow{startYear=y,season=y+"–"+(y+1),club=s.club,apps=s.apps,minutes=s.minutes,goals=s.goals,assists=s.assists,yellows=s.yellows,reds=s.reds,real=true});
            }
            foreach(var l in game??new PlayerStatLine[0])
                rows.Add(new CareerRow{startYear=l.season,season=l.season+"–"+(l.season+1),club=clubName(l.club),apps=l.apps,minutes=l.minutes,goals=l.goals,assists=l.assists,yellows=l.yellows,reds=l.reds,ratingSum=l.ratingSum,estimated=l.estimated});
            var blocks=new List<CareerClubBlock>();total=new CareerRow();
            foreach(var r in rows.OrderBy(r=>r.startYear).ThenBy(r=>r.club,StringComparer.Ordinal)){
                var b=blocks.FirstOrDefault(x=>x.club==r.club);
                if(b==null){b=new CareerClubBlock{club=r.club,firstYear=r.startYear};blocks.Add(b);}
                b.rows.Add(r);b.total.Add(r);b.lastYear=r.startYear;total.Add(r);
            }
            return blocks;
        }
        // « Paris (France) », « Paris », « France » ; vide si la source ne documente rien.
        public static string BirthLine(RealCareer c)
        {
            if(c==null)return "";string place=(c.birthPlace??"").Trim(),country=(c.birthCountry??"").Trim();
            country=Career.NationLabel(country);if(place.Length>0&&country.Length>0)return place+" ("+country+")";
            return place.Length>0?place:country;
        }
    }
}
