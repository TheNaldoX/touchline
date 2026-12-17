using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Touchline.Core;

// --notes : distribution des notes de match (moteur : journal du club géré ; estimées : matchs des autres clubs rejoués par AiMatchStats).
static class NotesReport
{
    static readonly CultureInfo FR=new CultureInfo("fr-FR");
    static string Line(string label,IList<float> v,IList<float> motm)
    {
        if(v.Count==0)return $"- {label} : aucune note.";
        double mean=v.Average(),sd=Math.Sqrt(v.Average(x=>(x-mean)*(x-mean)));
        return string.Format(FR,"- {0} : {1} notes, moyenne {2:0.00}, écart-type {3:0.00}, ≥ 8 : {4:0.0} %, < 5 : {5:0.0} %, ≥ 9 : {6:0.0} %, homme du match moyen {7:0.00} (≥ 8 dans {8:0} % des matchs).",
            label,v.Count,mean,sd,100.0*v.Count(x=>x>=8)/v.Count,100.0*v.Count(x=>x<5)/v.Count,100.0*v.Count(x=>x>=9)/v.Count,motm.Count==0?0:motm.Average(),motm.Count==0?0:100.0*motm.Count(x=>x>=8)/motm.Count);
    }
    static uint Fnv(string t){uint h=2166136261;foreach(char ch in t){h^=ch;h*=16777619;}return h;}
    public static void Print(Database db,Career c,string club)
    {
        Console.WriteLine("\n## Notes de match\n");
        var notes=new List<MatchNote>();
        foreach(var p in db.players.Where(p=>p.team==club))notes.AddRange(c.PlayerMatchNotes(p.id));
        var byMatch=notes.Where(n=>n.comp!=Career.NationalComp).GroupBy(n=>n.day+"|"+n.comp).Select(g=>g.Max(n=>n.rating)).ToList();
        Console.WriteLine(Line("Moteur (journal du club géré)",notes.Select(n=>n.rating).ToList(),byMatch));
        Console.WriteLine($"  Journal : {c.world.aiDepth.matchNotes.Count} lignes ; agrégats de compétition : {c.world.aiDepth.noteRows.Count} en cours, {c.world.aiDepth.noteArchive.Count} archivées.");
        var all=new List<float>();var best=new List<float>();var rng=new Random(7);
        int Poisson(double mean){double l=Math.Exp(-mean),p=1;int k=0;do{k++;p*=rng.NextDouble();}while(p>l);return k-1;}   // scores tirés comme SimulateFixture (moyennes 1,45 / 1,10)
        var clubs=db.clubs.Where(x=>x.playable&&db.Squad(x.id).Count>=14).ToList();
        for(int i=0;i+1<clubs.Count&&i<1200;i+=2){
            int hg=Poisson(1.45),ag=Poisson(1.1);
            foreach(var side in new[]{0,1}){
                var lines=AiMatchStats.Estimate(db.Squad((side==0?clubs[i]:clubs[i+1]).id),side==0?hg:ag,side==0?ag:hg,0,"n"+i+"/"+side,Fnv);
                all.AddRange(lines.Select(l=>l.rating));if(lines.Count>0)best.Add(lines.Max(l=>l.rating));
            }
        }
        Console.WriteLine(Line("Estimées (matchs des autres clubs)",all,best));
    }
}
