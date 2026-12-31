// Défis pour SeasonSim (--challenge <id>) : le club est celui du défi dans le championnat du club donné. Le gestionnaire vend les gros
// salaires hors des 14 meilleurs pendant le mercato, accepte les offres et rembourse la dette, pour mesurer si un défi financier est jouable.
using System;using System.Linq;using Touchline.Core;
static class ChallengeManager{
 const int KeepBest=14,MinSquad=26,ListPerWeek=3;const long CashReservePercent=5;   // MinSquad : le gestionnaire ne vend plus sous cet effectif (marge pour les absences en sélection)
 static int sold,listed;static long repaid,fees;
 static float Ab(PlayerData p)=>p.rating+p.development;
 public static string Club(Database db,string id,string club)=>Challenges.PickClub(db,id,db.clubs.First(x=>x.id==club).league)??club;
 public static void Step(Database db,Career c){
  if(!c.ChallengeActive||c.world.managerStatus!="employed")return;bool money=c.challenge.id==Challenges.Finances||c.challenge.id==Challenges.Wages;if(!money)return;
  try{
   // Objectif atteint (dette couverte par la trésorerie disponible, ou masse salariale sous la cible) : plus aucune vente.
   bool done=c.challenge.id==Challenges.Finances?c.life.cash-c.life.revenue/100*CashReservePercent>=c.world.debt:c.Payroll(db)<=c.challenge.targetWages;
   foreach(var o in c.world.offers.Where(o=>o.status=="sale"&&o.due>=c.life.day).ToArray()){if(done||db.Squad(c.club).Count<=MinSquad)break;try{long fee=o.fee;c.AcceptSale(db,o);sold++;fees+=fee;}catch(InvalidOperationException){}}
   if(!done&&c.WindowOpen&&c.life.day%7==0){
    var squad=db.Squad(c.club).OrderByDescending(Ab).ToList();int room=Math.Min(ListPerWeek,squad.Count-MinSquad);
    foreach(var p in squad.Skip(KeepBest).OrderByDescending(p=>p.wage)){if(room<=0)break;if(c.ListingFor(p.id)!=null)continue;try{c.ListMyPlayer(db,p.id,false);listed++;room--;}catch(InvalidOperationException){}}
   }
   if(c.challenge.id==Challenges.Finances&&c.life.day%7==1&&c.world.debt>0){
    long spare=c.life.cash-c.life.revenue/100*CashReservePercent,pay=Math.Min(c.world.debt,spare);if(pay>0){c.RepayDebt(pay);repaid+=pay;}
   }
  }catch(InvalidOperationException){} // jour de match
 }
 public static void Print(Database db,Career c){
  Console.WriteLine("\n## Défi\n");foreach(var line in c.ChallengeReport(db))Console.WriteLine("- "+line);
  Console.WriteLine($"- Gestionnaire : {listed} mises en liste, {sold} ventes ({fees/1e6:0.0} M€), {repaid/1e6:0.0} M€ remboursés, dette {c.world.debt/1e6:0.0} M€, trésorerie {c.life.cash/1e6:0.0} M€, confiance du conseil {c.life.boardTrust:0}, statut {c.world.managerStatus}");
 }
}
