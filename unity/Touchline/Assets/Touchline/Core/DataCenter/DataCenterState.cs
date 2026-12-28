using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Touchline.Core
{
    // Une ligne par match officiel du club dirigé. Le côté "pour" (F) est toujours le club dirigé, "contre" (A) l'adversaire.
    // Étend MatchSummary (40 derniers matchs, bureau) sans le remplacer : ici toutes les saisons conservées, avec zones, pressing et coups de pied arrêtés.
    [Serializable] public class DataMatchRecord
    {
        public int season,day;public string comp,opponent;public bool home;
        public int gf,ga,shotsF,shotsA,sotF,sotA,possF;          // possF : % de possession
        public float xgF,xgA;
        public int passesF,passesA,okF,okA;                        // passes tentées et réussies (moteur)
        public int oppZonePasses,myZonePasses;                     // passes réussies adverses / nôtres dans leurs 60 % propres (numérateur du PPDA)
        public int defActionsF,defActionsA;                        // tacles, interceptions, fautes dans la zone de pressing adverse
        public int finalThirdF,finalThirdA,progressiveF,progressiveA;
        public int highRecF,highRecA,countersF,countersA,crossesF,crossesA,throughF,throughA;
        public int cornersF,cornersA,foulsF,foulsA,offsidesF,offsidesA;
        public int spShotsF,spShotsA;public float spXgF,spXgA;     // tirs et xG issus de corners, coups francs, touches (penalty exclu)
        public float lineF,lineA;                                   // hauteur moyenne du bloc défensif depuis son but (m)
        public string shots="";                                     // détail des tirs ; vidé au-delà de DataCenter.ShotDetailSeasons saisons
        public string links="";                                     // réseau de passes du club : de>vers>nombre séparés par ;
        public string spots="";                                     // positions moyennes des deux camps (MatchInsights.EncodeSpots) ; même durée de conservation que les tirs
        public string momentum="";                                  // pression territoriale par minute, deux caractères par minute (MatchInsights.EncodeMomentum)
        public string heat="";                                      // chaleur par joueur du club pour ce match ; gardée pour les DataCenter.HeatDetailMatches derniers matchs
        public string Result=>FormGuide.Letter(true,gf,ga);
        public int Points=>gf>ga?3:gf==ga?1:0;
    }
    // Cumul saisonnier d'un joueur du club dirigé (côté 0) : chaleur et circulation du ballon.
    [Serializable] public class DataPlayerSeason
    {
        public string id;public int season,matches;
        public int[] cells=new int[MatchDataCapture.Cells];
        public float sx,sz;public int n,passes,progressive,received;
    }
    [Serializable] public class DataCenterState
    {
        public List<DataMatchRecord> matches=new List<DataMatchRecord>();
        public List<DataPlayerSeason> players=new List<DataPlayerSeason>();
        public List<DataClubSeason> clubs=new List<DataClubSeason>();   // buts attendus par club, championnat du club dirigé, saison en cours (lot saison)
    }

    public sealed class ShotRow { public int minute,side;public float u,v,xg;public char outcome,origin;public string player,keyPass=""; }   // keyPass : passeur du tir (absent des lignes enregistrées avant le lot 2)

    public static class DataCenter
    {
        public const int ShotDetailSeasons=2,PlayerSeasonsKept=3,MaxRecords=400,MaxLinks=30;
        public const int HeatDetailMatches=10;            // la chaleur par joueur d'un match n'est gardée que pour les dix derniers matchs (ceux du rapport d'après-match)
        public const float SetPieceWindowSeconds=12f;     // un tir est issu d'un coup de pied arrêté s'il suit la remise en jeu de moins de 12 s
        static readonly CultureInfo Inv=CultureInfo.InvariantCulture;

        public static char OutcomeCode(string outcome)=>outcome=="but"?'G':outcome=="arrêt"?'S':outcome=="poteau"?'W':outcome=="contré"?'B':'O';
        public static bool IsSetPiece(char origin)=>origin=='c'||origin=='f'||origin=='t';

        public static DataMatchRecord Build(MatchState m,int season,int day,string comp,string opponent,bool home)
        {
            var r=new DataMatchRecord{season=season,day=day,comp=comp,opponent=opponent,home=home,gf=m.score[0],ga=m.score[1],shotsF=m.shots[0],shotsA=m.shots[1]};
            var a=m.metrics[0];var b=m.metrics[1];var d=m.data??new MatchDataCapture();
            r.sotF=a.shotsOnTarget;r.sotA=b.shotsOnTarget;r.xgF=a.xg;r.xgA=b.xg;
            float poss=a.possessionSeconds+b.possessionSeconds;r.possF=poss>0?(int)Math.Round(100f*a.possessionSeconds/poss):50;
            r.passesF=m.passes[0];r.passesA=m.passes[1];r.okF=m.completedPasses[0];r.okA=m.completedPasses[1];
            r.oppZonePasses=d.ownZonePasses[1];r.myZonePasses=d.ownZonePasses[0];
            r.finalThirdF=d.finalThirdPasses[0];r.finalThirdA=d.finalThirdPasses[1];r.progressiveF=d.progressivePasses[0];r.progressiveA=d.progressivePasses[1];
            r.highRecF=a.highRecoveries;r.highRecA=b.highRecoveries;r.countersF=a.counters;r.countersA=b.counters;r.crossesF=a.crosses;r.crossesA=b.crosses;r.throughF=a.throughBalls;r.throughA=b.throughBalls;
            r.cornersF=a.corners;r.cornersA=b.corners;r.foulsF=a.fouls;r.foulsA=b.fouls;r.offsidesF=a.offsides;r.offsidesA=b.offsides;
            r.lineF=a.defensiveSamples>0?a.AverageLine+MatchMaps.PitchHalfLength:0;r.lineA=b.defensiveSamples>0?b.AverageLine+MatchMaps.PitchHalfLength:0;
            foreach(var e in m.events){
                if(e.kind!="tackle"&&e.kind!="interception"&&e.kind!="foul")continue;
                if(MatchMaps.Normalise(m,e).u>=PressZoneU){if(e.side==0)r.defActionsF++;else r.defActionsA++;}
            }
            var rows=ShotRows(m,d);var sb=new StringBuilder();
            foreach(var s in rows){
                if(sb.Length>0)sb.Append(';');
                sb.Append(s.minute).Append('|').Append((int)Math.Round(s.u*100)).Append('|').Append((int)Math.Round(s.v*100)).Append('|').Append((int)Math.Round(s.xg*1000)).Append('|').Append(s.outcome).Append('|').Append(s.side).Append('|').Append(s.player).Append('|').Append(s.origin).Append('|').Append(s.keyPass);
                if(IsSetPiece(s.origin)){if(s.side==0){r.spShotsF++;r.spXgF+=s.xg;}else{r.spShotsA++;r.spXgA+=s.xg;}}
            }
            r.shots=sb.ToString();
            var top=d.links.Where(l=>d.heat.Any(h=>h.id==l.from&&h.side==0)&&d.heat.Any(h=>h.id==l.to&&h.side==0)).OrderByDescending(l=>l.count).ThenBy(l=>l.from,StringComparer.Ordinal).ThenBy(l=>l.to,StringComparer.Ordinal).Take(MaxLinks);
            r.links=string.Join(";",top.Select(l=>l.from+">"+l.to+">"+l.count.ToString(Inv)));
            r.spots=MatchInsights.EncodeSpots(d.heat);r.momentum=MatchInsights.EncodeMomentum(d.pressure,m.SecondsPerMinute);r.heat=MatchInsights.EncodeHeat(d.heat,0);
            return r;
        }
        // Zone de pressing : u >= 0,4 dans le repère de l'équipe qui défend (les 60 % du terrain côté but adverse), soit x >= -10,5 m.
        public const float PressZoneU=.4f;

        public static List<ShotRow> ShotRows(MatchState m,MatchDataCapture d)
        {
            var dots=MatchMaps.Shots(m);var list=new List<ShotRow>();int k=0;
            foreach(var e in m.events){
                if(e.kind!="shot")continue;if(k>=dots.Count)break;var dot=dots[k++];
                char origin='p';
                if(d?.marks!=null)for(int i=d.marks.Count-1;i>=0;i--){var mk=d.marks[i];if(mk.side==e.side&&e.time>=mk.time&&e.time-mk.time<=SetPieceWindowSeconds){origin=mk.kind=="corner"?'c':mk.kind=="free-kick"?'f':mk.kind=="throw-in"?'t':'n';break;}}
                list.Add(new ShotRow{minute=dot.minute,side=dot.side,u=dot.u,v=dot.v,xg=dot.xg,outcome=OutcomeCode(dot.outcome),origin=origin,player=dot.player??"",keyPass=e.keyPass??""});
            }
            return list;
        }
        public static List<ShotRow> ParseShots(string text)
        {
            var list=new List<ShotRow>();if(string.IsNullOrEmpty(text))return list;
            foreach(var token in text.Split(';')){
                var f=token.Split('|');if(f.Length<8)continue;
                if(!int.TryParse(f[0],NumberStyles.Integer,Inv,out int min)||!int.TryParse(f[1],NumberStyles.Integer,Inv,out int u)||!int.TryParse(f[2],NumberStyles.Integer,Inv,out int v)||!int.TryParse(f[3],NumberStyles.Integer,Inv,out int xg)||!int.TryParse(f[5],NumberStyles.Integer,Inv,out int side))continue;
                list.Add(new ShotRow{minute=min,u=u/100f,v=v/100f,xg=xg/1000f,outcome=f[4].Length>0?f[4][0]:'O',side=side,player=f[6],origin=f[7].Length>0?f[7][0]:'p',keyPass=f.Length>8?f[8]:""});
            }
            return list;
        }
        public static List<(string from,string to,int count)> ParseLinks(string text)
        {
            var list=new List<(string,string,int)>();if(string.IsNullOrEmpty(text))return list;
            foreach(var token in text.Split(';')){var f=token.Split('>');if(f.Length==3&&int.TryParse(f[2],NumberStyles.Integer,Inv,out int c))list.Add((f[0],f[1],c));}
            return list;
        }

        // Ajoute la chaleur et la circulation du match (côté 0) au cumul saisonnier des joueurs.
        public static void AddPlayers(DataCenterState state,MatchDataCapture d,int season)
        {
            if(d==null)return;
            foreach(var h in d.heat){
                if(h.side!=0)continue;
                var p=state.players.FirstOrDefault(x=>x.id==h.id&&x.season==season);
                if(p==null){p=new DataPlayerSeason{id=h.id,season=season};state.players.Add(p);}
                if(h.n>0)p.matches++;
                for(int i=0;i<p.cells.Length&&i<h.cells.Length;i++)p.cells[i]+=h.cells[i];
                p.sx+=h.sx;p.sz+=h.sz;p.n+=h.n;p.passes+=h.passes;p.progressive+=h.progressive;p.received+=h.received;
            }
        }
        // Allège la sauvegarde : détail des tirs et réseaux limités aux dernières saisons, cumuls joueurs limités, nombre de lignes borné.
        public static void Prune(DataCenterState state,int season)
        {
            foreach(var r in state.matches)if(r.season<season-ShotDetailSeasons+1){r.shots="";r.links="";r.spots="";r.momentum="";}
            for(int i=0;i<state.matches.Count-HeatDetailMatches;i++)state.matches[i].heat="";
            state.players.RemoveAll(p=>p.season<season-PlayerSeasonsKept+1);
            state.clubs.RemoveAll(c=>c.season<season);
            if(state.matches.Count>MaxRecords)state.matches.RemoveRange(0,state.matches.Count-MaxRecords);
        }
    }

    public partial class Career
    {
        public DataCenterState DataState()=>world==null?null:(world.dataCenter??=new DataCenterState());
        // Appelé par RecordWorldMatch pour un match officiel réellement joué par le moteur (pas les amicaux).
        void RecordDataCenter(Fixture f)
        {
            if(match==null||world==null||f==null||f.league=="friendly")return;
            var state=DataState();bool home=f.home==club;
            state.matches.Add(Touchline.Core.DataCenter.Build(match,world.year,f.day,f.league,home?f.away:f.home,home));
            Touchline.Core.DataCenter.AddPlayers(state,match.data,world.year);
            RecordDeservedEngine(f);
            Touchline.Core.DataCenter.Prune(state,world.year);
        }
    }
}
