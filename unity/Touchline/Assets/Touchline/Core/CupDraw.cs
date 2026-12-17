using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Tirages des coupes nationales : tirage ouvert, les meilleurs clubs exemptes quand le tableau n'est pas une puissance de 2,
    // reception pour le club de la division inferieure, match rejoue selon la competition, annonce du tirage dans la boite de reception.
    public partial class Career
    {
        [NonSerialized] Database cupDb;
        public const int ReplayDelayDays=4;   // jours entre un match nul et sa rencontre rejouee

        // Division (1 = premiere) d'un club d'apres l'identifiant de sa division (fra.2 -> 2).
        public int ClubTier(string id)
        {
            var d=world.divisions.FirstOrDefault(x=>x.clubs.Contains(id));if(d==null)return AmateurClubs.IsAmateurId(id)?AmateurClubs.MinimumTier:1;
            int dot=d.id.LastIndexOf('.');return dot>=0&&int.TryParse(d.id.Substring(dot+1),out var t)?Math.Max(1,t):1;
        }
        // Pays dont la coupe autorise les rencontres rejouees (avant les demi-finales) ; ailleurs, prolongation puis tirs au but.
        public static bool CupReplayCountry(string country)=>country=="sco";
        bool CupHasReplay(Fixture f)=>f.league.StartsWith("cup-")&&CupReplayCountry(f.league.Substring(4))&&f.knockout&&!f.neutral;

        void ScheduleReplay(Fixture f)
        {
            var r=AddFixture(f.league,f.away,f.home,f.day+ReplayDelayDays,f.round,true,0,f.tie+"r");r.replay=true;r.source="Match rejoué";
            if(cupDb!=null&&(f.home==club||f.away==club))Mail("Secrétariat sportif","Match rejoué : "+CompetitionName(cupDb,f.league),"Égalité "+f.hg+"-"+f.ag+". La rencontre est rejouée le "+Epoch.AddDays(r.day).ToString("dd/MM")+(r.home==club?" chez vous.":" chez l’adversaire."));
        }

        // Les clubs exemptes (tableau incomplet) sont les mieux classes ; ils se placent au milieu de la liste, ignores par l'appariement i / n-1-i.
        List<string> CupDrawOrder(List<string> shuffled)
        {
            int power=1;while(power*2<shuffled.Count)power*=2;int games=shuffled.Count==power*2?shuffled.Count/2:shuffled.Count-power;
            int byes=shuffled.Count-games*2;if(byes<=0)return shuffled;
            var seeded=shuffled.Select((id,i)=>new{id,i}).OrderBy(x=>ClubTier(x.id)).ThenBy(x=>x.i).Take(byes).Select(x=>x.id).ToList();
            var players=shuffled.Where(id=>!seeded.Contains(id)).ToList();
            var order=new List<string>();order.AddRange(players.Take(games));order.AddRange(seeded);order.AddRange(players.Skip(games));return order;
        }

        // Ajoute les petits poucets d'une coupe nationale : le tableau devient une puissance de deux dont les clubs des divisions 1-2 sont exemptes du premier tour.
        List<string> AddAmateurs(Database db,string country,List<string> ids)
        {
            if(Array.IndexOf(AmateurClubs.Countries,country)<0)return ids;
            int pros=ids.Count(id=>ClubTier(id)<=2),existing=ids.Count-pros;if(pros<8)return ids;
            int add=AmateurClubs.TargetAmateurs(pros,existing,out _)-existing;if(add<=0||add>AmateurClubs.MaxPerSeason)return ids;
            var extra=AmateurClubs.Pick(country,world.year,add);AmateurClubs.Materialize(db,extra);return ids.Concat(extra).ToList();
        }
        public List<string> CupDrawOrderForTests(List<string> ids)=>CupDrawOrder(ids);

        void AnnounceCupDraw(Tournament cup,int day)
        {
            if(cupDb==null||string.IsNullOrEmpty(club))return;
            var mine=world.fixtures.FirstOrDefault(x=>x.league==cup.id&&x.round==cup.stage&&!x.played&&!x.replay&&(x.home==club||x.away==club));
            string name=CompetitionName(cupDb,cup.id);string Name(string id)=>cupDb.clubs.FirstOrDefault(c=>c.id==id)?.name??id;
            if(mine!=null){bool home=mine.home==club;string other=home?mine.away:mine.home;
                Mail("Fédération","Tirage au sort : "+name,"Prochain tour : "+(home?"vous recevez ":"déplacement à ")+Name(other)+" ("+ClubTierLabel(other)+"), le "+Epoch.AddDays(mine.day).ToString("dd/MM")+".");}
            else if(cup.seeds.Contains(club))Mail("Fédération","Tirage au sort : "+name,"Votre club est exempt de ce tour.");
        }
        string ClubTierLabel(string id)=>"division "+ClubTier(id);
    }
}
