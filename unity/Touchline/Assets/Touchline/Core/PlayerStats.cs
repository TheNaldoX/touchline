using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Statistiques individuelles par saison (une ligne par joueur, club et saison) ; l'ensemble des lignes forme l'historique de carrière.
    [Serializable] public class PlayerStatLine:ISaveCopy
    {
        public object SaveCopy()=>MemberwiseClone();
        public string id,name,club,group;     // group : GK, DF, MF, FW
        public int season,apps,minutes,goals,assists,cleanSheets,yellows,reds,saves,tackles;
        public int keyPasses;                 // passes menant à un tir (buts compris) ; absent des anciennes sauvegardes : 0
        public float ratingSum;               // somme des notes de match (note moyenne = ratingSum / apps)
        public bool estimated;                // vrai si une partie des matchs vient d'une estimation (match des autres clubs résolu sans le moteur)
        public float Rating=>apps>0?ratingSum/apps:0;
    }
    // Ce qu'un joueur a fait dans un match (entrée de la note).
    public sealed class PlayerMatchLine
    {
        public string id;public int minutes,goals,ownGoals,assists,keyPasses,yellows,reds,saves,tackles,conceded;
        public int clearances,claims,fouls,miscontrols,errors;   // dégagements/blocs, sorties du gardien, fautes commises, mauvais contrôles, erreurs menant à un but
        public float xgShot;public bool cleanSheet;public int result; // result : 1 victoire, 0 nul, -1 défaite
        public float rating;
        public ScoutLine scout;   // tirs, xG, xA, dribbles, passes ; null : non suivis (aucune donnée inventée)
    }

    public static class PlayerStats
    {
        // Note de match 0-10 façon Football Manager, sans aléatoire : base 6, contributions pondérées par poste (GK, DF, MF, FW), réduites pour un temps de jeu court.
        // Calibrée pour une moyenne ~6,6-6,9, l'homme du match souvent ≥ 8 et peu de notes < 5 (voir PlayerStatsTests et SeasonSim --notes).
        public const float BaseRating=6f,GoalBonus=1.1f,DefenderGoalBonus=1.4f,AssistBonus=.7f,ShotChanceBonus=.5f,
            TackleBonus=.1f,TackleCap=.6f,KeyPassBonus=.12f,KeyPassCap=.5f,
            SaveBonus=.2f,SaveCap=1.4f,ConcededMalus=.25f,DefenderConcededMalus=.15f,CleanSheetBonus=.6f,ResultBonus=.3f,YellowMalus=.3f,RedMalus=1.5f,OwnGoalMalus=.8f,
            ClearanceBonus=.08f,ClearanceCap=.4f,ClaimBonus=.05f,ClaimCap=.3f,FoulMalus=.08f,FoulCap=.4f,MiscontrolMalus=.05f,MiscontrolCap=.3f,ErrorMalus=.9f,
            PresenceBonus=.35f,MinRating=3f,MaxRating=10f,FullWeightMinutes=60f;
        public const int MinMinutesForRating=1,MinAppsForRanking=3;
        public const float ErrorWindowSeconds=10f;   // un mauvais contrôle suivi d'un but adverse dans ce délai est une erreur menant au but

        public static string Group(string position)=>FrontOfficeLegends.Group(position);

        public static float Rating(PlayerMatchLine l,string group)
        {
            bool gk=group=="GK",df=group=="DF";float d=0;
            d+=l.goals*(df||gk?DefenderGoalBonus:GoalBonus)+l.assists*AssistBonus+l.xgShot*ShotChanceBonus;
            d+=Math.Min(TackleCap,l.tackles*TackleBonus);
            d+=Math.Min(KeyPassCap,Math.Max(0,l.keyPasses-l.assists)*KeyPassBonus);   // la passe décisive est déjà payée par AssistBonus
            if(df)d+=Math.Min(ClearanceCap,l.clearances*ClearanceBonus);
            if(gk){d+=Math.Min(SaveCap,l.saves*SaveBonus)+Math.Min(ClaimCap,l.claims*ClaimBonus);}
            if(gk||df){d-=l.conceded*(gk?ConcededMalus:DefenderConcededMalus);if(l.cleanSheet)d+=CleanSheetBonus;}
            d-=Math.Min(FoulCap,l.fouls*FoulMalus)+Math.Min(MiscontrolCap,l.miscontrols*MiscontrolMalus)+l.errors*ErrorMalus;
            d+=l.result*ResultBonus-l.yellows*YellowMalus-l.reds*RedMalus-l.ownGoals*OwnGoalMalus;
            d*=Math.Min(1f,l.minutes/FullWeightMinutes);
            d+=PresenceBonus*Math.Min(1f,l.minutes/FullWeightMinutes);
            return Mathx.Clamp(BaseRating+d,MinRating,MaxRating);
        }

        // Lignes de match du côté `side` : titulaires = les 11 premiers de `used` pour le côté 0 (les suivants pour le côté 1), remplaçants et exclusions lus dans les évènements.
        public static List<PlayerMatchLine> FromMatch(IList<string> used,IList<MatchEvent> events,int side,float duration,int goalsFor,int goalsAgainst,Func<string,string> groupOf)
        {
            var lines=new Dictionary<string,PlayerMatchLine>();var slips=new List<(string id,float time)>();var start=new Dictionary<string,float>();var end=new Dictionary<string,float>();
            for(int i=0;i<11&&side*11+i<used.Count;i++){var id=used[side*11+i];lines[id]=new PlayerMatchLine{id=id};start[id]=0;}
            foreach(var e in events){
                if(e.side!=side&&e.kind!="goal")continue;
                switch(e.kind){
                    case "substitution":
                        if(e.player==null)break;
                        if(e.receiver!=null)end[e.receiver]=e.time;
                        lines[e.player]=new PlayerMatchLine{id=e.player};start[e.player]=e.time;break;
                    case "red":if(e.player!=null&&lines.TryGetValue(e.player,out var r)){r.reds++;end[e.player]=e.time;}break;
                    case "yellow":if(e.player!=null&&lines.TryGetValue(e.player,out var y))y.yellows++;break;
                    case "save":if(e.player!=null&&lines.TryGetValue(e.player,out var s))s.saves++;break;
                    case "tackle":case "interception":if(e.player!=null&&lines.TryGetValue(e.player,out var t))t.tackles++;break;
                    case "clearance":case "block":if(e.player!=null&&lines.TryGetValue(e.player,out var cl))cl.clearances++;break;
                    case "claim":if(e.player!=null&&lines.TryGetValue(e.player,out var cm))cm.claims++;break;
                    case "foul":if(e.player!=null&&lines.TryGetValue(e.player,out var fo))fo.fouls++;break;
                    case "miscontrol":if(e.player!=null&&lines.TryGetValue(e.player,out var mc)){mc.miscontrols++;slips.Add((e.player,e.time));}break;
                    case "shot":if(e.player!=null&&lines.TryGetValue(e.player,out var h))h.xgShot+=e.xg;if(!string.IsNullOrEmpty(e.keyPass)&&lines.TryGetValue(e.keyPass,out var kp))kp.keyPasses++;break;
                    case "goal":
                        if(string.IsNullOrEmpty(e.player))break;
                        bool own=e.text!=null&&e.text.Contains("propre but");   // e.side = camp qui marque ; en cas de contre son camp, le joueur est dans l'autre camp
                        if(own){if(e.side!=side&&lines.TryGetValue(e.player,out var o))o.ownGoals++;}
                        else if(e.side!=side){   // but encaissé : le dernier mauvais contrôle récent est une erreur
                            for(int k=slips.Count-1;k>=0;k--)if(e.time-slips[k].time>=0&&e.time-slips[k].time<=ErrorWindowSeconds){if(lines.TryGetValue(slips[k].id,out var er))er.errors++;slips.RemoveAt(k);break;}
                        }
                        else if(e.side==side){
                            if(lines.TryGetValue(e.player,out var g))g.goals++;
                            if(!string.IsNullOrEmpty(e.assist)&&lines.TryGetValue(e.assist,out var a))a.assists++;
                        }
                        break;
                }
            }
            int result=goalsFor>goalsAgainst?1:goalsFor<goalsAgainst?-1:0;
            foreach(var l in lines.Values){
                float from=start[l.id],to=end.TryGetValue(l.id,out var t)?Math.Min(t,duration):duration;
                l.minutes=duration<=0?0:(int)Math.Round(Mathx.Clamp((to-from)/duration,0,1)*90f);
                l.conceded=goalsAgainst;l.cleanSheet=goalsAgainst==0&&l.minutes>=FullWeightMinutes;l.result=result;
                l.rating=Rating(l,groupOf?.Invoke(l.id)??"MF");
            }
            return lines.Values.Where(l=>l.minutes>=MinMinutesForRating).ToList();
        }

        public static PlayerStatLine Line(List<PlayerStatLine> all,string id,string name,string club,string group,int season)
        {
            var l=all.FirstOrDefault(x=>x.id==id&&x.club==club&&x.season==season);
            if(l==null){l=new PlayerStatLine{id=id,name=name,club=club,group=group,season=season};all.Add(l);}
            return l;
        }
        public static void Add(List<PlayerStatLine> all,PlayerMatchLine m,string name,string club,string group,int season)
        {
            var l=Line(all,m.id,name,club,group,season);l.apps++;l.minutes+=m.minutes;l.goals+=m.goals;l.assists+=m.assists;l.keyPasses+=m.keyPasses;l.yellows+=m.yellows;l.reds+=m.reds;l.saves+=m.saves;l.tackles+=m.tackles;
            if(m.cleanSheet&&(group=="GK"||group=="DF"))l.cleanSheets++;l.ratingSum+=m.rating;
        }
        public static PlayerStatLine Total(IEnumerable<PlayerStatLine> lines)
        {
            var t=new PlayerStatLine();foreach(var l in lines){t.id=l.id;t.name=l.name;t.group=l.group;t.apps+=l.apps;t.minutes+=l.minutes;t.goals+=l.goals;t.assists+=l.assists;t.keyPasses+=l.keyPasses;t.cleanSheets+=l.cleanSheets;t.yellows+=l.yellows;t.reds+=l.reds;t.saves+=l.saves;t.tackles+=l.tackles;t.ratingSum+=l.ratingSum;}
            return t;
        }
        public static List<PlayerStatLine> History(List<PlayerStatLine> all,string id)=>(all??new List<PlayerStatLine>()).Where(l=>l.id==id).OrderBy(l=>l.season).ThenBy(l=>l.club,StringComparer.Ordinal).ToList();

        // Classements d'un club sur une saison (totaux par joueur si plusieurs lignes). Égalités : moins de matchs, puis identifiant.
        static IEnumerable<PlayerStatLine> Season(List<PlayerStatLine> all,string club,int season)=>(all??new List<PlayerStatLine>()).Where(l=>l.club==club&&l.season==season);
        public static List<PlayerStatLine> TopScorers(List<PlayerStatLine> all,string club,int season,int n)=>Season(all,club,season).Where(l=>l.goals>0).OrderByDescending(l=>l.goals).ThenBy(l=>l.apps).ThenBy(l=>l.id,StringComparer.Ordinal).Take(n).ToList();
        public static List<PlayerStatLine> TopAssisters(List<PlayerStatLine> all,string club,int season,int n)=>Season(all,club,season).Where(l=>l.assists>0).OrderByDescending(l=>l.assists).ThenBy(l=>l.apps).ThenBy(l=>l.id,StringComparer.Ordinal).Take(n).ToList();
        public static List<PlayerStatLine> BestRatings(List<PlayerStatLine> all,string club,int season,int n)=>Season(all,club,season).Where(l=>l.apps>=MinAppsForRanking).OrderByDescending(l=>l.Rating).ThenByDescending(l=>l.apps).ThenBy(l=>l.id,StringComparer.Ordinal).Take(n).ToList();
    }

    public partial class Career
    {
        public List<PlayerStatLine> playerStats=new List<PlayerStatLine>();   // absent des anciennes sauvegardes : recréé vide au chargement

        // Appelé par RecordWorldMatch pour un match de championnat ou de coupe réellement joué (pas les amicaux). Renvoie les lignes du côté du joueur.
        List<PlayerMatchLine> RecordPlayerStats(Database db,Fixture f)
        {
            if(match==null||world==null||f.league=="friendly")return null;
            playerStats??=new List<PlayerStatLine>();
            bool home=f.home==club;int gf=match.score[home?0:1],ga=match.score[home?1:0];
            string GroupOf(string id)=>PlayerStats.Group(db.Find(id)?.position);
            var lines=PlayerStats.FromMatch(match.used,match.events,0,match.HalfDuration*2f,gf,ga,GroupOf);
            var mine=new List<PlayerMatchLine>();ScoutModel.Measure(match,0,lines);
            foreach(var l in lines){var p=db.Find(l.id);if(p==null||p.team!=club)continue;PlayerStats.Add(playerStats,l,p.name,club,GroupOf(l.id),world.year);AddScoutLine(l);mine.Add(l);}
            NoteManagedMatch(f,home?f.away:f.home,mine);
            var theirs=PlayerStats.FromMatch(match.used,match.events,1,match.HalfDuration*2f,ga,gf,GroupOf);ScoutModel.Measure(match,1,theirs);
            RecordOpponentStats(db,f,theirs);
            return lines;
        }
        public List<PlayerStatLine> PlayerStatHistory(string id)=>AnyPlayerStatHistory(id);
    }
}
