// Complements de l'import (feat/db-polish) : clubs isoles, stades Wikidata, notes tirees de la valeur (Bresil, Japon), potentiel selon la trajectoire de valeur.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Touchline.Core;

static partial class P
{
    static readonly string[] ModelLeagues={"bra.1","bra.2","jpn.1"};   // championnats sans club EA : notes tirees de la valeur Transfermarkt
    // 3. Clubs EA isoles : rattaches a un vivier (europe) ou a un championnat « recrutement uniquement ». Revenus : mediane du groupe x spread par force EA.
    static Dictionary<string,List<(string key,string id)>> AddHomeClubs(Dictionary<string,List<EaFcRow>> eaClubs,Dictionary<string,string> clubMap,Dictionary<string,ClubData> clubById,List<ClubData> newClubs,Dictionary<string,string> clubShort,Dictionary<string,int> leagueTier)
    {
        var members=new Dictionary<string,List<(string key,string id)>>();
        foreach(var h in NewLeagues.Homes)
        {
            if(!eaClubs.ContainsKey(h.key)||clubMap.ContainsKey(h.key))continue;
            var c=NewLeagues.MakeHomeClub(h);clubMap[h.key]=c.id;newClubs.Add(c);clubById[c.id]=c;clubShort[c.id]=NewLeagues.Short(c.name);
            if(!members.TryGetValue(h.league,out var l))members[h.league]=l=new List<(string,string)>();l.Add((h.key,c.id));
        }
        foreach(var kv in members)
        {
            var revs=LeagueRevenueModel.Revenues(NewLeagues.HomeMedianRevenueM(kv.Key)*1e6,kv.Value.Select(m=>(m.id,(float)eaClubs[m.key].OrderByDescending(r=>r.overall).Take(14).Average(r=>(double)r.overall),false)).ToList());
            foreach(var m in kv.Value){var c=clubById[m.id];c.annualRevenue=revs[m.id];c.financeSource="Estimation de jeu · revenus estimés selon le niveau du championnat d’origine et la force de l’effectif EA";}
            if(kv.Key!="europe")leagueTier[kv.Key]=1;
        }
        return members;
    }

    // 1. Stades : Wikidata (CC0) par pays ; clubs sans stade documente seulement.
    static readonly Dictionary<string,string> LeagueCountry=new Dictionary<string,string>
    {
        {"ger","Germany"},{"swe","Sweden"},{"nor","Norway"},{"pol","Poland"},{"den","Denmark"},{"rou","Romania"},{"kor","South Korea"},{"ind","India"},{"irl","Ireland"},{"usa","United States"},
        {"arg","Argentina"},{"bra","Brazil"},{"col","Colombia"},{"mex","Mexico"},{"ksa","Saudi Arabia"},{"per","Peru"},{"chi","Chile"},{"uru","Uruguay"},{"ecu","Ecuador"},{"rsa","South Africa"},
        {"chn","People's Republic of China"},{"jpn","Japan"},{"aus","Australia"},{"sui","Switzerland"},{"ven","Venezuela"},{"par","Paraguay"},{"bol","Bolivia"},{"tha","Thailand"},{"uae","United Arab Emirates"}
    };
    static readonly Dictionary<string,string> EuropeCountry=new Dictionary<string,string>{{"Finlande","Finland"},{"Grèce","Greece"},{"Azerbaïdjan","Azerbaijan"},{"Bulgarie","Bulgaria"},{"Chypre","Cyprus"},{"Ukraine","Ukraine"}};
    static bool NoStadium(ClubData c)=>string.IsNullOrEmpty(c.stadium)||c.stadium.Contains("documenté");
    static void ApplyStadiums(Database db,string wdPath,JsonSerializerOptions opt,Action<string> R)
    {
        if(!File.Exists(wdPath)){R("Stades : fichier Wikidata absent, aucun stade ajoute");return;}
        var wd=JsonSerializer.Deserialize<Dictionary<string,List<VenueCandidate>>>(File.ReadAllText(wdPath),opt);
        int todo=0,found=0,withCap=0;var missing=new List<string>();var perLeague=new SortedDictionary<string,(int n,int ok)>(StringComparer.Ordinal);
        foreach(var c in db.clubs.Where(NoStadium))
        {
            todo++;string country=null;string pre=(c.league??"").Split('.')[0];
            if(c.league=="europe")EuropeCountry.TryGetValue(c.country??"",out country);else LeagueCountry.TryGetValue(pre,out country);
            VenueCandidate v=null;if(country!=null&&wd.TryGetValue(country,out var cands))v=StadiumMatch.Pick(c.name,c.reserve,cands);
            (int n,int ok) st=perLeague.TryGetValue(c.league??"",out var cur)?cur:(0,0);
            if(v==null){missing.Add(c.name+" ["+c.league+"]");perLeague[c.league??""]=(st.n+1,st.ok);continue;}
            found++;c.stadium=v.venueLabel;c.stadiumSource="Wikidata (CC0), https://www.wikidata.org/wiki/"+v.venue;
            int cap=StadiumMatch.ReliableCapacity(v.cap);c.stadiumCapacity=cap;
            if(cap>0){withCap++;c.capacitySource="Wikidata (CC0), propriété P1083 du stade https://www.wikidata.org/wiki/"+v.venue;}else c.capacitySource="Capacité non documentée";
            perLeague[c.league??""]=(st.n+1,st.ok+1);
        }
        R($"Stades Wikidata : {found}/{todo} clubs sans stade renseignes ({withCap} avec capacite)");
        foreach(var kv in perLeague)R($"  {kv.Key} : {kv.Value.ok}/{kv.Value.n}");
        R("  sans stade : "+string.Join(", ",missing));
    }
    // Les champs de stade des clubs deja presents dans database.json (les nouveaux clubs sont serialises apres coup).
    static void SyncStadiumFields(JsonArray rootClubs,IEnumerable<ClubData> clubs)
    {
        var byId=clubs.ToDictionary(c=>c.id);
        foreach(var n in rootClubs)
        {
            if(!byId.TryGetValue(n["id"].ToString(),out var c))continue;
            n["stadium"]=c.stadium;n["stadiumSource"]=c.stadiumSource;n["stadiumCapacity"]=c.stadiumCapacity;n["capacitySource"]=c.capacitySource;
        }
    }

