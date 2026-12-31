using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Touchline.Core
{
    // « À faire aujourd'hui » : ce qu'une seule touche peut régler depuis l'accueil, sans ouvrir l'écran concerné.
    // Chaque geste rapide appelle la règle existante (Treat, ResolveStory, SignStaffContract, StartApprovedProject) : aucune
    // règle nouvelle, aucun tirage. Un geste qui engage de l'argent porte un texte de confirmation (`confirm`) ; les autres
    // s'appliquent tout de suite. Transferts, prêts, promesses et contrats de joueurs restent des négociations : pas de geste rapide.
    public sealed class TodayQuick
    {
        public string key,choice,label;   // clé de la tâche, choix transmis à ResolveToday, texte du bouton
        public string confirm;            // non nul : montant engagé, à confirmer avant d'appliquer
        public bool primary;              // choix mis en avant (premier choix proposé par le staff)
    }
    public partial class Career
    {
        public const string TodayMedical="medical",TodayInbox="inbox",TodayStory="story",TodayStaff="staff",TodayFacilities="facilities";
        static string TodayEuros(long value)=>value.ToString("N0",CultureInfo.GetCultureInfo("fr-FR"))+" €";

        public List<MedicalCase> TodayPendingMedical(Database db)=>life.medical.Where(c=>c.closed<0&&string.IsNullOrEmpty(c.responsibilityEndedReason)&&c.treatment=="pending"&&PlayerMedicalResponsibility(c.player)&&db.Find(c.player)?.team==club).ToList();
        public List<StaffOffer> TodayStaffAgreements()=>staffOffers.Where(o=>o.club==club&&o.status=="accepted"&&o.due+7>=life.day).ToList();
        public StoryEvent TodayFirstStory()=>OpenStories().OrderBy(e=>e.due).FirstOrDefault();

        // Gestes rapides d'une tâche de l'accueil ; liste vide : la tâche s'ouvre seulement.
        public List<TodayQuick> TodayQuicks(Database db,string key)
        {
            var list=new List<TodayQuick>();if(world!=null&&world.managerStatus!="employed"||match!=null&&!match.finished)return list;
            switch(key){
                case TodayMedical:
                    if(life.managerBanUntil<=life.day&&TodayPendingMedical(db).Count>0)list.Add(new TodayQuick{key=key,choice="conservative",label="Soins conservateurs",primary=true});
                    break;
                case TodayInbox:
                    if(life.messages.Any(m=>!m.read))list.Add(new TodayQuick{key=key,choice="read",label="Tout marquer lu"});
                    break;
                case TodayStory:
                    var story=TodayFirstStory();if(story==null||life.managerBanUntil>life.day)break;
                    foreach(var o in StoryRules.Options(story.kind).Where(o=>story.options!=null&&Array.IndexOf(story.options,o.key)>=0))
                        list.Add(new TodayQuick{key=key,choice=o.key,label=o.label,primary=o.key==story.options[0]});
                    break;
                case TodayStaff:
                    var offers=TodayStaffAgreements();if(offers.Count==0||life.managerBanUntil>life.day)break;
                    long due=offers.Sum(o=>o.compensation+o.wage*2);
                    list.Add(new TodayQuick{key=key,choice="sign",label=offers.Count>1?"Signer les "+offers.Count:"Signer",primary=true,
                        confirm=(offers.Count>1?offers.Count+" contrats":"1 contrat")+" du staff · "+TodayEuros(due)+" à la signature, puis "+TodayEuros(offers.Sum(o=>MonthlySalary(o.wage)))+" par mois."});
                    break;
                case TodayFacilities:
                    var projects=life.projects.Where(p=>p.status=="approved").ToList();if(projects.Count==0||life.managerBanUntil>life.day)break;
                    list.Add(new TodayQuick{key=key,choice="start",label="Lancer les travaux",primary=true,
                        confirm=string.Join(", ",projects.Select(p=>FacilityName(p.kind)))+" · part du club "+TodayEuros(projects.Sum(p=>p.cost-p.contribution))+"."});
                    break;
            }
            return list;
        }

        // Applique un geste rapide et renvoie la phrase affichée au joueur. Lève l'exception de la règle appelée si elle refuse.
        public string ResolveToday(Database db,string key,string choice)
        {
            if(!TodayQuicks(db,key).Any(q=>q.choice==choice))throw new InvalidOperationException("Cette décision n’est plus en attente.");
            switch(key){
                case TodayMedical:
                    var cases=TodayPendingMedical(db);foreach(var c in cases)Treat(db,c.id,"conservative");
                    return cases.Count>1?"Soins conservateurs engagés pour "+cases.Count+" joueurs.":"Soins conservateurs engagés pour "+(db.Find(cases[0].player)?.name??"le joueur")+".";
                case TodayInbox:
                    int n=MarkAllMessagesRead().Length;return n>1?n+" messages marqués comme lus.":"Message marqué comme lu.";
                case TodayStory:
                    var story=TodayFirstStory();ResolveStory(db,story.id,choice);
                    return story.title+" : "+StoryRules.Options(story.kind).First(o=>o.key==choice).label.ToLower(CultureInfo.GetCultureInfo("fr-FR"))+".";
                case TodayStaff:
                    var offers=TodayStaffAgreements();foreach(var o in offers)SignStaffContract(db,o.staff);
                    return offers.Count>1?offers.Count+" contrats du staff signés.":"Contrat du staff signé.";
                case TodayFacilities:
                    var kinds=life.projects.Where(p=>p.status=="approved").Select(p=>p.kind).ToList();foreach(var k in kinds)StartApprovedProject(k);
                    return kinds.Count>1?kinds.Count+" chantiers lancés.":FacilityName(kinds[0])+" : travaux lancés.";
            }
            throw new ArgumentException("Tâche inconnue.");
        }
        // Promesses du registre encore ouvertes, la plus proche d'abord, et la parole du manager qui va avec (Core/Management/Promises.cs, PlayerDemands.cs).
        public const int TodayPromiseSoonDays=7;     // échéance jugée proche
        public sealed class TodayPromises { public int count,firstDue;public string firstPlayer,word;public float score;public bool urgent; }
        public TodayPromises TodayOpenPromises()
        {
            var open=OpenPromises().OrderBy(r=>r.due).ThenBy(r=>r.id).ToList();if(open.Count==0)return null;var word=ManagerWord();
            return new TodayPromises{count=open.Count,firstDue=open[0].due,firstPlayer=open[0].player,word=word.label,score=word.score,
                urgent=open[0].due-life.day<=TodayPromiseSoonDays||word.score<WordRules.Doubted};
        }
        // Mouvements du marché des derniers jours qui touchent le club ou son championnat (Core/MarketBoard.cs), du plus récent au plus ancien.
        public const int TodayMarketDays=7,TodayMarketRows=40;   // un prêt entre clubs de l'IA n'a pas de date (jour 0) : il n'est pas une nouvelle
        public List<MarketMove> TodayMarketMoves(Database db)
        {
            return MarketMoves(db,MarketBoardFilter.MyLeague,MarketBoardFilter.All,TodayMarketRows,out _).Where(m=>!(m.loan&&m.day==0)&&m.day<=life.day&&life.day-m.day<=TodayMarketDays).OrderByDescending(m=>m.day).ThenByDescending(m=>m.mine).ToList();
        }
        // Renvoie les identifiants des messages qui étaient non lus, pour qu'« Annuler » puisse les rendre.
        public int[] MarkAllMessagesRead(){var ids=life.messages.Where(m=>!m.read).Select(m=>m.id).ToArray();foreach(var m in life.messages)m.read=true;return ids;}
        public void RestoreUnread(int[] ids){if(ids==null)return;foreach(var m in life.messages)if(Array.IndexOf(ids,m.id)>=0)m.read=false;}
    }
}
