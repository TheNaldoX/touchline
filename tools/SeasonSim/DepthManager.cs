// Gestionnaire "profondeur" pour SeasonSim (--depth, avec --manager) : planning d'entraînement actif, entretiens, promesses,
// staff spécialisé dans l'enveloppe et renouvellements avec primes. Mesure l'économie et la cohérence du moral.
using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using Touchline.Core;
static class DepthManager{
 static readonly CultureInfo FR=CultureInfo.GetCultureInfo("fr-FR");
 static int chats,promisesMade,hired,renewalsWithExtras;static readonly List<string> lines=new();
 static string M(long v)=>(v/1e6).ToString("0.0",FR);
 public static void Step(Database db,Career c){
  if(c.world.managerStatus!="employed"||c.life==null)return;
  try{
   c.EnsureManagement();if(!c.TrainingScheduleOn)c.SetTrainingSchedule(true);
   if(c.life.day%7==0){
    // staff : un spécialiste par rôle vacant, si l'enveloppe le permet
    c.EnsureStaffMarket(db);
    foreach(var role in StaffRoles.Specialists){
     if(c.Staff(role).wage>0)continue;
     var cand=c.staffMarket.Where(s=>s.role==role&&s.club==null).OrderByDescending(s=>StaffRoles.Skill(new StaffMember{role=s.role,wage=1,physio=s.physio,attacking=s.attacking,defending=s.defending,goalkeeping=s.goalkeeping})).FirstOrDefault(s=>s.wage<=c.StaffBudgetLeft());
     if(cand==null)continue;cand.club=c.club;cand.until=c.life.day+365*2;c.life.staff.members.Add(cand);hired++;
    }
   }
   if(c.life.day%7==3){
    var worst=c.life.players.Where(p=>db.Find(p.id)?.team==c.club).OrderBy(p=>p.morale).FirstOrDefault();
    if(worst!=null&&c.life.day-worst.lastTalk>=PrivateChats.CooldownDays){try{c.PrivateChat(db,worst.id,worst.morale<55?PrivateChats.PlayingTime:PrivateChats.Praise);chats++;}catch(InvalidOperationException){}}
   }
   if(c.life.day%14==5&&c.life.matches>=5){
    var unhappy=c.life.players.Where(p=>db.Find(p.id)?.team==c.club&&p.morale<50&&!c.OpenPromises(p.id).Any()).OrderBy(p=>p.morale).FirstOrDefault();
    if(unhappy!=null)try{c.MakePromise(db,unhappy.id,PromiseKinds.Starts,2);promisesMade++;}catch(Exception){}
   }
  }catch(InvalidOperationException){}
 }
 public static void EndSeason(Database db,Career c,int year){
  var squad=c.life.players.Where(p=>db.Find(p.id)?.team==c.club).ToList();if(squad.Count==0)return;
  var pr=c.Promises();
  lines.Add($"| {year} | {squad.Average(p=>p.morale):0.0} | {squad.Average(p=>c.Happiness(db,p.id)):0.0} | {squad.Count(p=>p.morale<45)} | {chats} | {pr.Count(r=>r.status=="kept")}/{pr.Count(r=>r.status=="broken")}/{pr.Count(r=>r.status=="open")} | {c.StaffWeeklyPayroll()*52/1e6:0.00} / {c.StaffWeeklyBudget()*52/1e6:0.00} | {squad.Average(p=>db.Find(p.id).rating):0.0} | {squad.Average(p=>c.ProgressDelta(db,p.id,"physical")+c.ProgressDelta(db,p.id,"technical"))/2:+0.00;-0.00} | {M(c.life.cash)} |");
  chats=0;
  foreach(var key in new[]{"playtime","contract","team","promises"}){var all=squad.Select(p=>c.MoodBreakdown(db,p.id).FirstOrDefault(r=>r.key==key)?.value??0).ToList();Console.WriteLine($"  Humeur {year} {key} : moyenne {all.Average():0.0}, min {all.Min():0.0}, max {all.Max():0.0}");}
 }
 public static void Print(){
  Console.WriteLine("\n## Gestion approfondie (--depth)\n");
  Console.WriteLine("| Saison | Moral moyen | Humeur cible | Moral < 45 | Entretiens | Promesses tenues/rompues/ouvertes | Staff : masse / enveloppe (M€/an) | Note moyenne | Progression 6 mois (catégories) | Trésorerie (M€) |");
  Console.WriteLine("|---|---|---|---|---|---|---|---|---|---|");
  foreach(var l in lines)Console.WriteLine(l);
  Console.WriteLine($"\nSpécialistes recrutés : {hired} ; promesses faites : {promisesMade}");
 }
}