    // 4. Notes tirees de la valeur Transfermarkt pour les clubs sans EA des championnats ModelLeagues (modele ValueRatingModel, ajuste ici sur les joueurs EA apparies a une cotation).
    static HashSet<string> RateFromValue(List<PlayerData> rest,List<PlayerData> eaTrain,Dictionary<string,TmProfile> tmOf,Dictionary<string,ClubData> clubById,Dictionary<string,int> leagueTier,HashSet<string> protect,Action<string> R)
    {
        var rated=new HashSet<string>();
        int Tier(string lg)=>leagueTier.GetValueOrDefault(lg??"",2);
        var rows=eaTrain.Select(p=>{var lg=clubById[p.team].league;return (p.value,p.age,ValueRatingModel.LeagueGroup(lg,Tier(lg)),p.rating);}).ToList();
        var model=ValueRatingModel.Fit(rows);
        R($"Modele note ~ valeur (v{ValueRatingModel.ModelVersion}) : note = {model.coef[0]:F3} + {model.coef[1]:F3}*ln(valeur) + {model.coef[2]:F3}*max(0,age-30) + {model.coef[3]:F3}*max(0,24-age) + {model.coef[4]:F3}*[autre D1] + {model.coef[5]:F3}*[D2 ou moins] (n={rows.Count}, ecart-type des residus {model.ResidualSd(rows):F2} points ; coefficients par defaut du code : ecart-type {ValueRatingModel.Default.ResidualSd(rows):F2})");
        // Validation hors echantillon par championnat : residu moyen sur les joueurs EA (modele ajuste sans ce championnat).
        foreach(var lg in new[]{"bra.1","col.1","arg.1","uru.1","per.1","ecu.1","chi.1","chn.1","ksa.1","aus.1","kor.1","usa.1","mex.1"})
        {
            var inL=eaTrain.Where(p=>clubById[p.team].league==lg).ToList();if(inL.Count<15)continue;
            var m2=ValueRatingModel.Fit(eaTrain.Where(p=>clubById[p.team].league!=lg).Select(p=>{var l2=clubById[p.team].league;return (p.value,p.age,ValueRatingModel.LeagueGroup(l2,Tier(l2)),p.rating);}).ToList());
            var res=inL.Select(p=>p.rating-m2.Rate(p.value,p.age,lg,Tier(lg))).ToList();
            R($"  hors echantillon {lg} : n={inL.Count}, residu moyen {res.Average():+0.0;-0.0}, ecart absolu moyen {res.Average(Math.Abs):F1}");
        }
        foreach(var g in rest.Where(p=>ModelLeagues.Contains(clubById[p.team].league)).GroupBy(p=>clubById[p.team].league).OrderBy(g=>g.Key,StringComparer.Ordinal))
        {
            int n=0,prot=0;double r0=0,r1=0,v0=0,v1=0;int kept=0;
            foreach(var p in g)
            {
                if(protect.Contains(p.id)){prot++;continue;}   // note evaluee a la main (reference salariale sourcee) : conservee
                if(!tmOf.TryGetValue(p.id,out var t)||t.value<=0){kept++;continue;}
                string lg=g.Key;float old=p.rating;long oldValue=p.value;
                p.value=t.value;p.valueSource="Transfermarkt (jeu de données salimt/football-datasets), "+t.valueDate;
                string[] pos;string lev;PositionFamiliarity.Assign(p.positions!=null&&p.positions.Length>0?p.positions[0]:(p.position=="GB"?"GK":p.position),p.positions?.Skip(1),t.position,p.preferredFoot,null,out pos,out lev);
                p.positions=pos;p.positionLevels=lev;p.position=EaFcMapping.Group(pos[0]);
                p.rating=model.Rate(t.value,p.age,lg,Tier(lg));
                p.attributes=OpenDataRatings.BuildAttributes(p,OpenDataRatings.Archetype(p));
                p.potential=PotentialModel.Compute(p.id,p.rating,p.age,lg,Tier(lg),t.value);
                p.assessment="Note dérivée de la valeur de marché Transfermarkt, de l'âge et du niveau du championnat (modèle Touchline v"+ValueRatingModel.ModelVersion+", ajusté sur les joueurs EA SPORTS FC 27 cotés) ; référence de jeu, pas attributs mesurés.";
                n++;r0+=old;r1+=p.rating;v0+=oldValue;v1+=p.value;rated.Add(p.id);
            }
            R($"  {g.Key} : {n} joueurs notes par le modele ({kept} sans cotation gardes, {prot} evalues a la main gardes) ; note moyenne {r0/Math.Max(1,n):F1} -> {r1/Math.Max(1,n):F1}, valeur moyenne {v0/Math.Max(1,n)/1e6:F2} M -> {v1/Math.Max(1,n)/1e6:F2} M");
        }
        return rated;
    }

