using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Suspensions par cumul de cartons jaunes (championnat seulement) : 5 jaunes = 1 match, 10 = 2 matchs.
    // Compteur remis a zero a chaque saison et apres la YellowResetRound-ieme rencontre de championnat du club.
    public partial class Career
    {
        public const int YellowBanFirst=5,YellowBanSecond=10;   // seuils de jaunes
        public const int YellowResetRound=19;                    // rencontre de championnat (numero) apres laquelle le compteur repart a 0

        bool IsLeagueCompetition(string id)=>world.divisions.Any(d=>d.id==id);

        // Jour de la n-ieme prochaine rencontre du club (1 = la suivante), ou -1.
        int NextFixtureDay(int n)
        {
            var next=world.fixtures.Where(x=>!x.played&&x.league!="friendly"&&(x.home==club||x.away==club)).OrderBy(x=>x.day).Skip(n-1).FirstOrDefault();
            return next==null?-1:next.day;
        }

        public void ApplyYellowCards(Database db,Fixture f,IEnumerable<MatchEvent> events)
        {
            if(f==null||!IsLeagueCompetition(f.league))return;
            foreach(var e in events.Where(e=>e.kind=="yellow"&&e.side==0)){
                var person=life.players.FirstOrDefault(p=>p.id==e.player);if(person==null)continue;
                if(person.yellowYear!=world.year){person.yellowYear=world.year;person.yellows=0;}
                int before=person.yellows;person.yellows++;
                int matches=before<YellowBanFirst&&person.yellows>=YellowBanFirst?1:before<YellowBanSecond&&person.yellows>=YellowBanSecond?2:0;
                if(matches==0)continue;
                int day=NextFixtureDay(matches);person.banUntil=Math.Max(person.banUntil,day>=0?day+1:life.day+7*matches+1);
                Mail("Secrétariat sportif","Suspension : cumul de cartons jaunes",db.Find(person.id).name+" atteint "+person.yellows+" cartons jaunes en championnat et manquera "+matches+" rencontre"+(matches>1?"s":"")+".",person.id);
            }
            int played=world.fixtures.Count(x=>x.played&&x.league==f.league&&(x.home==club||x.away==club));
            if(played>=YellowResetRound)foreach(var p in life.players)if(p.yellowHalfYear!=world.year){p.yellowHalfYear=world.year;p.yellows=0;}
        }

        public const int AiBanDaysPerMatch=7;   // un match de suspension IA = une semaine d'indisponibilite (un match par semaine)
        // Clubs IA : exclusion = 1 match, jaunes cumules (saison, championnat et coupes confondus faute de compteur separe) = meme barème que le club gere.
        void AiDiscipline(PlayerData p,PlayerMatchLine m,int yellowsBefore,int yellowsAfter)
        {
            int matches=m.reds>0?1:0;
            if(yellowsBefore<YellowBanFirst&&yellowsAfter>=YellowBanFirst)matches=Math.Max(matches,1);
            if(yellowsBefore<YellowBanSecond&&yellowsAfter>=YellowBanSecond)matches=Math.Max(matches,2);
            if(matches==0||p.unavailableDays>0)return;
            int days=matches*AiBanDaysPerMatch;p.unavailableDays=days;AiDepth().injuries.Add(new AiInjury{player=p.id,kind="ban",until=life.day+days});
        }
    }
}
