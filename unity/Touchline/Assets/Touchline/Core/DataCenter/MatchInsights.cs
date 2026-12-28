using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Touchline.Core
{
    // Lot « match » du Centre des données : positions moyennes, réseau de passes, pression minute par minute et chaleur par joueur d'un match.
    // Tout vient de l'observateur passif (MatchDataCapture) ; fonctions pures, sans aléatoire. Formules : docs/CENTRE_DONNEES.md.
    public sealed class SpotRow
    {
        public string id;public int side,n;public float x,z;   // repère de l'équipe, en mètres ; n : relevés (un par seconde de jeu)
        public float U=>MatchInsights.Clamp01(.5f+x/MatchDataCapture.PitchLength);
        public float V=>MatchInsights.Clamp01(.5f+z/MatchDataCapture.PitchWidth);
    }
    public sealed class NetworkNode { public string id;public float u,v;public int n,passes; }   // passes : passes réussies données ou reçues parmi les liens tracés
    public sealed class NetworkEdge { public string a,b;public int count; }                      // les deux sens additionnés
    public sealed class PassNetwork
    {
        public List<NetworkNode> nodes=new List<NetworkNode>();public List<NetworkEdge> edges=new List<NetworkEdge>();
        public int MaxEdge=>edges.Count==0?0:edges.Max(e=>e.count);
        public int MaxNode=>nodes.Count==0?0:nodes.Max(n=>n.passes);
    }
    public sealed class MomentumSeries
    {
        public float[] us=new float[MatchDataCapture.MomentumMinutes],them=new float[MatchDataCapture.MomentumMinutes];   // secondes de pression par minute (0-60)
        public float[] balance=new float[MatchDataCapture.MomentumMinutes];                                              // nous moins eux, lissé
        public float[] quarterUs=new float[MatchInsights.Quarters],quarterThem=new float[MatchInsights.Quarters];         // secondes par quart d'heure
        public float Peak=>Math.Max(1f,balance.Max(v=>Math.Abs(v)));
    }
    public sealed class PlayerMatchHeat { public string id;public int n;public int[] cells=new int[MatchDataCapture.Cells]; }   // cells : 0-35, rapporté à la case la plus occupée du joueur
    public sealed class ShotSummary { public int shots,goals;public float xg;public ShotRow best;public float XgPerShot=>shots>0?xg/shots:0; }

    public static class MatchInsights
    {
        public const int Quarters=6,QuarterMinutes=15;
        public const int MomentumWindow=5;            // minutes : la courbe est une moyenne glissante centrée sur 5 minutes
        public const float QuarterEvenSeconds=15f;    // sous 15 s d'écart sur un quart d'heure, aucun camp n'a l'ascendant
        public const int NetworkPlayers=11;           // le réseau montre les onze joueurs les plus présents
        public const int HeatLevels=35;               // la chaleur d'un match est gardée sur 36 niveaux par case (un caractère)
        const string Alphabet="0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";   // 62 valeurs : 0 à 61
        const int MaxMinuteValue=60;
        static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
        public static float Clamp01(float v)=>v<0?0:v>1?1:v;
        static string N(float v,string format="0.00")=>v.ToString(format,Inv).Replace('.',',');

        // ---- Positions moyennes ----
        // camp>joueur>x>z>relevés, x et z en décimètres dans le repère de l'équipe.
        public static string EncodeSpots(IEnumerable<PlayerHeat> heat)
        {
            var sb=new StringBuilder();
            foreach(var h in heat??Enumerable.Empty<PlayerHeat>()){
                if(h==null||h.n<=0||string.IsNullOrEmpty(h.id))continue;
                if(sb.Length>0)sb.Append(';');
                sb.Append(h.side).Append('>').Append(h.id).Append('>').Append((int)Math.Round(h.AverageX*10)).Append('>').Append((int)Math.Round(h.AverageZ*10)).Append('>').Append(h.n);
            }
            return sb.ToString();
        }
        public static List<SpotRow> ParseSpots(string text)
        {
            var list=new List<SpotRow>();if(string.IsNullOrEmpty(text))return list;
            foreach(var token in text.Split(';')){
                var f=token.Split('>');if(f.Length!=5)continue;
                if(!int.TryParse(f[0],NumberStyles.Integer,Inv,out int side)||!int.TryParse(f[2],NumberStyles.Integer,Inv,out int x)||!int.TryParse(f[3],NumberStyles.Integer,Inv,out int z)||!int.TryParse(f[4],NumberStyles.Integer,Inv,out int n)||n<=0)continue;
                list.Add(new SpotRow{side=side,id=f[1],x=x/10f,z=z/10f,n=n});
            }
            return list;
        }
        // Positions moyennes d'une saison (cumul des joueurs du club dirigé).
        public static List<SpotRow> SeasonSpots(IEnumerable<DataPlayerSeason> players,int season)
            =>(players??Enumerable.Empty<DataPlayerSeason>()).Where(p=>p!=null&&p.season==season&&p.n>0).Select(p=>new SpotRow{id=p.id,side=0,n=p.n,x=p.sx/p.n,z=p.sz/p.n}).ToList();
        public static List<(string from,string to,int count)> SeasonLinks(IEnumerable<DataMatchRecord> records)
        {
            var totals=new Dictionary<(string,string),int>();
            foreach(var r in records??Enumerable.Empty<DataMatchRecord>())foreach(var l in DataCenter.ParseLinks(r.links)){var key=(l.from,l.to);totals.TryGetValue(key,out int c);totals[key]=c+l.count;}
            return totals.Select(k=>(k.Key.Item1,k.Key.Item2,k.Value)).ToList();
        }

        // ---- Réseau de passes ----
        // Nœuds : les joueurs les plus présents (relevés), placés à leur position moyenne. Liens : passes réussies entre deux nœuds, les deux sens additionnés.
        public static PassNetwork Network(IEnumerable<SpotRow> spots,IEnumerable<(string from,string to,int count)> links,int side=0,int maxNodes=NetworkPlayers)
        {
            var net=new PassNetwork();
            foreach(var s in (spots??Enumerable.Empty<SpotRow>()).Where(s=>s!=null&&s.side==side).GroupBy(s=>s.id).Select(g=>g.First()).OrderByDescending(s=>s.n).ThenBy(s=>s.id,StringComparer.Ordinal).Take(Math.Max(0,maxNodes)))
                net.nodes.Add(new NetworkNode{id=s.id,u=s.U,v=s.V,n=s.n});
            var by=net.nodes.ToDictionary(n=>n.id,n=>n,StringComparer.Ordinal);var merged=new Dictionary<(string,string),int>();
            foreach(var (from,to,count) in links??Enumerable.Empty<(string,string,int)>()){
                if(count<=0||from==to||!by.ContainsKey(from)||!by.ContainsKey(to))continue;
                var key=string.CompareOrdinal(from,to)<0?(from,to):(to,from);merged.TryGetValue(key,out int c);merged[key]=c+count;
                by[from].passes+=count;by[to].passes+=count;
            }
            net.edges=merged.Select(k=>new NetworkEdge{a=k.Key.Item1,b=k.Key.Item2,count=k.Value}).OrderByDescending(e=>e.count).ThenBy(e=>e.a,StringComparer.Ordinal).ThenBy(e=>e.b,StringComparer.Ordinal).ToList();
            return net;
        }
        public static string NetworkReading(PassNetwork net,Func<string,string> nameOf)
        {
            if(net==null||net.edges.Count==0)return "Aucune passe réussie relevée entre ces joueurs.";
            var e=net.edges[0];var hub=net.nodes.OrderByDescending(n=>n.passes).ThenBy(n=>n.id,StringComparer.Ordinal).First();
            return "Relation la plus utilisée : "+nameOf(e.a)+" et "+nameOf(e.b)+" ("+e.count+" passes réussies). Joueur le plus sollicité : "+nameOf(hub.id)+" ("+hub.passes+" passes données ou reçues).";
        }

        // ---- Pression territoriale minute par minute ----
        // Deux caractères par minute (nous, eux) : secondes de pression ramenées à une minute de 60 s, de 0 à 60. Vide si rien n'a été relevé.
        public static string EncodeMomentum(int[] pressure,float secondsPerMinute)
        {
            int minutes=MatchDataCapture.MomentumMinutes;
            if(pressure==null||pressure.Length!=2*minutes||secondsPerMinute<=0||pressure.All(v=>v==0))return "";
            float ticksPerMinute=secondsPerMinute*10f;var sb=new StringBuilder(2*minutes);
            for(int m=0;m<minutes;m++)for(int side=0;side<2;side++){
                int v=(int)Math.Round(MaxMinuteValue*pressure[side*minutes+m]/ticksPerMinute);sb.Append(Alphabet[v<0?0:v>MaxMinuteValue?MaxMinuteValue:v]);
            }
            return sb.ToString();
        }
        public static MomentumSeries ParseMomentum(string text)
        {
            int minutes=MatchDataCapture.MomentumMinutes;if(string.IsNullOrEmpty(text)||text.Length!=2*minutes)return null;
            var s=new MomentumSeries();
            for(int m=0;m<minutes;m++){
                int a=Alphabet.IndexOf(text[2*m]),b=Alphabet.IndexOf(text[2*m+1]);if(a<0||b<0||a>MaxMinuteValue||b>MaxMinuteValue)return null;
                s.us[m]=a;s.them[m]=b;s.quarterUs[m/QuarterMinutes]+=a;s.quarterThem[m/QuarterMinutes]+=b;
            }
            int half=MomentumWindow/2;
            for(int m=0;m<minutes;m++){
                int from=Math.Max(0,m-half),to=Math.Min(minutes-1,m+half);float sum=0;
                for(int k=from;k<=to;k++)sum+=s.us[k]-s.them[k];
                s.balance[m]=sum/(to-from+1);
            }
            return s;
        }
        // Somme de plusieurs matchs (confrontations) : quarts d'heure seulement.
        public static (float[] us,float[] them,int matches) QuarterTotals(IEnumerable<DataMatchRecord> records)
        {
            var us=new float[Quarters];var them=new float[Quarters];int n=0;
            foreach(var r in records??Enumerable.Empty<DataMatchRecord>()){var s=ParseMomentum(r?.momentum);if(s==null)continue;n++;for(int q=0;q<Quarters;q++){us[q]+=s.quarterUs[q];them[q]+=s.quarterThem[q];}}
            return (us,them,n);
        }
        public static string QuarterLabel(int q)=>q*QuarterMinutes+"e-"+(q+1)*QuarterMinutes+"e";
        public static string Duration(float seconds){int s=(int)Math.Round(seconds);return s>=60?s/60+" min "+(s%60).ToString("00",Inv)+" s":s+" s";}
        public static string MomentumReading(MomentumSeries s)
        {
            if(s==null)return "Pression non relevée pour ce match.";
            int ours=0,theirs=0,best=-1;float bestGap=0;
            for(int q=0;q<Quarters;q++){
                float gap=s.quarterUs[q]-s.quarterThem[q];
                if(gap>QuarterEvenSeconds)ours++;else if(gap<-QuarterEvenSeconds)theirs++;
                if(gap>bestGap){bestGap=gap;best=q;}
            }
            string text="Ascendant : vous sur "+ours+" quart(s) d’heure, l’adversaire sur "+theirs+", "+(Quarters-ours-theirs)+" équilibré(s).";
            if(best>=0&&bestGap>QuarterEvenSeconds)text+=" Votre temps fort : "+QuarterLabel(best)+" ("+Duration(s.quarterUs[best])+" de pression contre "+Duration(s.quarterThem[best])+").";
            return text;
        }

        // ---- Chaleur par joueur d'un match ----
        // joueur>48 caractères>relevés ; chaque case vaut 0 à 35, rapportée à la case la plus occupée du joueur (la carte est relative, pas en secondes).
        public static string EncodeHeat(IEnumerable<PlayerHeat> heat,int side)
        {
            var sb=new StringBuilder();
            foreach(var h in heat??Enumerable.Empty<PlayerHeat>()){
                if(h==null||h.side!=side||h.n<=0||string.IsNullOrEmpty(h.id)||h.cells==null||h.cells.Length!=MatchDataCapture.Cells)continue;
                int peak=h.cells.Max();if(peak<=0)continue;
                if(sb.Length>0)sb.Append(';');
                sb.Append(h.id).Append('>');
                foreach(int c in h.cells)sb.Append(Alphabet[(int)Math.Round((double)HeatLevels*c/peak)]);
                sb.Append('>').Append(h.n);
            }
            return sb.ToString();
        }
        public static List<PlayerMatchHeat> ParseHeat(string text)
        {
            var list=new List<PlayerMatchHeat>();if(string.IsNullOrEmpty(text))return list;
            foreach(var token in text.Split(';')){
                var f=token.Split('>');if(f.Length!=3||f[1].Length!=MatchDataCapture.Cells||!int.TryParse(f[2],NumberStyles.Integer,Inv,out int n)||n<=0)continue;
                var h=new PlayerMatchHeat{id=f[0],n=n};bool ok=true;
                for(int i=0;i<h.cells.Length;i++){int v=Alphabet.IndexOf(f[1][i]);if(v<0||v>HeatLevels){ok=false;break;}h.cells[i]=v;}
                if(ok)list.Add(h);
            }
            return list.OrderByDescending(h=>h.n).ThenBy(h=>h.id,StringComparer.Ordinal).ToList();
        }
        // Part des positions relevées dans le camp adverse (colonnes de la moitié offensive), 0-1 ; -1 sans relevé.
        public static float OpponentHalfShare(int[] cells)
        {
            if(cells==null||cells.Length!=MatchDataCapture.Cells)return -1;int total=0,high=0;
            for(int i=0;i<cells.Length;i++){total+=cells[i];if(i%MatchDataCapture.Cols>=MatchDataCapture.Cols/2)high+=cells[i];}
            return total>0?(float)high/total:-1;
        }

        // ---- Tirs ----
        public static string OutcomeLabel(char outcome)=>outcome=='G'?"but":outcome=='S'?"arrêté":outcome=='W'?"poteau":outcome=='B'?"contré":"non cadré";
        public static string OriginLabel(char origin)=>origin=='c'?"sur corner":origin=='f'?"sur coup franc":origin=='t'?"sur touche":origin=='n'?"penalty":"dans le jeu";
        public static ShotSummary Summary(IEnumerable<ShotRow> shots,int side)
        {
            var s=new ShotSummary();
            foreach(var r in shots??Enumerable.Empty<ShotRow>()){
                if(r==null||r.side!=side)continue;s.shots++;s.xg+=r.xg;if(r.outcome=='G')s.goals++;
                if(s.best==null||r.xg>s.best.xg)s.best=r;
            }
            return s;
        }
        public static string ShotReading(ShotSummary s)
        {
            if(s==null||s.shots==0)return "Aucun tir.";
            return s.shots+(s.shots>1?" tirs":" tir")+" pour "+N(s.xg)+" xG ("+N(s.XgPerShot)+" par tir), "+s.goals+(s.goals>1?" buts":" but")+". Meilleure occasion : "+s.best.minute+"e minute, "+N(s.best.xg)+" xG, "+OutcomeLabel(s.best.outcome)+".";
        }
    }
}