    // 6. Potentiel selon la trajectoire de la valeur de marche (PotentialTrend).
    static Func<int,double> lastExpected;
    static Dictionary<string,float> ApplyPotentialTrend(IEnumerable<PlayerData> players,Dictionary<string,TmProfile> tmOf,Dictionary<string,List<(string date,long value)>> hist,Action<string> R)
    {
        var before=new Dictionary<string,float>();int signal=0,up=0,down=0;var byAge=new SortedDictionary<int,List<float>>();
        int Bucket(int a)=>Math.Min(PotentialTrend.MaxAge,Math.Max(17,a));
        // 1. croissance de chaque joueur du jeu ; 2. croissance attendue = mediane des joueurs du jeu du meme age ; 3. variation de potentiel.
        var info=new List<(PlayerData p,double g,int ageObs)>();
        foreach(var p in players)
        {
            if(p.age>PotentialTrend.MaxAge+1||!tmOf.TryGetValue(p.id,out var t)||!hist.TryGetValue(t.id,out var pts))continue;
            double g=PotentialTrend.Growth(pts);if(double.IsNaN(g))continue;
            int ageObs=PotentialTrend.AgeAt(t.birth,pts.Max(x=>x.date));if(ageObs<0)continue;
            info.Add((p,g,ageObs));
        }
        var mean=info.GroupBy(x=>Bucket(x.ageObs)).ToDictionary(g=>g.Key,g=>{var o=g.Select(x=>x.g).OrderBy(x=>x).ToList();return o[o.Count/2];});
        Func<int,double> expected=a=>mean.TryGetValue(Bucket(a),out var m)?m:PotentialTrend.ExpectedGrowth(a);
        R("  croissance annualisee mediane de ln(valeur) par age a la derniere cotation (joueurs du jeu) : "+string.Join(", ",mean.OrderBy(k=>k.Key).Select(k=>k.Key+" ans "+k.Value.ToString("0.00",CultureInfo.InvariantCulture))));
        foreach(var (p,g,ageObs) in info)
        {
            float delta=PotentialTrend.Delta(ageObs,g,expected);float pot0=p.potential;
            p.potential=PotentialTrend.Apply(p.rating,p.potential,p.age,delta);
            before[p.id]=pot0;signal++;if(p.potential>pot0)up++;else if(p.potential<pot0)down++;
            if(!byAge.TryGetValue(Bucket(ageObs),out var l))byAge[Bucket(ageObs)]=l=new List<float>();l.Add(p.potential-pot0);
        }
        lastExpected=expected;
        R($"Potentiel et trajectoire de valeur (PotentialTrend v{PotentialTrend.ModelVersion}) : {signal} joueurs avec trajectoire, potentiel releve {up}, abaisse {down}, inchange {signal-up-down}");
        foreach(var kv in byAge)R($"  age a la derniere cotation {kv.Key}{(kv.Key==17?"-":kv.Key==25?"+":"")} : n={kv.Value.Count}, variation moyenne {kv.Value.Average():+0.00;-0.00;0.00}");
        return before;
    }
}
