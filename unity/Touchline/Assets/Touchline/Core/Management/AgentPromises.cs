using System;
using System.Linq;

namespace Touchline.Core
{
    // Promesses faites à l'agent d'un joueur : temps de jeu offert à une recrue pendant la négociation (convertie en promesse d'apparitions à la signature)
    // ou engagement de laisser partir un joueur de l'effectif. Tenues, elles renforcent la confiance des agents ; rompues, elles pèsent sur le joueur et sur
    // la réputation du club auprès des agents (agentTrust).
    [Serializable] public class AgentPromise { public int id,made,due,target,record=-1,resolved=-1;public string player,kind,status="open",detail; }
    public static class AgentPromiseKinds
    {
        public const string Starts="starts",Release="release";
        public const int DefaultReleaseDays=120,MaxStarts=10;
        public const float KeptAgentTrust=5,BrokenAgentTrust=-12,BrokenPlayerMorale=-8,BrokenPlayerTrust=-10;
        public static string Label(string kind)=>kind==Starts?"Temps de jeu promis à la recrue":"Départ autorisé";
    }
    public partial class Career
    {
        public System.Collections.Generic.IEnumerable<AgentPromise> OpenAgentPromises(string player=null)=>(life.agentPromises??new System.Collections.Generic.List<AgentPromise>()).Where(a=>(a.status=="open"||a.status=="pending")&&(player==null||a.player==player));
        bool IncomingOfferOpen(string player)=>world!=null&&world.offers.Any(o=>o.player==player&&OfferForManagedClub(o)&&!o.renewal&&(o.status=="pending"||o.status=="counter"||o.status=="accepted"));
        public AgentPromise MakeAgentPromise(Database db,string player,string kind,int target=0,int days=AgentPromiseKinds.DefaultReleaseDays)
        {
            OffPitch();var d=db.Find(player);if(d==null)throw new ArgumentException("Joueur inconnu.");
            life.agentPromises??=new System.Collections.Generic.List<AgentPromise>();
            if(kind!=AgentPromiseKinds.Starts&&kind!=AgentPromiseKinds.Release)throw new ArgumentException("Promesse inconnue.");
            if(OpenAgentPromises(player).Any(a=>a.kind==kind))throw new InvalidOperationException("Une promesse de ce type est déjà faite à cet agent.");
            var promise=new AgentPromise{id=life.agentPromises.Count==0?1:life.agentPromises.Max(a=>a.id)+1,player=player,kind=kind,made=life.day};
            if(kind==AgentPromiseKinds.Starts){
                if(!IncomingOfferOpen(player))throw new InvalidOperationException("Aucune négociation ouverte avec ce joueur.");
                if(target<1||target>AgentPromiseKinds.MaxStarts)throw new ArgumentException("1 à "+AgentPromiseKinds.MaxStarts+" apparitions.");
                promise.target=target;promise.status="pending";promise.detail=target+" apparition(s) en match officiel après sa signature.";
            }else{
                if(d.team!=club)throw new InvalidOperationException("Ce joueur n'appartient pas à votre effectif.");
                if(days<30||days>365)throw new ArgumentException("30 à 365 jours.");
                promise.due=life.day+days;promise.status="open";promise.detail="Le laisser partir avant le "+Epoch.AddDays(promise.due).ToString("dd/MM/yyyy")+".";
            }
            life.agentPromises.Add(promise);
            Mail("Agent de "+d.name,"Engagement pris",promise.detail+" Nous comptons sur votre parole.",player,"transfer");
            return promise;
        }
        // À la signature d'une recrue : la promesse de temps de jeu devient une promesse d'apparitions suivie comme les autres.
        void ActivateAgentPromises(Database db,string player)
        {
            if(life.agentPromises==null)return;
            foreach(var a in life.agentPromises.Where(a=>a.player==player&&a.kind==AgentPromiseKinds.Starts&&a.status=="pending")){
                var appearances=life.players.FirstOrDefault(x=>x.id==player)?.appearances??0;
                var record=new PromiseRecord{id=Promises().Count==0?1:Promises().Max(x=>x.id)+1,player=player,kind=PromiseKinds.Starts,made=life.day,due=life.day+PromiseKinds.DefaultDays,target=a.target,baseline=appearances,detail=a.detail};
                Promises().Add(record);a.record=record.id;a.due=record.due;a.status="open";
            }
        }
        void AgentPromiseDay(Database db)
        {
            if(life?.agentPromises==null||life.agentPromises.Count==0)return;
            foreach(var a in life.agentPromises.Where(a=>a.status=="open"||a.status=="pending").ToList()){
                var d=db.Find(a.player);var person=life.players.FirstOrDefault(x=>x.id==a.player);
                if(a.status=="pending"){if(!IncomingOfferOpen(a.player)&&d?.team!=club){a.status="void";a.resolved=life.day;}continue;}
                bool kept;
                if(a.kind==AgentPromiseKinds.Starts){
                    var r=Promises().FirstOrDefault(x=>x.id==a.record);if(r==null||r.status=="void"){a.status="void";a.resolved=life.day;continue;}
                    if(r.status=="open")continue;kept=r.status=="kept";
                }else{
                    kept=d==null||d.team!=club;if(!kept&&a.due>life.day)continue;
                }
                a.status=kept?"kept":"broken";a.resolved=life.day;
                life.agentTrust=Mathx.Clamp(life.agentTrust+(kept?AgentPromiseKinds.KeptAgentTrust:AgentPromiseKinds.BrokenAgentTrust),0,100);
                if(!kept&&person!=null&&a.kind==AgentPromiseKinds.Release){person.morale=Mathx.Clamp(person.morale+AgentPromiseKinds.BrokenPlayerMorale,10,100);person.trust=Mathx.Clamp(person.trust+AgentPromiseKinds.BrokenPlayerTrust,0,100);}
                Mail("Agent de "+(d?.name??a.player),kept?"Engagement tenu":"Engagement rompu",kept?"Vous avez tenu parole : "+a.detail:"Vous aviez promis : "+a.detail+" Ce n'est pas le cas ; les agents le sauront.",a.player,"transfer");
            }
        }
    }
}
