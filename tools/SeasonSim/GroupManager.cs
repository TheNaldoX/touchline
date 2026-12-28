// Groupe de clubs pour SeasonSim (--group) : rachète dès que le conseil l'accepte, place des jeunes à chaque mercato,
// fait un transfert interne par saison et affiche le bilan par saison (prix, solde annuel, valeur de revente, progression des placés).
// --group-flip : revend chaque club en fin de saison pour mesurer ce que coûte un aller-retour.
using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using Touchline.Core;
static class GroupManager{
 static readonly CultureInfo FR=CultureInfo.GetCultureInfo("fr-FR");
 const int SquadFloor=27,PlacedPerSeason=3; // le gestionnaire simulé garde 26 joueurs (trêves internationales) et place trois jeunes par saison au plus
 static int placedYear=-1,placedCount;
 static string M(long v)=>(v/1e6).ToString("0.00",FR);
 static readonly List<string> Lines=new();static readonly Dictionary<string,float> placedAt=new();
 static int purchases,refusals,placements,buys,sales,forced,lastTry=-999;static long paid,resold;static string lastRefusal="";
 public static void Step(Database db,Career c,bool flip){
  if(c.world.managerStatus!="employed"||c.frontOffice==null)return;
  try{
   if(c.GroupClubs.Count<ClubGroup.MaxOwned&&c.life.day-lastTry>=30){
    lastTry=c.life.day;string country=db.clubs.First(x=>x.id==c.club).country;
    foreach(var plan in new[]{false,true}){
     var best=db.clubs.Where(k=>k.id!=c.club&&k.playable&&!k.reserve&&k.annualRevenue<=c.life.revenue*ClubGroup.MaxRevenueShare&&c.Owned(k.id)==null&&db.Squad(k.id).Count>=18)
      .OrderByDescending(k=>k.country==country).ThenByDescending(k=>k.annualRevenue).ThenBy(k=>k.id,StringComparer.Ordinal).Take(400)
      .Select(k=>c.AcquisitionOffer(db,k.id,plan)).FirstOrDefault(o=>o.verdict.approved);
     if(best==null){if(plan){refusals++;var sample=db.clubs.Where(k=>k.id!=c.club&&k.playable&&!k.reserve&&k.annualRevenue<=c.life.revenue*ClubGroup.MaxRevenueShare).OrderByDescending(k=>k.annualRevenue).Select(k=>c.AcquisitionOffer(db,k.id,true)).FirstOrDefault();lastRefusal=sample==null?"aucun club":string.Join(", ",sample.verdict.titles);}continue;}
     c.AcquireClub(db,best.club.id,plan);purchases++;paid+=best.price;
     Lines.Add($"  {c.world.year} jour {c.life.day} : rachat de {best.club.name} ({best.club.league}, recettes {M(best.club.annualRevenue)} M€) pour {M(best.price)} M€{(plan?" en trois versements":"")} ; trésorerie restante {M(c.life.cash)} M€");break;
    }
   }
   if(c.WindowOpen&&c.life.day%5==0)foreach(var o in c.GroupClubs){
    foreach(var p in db.Squad(c.club).Where(p=>p.age>=ClubGroup.PlacedMinAge&&p.age<=ClubGroup.PlacedMaxAge&&!p.Goalkeeper).OrderBy(p=>p.rating).ThenBy(p=>p.id,StringComparer.Ordinal).Take(2))
     if(db.Squad(c.club).Count>=SquadFloor&&Quota(c)&&c.GroupPlacementBlocker(db,p.id,o.club)==null){placedCount++;c.PlaceInGroup(db,p.id,o.club);placements++;placedAt[p.id]=p.rating;}
    if(c.GroupMovesLeft(o.club)==ClubGroup.MaxMovesPerSeason){
     var star=db.Squad(o.club).OrderByDescending(p=>p.rating).ThenBy(p=>p.id,StringComparer.Ordinal).FirstOrDefault(p=>c.GroupBuyBlocker(db,p.id)==null);
     if(star!=null){c.BuyFromGroup(db,star.id);buys++;}
     else if(db.Squad(c.club).Count>=SquadFloor+1){var spare=db.Squad(c.club).OrderBy(p=>p.rating).ThenBy(p=>p.id,StringComparer.Ordinal).FirstOrDefault(p=>c.GroupSaleBlocker(db,p.id,o.club)==null);if(spare!=null){c.SellToGroup(db,spare.id,o.club);sales++;}}
    }
   }
  }catch(InvalidOperationException e){if(!e.Message.Contains("match"))Lines.Add($"  {c.world.year} jour {c.life.day} : {e.Message}");}
 }
 static bool Quota(Career c){if(placedYear!=c.world.year){placedYear=c.world.year;placedCount=0;}return placedCount<PlacedPerSeason;}
 static readonly Dictionary<string,OwnedClub> seen=new();
 public static void EndSeason(Database db,Career c,int year,bool flip){
  foreach(var gone in seen.Keys.Where(id=>c.Owned(id)==null).ToList()){forced++;Lines.Add($"  {year} : {db.clubs.First(x=>x.id==gone).name} n'est plus dans le groupe (cession imposée ou changement de club)");seen.Remove(gone);}
  foreach(var o in c.GroupClubs.ToList()){
   seen[o.club]=o;var data=db.clubs.First(x=>x.id==o.club);var kids=c.GroupPlaced(db,o.club);
   float gain=placedAt.Count==0?0:placedAt.Average(k=>(db.Find(k.Key)?.rating??k.Value)-k.Value);
   long resale=c.OwnedResalePrice(db,o.club);
   Lines.Add($"  {year} : {data.name} ({data.league}) solde annuel {M(o.lastNetYear==year?o.lastNet:0)} M€, remontées cumulées {M(o.dividends)} M€, déficits couverts {M(o.covered)} M€, annuités restantes {o.instalmentsLeft}, valeur de revente {M(resale)} M€ pour {M(o.price)} M€ payés, placés {kids.Count}, gain moyen des placés {gain.ToString("0.00",FR)}");
   if(flip){try{long before=c.life.cash;c.SellOwnedClub(db,o.club);resold+=c.life.cash-before;seen.Remove(o.club);}catch(InvalidOperationException){}}
  }
  Lines.Add($"  {year} : trésorerie {M(c.life.cash)} M€, recettes {M(c.life.revenue)} M€, dette {M(c.world.debt)} M€, fair-play {c.FairPlay(db).level}, confiance {c.life.boardTrust:0}");
 }
 public static void Print(Database db,Career c){
  Console.WriteLine("\n## Groupe de clubs\n");foreach(var l in Lines)Console.WriteLine(l);
  long value=c.GroupClubs.Sum(o=>c.OwnedResalePrice(db,o.club)),net=c.GroupClubs.Sum(o=>o.dividends-o.covered-o.invested);
  Console.WriteLine($"  Bilan : {purchases} rachat(s) pour {M(paid)} M€, {refusals} mois sans club accepté ({lastRefusal}), {placements} placement(s), {buys} achat(s) et {sales} vente(s) internes, {forced} sortie(s) du groupe, reventes {M(resold)} M€, valeur de revente actuelle {M(value)} M€.");
 }
}
