using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Moments forts et histoire du club : cérémonies de fin de saison (meilleur joueur, buteur, jeune, équipe type, Ballon d'Or calculé sur les
    // statistiques simulées), bilan de mi-saison, présentation de la promotion du centre, archive des saisons, palmarès de l'entraîneur.
    // Aucun tirage dans le flux du moteur : les écarts viennent d'un hachage stable (année + joueur), la partie reste rejouable.
    [Serializable] public class StoryPick
    {
        public string player,club;public float value;
        public int apps,goals,assists;public float rating;   // chiffres de la saison au moment du vote (0 dans une ancienne sauvegarde)
    }
    [Serializable] public class SeasonCeremony
    {
        public int year;public string league;
        public StoryPick best,young,scorer,ballon;                 // dans le championnat du club géré ; ballon = tous championnats
        public List<string> xi=new List<string>();                  // équipe type (4-3-3) du championnat du club géré
        public List<string> xiClubs=new List<string>();            // club de chaque joueur de l'équipe type au moment du vote (vide dans une ancienne sauvegarde)
        public List<StoryPick> ballonTop=new List<StoryPick>();     // les cinq premiers du Ballon d'Or
    }
    [Serializable] public class SeasonArchive { public int year;public string league,champion,second,third,scorer,scorerClub;public int scorerGoals; }
    [Serializable] public class ManagerHonour { public int year;public string club,competition; }
    [Serializable] public class IntakeRecord { public int year;public string club;public List<string> players=new List<string>(); }
    [Serializable] public class SeasonStoryState
    {
        public List<SeasonCeremony> ceremonies=new List<SeasonCeremony>();public List<SeasonArchive> archive=new List<SeasonArchive>();
        public List<ManagerHonour> managerHonours=new List<ManagerHonour>();public List<IntakeRecord> intakes=new List<IntakeRecord>();
        public int midSeasonYear=-1;
        public List<string> pendingShows=new List<string>();        // grands moments à mettre en scène (clé de Showcases), du plus ancien au plus récent
    }
    public sealed class TrophyLine { public string competition;public List<int> years=new List<int>(); }
    public sealed class ClubLegend { public string player,name;public int apps,goals,firstYear,lastYear;public float points; }

    public partial class Career
    {
        public const int StoryCeremoniesKept=30,StoryArchiveKept=15,StoryIntakesKept=10;
        public const int BallonMinAppsShare=50;                  // % des matchs du plus utilisé pour être éligible au Ballon d'Or
        public const float BallonTitleBonus=1.2f,BallonCupBonus=.5f;   // points de note ajoutés si le club est champion / vainqueur de coupe
        public const float BallonQualityPerPoint=.04f,BallonLuck=.35f; // prestige du niveau (au-dessus de 70) et écart stable (graine = année + joueur)
        public const int LegendPoints=60;                         // 2 points par but + 1 par match : seuil pour devenir une légende
        public const int MidSeasonMonth=1;                        // le bilan tombe le 1er janvier
        public const float MidSeasonTrustPerPlace=.5f,MidSeasonTrustMax=3;
        const int XiGoalkeepers=1,XiDefenders=4,XiMidfielders=3,XiForwards=3;

        public SeasonStoryState Story{get{world.story??=new SeasonStoryState();return world.story;}}
        public SeasonCeremony CeremonyOf(int year)=>Story.ceremonies.FirstOrDefault(c=>c.year==year);
        public void RecordManagerHonour(string competition)
        {
            if(world==null||string.IsNullOrEmpty(club)||world.managerStatus!="employed")return;
            Story.managerHonours.RemoveAll(h=>h.year==world.year&&h.club==club&&h.competition==competition);
            Story.managerHonours.Add(new ManagerHonour{year=world.year,club=club,competition=competition});
        }

        // Salle des trophées : titres du club, par compétition, du plus récent au plus ancien.
        public List<TrophyLine> TrophyRoom(string id)=>(world?.honours??new List<Honour>()).Where(h=>h.club==id).GroupBy(h=>h.competition)
            .Select(g=>new TrophyLine{competition=g.Key,years=g.Select(h=>h.year).OrderByDescending(y=>y).ToList()}).OrderByDescending(t=>t.years.Count).ThenBy(t=>t.competition,StringComparer.Ordinal).ToList();
        public List<ClubLegend> ClubLegends(string id,int n)
        {
            var b=RecordBook(id);
            return b.scorers.Select(s=>new ClubLegend{player=s.player,name=s.name,apps=s.apps,goals=s.goals,firstYear=s.firstYear,lastYear=s.lastYear,points=s.goals*2+s.apps})
                .Where(l=>l.points>=LegendPoints).OrderByDescending(l=>l.points).ThenBy(l=>l.name,StringComparer.Ordinal).Take(n).ToList();
        }
        public ClubScorer MostAppearances(string id)=>RecordBook(id).scorers.OrderByDescending(s=>s.apps).ThenBy(s=>s.name,StringComparer.Ordinal).FirstOrDefault();

        static StoryPick Pick(PlayerStatLine l,float value)=>l==null?null:new StoryPick{player=l.id,club=l.club,value=value,apps=l.apps,goals=l.goals,assists=l.assists,rating=l.Rating};
        float BallonScore(Database db,PlayerStatLine l,HashSet<string> champions,HashSet<string> cupWinners)
        {
            float score=AwardScore(l)+(champions.Contains(l.club)?BallonTitleBonus:0)+(cupWinners.Contains(l.club)?BallonCupBonus:0);
            var p=db.Find(l.id);if(p!=null)score+=Math.Max(0,p.rating-70)*BallonQualityPerPoint;
            return score+StableIdentity("ballon/"+world.year+"/"+l.id)%1001/1000f*BallonLuck;
        }
        static IEnumerable<PlayerStatLine> BestOf(IEnumerable<PlayerStatLine> pool,string group,int n)=>pool.Where(l=>l.group==group).OrderByDescending(AwardScore).ThenBy(l=>l.id,StringComparer.Ordinal).Take(n);

        // Appelé à la fin de la saison, avant la remise à zéro des statistiques et la remise à plat des divisions.
        void RecordSeasonStory(Database db)
        {
            if(world==null||db==null)return;FlushAiStats();string pendingTitle=null;var lines=SeasonStatLines(db).Where(l=>l.apps>0).ToList();var story=Story;
            var champions=new HashSet<string>();var cupWinners=new HashSet<string>(world.honours.Where(h=>h.year==world.year&&h.competition.StartsWith("cup-",StringComparison.Ordinal)).Select(h=>h.club));
            string ownLeague=world.divisions.FirstOrDefault(d=>d.clubs.Contains(club))?.id;
            story.archive.RemoveAll(a=>a.year==world.year);
            foreach(var d in world.divisions){
                var table=Table(d.id);if(table.Count==0)continue;champions.Add(table[0].club);var members=new HashSet<string>(d.clubs);
                var top=Leaders(lines.Where(l=>members.Contains(l.club)),"goals").FirstOrDefault();
                story.archive.Add(new SeasonArchive{year=world.year,league=d.id,champion=table[0].club,second=table.Count>1?table[1].club:null,third=table.Count>2?table[2].club:null,scorer=top?.id,scorerClub=top?.club,scorerGoals=top?.goals??0});
                if(d.id==ownLeague&&table[0].club==club){RecordManagerHonour(d.id);if(world.managerStatus=="employed")pendingTitle=d.id;}
            }
            story.archive.RemoveAll(a=>a.year<=world.year-StoryArchiveKept);
            story.ceremonies.RemoveAll(c=>c.year==world.year);
            var cer=new SeasonCeremony{year=world.year,league=ownLeague};
            if(ownLeague!=null){
                var members=new HashSet<string>(world.divisions.First(d=>d.id==ownLeague).clubs);var pool=lines.Where(l=>members.Contains(l.club)).ToList();
                int needed=pool.Count==0?0:Math.Max(3,pool.Max(l=>l.apps)*AwardMinAppsShare/100);var regular=pool.Where(l=>l.apps>=needed).ToList();
                var best=regular.OrderByDescending(AwardScore).ThenBy(l=>l.id,StringComparer.Ordinal).FirstOrDefault();cer.best=Pick(best,best==null?0:AwardScore(best));
                var young=regular.Where(l=>(db.Find(l.id)?.age??99)<=AwardYoungMaxAge).OrderByDescending(AwardScore).ThenBy(l=>l.id,StringComparer.Ordinal).FirstOrDefault();cer.young=Pick(young,young==null?0:AwardScore(young));
                var scorer=Leaders(pool,"goals").FirstOrDefault();cer.scorer=Pick(scorer,scorer?.goals??0);
                var eleven=BestOf(regular,"GK",XiGoalkeepers).Concat(BestOf(regular,"DF",XiDefenders)).Concat(BestOf(regular,"MF",XiMidfielders)).Concat(BestOf(regular,"FW",XiForwards)).ToList();
                cer.xi.AddRange(eleven.Select(l=>l.id));cer.xiClubs.AddRange(eleven.Select(l=>l.club));
            }
            if(lines.Count>0){
                int need=Math.Max(3,lines.Max(l=>l.apps)*BallonMinAppsShare/100);
                cer.ballonTop=lines.Where(l=>l.apps>=need).Select(l=>Pick(l,BallonScore(db,l,champions,cupWinners))).OrderByDescending(p=>p.value).ThenBy(p=>p.player,StringComparer.Ordinal).Take(5).ToList();
                cer.ballon=cer.ballonTop.FirstOrDefault();
            }
            story.ceremonies.Add(cer);story.ceremonies.RemoveAll(c=>c.year<=world.year-StoryCeremoniesKept);
            if(world.managerStatus=="employed"){if(pendingTitle!=null)QueueTitle(pendingTitle,world.year);MailCeremony(db,cer);if(cer.ballon!=null)QueueShow(Showcases.GalaKey(cer.year));}
        }
        void MailCeremony(Database db,SeasonCeremony c)
        {
            string Name(string id)=>db.Find(id)?.name??id;string Club(string id)=>db.clubs.FirstOrDefault(x=>x.id==id)?.name??id;
            var text=new List<string>();
            if(c.ballon!=null)text.Add("Ballon d’Or : "+Name(c.ballon.player)+" ("+Club(c.ballon.club)+")"+(c.ballonTop.Count>1?", devant "+string.Join(" et ",c.ballonTop.Skip(1).Take(2).Select(p=>Name(p.player))):""));
            if(c.best!=null)text.Add("Meilleur joueur du championnat : "+Name(c.best.player));
            if(c.scorer!=null)text.Add("Meilleur buteur : "+Name(c.scorer.player)+" ("+c.scorer.value.ToString("0")+" buts)");
            if(c.young!=null)text.Add("Meilleur jeune : "+Name(c.young.player));
            int mine=c.xi.Count(id=>db.Find(id)?.team==club);
            if(c.xi.Count>0)text.Add("Équipe type : "+string.Join(", ",c.xi.Select(Name))+(mine>0?"\n"+mine+" joueur(s) de votre club y figurent.":""));
            if(text.Count==0)return;
            Mail("Ligue","Cérémonie de fin de saison "+c.year+"–"+(c.year+1),string.Join("\n",text)+"\nLe classement du Ballon d’Or vient des statistiques simulées, pondérées par les titres et le niveau.",c.ballon?.player,c.ballon!=null?"show":null,c.ballon!=null?Showcases.GalaKey(c.year):null);
        }

        // Quotidien : bilan de mi-saison de la direction.
        void StoryDay(Database db)
        {
            if(world==null||life==null||world.managerStatus!="employed"||Story.midSeasonYear==world.year)return;
            if(life.day<DayOf(new DateTime(world.year+1,MidSeasonMonth,1)))return;
            Story.midSeasonYear=world.year;
            var div=world.divisions.FirstOrDefault(d=>d.clubs.Contains(club));if(div==null)return;var table=Table(div.id);var own=table.FirstOrDefault(t=>t.club==club);if(own==null||own.played==0)return;
            int rank=table.IndexOf(own)+1;var objective=world.boardObjectives?.FirstOrDefault(o=>o.club==club&&o.season==world.year);
            float change=objective==null?0:Mathx.Clamp((objective.targetRank-rank)*MidSeasonTrustPerPlace,-MidSeasonTrustMax,MidSeasonTrustMax);life.boardTrust=Mathx.Clamp(life.boardTrust+change,0,100);
            var top=SeasonStatLines(db).Where(l=>l.club==club&&l.goals>0).OrderByDescending(l=>l.goals).ThenBy(l=>l.id,StringComparer.Ordinal).FirstOrDefault();
            string verdict=objective==null?"Aucun objectif n’avait été fixé.":rank<=objective.targetRank?"Vous êtes dans l’objectif ("+objective.targetRank+"e ou mieux).":"Vous êtes en retard sur l’objectif ("+objective.targetRank+"e ou mieux).";
            Mail("Présidence","Bilan de mi-saison",rank+"e sur "+table.Count+" après "+own.played+" matchs : "+own.points+" points, différence "+(own.gf-own.ga).ToString("+0;-0;0")+". "+verdict+(top!=null?" Meilleur buteur du club : "+(db.Find(top.id)?.name??top.id)+" ("+top.goals+").":"")+(change!=0?" Confiance du conseil : "+change.ToString("+0.0;-0.0")+".":""));
        }
        public void StoryDayForTests(Database db)=>StoryDay(db);
        public void RecordSeasonStoryForTests(Database db)=>RecordSeasonStory(db);
        public void CreateIntakeForTests(Database db)=>CreateIntake(db);

        // Présentation de la promotion du centre : les meilleurs profils selon l'estimation du staff.
        void RecordIntake(Database db,List<string> ids)
        {
            var story=Story;story.intakes.RemoveAll(i=>i.club==club&&i.year==world.year);story.intakes.Add(new IntakeRecord{year=world.year,club=club,players=ids});
            story.intakes.RemoveAll(i=>i.year<=world.year-StoryIntakesKept);
        }
        public List<string> IntakeHighlights(Database db,IntakeRecord r,int n)=>r.players.Where(id=>db.Find(id)!=null).OrderByDescending(id=>AcademyEstimate(db,id,true)).ThenBy(id=>id,StringComparer.Ordinal).Take(n).ToList();
        string IntakePresentation(Database db,List<string> ids)
        {
            var r=new IntakeRecord{players=ids};var lines=IntakeHighlights(db,r,3).Select(id=>{var p=db.Find(id);float est=AcademyEstimate(db,id,true);return p.name+" · "+FootballPositions.Label(p.positions?.FirstOrDefault()??p.position)+" · "+p.age+" ans"+(est>0?" · potentiel estimé "+est.ToString("0"):"");});
            return string.Join("\n",lines);
        }
    }
}
