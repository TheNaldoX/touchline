using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Liste des transferts et des prêts du club géré : suggestions de l'adjoint (mêmes règles que l'IA), mise en liste manuelle,
    // offres des clubs IA sur les joueurs listés, message de boîte de réception sur les mises en liste notables.
    public partial class Career
    {
        // Joueurs que l'adjoint conseille de proposer, selon les règles des clubs IA (jamais un titulaire clé).
        public List<ListingSuggestion> TransferListSuggestions(Database db)
        {
            var result=new List<ListingSuggestion>();if(world==null||life==null||world.managerStatus!="employed")return result;
            var team=db.clubs.FirstOrDefault(t=>t.id==club&&t.annualRevenue>0);if(team==null)return result;
            var w=ListingContext(db,true);if(!w.squads.TryGetValue(club,out var squad))return result;
            string stage=(WindowOpen?ListingWindowKey():Date.Year.ToString())+"/open";
            foreach(var pick in EvaluateListings(db,team,squad,w,stage,TransferListRules.MaxSalePerClubWindow,TransferListRules.MaxLoanPerClubWindow,true)){
                var l=new TransferListing();var c=w.contractOf.TryGetValue(pick.p.id,out var emp)?emp:null;
                if(pick.loan){l.reason=pick.reason;FillLoanTerms(l,pick.p,team,c,w);}
                else l.asking=TransferListRules.AskingPrice(pick.p.value,pick.p.age,c==null?365:c.until-life.day,pick.p.wage,false,ListingDemand(w,pick.p,club));
                result.Add(new ListingSuggestion{player=pick.p.id,loan=pick.loan,reason=pick.reason,reasonLabel=TransferListRules.ReasonLabel(pick.reason),asking=l.asking,loanEndDay=l.loanEndDay,wagePercent=l.wagePercent,optionFee=l.optionFee,obligationFee=l.obligationFee});
            }
            return result;
        }
        public void ListMyPlayer(Database db,string id,bool loan)
        {
            OffPitch();var p=db.Find(id);
            if(p==null||p.team!=club||PlayingCareerEnded(p)||HasActiveLoan(id)||p.age<18)throw new InvalidOperationException("Ce joueur ne peut pas être placé sur une liste.");
            if(db.Squad(club).Count<=19)throw new InvalidOperationException("Le club doit conserver dix-neuf joueurs.");
            if(ListingFor(id)!=null)throw new InvalidOperationException("Ce joueur est déjà sur une liste.");
            var team=db.clubs.First(t=>t.id==club);var w=ListingContext(db,true);var c=Contract(db,id);if(c.until-life.day<30)throw new InvalidOperationException("Contrat trop court pour être listé.");
            string window=WindowOpen?ListingWindowKey():(Date.Month>=6?(Date.Year+1)+"-J":Date.Year+"-E");
            var stats=StatsFor(window);var pick=new ListPick{p=p,reason=TransferListRules.ReasonHuman,loan=loan};
            w.contractOf[id]=c;PlaceListing(db,team,pick,w,window,stats,"manual",true);
            var l=ListingFor(id);if(l!=null&&!WindowOpen){l.until=Math.Min(c.until,life.day+120);}
            Mail("Directeur sportif",(loan?"Prêt possible : ":"Transférable : ")+p.name,p.name+" est placé sur la liste "+(loan?"des prêts":"des transferts")+". "+ListingLabel(id)+". Les offres arrivent pendant le mercato ; rien n’est signé sans votre accord.",id,"transfer");
        }
        public void UnlistMyPlayer(Database db,string id)
        {
            OffPitch();var l=ListingFor(id);if(l==null||l.club!=club)throw new InvalidOperationException("Ce joueur n’est pas sur une de vos listes.");
            l.status=3;listingVersion++;StatsFor(l.window).withdrawn++;listingEvent?.Invoke("withdrawn",l);
        }
        void SuggestForManagedClub(Database db,ClubData team,List<PlayerData> squad,ListingWorld w,string stage,int saleRoom,int loanRoom,string window)
        {
            var picks=EvaluateListings(db,team,squad,w,stage,Math.Max(1,saleRoom),Math.Max(0,loanRoom),true).Where(x=>ListingFor(x.p.id)==null).Take(3).ToList();if(picks.Count==0)return;
            string phase=stage.EndsWith("/open")?"ouverture du mercato":stage.EndsWith("/mid")?"mi-mercato":"dernière semaine du mercato";
            Mail("Adjoint","Joueurs à proposer ("+phase+")",string.Join("\n",picks.Select(x=>x.p.name+" ("+x.p.age+" ans) : "+(x.loan?"prêt, ":"transfert, ")+TransferListRules.ReasonLabel(x.reason).ToLowerInvariant()+"."))+"\nVous pouvez les placer sur la liste depuis leur fiche. Aucun titulaire clé n’est proposé.",picks[0].p.id,"transfer");
        }
        // Un message au plus par étape : les joueurs listés qui intéressent l'entraîneur (suivis, favoris, observés), sinon les plus chers.
        void ListingNews(Database db,string window,string stage)
        {
            var fresh=world.transferListings.Where(l=>l.Active&&!l.human&&l.window==window&&life.day-l.listedDay<TransferListRules.StageDays&&l.club!=club).ToList();if(fresh.Count==0)return;
            bool Follows(TransferListing l)=>shortlist.Contains(l.player)||IsFavourite(l.player)||Knowledge(l.player)>=40;
            var shown=fresh.OrderByDescending(Follows).ThenByDescending(l=>l.value).ThenBy(l=>l.player,StringComparer.Ordinal).Take(3).ToList();
            var names=shown.Select(l=>{var p=db.Find(l.player);var t=db.clubs.FirstOrDefault(x=>x.id==l.club);return p.name+" ("+(t?.name??l.club)+", "+(l.loan?"prêt possible":"transférable")+")";});
            Mail("Cellule recrutement","Nouveaux joueurs sur les listes",string.Join("\n",names)+"\n"+fresh.Count+" joueur(s) listé(s) en Europe ce jour ; filtres « Liste des transferts » et « Disponibles au prêt » dans Recrutement.",shown[0].player,"transfer");
        }
        // Chaque semaine de mercato, un club IA intéressé se manifeste pour un joueur listé du club géré.
        void HumanListingOffers(Database db)
        {
            if(world.managerStatus!="employed")return;
            foreach(var l in world.transferListings.Where(l=>l.Active&&l.human&&l.club==club).ToArray()){
                var p=db.Find(l.player);if(p==null||p.team!=club)continue;
                if(MixedIdentity("humanlist/"+l.player+"/"+life.day)%100>=45)continue;
                if(!l.loan){
                    if(world.offers.Any(o=>o.player==l.player&&(o.status=="sale"||o.status=="sale-pending")&&o.due>=life.day))continue;
                    if(life.day-l.lastCutDay>=TransferListRules.CutEveryDays){l.asking=TransferListRules.CutPrice(l.asking,l.value);l.lastCutDay=life.day;l.cuts++;}
                    if(MixedIdentity("humanswap/"+l.player+"/"+life.day)%100<ExchangeOfferChance&&ProposeSaleExchange(db,l,p))continue;
                    try{ListForSale(db,l.player,(long)(l.asking*.95));}catch(InvalidOperationException){}
                }else{
                    if(outgoingLoans.Any(o=>o.player==l.player&&(o.status=="pending"||o.status=="accepted")))continue;
                    var w=ListingContext(db);var terms=ListedLoanTerms(l);
                    foreach(var id in LoanBorrowerCandidates(w,p,l,12)){
                        if(!LoanRecipientAllowed(db,id)||!w.squads.TryGetValue(id,out var squad)||squad.Count>=AiSquadTargetMax+1)continue;var a=AssessLoan(p,w.teams[id],squad,terms,l.asking,true);
                        if(!a.levelCompatible||!a.affordable||a.estimatedMinutesPerMatch<Math.Max(45,l.minutes)||terms.loanEndDay<=life.day+7)continue;
                        var offer=new OutgoingLoanOffer{player=l.player,owner=club,borrower=id,fee=l.asking,terms=terms,due=life.day,status="accepted"};outgoingLoans.Add(offer);
                        Mail(w.teams[id].name,"Demande de prêt pour "+p.name,w.teams[id].name+" souhaite accueillir "+p.name+" jusqu’au "+Epoch.AddDays(terms.loanEndDay).ToString("dd/MM")+" ("+terms.loanWagePercent+" % du salaire pris en charge). Vous disposez de sept jours pour signer le prêt.",l.player,"transfer",OutgoingLoanMessageReference(offer));
                        break;
                    }
                }
            }
        }
    }
}
