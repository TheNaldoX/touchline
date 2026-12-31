using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Joueurs à personnalité : demandes (place de titulaire, prolongation, départ) selon le profil (Ambitieux, Collectif, Réservé, Exigeant),
    // parole du manager mémorisée à partir du registre des promesses, suites d'une promesse tenue ou rompue selon le profil.
    // Aucun tirage : tout vient de l'état et d'empreintes stables. Les chiffres sont des cibles de conception.
    public sealed class ManagerWordSummary { public int kept,broken,open;public float score;public string label; }
    public static class WordRules
    {
        public const int MemoryDays=365;                 // promesses dont le vestiaire se souvient
        public const float Start=60,PerKept=6,PerBroken=14;   // 0–100
        public const float Respected=75,Reliable=50,Doubted=40,Discredited=30;
        public const float DiscreditedWeeklyTrust=-.25f; // confiance perdue chaque semaine par tout l'effectif sous Discredited
        public const float DiscreditedTrustFloor=45;     // ce doute général ne fait pas descendre la confiance d'un joueur sous ce seuil
        public static float Score(int kept,int broken)=>Mathx.Clamp(Start+PerKept*kept-PerBroken*broken,0,100);
        public static string Label(float score)=>score>=Respected?"Parole respectée":score>=Reliable?"Parole fiable":score>=Discredited?"Parole fragile":"Parole discréditée";
    }
    public static class DemandRules
    {
        public const string Role="demand-role",Contract="demand-contract",Sale="demand-sale";
        public const string Promise="promise",Explain="explain",Refuse="refuse";
        public const int AnswerDays=7,Cooldown=90,SaleCooldown=180,MinOpportunities=8;
        public const int QuietDays=28;                                // délai entre deux affaires de joueur (demande ou plainte)
        public const int RoleTopRanks=11,RoleDemandRanks=8,ContractTopRanks=5;   // rang dans l'effectif (note + progression) : onze de référence, cadres qui réclament leur place, cadres qui réclament un contrat
        public const float RoleShareBelow=.4f;                        // part des matchs jouée sous laquelle un cadre réclame sa place
        public const float ContractWageShare=.6f;                     // salaire sous cette part de la moyenne des cinq meilleurs
        public const float SaleLevelGap=4;                            // points au-dessus du niveau du onze
        public const int SaleAmbition=14,SaleWindowLeadDays=30;       // ambition cachée (1–20) ; jours avant l'ouverture du mercato
        public const float ExplainTrust=55,ExplainTrustPatient=45;    // confiance minimale pour qu'une explication passe (profils Collectif et Réservé plus patients)
        public const float LeaderBrokenCohesion=-4,LeaderKeptCohesion=2,LeaderRefusedCohesion=-2;
        public const float PressSupporters=-2,PressBoard=-1;          // un Exigeant trahi parle à la presse
        public static bool Handles(string kind)=>kind==Role||kind==Contract||kind==Sale;
        public static StoryOption[] Options(string kind)
        {
            StoryOption O(string k,string l)=>new StoryOption{key=k,label=l};
            if(kind==Role)return new[]{O(Promise,"Promettre une place de titulaire"),O(Explain,"Expliquer la concurrence"),O(Refuse,"Refuser")};
            if(kind==Contract)return new[]{O(Promise,"Promettre une prolongation"),O(Explain,"Demander de patienter"),O(Refuse,"Refuser")};
            return new[]{O(Promise,"Promettre de le laisser partir"),O(Explain,"Le convaincre de rester"),O(Refuse,"Refuser tout départ")};
        }
        public static string PromiseKind(string demand)=>demand==Role?PromiseKinds.Role:demand==Contract?PromiseKinds.Renewal:PromiseKinds.Sale;
        // Effet d'un refus (moral, confiance) selon la personnalité : les ambitieux et les exigeants le prennent le plus mal.
        public static (float morale,float trust) RefusalEffect(string personality)=>personality=="Ambitieux"?(-5f,-5f):personality=="Exigeant"?(-4f,-4f):personality=="Réservé"?(-4f,-2f):(-2f,-2f);
    }

    public partial class Career
    {
        // Parole du manager : promesses tenues et rompues sur un an, tous joueurs confondus.
        public ManagerWordSummary ManagerWord()
        {
            var w=new ManagerWordSummary();
            foreach(var r in management?.promises??new List<PromiseRecord>()){
                if(r.status=="open")w.open++;
                else if(r.resolved>=0&&life.day-r.resolved<=WordRules.MemoryDays){if(r.status=="kept")w.kept++;else if(r.status=="broken")w.broken++;}
            }
            w.score=WordRules.Score(w.kept,w.broken);w.label=WordRules.Label(w.score);return w;
        }
        // Jour jusqu'auquel ce joueur refuse toute nouvelle promesse (0 = aucune méfiance).
        public int DistrustUntil(string player)
        {
            var last=(management?.promises??new List<PromiseRecord>()).Where(r=>r.player==player&&r.resolved>=0&&(r.status=="kept"||r.status=="broken")).OrderByDescending(r=>r.resolved).ThenByDescending(r=>r.id).FirstOrDefault();
            return last!=null&&last.status=="broken"?last.resolved+PromiseKinds.DistrustDays:0;
        }
        // Ce que le joueur retient de vous : dernière promesse tenue ou rompue, promesses en cours.
        public string PromiseMemory(Database db,string player)
        {
            var all=(management?.promises??new List<PromiseRecord>()).Where(r=>r.player==player).ToList();if(all.Count==0)return "Aucune promesse entre vous.";
            int kept=all.Count(r=>r.status=="kept"),broken=all.Count(r=>r.status=="broken"),open=all.Count(r=>r.status=="open");
            string text=kept+" tenue(s), "+broken+" rompue(s)"+(open>0?", "+open+" en cours":"");
            int until=DistrustUntil(player);return until>life.day?text+" · ne croit plus vos promesses jusqu’au "+Epoch.AddDays(until).ToString("dd/MM/yyyy"):text;
        }
        // Suites d'une promesse selon la personnalité et le poids du joueur dans le vestiaire.
        void PromiseAftermath(Database db,PromiseRecord r,PlayerData d,PlayerLife p,bool kept)
        {
            string personality=CareerPersonality(r.player);var s=EnsureStories();bool leader=DressingLeaders(db).Contains(r.player);
            if(kept){
                if(leader)s.cohesion=Mathx.Clamp(s.cohesion+DemandRules.LeaderKeptCohesion,0,100);
                if(personality=="Ambitieux"||personality=="Exigeant")p.trust=Mathx.Clamp(p.trust+2,0,100);
                else if(personality=="Réservé")p.morale=Mathx.Clamp(p.morale+2,10,100);
                else Shift(x=>x.id!=r.player&&CareerPersonality(x.id)=="Collectif",.5f);
                return;
            }
            if(leader){s.cohesion=Mathx.Clamp(s.cohesion+DemandRules.LeaderBrokenCohesion,0,100);Mail("Adjoint","Le vestiaire a vu la promesse rompue",d.name+" pèse dans le groupe : sa déception se voit et la cohésion en souffre.",r.player,"talk");}
            if(personality=="Ambitieux")RequestDepartureNow(db,d,"Vous n’avez pas tenu parole ("+PromiseKinds.Label(r.kind).ToLowerInvariant()+"). Je ne me vois plus ici : je demande à partir. Aucune vente ne peut être signée sans votre décision.");
            else if(personality=="Exigeant"){
                world.supporterTrust=Mathx.Clamp(world.supporterTrust+DemandRules.PressSupporters,0,100);life.boardTrust=Mathx.Clamp(life.boardTrust+DemandRules.PressBoard,0,100);
                Mail("Presse","« On m’avait donné une parole » : "+d.name+" s’exprime",d.name+" regrette publiquement une promesse non tenue. Les supporteurs et le conseil en prennent note.",r.player,"talk");
            }
            else if(personality=="Réservé")p.morale=Mathx.Clamp(p.morale-4,10,100);
        }
        // Demande de départ immédiate (promesse rompue, refus d'un départ) : même dossier que les demandes nées du temps de jeu.
        void RequestDepartureNow(Database db,PlayerData d,string text)
        {
            departureRequests??=new List<DepartureRequest>();
            var contract=world?.contracts?.FirstOrDefault(c=>c.player==d.id&&c.club==club);if(contract==null||!string.IsNullOrEmpty(contract.parent))return;
            var r=DepartureFor(d.id);if(r!=null&&r.status=="requested")return;
            if(r==null){r=new DepartureRequest{club=club,player=d.id};departureRequests.Add(r);}
            r.status="requested";r.since=life.day;r.opened=life.day;r.lastChecked=life.day;
            Mail(d.name,"Je souhaite partir",text,d.id,"talk","departure/"+club+"/"+d.id+"/"+r.opened);
        }
        bool DemandBlocked(StoriesState s,string player,string kind)
        {
            int cooldown=kind==DemandRules.Sale?DemandRules.SaleCooldown:DemandRules.Cooldown;
            return s.events.Any(e=>e.player==player&&(e.status=="open"||DemandRules.Handles(e.kind)&&life.day-e.day<DemandRules.Cooldown||e.kind==kind&&life.day-e.day<cooldown))
                ||OpenPromises(player).Any(r=>r.kind==DemandRules.PromiseKind(kind));
        }
        int DaysToNextWindow()
        {
            if(WindowOpen)return 0;
            foreach(var open in new[]{new DateTime(Date.Year,1,1),new DateTime(Date.Year,6,15),new DateTime(Date.Year+1,1,1)}){int days=DayOf(open)-life.day;if(days>=0)return days;}
            return 365;
        }
        // Chaque semaine, au plus une demande : un cadre qui joue trop peu, un cadre sous-payé, un ambitieux trop fort pour le club.
        void DemandWeek(Database db,StoriesState s)
        {
            if(world?.managerStatus!="employed"||life==null)return;
            if(ManagerWord().score<WordRules.Discredited)Shift(p=>p.trust>WordRules.DiscreditedTrustFloor,0,WordRules.DiscreditedWeeklyTrust);
            // Une seule affaire de joueur à la fois : pas de demande tant qu'une autre attend une réponse, ni la semaine d'une plainte.
            if(life.matches<MoodModel.MinMatchesForPlaytime||s.events.Any(e=>(DemandRules.Handles(e.kind)||e.kind==StoryRules.Grievance)&&(e.status=="open"||life.day-e.day<DemandRules.QuietDays)))return;
            var squad=life.players.Select(p=>(life:p,data:db.Find(p.id))).Where(x=>x.data!=null&&x.data.team==club&&Available(x.life.id)&&!HasActiveLoan(x.life.id))
                .OrderByDescending(x=>x.data.rating+x.data.development).ThenBy(x=>x.data.id,StringComparer.Ordinal).ToList();
            if(squad.Count<DemandRules.RoleTopRanks)return;
            float level=(float)squad.Take(DemandRules.RoleTopRanks).Average(x=>x.data.rating+x.data.development);
            double topWage=squad.Take(DemandRules.ContractTopRanks).Average(x=>(double)x.data.wage);
            bool windowNear=DaysToNextWindow()<=DemandRules.SaleWindowLeadDays;
            for(int rank=0;rank<squad.Count&&rank<DemandRules.RoleTopRanks;rank++){
                var x=squad[rank];string id=x.life.id,personality=CareerPersonality(id);bool pushy=personality=="Ambitieux"||personality=="Exigeant";string name=x.data.name;
                // Trop fort pour le club : un ambitieux veut voir plus haut à l'approche du mercato.
                if(personality=="Ambitieux"&&windowNear&&PersonalityTrait(id,Ambition)>=DemandRules.SaleAmbition&&x.data.rating+x.data.development>=level+DemandRules.SaleLevelGap&&!DemandBlocked(s,id,DemandRules.Sale)&&DepartureFor(id)?.status!="requested"){
                    OpenStory(DemandRules.Sale,name+" veut voir plus haut",name+" (ambitieux) : « J’ai le niveau pour un plus grand club. Au prochain mercato, laissez-moi partir si une offre arrive. »",life.day+DemandRules.AnswerDays,id,null,name);return;}
                // Cadre qui joue moins d'un match sur deux : il réclame sa place avant que son moral ne tombe.
                int opportunities=RoleMatchOpportunities(id);
                if(pushy&&rank<DemandRules.RoleDemandRanks&&opportunities>=DemandRules.MinOpportunities&&RoleAppearances(id)<opportunities*DemandRules.RoleShareBelow&&!DemandBlocked(s,id,DemandRules.Role)){
                    OpenStory(DemandRules.Role,name+" réclame sa place",name+" ("+personality.ToLowerInvariant()+") : « "+RoleAppearances(id)+" match(s) sur "+opportunities+". Je fais partie des meilleurs de l’effectif : je veux être titulaire. »",life.day+DemandRules.AnswerDays,id,null,name);return;}
                // Cadre payé bien en dessous des autres cadres.
                if(pushy&&rank<DemandRules.ContractTopRanks&&x.data.age<=31&&x.data.wage<topWage*DemandRules.ContractWageShare&&!DemandBlocked(s,id,DemandRules.Contract)
                    &&!world.offers.Any(o=>o.player==id&&o.renewal&&(o.status=="pending"||o.status=="accepted"||o.status=="counter"))){
                    OpenStory(DemandRules.Contract,name+" veut un nouveau contrat",name+" ("+personality.ToLowerInvariant()+") : « Je porte l’équipe et je gagne bien moins que les autres cadres. J’attends une prolongation à la hauteur. »",life.day+DemandRules.AnswerDays,id,null,name);return;}
            }
        }
        // Réponse à une demande : promesse (inscrite au registre), explication (crue selon la confiance et la parole), refus.
        string ApplyDemand(Database db,StoriesState s,StoryEvent e,string choice,bool expired)
        {
            var p=life.players.FirstOrDefault(x=>x.id==e.player);var d=db.Find(e.player);if(p==null||d==null||d.team!=club){e.status="void";return null;}
            string personality=CareerPersonality(e.player);string note=null;p.lastTalk=expired?p.lastTalk:life.day-3;   // la promesse elle-même demande trois jours depuis le dernier échange
            if(choice==DemandRules.Promise){
                try{var made=MakePromise(db,e.player,DemandRules.PromiseKind(e.kind),0);return "Promesse inscrite au registre : "+made.detail+" Échéance le "+Epoch.AddDays(made.due).ToString("dd/MM/yyyy")+".";}
                catch(InvalidOperationException ex){choice=DemandRules.Explain;note="Promesse impossible : "+ex.Message+" ";}
            }
            p.lastTalk=expired?p.lastTalk:life.day;
            if(choice==DemandRules.Explain){
                bool patient=personality=="Collectif"||personality=="Réservé";
                bool credible=ManagerWord().score>=WordRules.Reliable&&p.trust>=(patient?DemandRules.ExplainTrustPatient:DemandRules.ExplainTrust);
                p.morale=Mathx.Clamp(p.morale+(credible?1.5f:-2f),10,100);p.trust=Mathx.Clamp(p.trust+(credible?1f:-3f),0,100);
                return note+(credible?d.name+" accepte vos explications pour l’instant.":d.name+" n’est pas convaincu : votre parole ne suffit plus.");
            }
            var effect=DemandRules.RefusalEffect(personality);
            p.morale=Mathx.Clamp(p.morale+effect.morale,10,100);p.trust=Mathx.Clamp(p.trust+effect.trust-(expired?2:0),0,100);
            if(DressingLeaders(db).Contains(e.player))s.cohesion=Mathx.Clamp(s.cohesion+DemandRules.LeaderRefusedCohesion,0,100);
            if(e.kind==DemandRules.Sale&&personality=="Ambitieux"){RequestDepartureNow(db,d,"Vous refusez d’entendre mon ambition. Je demande officiellement à partir. Aucune vente ne peut être signée sans votre décision.");return note+d.name+" dépose une demande de départ.";}
            return note+(expired?d.name+" retient que vous ne lui avez pas répondu.":d.name+" encaisse le refus ("+personality.ToLowerInvariant()+").");
        }
        public void DemandWeekForTests(Database db)=>DemandWeek(db,EnsureStories());
        public void PromiseDayForTests(Database db)=>PromiseDay(db);
    }
}
