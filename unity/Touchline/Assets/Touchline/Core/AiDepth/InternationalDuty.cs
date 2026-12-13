using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Treves internationales : quatre fenetres par saison (septembre, octobre, novembre, mars). Les meilleurs joueurs de chaque
    // nationalite sont convoques (23 au plus), indisponibles pendant la fenetre, puis reviennent fatigues, parfois blesses.
    // Le club gere voit un message dans la boite de reception ; les autres clubs perdent leurs convoques dans Strength.
    public partial class Career
    {
        public const int InternationalWindowDays=6;        // jours d'absence des convoques
        public const int NationalSquadSize=23;             // convoques par nationalite
        public const int MinCallUpRating=62;               // niveau minimal (0-100) pour etre convoque
        public const int MinCallUpAge=18;                  // ans
        public const float DutyReturnInjuryChance=.02f;    // risque de blessure au retour (x InjuryProneness)
        public const int DutyInjuryDaysMin=14,DutyInjuryDaysSpread=21; // duree d'une blessure ramenee d'une selection (jours, IA)
        public const float DutyFatigue=6f;                 // perte de condition d'un joueur du club gere au retour (points)

        // Debuts de fenetre de la saison en cours (jours absolus) : 4 septembre, 9 octobre, 13 novembre, 20 mars.
        public IEnumerable<int> InternationalWindowStarts()=>WindowStartsOf(world.year);

        // Fenetre contenant ce jour (debut), ou -1.
        public int ActiveInternationalWindow(int day)
        {
            foreach(var s in InternationalWindowStarts())if(day>=s&&day<s+InternationalWindowDays)return s;
            return -1;
        }

        public const int FirstBreakSeason=2027;   // les saisons deja generees (2026 : dates importees) ne bougent pas

        // Jour de match autorise : les championnats et coupes ne se jouent pas pendant une treve (amicaux exceptes). Retourne le premier jour libre >= f.day.
        int InternationalBreakFree(Fixture f)
        {
            if(world.year<FirstBreakSeason||f.league=="friendly")return f.day;
            int w=ActiveInternationalWindow(f.day);return w<0?f.day:w+InternationalWindowDays;
        }

        public bool OnInternationalDuty(string playerId){var d=AiDepth().duty;return d.window>=0&&d.called.Length>0&&(","+d.called+",").Contains(","+playerId+",");}

        public void InternationalDayForTests(Database db)=>InternationalDay(db);

        void InternationalDay(Database db)
        {
            if(world==null||life==null)return;var s=AiDepth().duty;
            if(s.window>=0&&life.day>=s.until)EndInternationalDuty(db,s);
            if(s.window<0){int w=ActiveInternationalWindow(life.day);if(w>=0)StartInternationalDuty(db,s,w);}
            else MaintainInternationalDuty(db,s);
        }

        void StartInternationalDuty(Database db,DutyState s,int window)
        {
            int until=window+InternationalWindowDays;var ids=new List<string>();
            var squads=db.players.Where(p=>!string.IsNullOrEmpty(p.nationality)&&p.age>=MinCallUpAge&&p.rating>=MinCallUpRating&&p.team!=null&&p.team!="free"&&p.team!="retired"&&!p.team.StartsWith("academy-"))
                .Where(p=>NationOf(p.nationality).Length>0).GroupBy(p=>NationOf(p.nationality),StringComparer.Ordinal);
            foreach(var nation in squads){
                int n=0;
                if(ManagesNation&&nation.Key==ManagedNation){   // le sélectionneur choisit lui-même ses 23 (les blessés restent chez eux)
                    foreach(var id in NationalSquadIds(db)){var q=db.Find(id);if(q!=null&&q.age>=MinCallUpAge&&q.team!=null&&q.team!="free"&&q.team!="retired"&&!(q.team==club&&Injury(id)!=null)&&!AiDepth().injuries.Any(i=>i.player==id)){ids.Add(id);n++;}}
                    continue;
                }
                foreach(var p in nation.OrderByDescending(p=>p.rating).ThenBy(p=>p.id,StringComparer.Ordinal)){
                    if(n>=NationalSquadSize)break;
                    if(p.unavailableDays>0||(p.team==club&&Injury(p.id)!=null))continue;
                    ids.Add(p.id);n++;
                }
            }
            s.window=window;s.until=until;s.called=string.Join(",",ids);
            var own=ids.Select(id=>db.Find(id)).Where(p=>p!=null&&p.team==club).ToList();
            foreach(var p in own){var person=life.players.FirstOrDefault(x=>x.id==p.id);if(person!=null){person.dutyUntil=until;person.morale=Mathx.Clamp(person.morale+3,10,100);}}
            if(own.Count>0)Mail("Secrétariat sportif","Trêve internationale : "+own.Count+" convoqué"+(own.Count>1?"s":""),
                string.Join(", ",own.Select(p=>p.name+" ("+p.nationality+")"))+" rejoignent leur sélection jusqu’au "+Epoch.AddDays(until).ToString("dd/MM")+". Ils manqueront les rencontres de la période et reviendront avec un peu de fatigue.",own[0].id,"calendar");
            MaintainInternationalDuty(db,s);
        }

        // Idempotent : rejoue l'absence chaque jour, donc robuste aux sauvegardes/rechargements en cours de fenetre.
        void MaintainInternationalDuty(Database db,DutyState s)
        {
            int left=s.until-life.day;if(left<=0)return;
            foreach(var id in s.called.Split(',')){var p=db.Find(id);if(p!=null&&p.team!=club&&p.unavailableDays<left)p.unavailableDays=left;}
        }

        void EndInternationalDuty(Database db,DutyState s)
        {
            var returned=new List<string>();
            var injured=new HashSet<string>(AiDepth().injuries.Select(i=>i.player));
            foreach(var id in s.called.Split(',',StringSplitOptions.RemoveEmptyEntries)){
                var p=db.Find(id);if(p==null)continue;
                bool hurt=MixedIdentity("duty/"+id+"/"+s.window)%1000<DutyReturnInjuryChance*InjuryProneness.Factor(p)*1000;
                var person=p.team==club?life.players.FirstOrDefault(x=>x.id==id):null;
                if(person!=null){
                    person.dutyUntil=0;person.fitness=Mathx.Clamp(person.fitness-DutyFatigue,15,100);p.caps++;SavePlayer(p);
                    if(hurt&&Injury(id)==null){OpenInjury(db,id,"muscle");returned.Add(p.name+" (blessé)");}else returned.Add(p.name);
                }else{
                    if(!injured.Contains(id))p.unavailableDays=0;
                    if(hurt&&!injured.Contains(id)){int days=DutyInjuryDaysMin+(int)(MixedIdentity("dutyd/"+id+"/"+s.window)%DutyInjuryDaysSpread);
                        p.unavailableDays=days;AiDepth().injuries.Add(new AiInjury{player=id,until=life.day+days});SavePlayer(p);}
                }
            }
            if(returned.Count>0)Mail("Staff médical","Retour de sélection",string.Join(", ",returned)+" : de retour d'internationale.",null,"medical");
            s.window=-1;s.until=-1;s.called="";
        }
    }
}
