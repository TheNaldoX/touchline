// Gestionnaire actif pour SeasonSim (--manager) : renouvelle les contrats utiles et signe des joueurs dans l'enveloppe du conseil,
// pour mesurer si le plafond de transferts (12 % des recettes + part de l'excédent) bride un club riche.
using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using Touchline.Core;
static class ActiveManager{
 const int SquadMax=26,SignPerWindow=5,WindowSpan=75,RenewHorizonDays=240,TopToRenew=20;
 static readonly Dictionary<string,int> Minimum=new(){{"GK",2},{"DF",7},{"MF",7},{"FW",4}};
 static readonly CultureInfo FR=CultureInfo.GetCultureInfo("fr-FR");
 public class Row{public int year;public long cash,revenue,payroll,fees,ceilingAtWindow,blockedFees;public int squad,signings,renewals,refused,blocked,wageBlocked;public float top14,age;}
 public static readonly List<Row> Rows=new();
 static int signings,renewals,refused,blocked,wageBlocked;static long fees,blockedFees,ceilingAtWindow;static int windowStart=-999;static readonly HashSet<string> tried=new();
 static string M(long v)=>(v/1e6).ToString("0.0",FR);
 static float Ab(PlayerData p)=>p.rating+p.development;
 public static void Step(Database db,Career c){
  if(c.world.managerStatus!="employed")return;
  try{
   foreach(var o in c.world.offers.Where(o=>o.status=="accepted"&&o.destination==c.club).ToArray())try{c.SignTransfer(db,o.player);if(o.renewal)renewals++;else{signings++;fees+=o.fee;}}catch(InvalidOperationException){}
   foreach(var o in c.world.offers.Where(o=>o.status=="counter"&&o.destination==c.club&&o.due>=c.life.day-3&&o.attempts<2).ToArray())try{c.ProposeTransfer(db,o.player,o.fee,o.wage,o.years,o.role);}catch(Exception){}
   if(c.life.day%3==0)Renew(db,c);
   if(c.WindowOpen&&c.life.day%2==0)Sign(db,c);
  }catch(InvalidOperationException){} // jour de match
 }
 static void Renew(Database db,Career c){
  var squad=db.Squad(c.club).OrderByDescending(Ab).ToList();
  for(int i=0;i<Math.Min(TopToRenew,squad.Count);i++){
   var p=squad[i];if(p.age>34||c.HasActiveLoan(p.id))continue;
   var k=c.Contract(db,p.id);if(k.until-c.life.day>RenewHorizonDays||k.until<c.life.day)continue;
   if(c.world.offers.Any(o=>o.player==p.id&&o.destination==c.club&&(o.status=="pending"||o.status=="accepted")))continue;
   long wage=(long)(p.wage*1.1)+1;int years=p.age<30?4:p.age<33?2:1;
   try{c.ProposeTransfer(db,p.id,0,wage,years,i<11?"starter":"rotation");}catch(Exception e){if(e.Message.Contains("plafond")||e.Message.Contains("salarial"))wageBlocked++;}
  }
 }
 static void Sign(Database db,Career c){
  if(c.life.day-windowStart>WindowSpan){windowStart=c.life.day;ceilingAtWindow=c.BudgetSummary(db).policyRemaining;}
  var squad=db.Squad(c.club);if(squad.Count>=SquadMax||c.signings.Count(s=>c.life.day-s.day<WindowSpan)>=SignPerWindow)return;
  var level=squad.OrderByDescending(Ab).Take(14).Select(Ab).DefaultIfEmpty(60).Average();
  string need=null;foreach(var g in Minimum)if(squad.Count(p=>FrontOfficeLegends.Group(p.position)==g.Key)<g.Value){need=g.Key;break;}
  var b=c.BudgetSummary(db);long cashRoom=b.cashRemaining;
  var pool=db.players.Where(p=>p.team!=c.club&&p.team!="retired"&&p.age>=19&&p.age<=31&&p.value>0&&!tried.Contains(p.id+c.world.year)&&(need!=null?FrontOfficeLegends.Group(p.position)==need:Ab(p)>=level+1.5f)&&Ab(p)>=level-(need!=null?6:0))
    .OrderByDescending(Ab).Take(40).ToList();
  foreach(var p in pool){
   if(c.world.offers.Any(o=>o.player==p.id&&o.destination==c.club&&(o.status=="pending"||o.status=="accepted")))continue;
   if(c.HasActiveLoan(p.id))continue;
   long fee=p.team=="free"?0:(long)(p.value*1.1);tried.Add(p.id+c.world.year);
   if(fee>c.TransferBudget){if(fee<=cashRoom){blocked++;blockedFees+=fee;}continue;}   // refusé par le plafond alors que la trésorerie le permettait
   var interest=c.PlayerTransferInterest(db,p.id,"starter");if(interest.refuses){refused++;continue;}
   long wage=Math.Max(interest.requiredWeeklyWage,(long)(p.wage*1.12));
   try{c.ProposeTransfer(db,p.id,fee,wage,3,Ab(p)>=level?"starter":"rotation");return;}catch(Exception e){if(e.Message.Contains("plafond")||e.Message.Contains("salarial"))wageBlocked++;}
  }
 }
 public static void EndSeason(Database db,Career c,int year){
  var sq=db.Squad(c.club);Rows.Add(new Row{year=year,cash=c.life.cash,revenue=c.life.revenue,payroll=c.Payroll(db)*52,fees=fees,ceilingAtWindow=ceilingAtWindow,blockedFees=blockedFees,squad=sq.Count,signings=signings,renewals=renewals,refused=refused,blocked=blocked,wageBlocked=wageBlocked,
   top14=sq.Count==0?0:(float)sq.OrderByDescending(Ab).Take(14).Average(Ab),age=sq.Count==0?0:(float)sq.Average(p=>p.age)});
  signings=renewals=refused=blocked=wageBlocked=0;fees=blockedFees=0;windowStart=-999;
 }
 public static void Print(){
  Console.WriteLine("\n## Gestionnaire actif\n");
  Console.WriteLine("| Saison | Trésorerie | Recettes | Masse salariale | Effectif | Force top 14 | Âge | Signatures | Indemnités | Renouvellements | Plafond transferts (début mercato) | Refus plafond (nb / montant) | Refus joueur | Refus salaires |");
  Console.WriteLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
  foreach(var r in Rows)Console.WriteLine($"| {r.year} | {M(r.cash)} M€ | {M(r.revenue)} M€ | {M(r.payroll)} M€ | {r.squad} | {r.top14.ToString("0.0",FR)} | {r.age.ToString("0.0",FR)} | {r.signings} | {M(r.fees)} M€ | {r.renewals} | {M(r.ceilingAtWindow)} M€ | {r.blocked} / {M(r.blockedFees)} M€ | {r.refused} | {r.wageBlocked} |");
 }
}
