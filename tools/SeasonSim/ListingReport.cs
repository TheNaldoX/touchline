using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using Touchline.Core;
// --listings : joueurs listés, vendus, prêtés par fenêtre et par division ; cohérence des prêts, prix, plafonds par club.
static class ListingReport
{
    static readonly CultureInfo FR=new CultureInfo("fr-FR");
    sealed class Row{public int loanListed,listed,sold,loaned,expired,elsewhere,withdrawn;}
    static readonly SortedDictionary<string,Row> byWindow=new(),byWindowTier=new();
    static readonly Dictionary<string,int> perClub=new();static readonly List<double> priceRatio=new(),loanGap=new(),rankOfListed=new();
    static int starterListed,starListed,loanSameLeague,loanTotal,loanHighClub,keyListed,recalled,swaps;static readonly int[] reasons=new int[12];
    static Database db;static Career c;
    static Row R(SortedDictionary<string,Row> d,string k){if(!d.TryGetValue(k,out var r))d[k]=r=new Row();return r;}
    static string Tier(string club){var t=db.clubs.FirstOrDefault(x=>x.id==club);if(t?.league==null)return "?";var bits=t.league.Split('.');return bits.Length>1?"D"+bits[1]:"D?";}
    static float Level(string club)=>(float)db.players.Where(p=>p.team==club).Select(p=>p.rating+p.development).OrderByDescending(v=>v).Take(11).DefaultIfEmpty(30).Average();
    public static void Attach(Database d,Career career)
    {
        db=d;c=career;
        career.listingEvent=(kind,l)=>{
            var w=R(byWindow,l.window);var wt=R(byWindowTier,l.window+" "+Tier(l.club));
            switch(kind){
                case "listed":w.listed++;wt.listed++;if(l.loan)w.loanListed++;reasons[Math.Max(0,Math.Min(11,l.reason))]++;perClub[l.window+"/"+l.club]=perClub.GetValueOrDefault(l.window+"/"+l.club)+1;
                    if(!l.loan&&l.value>0)priceRatio.Add((double)l.asking/l.value);
                    {var squad=db.players.Where(p=>p.team==l.club).OrderByDescending(p=>p.rating+p.development).ThenBy(p=>p.id,StringComparer.Ordinal).Select(p=>p.id).ToList();int rk=squad.IndexOf(l.player);rankOfListed.Add(rk);if(rk>=0&&rk<5)starListed++;if(rk>=0&&rk<14)keyListed++;if(rk>=0&&rk<11)starterListed++;}break;
                case "sold":w.sold++;wt.sold++;break;
                case "loaned":w.loaned++;wt.loaned++;loanTotal++;
                    {var p=db.Find(l.player);if(p!=null){var owner=db.clubs.First(x=>x.id==l.club);var host=db.clubs.First(x=>x.id==p.team);loanGap.Add(p.rating+p.development-Level(p.team));if(owner.league==host.league)loanSameLeague++;if(host.annualRevenue>owner.annualRevenue*1.2)loanHighClub++;}}break;
                case "expired":w.expired++;wt.expired++;break;
                case "elsewhere":w.elsewhere++;wt.elsewhere++;break;
                case "withdrawn":w.withdrawn++;wt.withdrawn++;break;
                case "recalled":recalled++;break;
                case "swap":swaps++;break;
            }
        };
    }
    static string Stat(List<double> v)=>v.Count==0?"n/a":$"min {v.Min():0.00}, médiane {v.OrderBy(x=>x).ElementAt(v.Count/2):0.00}, max {v.Max():0.00}";
    public static void Print()
    {
        Console.WriteLine("\n## Listes des transferts et des prêts\n");
        Console.WriteLine("| Fenêtre | Listés | dont prêts | Vendus (liste) | Prêtés | Expirés | Partis ailleurs | Retirés | Taux conclu |\n|---|---|---|---|---|---|---|---|---|");
        foreach(var kv in byWindow)Console.WriteLine($"| {kv.Key} | {kv.Value.listed} | {kv.Value.loanListed} | {kv.Value.sold} | {kv.Value.loaned} | {kv.Value.expired} | {kv.Value.elsewhere} | {kv.Value.withdrawn} | {(kv.Value.listed==0?0:100.0*(kv.Value.sold+kv.Value.loaned)/kv.Value.listed):0} % |");
        Console.WriteLine("\nPar division (premier chiffre : listés / vendus / prêtés) :");
        foreach(var g in byWindowTier.GroupBy(k=>k.Key.Substring(k.Key.IndexOf(' ')+1)).OrderBy(g=>g.Key))Console.WriteLine($"- {g.Key} : {g.Sum(k=>k.Value.listed)} / {g.Sum(k=>k.Value.sold)} / {g.Sum(k=>k.Value.loaned)}");
        Console.WriteLine($"\nPrêts rappelés par le prêteur en janvier : {recalled} ; échanges entre clubs : {swaps}.");
        var totalTransfers=c.world.aiTransfers.Count;int viaList=byWindow.Values.Sum(r=>r.sold);
        Console.WriteLine($"\nTransferts IA enregistrés (derniers 3000) : {totalTransfers}, dont via la liste (toutes saisons) : {viaList}.");
        Console.WriteLine($"Plafond par club et par fenêtre : max {(perClub.Count==0?0:perClub.Values.Max())} listés, clubs concernés {perClub.Count}.");
        Console.WriteLine($"Titulaires clés listés (rang < 14) : {keyListed}, titulaires (rang < 11) : {starterListed}, étoiles (rang < 5) : {starListed}. Rang médian des listés : {(rankOfListed.Count==0?0:rankOfListed.OrderBy(x=>x).ElementAt(rankOfListed.Count/2))}.");
        Console.WriteLine($"Prix demandé / valeur : {Stat(priceRatio)}.");
        Console.WriteLine($"Prêts : {loanTotal}, écart niveau joueur - niveau du club d'accueil : {Stat(loanGap)}, même championnat : {loanSameLeague}, club d'accueil bien plus riche : {loanHighClub}.");
        Console.WriteLine("Motifs : "+string.Join(", ",Enumerable.Range(1,10).Select(i=>TransferListRules.ReasonLabel(i)+" "+reasons[i])));
        Console.WriteLine($"Listes actives en fin de simulation : {c.ActiveListings(false).Count()} transferts, {c.ActiveListings(true).Count()} prêts.");
    }
}
