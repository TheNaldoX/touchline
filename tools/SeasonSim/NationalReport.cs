using System;
using System.Collections.Generic;
using System.Linq;
using Touchline.Core;

// --national : le club dirige aussi la sélection de son joueur le plus représenté (matchs simulés, ou moteur avec --nationalengine) ;
// compte rendu des tournois d'été et de leur effet sur la préparation des clubs.
static class NationalReport
{
    public static int AbsentPeak,RestingPeak,UnavailablePeak,Matches;
    static readonly List<string> Lines=new List<string>();
    static readonly Dictionary<int,float[]> OwnFitness=new Dictionary<int,float[]>();   // année -> condition moyenne du club géré (avant le tournoi, après le retour)
    static int lastAbsent;

    public static void Appoint(Database db,Career c,string club)
    {
        c.NationalDayForTests(db);
        var nation=db.Squad(club).Select(p=>Career.NationOf(p.nationality)).Where(x=>x.Length>0).GroupBy(x=>x).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key,StringComparer.Ordinal).First().Key;
        c.AppointNationalManager(db,nation);Console.WriteLine($"Sélection dirigée : {nation} ({c.NationalRank(nation)}e, Elo {c.Elo(nation):0})");
    }
    // Échantillon quotidien : joueurs absents (tournoi), au repos, et indisponibles dans les clubs.
    public static void Sample(Database db,Career c)
    {
        var n=c.NationalStateView;if(n.absences.Count==0){lastAbsent=0;return;}
        int absent=n.absences.Where(a=>!a.resting).Sum(a=>a.ids.Split(',').Length),resting=n.absences.Where(a=>a.resting).Sum(a=>a.ids.Split(',').Length);
        AbsentPeak=Math.Max(AbsentPeak,absent);RestingPeak=Math.Max(RestingPeak,resting);
        UnavailablePeak=Math.Max(UnavailablePeak,db.players.Count(p=>p.unavailableDays>0&&p.team!=null&&p.team!="free"&&p.team!="retired"));
        int year=c.Date.Year;var own=c.life.players.Where(p=>db.Find(p.id)?.team==c.club).ToList();if(own.Count==0)return;
        if(!OwnFitness.TryGetValue(year,out var f)){f=new float[]{own.Average(p=>p.fitness),-1};OwnFitness[year]=f;}
        if(resting>0&&absent==0&&f[1]<0&&lastAbsent>0)f[1]=own.Average(p=>p.fitness);
        lastAbsent=absent;
    }
    public static void Print(Database db,Career c)
    {
        var n=c.NationalStateView;Console.WriteLine("\n## Sélections nationales\n");
        Console.WriteLine($"Nations classées : {n.ratings.Count} ; matchs de sélection joués par le manager : {Matches} ; équipes en tournoi, pic de joueurs absents des clubs : {AbsentPeak}, au repos au retour : {RestingPeak}, pic d'indisponibles tous clubs : {UnavailablePeak}.");
        foreach(var h in n.honours.OrderBy(h=>h.year))Console.WriteLine($"- {Career.TournamentLabel(h.comp.Length>2&&char.IsDigit(h.comp[h.comp.Length-1])?h.comp.Substring(0,h.comp.Length-4):h.comp)} {h.year} : {Career.NationLabel(h.champion)} bat {Career.NationLabel(h.runnerUp)}"+(h.managedStage>=0?$" ; votre étape : {Career.StageLabel(h.managedStage)}":""));
        foreach(var kv in OwnFitness.OrderBy(k=>k.Key))Console.WriteLine($"- Condition moyenne du club géré {kv.Key} : {kv.Value[0]:0.0} avant le tournoi, {(kv.Value[1]<0?"(pas de retour observé)":kv.Value[1].ToString("0.0")+" au retour")}");
        Console.WriteLine("Top 10 Elo : "+string.Join(", ",c.NationalRanking().Take(10).Select((r,i)=>$"{i+1}. {Career.NationLabel(r.nation)} {r.elo:0}")));
        if(c.ManagesNation||n.managed!="")Console.WriteLine($"Votre sélection : {Career.NationLabel(n.managed)} {c.NationalRank(n.managed)}e, confiance fédération {n.federationTrust:0}");
        else Console.WriteLine("Aucune sélection dirigée à la fin (licenciement ou démission).");
        Console.WriteLine("Actualités récentes :");foreach(var item in c.NationalNewsFeed().Take(6))Console.WriteLine("  - "+item.text);
    }
}
