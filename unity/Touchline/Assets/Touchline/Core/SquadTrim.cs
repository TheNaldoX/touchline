// Reduction d'un effectif trop gros : garde les joueurs a conserver (portrait, reference salariale, joueur libre), les gardiens,
// un minimum par ligne, les meilleurs jeunes (par potentiel), puis complete par la note.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    public static class SquadTrim
    {
        public const int Goalkeepers=3,MinDef=8,MinMid=8,MinAtt=5,Youth=5,YouthMaxAge=21;
    public static List<PlayerData> Select(List<PlayerData> squad,HashSet<string> protect,int target)
    {
        var sel=new List<PlayerData>();
        void Add(PlayerData p){if(!sel.Contains(p))sel.Add(p);}
        foreach(var p in squad.Where(p=>protect.Contains(p.id)))Add(p);
        IEnumerable<PlayerData> Best(Func<PlayerData,bool> f)=>squad.Where(f).OrderByDescending(p=>p.rating).ThenBy(p=>p.id,StringComparer.Ordinal);
        foreach(var p in Best(x=>x.Goalkeeper).Take(Goalkeepers))Add(p);
        foreach(var (grp,min) in new[]{("DEF",MinDef),("MIL",MinMid),("ATT",MinAtt)})
            foreach(var p in Best(x=>x.position==grp&&!x.Goalkeeper).Take(Math.Max(0,min-sel.Count(s=>s.position==grp&&!s.Goalkeeper))))Add(p);
        foreach(var p in squad.Where(x=>x.age<=YouthMaxAge).OrderByDescending(x=>x.potential).ThenBy(x=>x.id,StringComparer.Ordinal).Take(Youth))if(sel.Count<target)Add(p);
        foreach(var p in Best(x=>true))if(sel.Count<target)Add(p);
        return sel;
    }
}
}

namespace Touchline.Core
{
    // Revenus des clubs d'un championnat ajoute : mediane du championnat x 6^(0,5 - rang/(n-1)) selon la force de l'effectif
    // (meilleur ~2,45x, dernier ~0,41x ; equipes reserves 0,4x). Mediane = niveau du championnat (voir tools/DbImport/NewLeagues.cs).
    public static class LeagueRevenueModel
    {
        public const double Spread=6,ReserveFactor=.4;
        public static Dictionary<string,long> Revenues(double medianRevenue,List<(string id,float strength,bool reserve)> clubs)
        {
            var res=new Dictionary<string,long>();
            var ranked=clubs.Where(c=>!c.reserve).OrderByDescending(c=>c.strength).ThenBy(c=>c.id,StringComparer.Ordinal).ToList();
            for(int i=0;i<ranked.Count;i++)res[ranked[i].id]=Round(medianRevenue*Math.Pow(Spread,.5-(ranked.Count>1?i/(double)(ranked.Count-1):.5)));
            foreach(var c in clubs.Where(c=>c.reserve))res[c.id]=Round(medianRevenue*ReserveFactor);
            return res;
        }
        static long Round(double v)=>(long)(Math.Round(v/1000)*1000);
    }
}
