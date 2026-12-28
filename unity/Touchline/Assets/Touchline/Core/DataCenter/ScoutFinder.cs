using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Recherche d'un remplaçant : joueurs du même poste, filtres, titre calculé, rangs percentiles et pistes proches.
    public sealed class ScoutPlayer
    {
        public string id,name,club,group;public int age;public long value;public ScoutLine line;
        public int Minutes=>line.minutes;
        float Per90(float v)=>PlayerAnalytics.Per90(v,line.minutes);
        public float Xg=>Per90(line.xg/1000f);public float Xa=>Per90(line.xa/1000f);public float Threat=>Xg+Xa;
        public float SaveShare=>line.saves+line.conceded>0?100f*line.saves/(line.saves+line.conceded):0;
        public float Saves=>Per90(line.saves);
        public float Get(string axis)
        {
            switch(axis){
                case "xg":return Xg;case "xgShot":return line.shots>0?line.xg/1000f/line.shots:0;case "shots":return Per90(line.shots);
                case "dribbles":return Per90(line.dribbles);case "progressive":return Per90(line.progressive);case "passes":return Per90(line.passes);
                case "keyPasses":return Per90(line.keyPasses);case "xa":return Xa;case "tackles":return Per90(line.tackles);
                case "saves":return Saves;case "saveShare":return SaveShare;case "cleanSheets":return line.apps>0?(float)line.cleanSheets/line.apps:0;
                case "conceded":return -Per90(line.conceded);   // moins on encaisse, mieux on est classé
                default:return 0;
            }
        }
    }
    public sealed class ScoutAxis { public string key,label,family; }
    public sealed class ScoutQuery { public int maxAge,minMinutes;public long maxValue;public bool previous; }   // 0 : pas de limite d'âge ou de valeur
    public sealed class ScoutPick { public ScoutPlayer player;public float[] ranks;public float distance,similarity;public string sentence; }   // similarity : 0-100, voir ScoutFinder.Similarity
    public sealed class ScoutComparison { public ScoutAxis[] axes;public List<ScoutPlayer> players=new List<ScoutPlayer>();public List<float[]> ranks=new List<float[]>();public int rankPool;public string group; }
    public sealed class ScoutFinderReport
    {
        public ScoutPlayer reference;public bool comparable;public string title,radarTitle;
        public List<ScoutPlayer> candidates=new List<ScoutPlayer>(),top=new List<ScoutPlayer>();
        public List<ScoutPick> picks=new List<ScoutPick>(),similar=new List<ScoutPick>();public ScoutAxis[] axes;public float[] referenceRanks;public int rankPool;
    }

    public static class ScoutFinder
    {
        public const int MinSampleMinutes=270;      // trois matchs complets : en dessous, aucune comparaison
        public const int PickCount=5,TableCount=10,SimilarCount=10,CompareMax=3;
        public const float SentenceGap=8f;          // écart de rang (points) à partir duquel une phrase signale une différence

        static ScoutAxis A(string key,string label,string family)=>new ScoutAxis{key=key,label=label,family=family};
        public static ScoutAxis[] Axes(string group)
        {
            var passes=A("passes","Passes","ball");var progressive=A("progressive","Progressives","ball");var dribbles=A("dribbles","Dribbles","ball");
            var xg=A("xg","xG","finish");var keyPasses=A("keyPasses","Passes clés","create");var xa=A("xa","xA","create");var tackles=A("tackles","Tacles+int.","defend");
            switch(group){
                case "GK":return new[]{A("saves","Arrêts","stop"),A("saveShare","% d’arrêts","stop"),A("cleanSheets","Sans but","stop"),A("conceded","Buts évités","stop"),progressive,passes};
                case "DF":return new[]{tackles,xg,dribbles,progressive,passes,keyPasses,xa};
                case "MF":return new[]{xg,A("shots","Tirs","finish"),dribbles,progressive,passes,keyPasses,xa,tackles};
                default:return new[]{xg,A("xgShot","xG par tir","finish"),A("shots","Tirs","finish"),dribbles,progressive,passes,keyPasses,xa};
            }
        }
        public static string GroupName(string group,bool plural)=>
            group=="GK"?(plural?"gardiens":"gardien"):group=="DF"?(plural?"défenseurs":"défenseur"):group=="MF"?(plural?"milieux":"milieu"):(plural?"attaquants":"attaquant");
        public static string Of(string name)=>!string.IsNullOrEmpty(name)&&"AEIOUÉÈÎÏÔÖÂ".IndexOf(char.ToUpperInvariant(name[0]))>=0?"d’"+name:"de "+name;
        public static string Money(long value)=>value<=0?"n.d.":value<1000000?Math.Round(value/1000.0).ToString("0")+" k€":(value/1000000f).ToString(value%1000000==0?"0":"0.0",System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))+" M€";

        static bool Passes(ScoutPlayer p,ScoutQuery q)=>p.Minutes>=Math.Max(1,q.minMinutes)&&(q.maxAge<=0||p.age<=q.maxAge)&&(q.maxValue<=0||p.value>0&&p.value<=q.maxValue);

        public static ScoutFinderReport Build(IEnumerable<ScoutPlayer> players,ScoutPlayer reference,ScoutQuery q)
        {
            var r=new ScoutFinderReport{reference=reference,axes=Axes(reference.group)};bool keeper=reference.group=="GK";
            var same=players.Where(p=>p.group==reference.group&&p.id!=reference.id).ToList();
            r.candidates=same.Where(p=>Passes(p,q)).ToList();
            r.comparable=reference.Minutes>=MinSampleMinutes;
            r.title=Title(reference,r.candidates,q,r.comparable);
            r.top=r.candidates.OrderByDescending(p=>keeper?p.SaveShare:p.Threat).ThenByDescending(p=>p.Minutes).ThenBy(p=>p.id,StringComparer.Ordinal).Take(TableCount).ToList();
            // Rangs : parmi tous les joueurs du poste ayant le temps de jeu demandé, sans filtre d'âge ni de valeur, référence exclue.
            var pool=same.Where(p=>p.Minutes>=Math.Max(MinSampleMinutes,q.minMinutes)).ToList();r.rankPool=pool.Count;
            if(!r.comparable||pool.Count==0){r.radarTitle="";return r;}
            var sorted=r.axes.Select(a=>{var v=pool.Select(p=>p.Get(a.key)).ToArray();Array.Sort(v);return v;}).ToArray();
            float[] Ranks(ScoutPlayer p)=>r.axes.Select((a,i)=>Rank(p.Get(a.key),sorted[i])).ToArray();
            r.referenceRanks=Ranks(reference);
            foreach(var p in r.candidates.Where(p=>p.Minutes>=MinSampleMinutes)){
                var ranks=Ranks(p);float d=0;for(int i=0;i<ranks.Length;i++){float x=ranks[i]-r.referenceRanks[i];d+=x*x;}
                float distance=(float)Math.Sqrt(d/ranks.Length);
                r.picks.Add(new ScoutPick{player=p,ranks=ranks,distance=distance,similarity=Similarity(distance)});
            }
            r.similar=r.picks.OrderBy(x=>x.distance).ThenBy(x=>x.player.id,StringComparer.Ordinal).Take(SimilarCount).ToList();
            r.picks=r.similar.Take(PickCount).ToList();
            foreach(var pick in r.picks)pick.sentence=Sentence(r.axes,pick.ranks,r.referenceRanks);
            r.radarTitle=RadarTitle(r);
            return r;
        }
        // Ressemblance (0-100) : 100 moins l'écart quadratique moyen des rangs (en points de rang). 100 = mêmes rangs sur tous les axes.
        public static float Similarity(float distance)=>Math.Max(0,Math.Min(100,100f-distance));
        // Comparateur : deux ou trois joueurs du même poste (celui du premier), en rangs parmi tous les joueurs suivis du poste ayant au moins MinSampleMinutes.
        // Un joueur d'un autre poste ou sans assez de minutes est écarté.
        public static ScoutComparison Compare(IEnumerable<ScoutPlayer> players,IList<string> ids)
        {
            var all=players as IList<ScoutPlayer>??players.ToList();var c=new ScoutComparison();
            var first=ids.Select(id=>all.FirstOrDefault(p=>p.id==id)).FirstOrDefault(p=>p!=null&&p.Minutes>=MinSampleMinutes);
            if(first==null){c.axes=new ScoutAxis[0];return c;}
            c.group=first.group;c.axes=Axes(first.group);
            var pool=all.Where(p=>p.group==first.group&&p.Minutes>=MinSampleMinutes).ToList();c.rankPool=pool.Count;
            var sorted=c.axes.Select(a=>{var v=pool.Select(p=>p.Get(a.key)).ToArray();Array.Sort(v);return v;}).ToArray();
            foreach(var id in ids.Distinct().Take(CompareMax)){
                var p=pool.FirstOrDefault(x=>x.id==id);if(p==null)continue;
                c.players.Add(p);c.ranks.Add(c.axes.Select((a,i)=>Rank(p.Get(a.key),sorted[i])).ToArray());
            }
            return c;
        }
        // Part (0-100) des valeurs du groupe strictement inférieures, plus la moitié des égales.
        static float Rank(float value,float[] sorted)
        {
            int Lower(bool inclusive){int lo=0,hi=sorted.Length;while(lo<hi){int mid=(lo+hi)/2;if(sorted[mid]<value||inclusive&&sorted[mid]==value)lo=mid+1;else hi=mid;}return lo;}
            int below=Lower(false),upTo=Lower(true);return 100f*(below+(upTo-below)*.5f)/sorted.Length;
        }
        static string Scope(ScoutQuery q)
        {
            var parts=new List<string>();
            if(q.maxValue>0)parts.Add("à "+Money(q.maxValue)+" maximum");
            if(q.maxAge>0)parts.Add(q.maxAge+" ans ou moins");
            if(parts.Count==0)return "Dans votre partie";
            var text=string.Join(" et ",parts);return char.ToUpperInvariant(text[0])+text.Substring(1);
        }
        // Conclusion : ne dit que ce que les valeurs affichées permettent (au moins aussi bien = valeur supérieure ou égale).
        public static string Title(ScoutPlayer reference,IList<ScoutPlayer> candidates,ScoutQuery q,bool comparable)
        {
            bool keeper=reference.group=="GK";string stat=keeper?"% d’arrêts":"xG";
            if(!comparable)return reference.name+" n’a pas encore assez joué pour être comparé";
            if(candidates.Count==0)return "Aucun "+GroupName(reference.group,false)+" ne passe ces filtres";
            float mark=keeper?reference.SaveShare:reference.Xg;
            var better=candidates.Where(p=>(keeper?p.SaveShare:p.Xg)>=mark).ToList();
            if(better.Count==0)return Scope(q)+", personne n’égale le "+stat+" "+Of(reference.name);
            if(better.Count==1)return Scope(q)+", seul "+better[0].name+" égale ou dépasse le "+stat+" "+Of(reference.name);
            return Scope(q)+", "+better.Count+" "+GroupName(reference.group,true)+" égalent ou dépassent le "+stat+" "+Of(reference.name);
        }
        static readonly (string family,string verb)[] Families={("finish","conclut"),("create","crée"),("ball","joue le ballon"),("defend","défend"),("stop","arrête")};
        public static string Sentence(ScoutAxis[] axes,float[] ranks,float[] reference)
        {
            var more=new List<string>();var less=new List<string>();
            foreach(var (family,verb) in Families){
                float sum=0;int n=0;for(int i=0;i<axes.Length;i++)if(axes[i].family==family){sum+=ranks[i]-reference[i];n++;}
                if(n==0)continue;if(sum/n>=SentenceGap)more.Add(verb);else if(sum/n<=-SentenceGap)less.Add(verb);
            }
            string Join(List<string> l)=>l.Count<2?l[0]:string.Join(", ",l.Take(l.Count-1))+" et "+l[l.Count-1];
            string text=more.Count>0&&less.Count>0?Join(more)+" plus que lui, mais "+Join(less)+" moins.":
                more.Count>0?Join(more)+" plus que lui, à niveau proche sur le reste.":
                less.Count>0?Join(less)+" moins que lui, à niveau proche sur le reste.":
                ranks.Zip(reference,(a,b)=>Math.Abs(a-b)).Max()<SentenceGap*2?"profil très proche du sien sur tous les axes.":"profil proche en moyenne, avec des écarts sur certains axes.";
            return char.ToUpperInvariant(text[0])+text.Substring(1);
        }
        static string RadarTitle(ScoutFinderReport r)
        {
            if(r.picks.Count==0)return "Aucune piste avec assez de minutes";
            var first=r.picks[0].player.name;string key=r.reference.group=="GK"?"saveShare":"xg";
            int axis=Array.FindIndex(r.axes,a=>a.key==key);
            var other=r.picks.Skip(1).OrderBy(p=>Math.Abs(p.ranks[axis]-r.referenceRanks[axis])).FirstOrDefault();
            if(other==null||Math.Abs(other.ranks[axis]-r.referenceRanks[axis])>SentenceGap)return first+" a le profil le plus proche "+Of(r.reference.name);
            return first+" a le profil le plus proche, "+other.player.name+(r.reference.group=="GK"?" la même sûreté":" le même sens du but");
        }
    }

    public partial class Career
    {
        // Tous les joueurs suivis d'une saison (hors retraités), avec leur club, âge et valeur actuels.
        public List<ScoutPlayer> ScoutPlayers(Database db,bool previous)
        {
            var list=new List<ScoutPlayer>();if(db==null)return list;
            foreach(var line in ScoutLines(previous)){
                var p=db.Find(line.id);if(p==null||p.team=="retired")continue;
                list.Add(new ScoutPlayer{id=p.id,name=p.name,club=p.team,group=PlayerStats.Group(p.position),age=p.age,value=p.value,line=line});
            }
            return list;
        }
    }
}
