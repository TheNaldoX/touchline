using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Indicateurs d'équipe calculés depuis les lignes DataMatchRecord. Fonctions pures, bornées, sans aléatoire ; formules : docs/CENTRE_DONNEES.md.
    public sealed class TeamAggregate
    {
        public int matches,points,won,drawn,lost,gf,ga;
        public float xgF,xgA,xPoints;
        public float shotsF,shotsA,sotF,sotA,possession,ppdaF,ppdaA,tilt,progressiveF,highRecF,countersF,countersA,spXgF,spXgA,lineF;
        public bool hasPpdaF,hasPpdaA,hasTilt;
        public float XgDiffPerMatch=>matches>0?(xgF-xgA)/matches:0;
        public float LuckPoints=>points-xPoints;   // points réels moins points attendus : positif = réussite
    }

    public static class TeamAnalytics
    {
        // Le xG du moteur sous-estime les buts : rapport buts / xG de 1,18 sur 100 matchs (tools/Calibration, graine 1). Appliqué aux points attendus
        // pour que la chance mesurée soit centrée sur zéro en moyenne.
        public const float EngineXgScale=1.18f;
        public const int MaxGoals=10;                 // la loi de Poisson est tronquée à 10 buts par équipe (probabilité résiduelle négligeable)
        public const int FormShort=5,FormLong=10;
        public const int MinMatchesForRate=3;         // sous ce nombre de matchs, les moyennes sont signalées comme peu fiables

        static double[] Poisson(double lambda)
        {
            var p=new double[MaxGoals+1];double l=Math.Max(1e-6,Math.Min(15,lambda));p[0]=Math.Exp(-l);
            for(int k=1;k<=MaxGoals;k++)p[k]=p[k-1]*l/k;return p;
        }
        // Probabilités de victoire, nul, défaite de l'équipe "pour" selon deux xG (deux lois de Poisson indépendantes, xG x EngineXgScale).
        public static (float win,float draw,float loss) Outcome(float xgFor,float xgAgainst)
        {
            var a=Poisson(xgFor*EngineXgScale);var b=Poisson(xgAgainst*EngineXgScale);double w=0,d=0,l=0;
            for(int i=0;i<=MaxGoals;i++)for(int j=0;j<=MaxGoals;j++){double q=a[i]*b[j];if(i>j)w+=q;else if(i==j)d+=q;else l+=q;}
            double t=w+d+l;if(t<=0)return (0,1,0);return ((float)(w/t),(float)(d/t),(float)(l/t));
        }
        public static float ExpectedPoints(float xgFor,float xgAgainst){var o=Outcome(xgFor,xgAgainst);return 3*o.win+o.draw;}

        // PPDA : passes réussies adverses dans leurs 60 % propres par action défensive (tacle, interception, faute) dans cette zone. Plus bas = pressing plus intense.
        // Indéfini (négatif) sans action défensive.
        public static float Ppda(int opponentPasses,int defensiveActions)=>defensiveActions>0?(float)opponentPasses/defensiveActions:-1f;
        // Inclinaison du terrain : part des passes réussies dans le dernier tiers (0-1) ; 0,5 si aucune.
        public static float FieldTilt(int ours,int theirs)=>ours+theirs>0?(float)ours/(ours+theirs):.5f;

        public static TeamAggregate Aggregate(IEnumerable<DataMatchRecord> records)
        {
            var list=records?.Where(r=>r!=null).ToList()??new List<DataMatchRecord>();var t=new TeamAggregate{matches=list.Count};
            if(list.Count==0)return t;
            int oppP=0,defF=0,myP=0,defA=0,tf=0,ta=0;float poss=0;
            foreach(var r in list){
                t.points+=r.Points;if(r.gf>r.ga)t.won++;else if(r.gf==r.ga)t.drawn++;else t.lost++;t.gf+=r.gf;t.ga+=r.ga;
                t.xgF+=r.xgF;t.xgA+=r.xgA;t.xPoints+=ExpectedPoints(r.xgF,r.xgA);
                t.shotsF+=r.shotsF;t.shotsA+=r.shotsA;t.sotF+=r.sotF;t.sotA+=r.sotA;poss+=r.possF;t.progressiveF+=r.progressiveF;t.highRecF+=r.highRecF;
                t.countersF+=r.countersF;t.countersA+=r.countersA;t.spXgF+=r.spXgF;t.spXgA+=r.spXgA;t.lineF+=r.lineF;
                oppP+=r.oppZonePasses;defF+=r.defActionsF;myP+=r.myZonePasses;defA+=r.defActionsA;tf+=r.finalThirdF;ta+=r.finalThirdA;
            }
            float n=list.Count;t.shotsF/=n;t.shotsA/=n;t.sotF/=n;t.sotA/=n;t.possession=poss/n;t.progressiveF/=n;t.highRecF/=n;t.countersF/=n;t.countersA/=n;t.spXgF/=n;t.spXgA/=n;t.lineF/=n;
            float pf=Ppda(oppP,defF),pa=Ppda(myP,defA);t.hasPpdaF=pf>=0;t.hasPpdaA=pa>=0;t.ppdaF=Math.Max(0,pf);t.ppdaA=Math.Max(0,pa);
            t.hasTilt=tf+ta>0;t.tilt=FieldTilt(tf,ta);
            return t;
        }

        // Filtre : saison (-1 = toutes), compétition ("" = toutes, "L" = championnat, "C" = coupes, sinon identifiant exact), derniers matchs (0 = tous). Ordre chronologique.
        public static List<DataMatchRecord> Filter(IEnumerable<DataMatchRecord> all,int season,string comp,int last,Func<string,bool> isLeague)
        {
            var q=(all??Enumerable.Empty<DataMatchRecord>()).Where(r=>r!=null&&(season<0||r.season==season));
            if(!string.IsNullOrEmpty(comp))q=q.Where(r=>comp=="L"?isLeague!=null&&isLeague(r.comp):comp=="C"?isLeague==null||!isLeague(r.comp):r.comp==comp);
            var list=q.OrderBy(r=>r.season).ThenBy(r=>r.day).ToList();
            if(last>0&&list.Count>last)list=list.Skip(list.Count-last).ToList();
            return list;
        }
        // Lettres V/N/D des derniers matchs (du plus ancien au plus récent).
        public static string[] FormLetters(IList<DataMatchRecord> chronological,int n)=>chronological.Skip(Math.Max(0,chronological.Count-n)).Select(r=>r.Result).ToArray();
        // Moyenne glissante (fenêtre w, bornée au début de la série) pour la tendance de xG.
        public static float[] MovingAverage(IList<float> values,int w)
        {
            var o=new float[values.Count];w=Math.Max(1,w);
            for(int i=0;i<values.Count;i++){int from=Math.Max(0,i-w+1);float s=0;for(int k=from;k<=i;k++)s+=values[k];o[i]=s/(i-from+1);}
            return o;
        }
        // Tirs d'une liste de matchs (côté 0 = nous, 1 = eux) ; les saisons dont le détail est purgé n'en donnent pas.
        public static List<ShotRow> Shots(IEnumerable<DataMatchRecord> records,int side)=>records.SelectMany(r=>DataCenter.ParseShots(r.shots)).Where(s=>s.side==side).ToList();

        // Zones de tir selon la distance au but et le décalage latéral (m) : 0 petite surface, 1 surface axe, 2 surface côtés, 3 hors surface proche, 4 loin.
        public const float SixYardDepth=5.5f,BoxDepth=16.5f,CloseRange=25f,CentralHalfWidth=9.16f,BoxHalfWidth=20.16f;
        public static readonly string[] ZoneLabels={"Petite surface","Surface, axe","Surface, côtés","Hors surface proche","Loin"};
        public static int ShotZone(float u,float v)
        {
            float depth=(1f-u)*MatchDataCapture.PitchLength,lateral=Math.Abs(v-.5f)*MatchDataCapture.PitchWidth;
            if(depth<=SixYardDepth&&lateral<=CentralHalfWidth)return 0;
            if(depth<=BoxDepth&&lateral<=CentralHalfWidth)return 1;
            if(depth<=BoxDepth&&lateral<=BoxHalfWidth)return 2;
            return depth<=CloseRange?3:4;
        }
        public sealed class ZoneStat{public int shots,goals;public float xg;}
        public static ZoneStat[] ZoneStats(IEnumerable<ShotRow> shots)
        {
            var z=new ZoneStat[5];for(int i=0;i<5;i++)z[i]=new ZoneStat();
            foreach(var s in shots){var c=z[ShotZone(s.u,s.v)];c.shots++;c.xg+=s.xg;if(s.outcome=='G')c.goals++;}
            return z;
        }
    }
}
