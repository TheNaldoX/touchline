using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Préparation physique : charge, fatigue et risque estimés depuis les règles du jeu. Indices de jeu, pas un diagnostic médical.
    public sealed class HealthRow
    {
        public string id,name,position,advice,tone;
        public float fitness,riskPct,acwr=-1,proneness,relapse;
        public int minutes7,minutes28,restDays=-1,injuryDays;
        public bool injured;
    }
    public sealed class HealthSummary { public int injured,toRest,fresh;public float averageFitness,weekBalance;public List<HealthRow> rows=new List<HealthRow>(); }

    public static class HealthAnalytics
    {
        public const int AcuteDays=7,ChronicDays=28;
        public const float AcwrHigh=1.5f,AcwrLow=.8f;          // rapport charge aiguë / chronique : au-dessus de 1,5 la charge récente est brutale (repère courant en préparation physique)
        public const float RiskHighPct=2.0f,RiskMidPct=1.3f;   // risque estimé après un match : base du jeu 0,9 % pour un joueur frais
        public const float LowFitness=60f,FreshFitness=90f;
        public const int HeavyMinutes28=PlayerAnalytics.LoadHeavyMinutes,LightMinutes28=PlayerAnalytics.LoadLightMinutes;

        // Charge aiguë (7 jours) / charge chronique (moyenne hebdomadaire sur 28 jours). -1 sans charge chronique.
        public static float Acwr(int minutes7,int minutes28)
        {
            float chronic=minutes28/(ChronicDays/(float)AcuteDays);return chronic<=0?-1f:minutes7/chronic;
        }
        // Risque, en %, qu'un joueur se blesse après un match joué : exactement la règle de Career (MatchInjuryBase x (1 + manque de condition / 35) x fragilité x rechute).
        public static float MatchInjuryRiskPct(float fitness,float proneness,float relapseFactor)
        {
            float f=Math.Max(0,Math.Min(100,fitness));return 100f*Career.MatchInjuryBase*(1+(100-f)/Career.MatchInjuryFitnessScale)*InjuryProneness.Factor(proneness)*Math.Max(1f,relapseFactor);
        }
        public static string Advice(bool injured,float riskPct,float fitness,float acwr,int minutes28,out string tone)
        {
            tone="blue";
            if(injured){tone="red";return "Indisponible";}
            if(riskPct>=RiskHighPct||fitness<LowFitness){tone="red";return "Ménager : repos conseillé";}
            if(acwr>AcwrHigh||minutes28>=HeavyMinutes28){tone="orange";return "Charge élevée : faire tourner";}
            if(riskPct>=RiskMidPct){tone="orange";return "À surveiller";}
            if(fitness>=FreshFitness&&minutes28<=LightMinutes28){tone="lime";return "Frais : peut jouer plus";}
            tone="blue";return "Rien à signaler";
        }
    }

    public partial class Career
    {
        // Lignes de santé de l'effectif, de la plus urgente à la moins urgente. Minutes tirées du journal des notes (matchs officiels).
        public HealthSummary BuildHealth(Database db)
        {
            var summary=new HealthSummary();if(world==null||db==null)return summary;
            foreach(var p in db.Squad(club)){
                var notes=PlayerMatchNotes(p.id);
                var row=new HealthRow{id=p.id,name=p.name,position=p.position,fitness=p.fitness,proneness=p.injuryProneness,relapse=RelapseFactor(p.id)};
                var inj=Injury(p.id);row.injured=inj!=null;row.injuryDays=inj?.remaining??0;
                row.minutes28=notes.Where(n=>n.day<=life.day&&life.day-n.day<HealthAnalytics.ChronicDays).Sum(n=>n.minutes);
                row.minutes7=notes.Where(n=>n.day<=life.day&&life.day-n.day<HealthAnalytics.AcuteDays).Sum(n=>n.minutes);
                var last=notes.Where(n=>n.day<=life.day).OrderByDescending(n=>n.day).FirstOrDefault();row.restDays=last==null?-1:life.day-last.day;
                row.acwr=HealthAnalytics.Acwr(row.minutes7,row.minutes28);row.riskPct=HealthAnalytics.MatchInjuryRiskPct(p.fitness,p.injuryProneness,row.relapse);
                row.advice=HealthAnalytics.Advice(row.injured,row.riskPct,p.fitness,row.acwr,row.minutes28,out row.tone);
                summary.rows.Add(row);
            }
            summary.rows=summary.rows.OrderBy(r=>r.injured?0:r.tone=="red"?1:r.tone=="orange"?2:r.tone=="lime"?4:3).ThenByDescending(r=>r.riskPct).ThenBy(r=>r.id,StringComparer.Ordinal).ToList();
            summary.injured=summary.rows.Count(r=>r.injured);summary.toRest=summary.rows.Count(r=>!r.injured&&r.tone=="red");summary.fresh=summary.rows.Count(r=>r.tone=="lime");
            summary.averageFitness=summary.rows.Count==0?0:summary.rows.Average(r=>r.fitness);summary.weekBalance=WeekFitnessBalance();
            return summary;
        }
    }
}
