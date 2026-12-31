using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Registre de promesses : apparitions, recrue à un poste, renouvellement, place de titulaire, départ au prochain mercato. Chaque promesse a une échéance, est
    // vérifiée automatiquement et change moral et confiance (la rupture coûte plus que la tenue ne rapporte).
    // La promesse historique de temps de jeu (PlayerLife.promiseUntil) reste gérée à part et apparaît dans le résumé.
    [Serializable] public class PromiseRecord
    {
        public int id,made,due,resolved=-1,target,baseline;
        public int matches;   // place de titulaire : matchs officiels du club déjà joués le jour de la promesse
        public string player,kind,group,status="open",detail;
    }
    public static class PromiseKinds
    {
        public const string Starts="starts",Signing="signing",Renewal="renewal",Role="role",Sale="sale";
        public static readonly string[] All={Starts,Signing,Renewal,Role,Sale};
        public static string Label(string kind)=>kind==Starts?"Apparitions":kind==Signing?"Recrue":kind==Role?"Place de titulaire":kind==Sale?"Départ autorisé":"Renouvellement";
        public const int RoleSharePercent=60;            // place de titulaire : part des matchs officiels à disputer d'ici l'échéance
        public const int RoleMinMatches=4;               // matchs officiels nécessaires pour juger ; sinon l'échéance recule
        public const int RoleExtendDays=14,RoleMaxDays=120;
        public const int SaleMinDays=14;                 // départ promis : il reste au moins ce délai avant la clôture visée
        public const int DistrustDays=90;                // après une promesse rompue, le joueur n'en accepte plus pendant ce délai
        public const float DoubtedMadeShare=.5f;         // part de l'effet d'une promesse quand la parole du manager est entamée
        public const int DefaultDays=42,MaxOpenPerPlayer=2,StartsMinutes=30;
        public const float MadeMorale=3,MadeTrust=2,KeptMorale=4,KeptTrust=6,BrokenMorale=-9,BrokenTrust=-12,TeammateBrokenMorale=-1,OpenWarning=-1;
    }

    public partial class Career
    {
        public List<PromiseRecord> Promises(){EnsureManagement().promises??=new List<PromiseRecord>();return management.promises;}
        public IEnumerable<PromiseRecord> OpenPromises(string player=null)=>Promises().Where(r=>r.status=="open"&&(player==null||r.player==player));
        // target : nombre d'apparitions (Starts), note minimale de la recrue (Signing) ; group : GK/DF/MF/FW pour Signing.
        public PromiseRecord MakePromise(Database db,string player,string kind,int target,string group=null,int days=PromiseKinds.DefaultDays)
        {
            OffPitch();var p=Person(player);var d=db.Find(player);
            if(d==null||d.team!=club)throw new InvalidOperationException("Ce joueur n'appartient pas à votre effectif.");
            if(Array.IndexOf(PromiseKinds.All,kind)<0)throw new ArgumentException("Promesse inconnue.");
            if(life.day-p.lastTalk<3)throw new InvalidOperationException("Laissez quelques jours à votre dernier échange.");
            if(OpenPromises(player).Count()>=PromiseKinds.MaxOpenPerPlayer||OpenPromises(player).Any(r=>r.kind==kind))throw new InvalidOperationException("Une promesse de ce type est déjà en cours.");
            int distrust=DistrustUntil(player);if(distrust>life.day)throw new InvalidOperationException(d.name+" ne croit plus vos promesses : la dernière n'a pas été tenue. Il attend des actes, pas avant le "+Epoch.AddDays(distrust).ToString("dd/MM/yyyy")+".");
            if(kind==PromiseKinds.Role){if(Injury(player)!=null)throw new InvalidOperationException("Impossible de promettre une place de titulaire à un joueur blessé.");target=PromiseKinds.RoleSharePercent;}
            if(kind==PromiseKinds.Sale){if(HasActiveLoan(player))throw new InvalidOperationException("Ce joueur est prêté : son départ ne dépend pas de vous.");target=ListedForSaleByClub(player)?1:0;days=SalePromiseDays();}
            if(kind==PromiseKinds.Starts){if(Injury(player)!=null)throw new InvalidOperationException("Impossible de promettre du temps de jeu à un joueur blessé.");if(target<1||target>10)throw new ArgumentException("1 à 10 apparitions.");}
            if(kind==PromiseKinds.Signing&&(string.IsNullOrEmpty(group)||target<40||target>95))throw new ArgumentException("Précisez un poste et une note minimale de 40 à 95.");
            var contract=world?.contracts.FirstOrDefault(c=>c.player==player&&c.club==club);
            if(kind==PromiseKinds.Renewal&&contract==null)throw new InvalidOperationException("Aucun contrat à renouveler.");
            var r=new PromiseRecord{id=Promises().Count==0?1:Promises().Max(x=>x.id)+1,player=player,kind=kind,made=life.day,due=life.day+days,target=target,group=group,
                baseline=kind==PromiseKinds.Renewal?contract.until:kind==PromiseKinds.Starts||kind==PromiseKinds.Role?p.appearances:0,matches=life.matches,detail=PromiseDetail(kind,target,group)};
            // Une parole entamée par des promesses rompues rassure moins.
            float credit=ManagerWord().score>=WordRules.Doubted?1:PromiseKinds.DoubtedMadeShare;
            Promises().Add(r);p.lastTalk=life.day;p.morale=Mathx.Clamp(p.morale+PromiseKinds.MadeMorale*credit,10,100);p.trust=Mathx.Clamp(p.trust+PromiseKinds.MadeTrust*credit,0,100);
            Mail(d.name,"Votre promesse","Vous m'avez promis : "+r.detail+" Échéance le "+Epoch.AddDays(r.due).ToString("dd/MM/yyyy")+". Je compte sur vous.",player,"talk");
            return r;
        }
        static string PromiseDetail(string kind,int target,string group)=>kind==PromiseKinds.Starts?target+" apparition(s) en match officiel."
            :kind==PromiseKinds.Signing?"Un renfort au poste "+group+" d'une note d'au moins "+target+"."
            :kind==PromiseKinds.Role?"Une place de titulaire : au moins "+target+" % des matchs officiels d'ici l'échéance."
            :kind==PromiseKinds.Sale?"Un départ au prochain mercato : placé sur la liste des transferts ou vendu.":"Une prolongation de contrat avant l'échéance.";
        public string PromiseProgress(Database db,PromiseRecord r)
        {
            if(r.status!="open")return r.status=="kept"?"Tenue":"Rompue";
            if(r.kind==PromiseKinds.Starts)return Math.Min(r.target,PromiseValue(r))+" / "+r.target+" apparitions";
            if(r.kind==PromiseKinds.Role){int played=Math.Max(0,life.matches-r.matches);return PromiseValue(r)+" apparition(s) sur "+played+" match(s), "+RoleNeeded(r,played)+" attendue(s)";}
            if(r.kind==PromiseKinds.Sale)return r.target>0||ListedForSaleByClub(r.player)?"Placé sur la liste des transferts, validation à l'échéance":"Pas encore sur la liste des transferts";
            return PromiseKept(db,r)?"Condition remplie, validation à l'échéance":"En cours";
        }
        int PromiseValue(PromiseRecord r)=>r.kind==PromiseKinds.Starts||r.kind==PromiseKinds.Role?Math.Max(0,(life.players.FirstOrDefault(p=>p.id==r.player)?.appearances??0)-r.baseline):0;
        static int RoleNeeded(PromiseRecord r,int played)=>(played*r.target+99)/100;
        bool ListedForSaleByClub(string player){var l=ListingFor(player);return l!=null&&!l.loan&&l.club==club;}
        // Échéance d'une promesse de départ : la clôture du mercato en cours, sinon celle du prochain.
        int SalePromiseDays()
        {
            foreach(var close in new[]{new DateTime(Date.Year,1,31),new DateTime(Date.Year,9,1),new DateTime(Date.Year+1,1,31)}){int days=DayOf(close)-life.day;if(days>=PromiseKinds.SaleMinDays)return days;}
            return PromiseKinds.DefaultDays;
        }
        bool PromiseKept(Database db,PromiseRecord r)
        {
            if(r.kind==PromiseKinds.Starts)return PromiseValue(r)>=r.target;
            if(r.kind==PromiseKinds.Role){int played=life.matches-r.matches;return played>=PromiseKinds.RoleMinMatches&&PromiseValue(r)>=RoleNeeded(r,played);}
            if(r.kind==PromiseKinds.Sale)return r.target>0||ListedForSaleByClub(r.player);
            if(r.kind==PromiseKinds.Renewal){var c=world?.contracts.FirstOrDefault(x=>x.player==r.player&&x.club==club);return c!=null&&c.until>r.baseline+180;}
            return world.contracts.Any(c=>c.club==club&&c.joined>=r.made&&c.until>life.day&&db.Find(c.player)!=null&&db.Find(c.player).rating>=r.target&&PlayerStats.Group(db.Find(c.player).position)==r.group);
        }
        // Vérification quotidienne : tenue anticipée, échéance dépassée = rupture.
        void PromiseDay(Database db)
        {
            if(world?.managerStatus!="employed"||management?.promises==null)return;
            foreach(var r in management.promises.Where(r=>r.status=="open").ToList()){
                var d=db.Find(r.player);var p=life.players.FirstOrDefault(x=>x.id==r.player);
                // Départ promis et joueur parti : parole tenue. Tout autre départ annule la promesse.
                if(d==null||p==null||d.team!=club){r.status=r.kind==PromiseKinds.Sale&&d!=null&&d.team!="retired"&&d.team!="free"?"kept":"void";r.resolved=life.day;continue;}
                if(r.kind==PromiseKinds.Sale&&r.target==0&&ListedForSaleByClub(r.player))r.target=1;   // il a été proposé au moins une fois
                if(r.kind==PromiseKinds.Role&&r.due<=life.day&&life.matches-r.matches<PromiseKinds.RoleMinMatches&&life.day-r.made<PromiseKinds.RoleMaxDays){r.due=life.day+PromiseKinds.RoleExtendDays;continue;}   // trêve : pas assez de matchs pour juger
                if(Injury(r.player)!=null&&r.kind==PromiseKinds.Starts&&r.due<=life.day){r.due=life.day+1;continue;}   // l'échéance attend la fin de la blessure
                bool kept=PromiseKept(db,r);if(r.due>life.day&&(!kept||r.kind==PromiseKinds.Role||r.kind==PromiseKinds.Sale))continue;   // titulaire et départ se jugent à l'échéance
                r.status=kept?"kept":"broken";r.resolved=life.day;
                p.trust=Mathx.Clamp(p.trust+(kept?PromiseKinds.KeptTrust:PromiseKinds.BrokenTrust),0,100);p.morale=Mathx.Clamp(p.morale+(kept?PromiseKinds.KeptMorale:PromiseKinds.BrokenMorale),10,100);
                if(!kept)foreach(var other in life.players.Where(o=>o.id!=r.player&&CareerPersonality(o.id)=="Collectif"))other.morale=Mathx.Clamp(other.morale+PromiseKinds.TeammateBrokenMorale,10,100);
                Mail(d.name,kept?"Promesse tenue":"Promesse non tenue",kept?"Merci d'avoir tenu parole : "+r.detail:"Vous m'aviez promis : "+r.detail+" Ce n'est pas le cas, j'attends des explications.",r.player,"talk");
                PromiseAftermath(db,r,d,p,kept);
            }
        }
        // Effet des promesses sur l'humeur : tenues et rompues récentes, promesse ouverte presque échue et non remplie.
        float PromiseMoodValue(string player)
        {
            float v=0;if(management?.promises==null)return 0;
            foreach(var r in management.promises.Where(r=>r.player==player)){
                if(r.status=="kept"&&life.day-r.resolved<=MoodModel.PromiseMemoryDays)v+=2;
                else if(r.status=="broken"&&life.day-r.resolved<=MoodModel.PromiseMemoryDays)v-=5;
                else if(r.status=="open"&&r.due-life.day<=7)v+=PromiseKinds.OpenWarning;
            }
            return v;
        }
    }
}
