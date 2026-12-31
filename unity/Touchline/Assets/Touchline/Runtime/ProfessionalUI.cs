using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    public sealed partial class TouchlineApp
    {
        string calendarCompetition,recruitSearch="",recruitRole="Tous";int recruitPage;bool presentationPending;AudioSource anthem;string marketFilter="Tous";
        string ClubName(string id)=>id=="free"?"Libre de contrat":Database.clubs.FirstOrDefault(c=>c.id==id)?.name??Core.Career.NationLabel(id);
        string FixtureDay(Fixture f)=>Touchline.Core.Career.Epoch.AddDays(f.day).ToString("dd MMM yyyy",French);
        void CalendarPage()=>CalendarWorkspace();
        void ClubProfile(string id)
        {
            var panel=Modal(ClubName(id));var s=Scroll(panel);var data=Database.clubs.First(c=>c.id==id);ClubPhotoBanner(s,data);Text(s,"Recettes prévisionnelles de jeu : "+Money(data.annualRevenue),"muted");if(!string.IsNullOrEmpty(data.stadium))Text(s,"Stade : "+data.stadium+(data.stadiumCapacity>0?" · "+data.stadiumCapacity.ToString("N0",French)+" places annoncées":""));if(data.referenceRevenue>0){Text(s,"Revenus publiés "+PublicSeason(data.referenceSeason)+" : "+Money(data.referenceRevenue)+". Ce montant ne représente pas le budget de transferts.","muted");Text(s,data.referenceFinanceSource,"footnote");}if(!string.IsNullOrEmpty(data.sourceSeason))Text(s,"Effectif : "+PublicSeason(data.sourceSeason),"muted");Text(s,data.financeSource??"Estimation de simulation","footnote");
            Button(s,"Sources et finances publiées",()=>ClubProvenancePanel(id)).name="club-sources";
            Heading(s,"Palmarès de la carrière");var honours=Career.world.honours.Where(h=>h.club==id).Reverse();foreach(var h in honours)Text(s,h.year+" / "+(h.year+1)+" · "+Career.CompetitionName(Database,h.competition));if(!honours.Any())Text(s,"Aucun titre enregistré dans cette carrière.","muted");
            Heading(s,"Effectif");foreach(var p in Database.Squad(id)){var row=Row(s,"list-row");Text(row,p.name+" · "+p.age+" ans · "+FrenchFootballPositions.Label(p.position));Button(row,"Fiche",()=>PlayerProfile(p.id,()=>ClubProfile(id),"Retour au club"));}
        }
        void RecruitmentPage()=>RecruitmentWorkspace();
        sealed class TransferFormDraft
        {
            public long fee,monthly,bonus,clause,option,obligation;
            public int years=3,role,share=100,days,appearances,upfront=100,instalments;
            public bool precontract,recall;
        }
        // Brouillons de négociation : une offre fermée sans envoi se reprend telle quelle (durée de la session).
        sealed class TransferDrafts{public TransferFormDraft permanent,borrowed;public bool loan;public string signature;}
        readonly Dictionary<string,TransferDrafts> transferDrafts=new Dictionary<string,TransferDrafts>();object transferDraftCareer;
        void ClearTransferDrafts()=>transferDrafts.Clear();
        int LoanMaximumDays(Employment parent)=>Math.Min(365,Math.Max(0,parent.until-Career.life.day));
        int LoanDefaultDays(Employment parent)=>Math.Min(LoanMaximumDays(parent),Math.Max(28,Career.world.seasonEnd-Career.life.day));
        bool LoanDurationValid(Employment parent,int days)=>days>=28&&days<=LoanMaximumDays(parent);
        // Durée d'un prêt : de 28 jours à l'échéance du contrat parent (365 au plus) ; puces 3 mois, 6 mois, 1 an quand elles tiennent.
        NumberSpec LoanDaysSpec(Employment parent)
        {
            int max=LoanMaximumDays(parent);int top=max>=28?max:365;
            var spec=NumberSpec.Days(28,top).Recommend(LoanDefaultDays(parent),"Par défaut");
            foreach(var (label,days) in new[]{("3 mois",91),("6 mois",182),("1 an",365)})if(days<=top)spec.Preset(label,days);
            return spec;
        }
        // Compare un montant saisi à la fourchette indicative de l'agent ; null sans fourchette.
        string AgentRangeHint(long value,long low,long high,out string tone)
        {
            tone=null;if(high<=0)return null;string range=" ("+Money(low)+" à "+Money(high)+")";
            if(value<low){tone="warn";return "Sous la fourchette indicative de l’agent"+range+".";}
            if(value>high){tone="warn";return "Au-dessus de la fourchette indicative de l’agent"+range+".";}
            tone="ok";return "Dans la fourchette indicative de l’agent"+range+".";
        }
        string LoanDurationText(Employment parent,int days)
        {
            int maximum=LoanMaximumDays(parent);
            if(maximum<28)return "Prêt indisponible : le contrat parent expire dans moins de 28 jours. Une prolongation est nécessaire.";
            if(days<28||days>365)return "Durée invalide : choisissez de 28 à "+maximum+" jours, sans dépasser le contrat parent.";
            if(days>maximum)return "Durée invalide : le prêt dépasse l’échéance du contrat parent. Maximum : "+maximum+" jours.";
            return "Fin du prêt : "+Core.Career.Epoch.AddDays(Career.life.day+days).ToString("dd MMM yyyy",French)+" · maximum "+maximum+" jours.";
        }
        void TransferDialog(string id)
        {
            var p=Database.Find(id);if(p==null){Message("Ce joueur n’est plus disponible.");return;}
            if(p.team=="retired"||Career.PlayerRetirementEffective(id)){Message("La retraite de ce joueur est effective. Aucun nouveau contrat de joueur ne peut être négocié.");return;}
            if(Career.HasActiveLoan(id)){ActiveLoanContractDialog(id);return;}
            var accepted=Career.world.offers.LastOrDefault(o=>o.player==id&&(o.destination==null||o.destination==Career.club)&&o.status=="accepted"&&o.due+7>=Career.life.day);if(accepted!=null){TransferAgreementReview(accepted);return;}var outgoing=Career.outgoingLoans.LastOrDefault(o=>o.player==id&&o.owner==Career.club&&o.status=="accepted"&&o.due+7>=Career.life.day);if(outgoing!=null){OutgoingLoanAgreementReview(outgoing);return;}
            var panel=Modal("Négociation · "+p.name);panel.name="transfer-negotiation-form";panel.AddToClassList("mk-sheet");
            var steps=Row(panel,"mk-steps");steps.name="negotiation-steps";
            if(shellPlan.shortHeight){steps.AddToClassList("mk-steps-inline");panel[0].Insert(1,steps);} // écran bas : étapes sur la ligne du titre
            var s=Scroll(panel);s.name="negotiation-scroll";s.AddToClassList("mk-form");bool own=p.team==Career.club;
            var clubStep=NegotiationStep(s,"negotiation-section-club","1 · Club");var playerStep=NegotiationStep(s,"negotiation-section-joueur","2 · Joueur");var recapStep=NegotiationStep(s,"negotiation-section-recap","3 · Récapitulatif");
            NegotiationSteps(steps,s,("Club","negotiation-step-club",clubStep),("Joueur","negotiation-step-joueur",playerStep),("Récapitulatif","negotiation-step-recap",recapStep));
            var previous=Career.world.offers.LastOrDefault(o=>o.player==id&&o.status=="counter"&&(o.destination==null||o.destination==Career.club)&&o.seller==p.team);
            var normalPrevious=previous?.loan==false?previous:null;var loanPrevious=previous?.loan==true?previous:null;
            var range=Career.PlayerAgent(Database,id);var loanRange=Career.PlayerAgent(Database,id,true);var agent=Card(playerStep);Text(agent,"AGENT · PREMIER ÉCHANGE","eyebrow");var agentMessage=Text(agent,range.message,"muted");agentMessage.name="negotiation-agent-message";
            var agentInterest=own?null:Text(agent,"","scout-status");if(agentInterest!=null)agentInterest.name="negotiation-interest";
            var agentConditions=Text(agent,"","muted");agentConditions.name="negotiation-agent-conditions";
            var contract=Career.Contract(Database,id);Text(clubStep,"Échéance actuelle : "+Core.Career.Epoch.AddDays(contract.until).ToString("dd MMM yyyy",French)+(contract.estimated?" · estimation de jeu":""),"muted");
            var permanent=new TransferFormDraft{fee=own||p.team=="free"?0:normalPrevious?.fee??p.value,monthly=Core.Career.MonthlySalary(normalPrevious?.wage??(long)(p.wage*1.12f)),years=normalPrevious?.years??3,role=Array.IndexOf(PlayingTimeRoles.All,PlayingTimeRoles.Normalize(normalPrevious?.role??(own?contract.role:"rotation"))),bonus=normalPrevious?.bonus??0,clause=normalPrevious?.clause??0,precontract=normalPrevious?.precontract==true,upfront=normalPrevious?.terms?.upfrontPercent??100,instalments=normalPrevious?.terms?.instalments??0};
            var borrowed=new TransferFormDraft{fee=loanPrevious?.fee??loanRange.feeHigh,monthly=Core.Career.MonthlySalary(p.wage),years=loanPrevious?.years??3,role=Array.IndexOf(PlayingTimeRoles.All,PlayingTimeRoles.Normalize(loanPrevious?.role??"rotation")),bonus=loanPrevious?.bonus??0,clause=loanPrevious?.clause??0,share=loanPrevious?.terms?.loanWagePercent??100,days=loanPrevious?.terms!=null?loanPrevious.terms.loanEndDay-Career.life.day:LoanDefaultDays(contract),option=loanPrevious?.terms?.optionFee??0,obligation=loanPrevious?.terms?.obligationFee??0,appearances=loanPrevious?.terms?.obligationAppearances??0,recall=loanPrevious?.terms?.recall==true};
            if(!ReferenceEquals(transferDraftCareer,Career)){transferDrafts.Clear();transferDraftCareer=Career;}
            // Une nouvelle contre-offre remplace le brouillon.
            string signature=previous==null?"":previous.due+":"+previous.fee+":"+previous.wage+":"+previous.loan;
            bool resumed=transferDrafts.TryGetValue(id,out var draft)&&draft.signature==signature;
            if(resumed){permanent=draft.permanent;borrowed=draft.borrowed;}
            // Champs de nombre (NumberField) : plafonds ronds autour de la valeur du joueur, repères de l'agent en puces.
            long feeCap=NumberStepping.NiceCeiling(Math.Max(1000000L,Math.Max(p.value*3,Math.Max(permanent.fee,borrowed.fee)*2)));
            long wageCap=NumberStepping.NiceCeiling(Math.Max(100000L,Math.Max(Core.Career.MonthlySalary(p.wage)*4,Math.Max(permanent.monthly,Core.Career.MonthlySalary(p.wage))*3)));
            var feeSpec=NumberSpec.Euro(0,feeCap).Recommend(permanent.fee>0?permanent.fee:p.value,normalPrevious!=null?"Contre-offre":"Valeur estimée");if(Career.TransferBudget>0&&Career.TransferBudget<=feeCap)feeSpec.Preset("Mon budget",Career.TransferBudget);
            var fee=new NumberField("Indemnité de transfert",feeSpec);fee.name="negotiation-fee";clubStep.Add(fee);fee.SetEnabled(!own&&p.team!="free");
            var wageSpec=NumberSpec.Euro(0,wageCap).Recommend(permanent.monthly>0?permanent.monthly:Core.Career.MonthlySalary(p.wage),normalPrevious!=null?"Contre-offre":"Proposition").Preset("Agent : bas",range.monthlyLow).Preset("Agent : haut",range.monthlyHigh).NoMax();
            var wage=new NumberField("Salaire mensuel proposé",wageSpec);wage.name="negotiation-monthly-wage";playerStep.Add(wage);
            var years=new NumberField("Durée du contrat",NumberSpec.Years(1,5)).Segmented();years.name="negotiation-years";playerStep.Add(years);
            var roleCard=new VisualElement();roleCard.AddToClassList("negotiation-role-card");agent.Add(roleCard);
            var role=new DropdownField("Temps de jeu promis",PlayingTimeRoles.All.Select(PlayingTimeRoles.Label).ToList(),2);role.name="negotiation-role";roleCard.Add(role);
            var roleDescription=Text(roleCard,"","notice");roleDescription.name="negotiation-role-description";
            var roleDetails=new Foldout{text="Avis détaillé de l’agent",value=false,name="negotiation-agent-details"};agent.Add(roleDetails);roleDetails.Add(agentMessage);roleDetails.Add(roleDescription);
            Action refreshAgent=null,refreshCost=null;AgentEstimate lastEstimate=range;
            Action refreshRole=()=>{string promised=PlayingTimeRoles.All[Mathf.Clamp(role.index,0,PlayingTimeRoles.All.Length-1)];roleDescription.text=PlayingTimeRoles.Description(promised)+(promised=="youth"&&p.age>=24?" Ce statut est réservé aux joueurs de moins de 24 ans. Choisissez un autre engagement.":"");if(promised=="youth"&&p.age>=24)roleDetails.value=true;refreshAgent?.Invoke();};
            role.RegisterValueChangedCallback(_=>refreshRole());
            if(own)Text(roleCard,"Engagement actuel : "+PlayingTimeRoles.Label(contract.role),"muted").name="negotiation-current-role";
            Text(roleDetails,"Promesse suivie après signature : son utilisation et ses indisponibilités médicales comptent dans sa satisfaction.","footnote");
            var clauses=new Foldout{text="Primes et clauses",value=false,name="negotiation-extra-clauses"};playerStep.Add(clauses);
            var bonus=new NumberField("Prime de présence (par apparition)",NumberSpec.Euro(0,NumberStepping.NiceCeiling(Math.Max(100000L,Core.Career.MonthlySalary(p.wage)))).Zero("Aucune").NoMax());bonus.name="negotiation-bonus";clauses.Add(bonus);
            var clause=new NumberField("Clause libératoire",NumberSpec.Euro(0,NumberStepping.NiceCeiling(Math.Max(1000000L,p.value*5))).Zero("Aucune").Preset("Valeur du joueur",p.value).Preset("2 x sa valeur",p.value*2).NoRelative());clause.name="negotiation-clause";clauses.Add(clause);
            // Échange : un de vos joueurs que le club vendeur accepte, déduit de l'indemnité ; le complément se règle en argent.
            var swapPlayers=own||p.team=="free"?new List<PlayerData>():Career.ExchangeCandidates(Database,id,ExchangePickerRows);
            var swap=new DropdownField("Joueur proposé en échange",new[]{"Aucun"}.Concat(swapPlayers.Select(x=>x.name+" · crédité "+Money((long)(x.value*Core.Career.ExchangeValueShare)))).ToList(),0);swap.name="negotiation-exchange";clubStep.Add(swap);swap.style.display=swapPlayers.Count>0?DisplayStyle.Flex:DisplayStyle.None;
            var swapNote=Text(clubStep,"","footnote");swapNote.name="negotiation-exchange-note";swapNote.style.display=DisplayStyle.None;
            var pre=new Toggle("Précontrat : arrivée après le contrat actuel");pre.name="negotiation-precontract";clubStep.Add(pre);pre.SetEnabled(Career.CanPrecontract(Database,id));
            var loan=new Toggle("Négocier un prêt");loan.name="negotiation-loan";clubStep.Add(loan);loan.SetEnabled(!own&&p.team!="free"&&!contract.IsLoan&&LoanMaximumDays(contract)>=28);if(!own&&p.team!="free"&&!contract.IsLoan&&LoanMaximumDays(contract)<28)Text(clubStep,LoanDurationText(contract,0),"notice").name="negotiation-loan-unavailable";
            var terms=new Foldout{text="Prêt : salaire, durée et achat",value=false};terms.name="negotiation-loan-terms";clubStep.Add(terms);
            var share=new NumberField("Part du salaire que vous payez",NumberSpec.Percent(0,100).Preset("Moitié",50).Preset("Tout",100));share.name="negotiation-loan-share";terms.Add(share);
            var days=new NumberField("Durée du prêt",LoanDaysSpec(contract));days.name="negotiation-loan-days";terms.Add(days);
            var option=new NumberField("Option d’achat",NumberSpec.Euro(0,feeCap).Zero("Aucune").Preset("Valeur du joueur",p.value).NoRelative());option.name="negotiation-loan-option";terms.Add(option);
            var obligation=new NumberField("Obligation d’achat",NumberSpec.Euro(0,feeCap).Zero("Aucune").Preset("Valeur du joueur",p.value).NoRelative());obligation.name="negotiation-loan-obligation";terms.Add(obligation);
            var appearances=new NumberField("Apparitions qui déclenchent l’obligation",NumberSpec.Count(0,50,"matchs").Zero("Automatique").NoMax());appearances.name="negotiation-loan-appearances";terms.Add(appearances);var recall=new Toggle("Rappel possible pendant le mercato");recall.name="negotiation-loan-recall";terms.Add(recall);
            var payments=new Foldout{text="Échelonnement de l’indemnité",value=false};clubStep.Add(payments);var upfront=new NumberField("Part payée à la signature",NumberSpec.Percent(0,100).Preset("Tout",100).Preset("Moitié",50));upfront.name="negotiation-upfront";payments.Add(upfront);var instalments=new NumberField("Échéances trimestrielles",NumberSpec.Count(0,4)).Segmented();instalments.name="negotiation-instalments";payments.Add(instalments);
            var endDate=Text(terms,"","muted");endDate.name="negotiation-loan-end-date";var contribution=Text(terms,"","notice");contribution.name="loan-monthly-contributions";bool loading=false;Button submit=null;
            Action refreshContribution=()=>{
                contribution.style.display=loan.value?DisplayStyle.Flex:DisplayStyle.None;
                endDate.text=LoanDurationText(contract,days.intValue);endDate.EnableInClassList("notice",!LoanDurationValid(contract,days.intValue));
                bool valid=share.value>=0&&share.value<=100;submit?.SetEnabled(PlayerManagementAvailable&&(PlayingTimeRoles.All[Mathf.Clamp(role.index,0,PlayingTimeRoles.All.Length-1)]!="youth"||p.age<24)&&(!loan.value||(valid&&loan.enabledSelf&&LoanDurationValid(contract,days.intValue))));
                if(!valid){contribution.text="Pourcentage invalide : indiquez une prise en charge entre 0 et 100 %. Aucun accord ne sera envoyé avec cette valeur.";return;}
                long borrower=p.wage*share.value/100,owner=p.wage-borrower;contribution.text="Votre club : "+Money(Core.Career.MonthlySalary(borrower))+" / mois · "+ClubName(p.team)+" : "+Money(Core.Career.MonthlySalary(owner))+" / mois. Répartition du contrat parent, sans augmentation salariale.";
            };
            refreshAgent=()=>{
                string promised=PlayingTimeRoles.All[Mathf.Clamp(role.index,0,PlayingTimeRoles.All.Length-1)];
                var estimate=loan.value?loanRange:Career.PlayerAgent(Database,id,role:promised);lastEstimate=estimate;agentMessage.text=estimate.message;
                agentConditions.text="Indemnité indicative : "+Money(pre.value?0:estimate.feeLow)+" à "+Money(pre.value?0:estimate.feeHigh)+(loan.value?" · Contrat parent : "+Money(estimate.monthlyLow)+" / mois. Votre part se règle en pourcentage.":" · Salaire : "+Money(estimate.monthlyLow)+" à "+Money(estimate.monthlyHigh)+" / mois");
                refreshCost?.Invoke();
                if(agentInterest==null)return;
                if(loan.value){agentInterest.text="Prêt : accord du club propriétaire et du joueur encore à obtenir. Salaire du contrat parent conservé.";return;}
                var interest=Career.PlayerTransferInterest(Database,id,promised);agentInterest.text="Projet : "+PlayingTimeRoles.Label(promised)+" · "+interest.label+(interest.reasons.Count>0?" · "+string.Join(" ",interest.reasons):"");
            };
            Action<TransferFormDraft> capture=d=>{d.fee=fee.value;d.monthly=wage.value;d.years=years.intValue;d.role=role.index;d.bonus=bonus.value;d.clause=clause.value;d.precontract=pre.value;d.share=share.intValue;d.days=days.intValue;d.option=option.value;d.obligation=obligation.value;d.appearances=appearances.intValue;d.recall=recall.value;d.upfront=upfront.intValue;d.instalments=instalments.intValue;};
            Action<bool> restore=isLoan=>{
                loading=true;var d=isLoan?borrowed:permanent;loan.SetValueWithoutNotify(isLoan);pre.SetValueWithoutNotify(!isLoan&&d.precontract);fee.SetValueWithoutNotify(d.fee);wage.SetValueWithoutNotify(isLoan?Core.Career.MonthlySalary(p.wage):d.monthly);years.SetValueWithoutNotify(d.years);role.SetValueWithoutNotify(role.choices[Mathf.Clamp(d.role,0,role.choices.Count-1)]);bonus.SetValueWithoutNotify(d.bonus);clause.SetValueWithoutNotify(d.clause);share.SetValueWithoutNotify(d.share);days.SetValueWithoutNotify(d.days);option.SetValueWithoutNotify(d.option);obligation.SetValueWithoutNotify(d.obligation);appearances.SetValueWithoutNotify(d.appearances);recall.SetValueWithoutNotify(d.recall);upfront.SetValueWithoutNotify(d.upfront);instalments.SetValueWithoutNotify(d.instalments);
                wage.SetEnabled(!isLoan);wage.label=isLoan?"Salaire mensuel du contrat parent":"Salaire mensuel proposé";terms.SetEnabled(isLoan);terms.value=isLoan;terms.style.display=isLoan?DisplayStyle.Flex:DisplayStyle.None;payments.SetEnabled(!isLoan&&!pre.value);payments.style.display=!isLoan&&!own&&p.team!="free"?DisplayStyle.Flex:DisplayStyle.None;years.SetEnabled(!isLoan);clauses.value=d.bonus>0||d.clause>0;
                loading=false;refreshContribution();refreshRole();
            };
            loan.RegisterValueChangedCallback(e=>{if(loading)return;capture(e.previousValue?borrowed:permanent);restore(e.newValue);});
            long transferFeeBeforePre=permanent.precontract&&!own&&p.team!="free"?p.value:permanent.fee;
            pre.RegisterValueChangedCallback(e=>{if(loading)return;if(e.newValue){if(loan.value){loan.value=false;pre.SetValueWithoutNotify(true);}transferFeeBeforePre=fee.value;fee.value=0;}else fee.value=transferFeeBeforePre;payments.SetEnabled(!loan.value&&!pre.value);refreshAgent();});
            share.RegisterValueChangedCallback(e=>refreshContribution());days.RegisterValueChangedCallback(e=>refreshContribution());role.RegisterValueChangedCallback(e=>refreshContribution());
            var error=Text(recapStep,"","notice");error.name="negotiation-error";error.style.display=DisplayStyle.None;error.style.fontSize=14;error.style.whiteSpace=WhiteSpace.Normal;error.focusable=true;
            var costCard=Card(recapStep);costCard.name="negotiation-cost-preview";Text(costCard,"VOTRE ENGAGEMENT FINANCIER","eyebrow");
            var costNow=Text(costCard,"","scout-status");costNow.name="negotiation-cost-now";
            var costLater=Text(costCard,"","muted");var costSalary=Text(costCard,"","muted");costSalary.name="negotiation-cost-salary";
            var costClauses=Text(costCard,"","footnote");var costWarning=Text(costCard,"","muted");
            var footer=new VisualElement{name="negotiation-footer"};footer.AddToClassList("negotiation-footer");panel.Add(footer);var summary=Text(footer,"","muted");summary.name="negotiation-sticky-cost";
            costCard.style.paddingTop=costCard.style.paddingBottom=12;
            foreach(var label in new[]{costNow,costLater,costSalary,costClauses,costWarning}){label.style.marginTop=4;label.style.marginBottom=4;}
            refreshCost=()=>{
                if(loading)return;
                {
                    string feeTone=null,wageTone=null;
                    string feeHint=!pre.value&&fee.enabledSelf?AgentRangeHint(fee.value,lastEstimate.feeLow,lastEstimate.feeHigh,out feeTone):null;
                    fee.SetHint(feeHint,feeTone);
                    string wageHint=!loan.value?AgentRangeHint(wage.value,lastEstimate.monthlyLow,lastEstimate.monthlyHigh,out wageTone):"Salaire du contrat parent conservé : seule votre part se règle ci-dessous.";
                    wage.SetHint(wageHint,wageTone);
                }
                try{
                    var quote=Career.PreviewTransferCost(Database,id,fee.value,loan.value?p.wage:Core.Career.WeeklySalary(wage.value),loan.value,pre.value,
                        new MarketTerms{loanWagePercent=loan.value?share.intValue:100,loanEndDay=Career.life.day+days.intValue,optionFee=loan.value?option.value:0,obligationFee=loan.value?obligation.value:0,obligationAppearances=loan.value?appearances.intValue:0,recall=loan.value&&recall.value,upfrontPercent=loan.value||pre.value?100:upfront.intValue,instalments=loan.value||pre.value?0:instalments.intValue});
                    costNow.text="À la signature : "+Money(quote.cashAtSignature)+" · dont agent "+Money(quote.agentFee);
                    summary.text=Money(quote.cashAtSignature)+" à signer"+(quote.deferredFee>0?" · "+Money(quote.deferredFee)+" différés":"")+" · "+Money(quote.monthlyWage)+" / mois";
                    costLater.text="Indemnité totale : "+Money(quote.fee)+(quote.deferredFee>0?" · reste "+Money(quote.deferredFee)+" en "+quote.instalments+" échéances trimestrielles.":" · aucun paiement différé.");
                    costSalary.text="Salaire brut à votre charge : "+Money(quote.monthlyWage)+" / mois"+(quote.salaryOnArrival?", à partir de son arrivée.":".");
                    costClauses.text=(quote.optionFee>0?"Option facultative : "+Money(quote.optionFee)+", exclue du montant à signer. ":quote.obligationFee>0?"Obligation d’achat : "+Money(quote.obligationFee)+", réservée au budget mais non payée à la signature. ":"")+"Hors charges employeur et primes de présence ("+Money(Math.Max(0,bonus.value))+" par apparition). Aucune dépense avant confirmation de l’accord.";
                    costWarning.text=quote.cashAtSignature>Career.life.cash?"Trésorerie actuelle insuffisante pour signer ces conditions.":quote.fee>Career.TransferBudget-quote.obligationFee?"Indemnité et obligation dépassent le budget disponible.":"Agent : deux semaines du salaire intégral. Accord et budgets à confirmer avant signature.";
                }catch(ArgumentException){summary.text=costNow.text="Aperçu indisponible : corrigez les montants et les clauses.";costLater.text=costSalary.text=costClauses.text=costWarning.text="";}
                catch(OverflowException){summary.text=costNow.text="Montant trop élevé pour établir cet aperçu.";costLater.text=costSalary.text=costClauses.text=costWarning.text="";}
            };
            foreach(var field in new[]{fee,wage,bonus,option,obligation})field.RegisterValueChangedCallback(_=>refreshCost());
            foreach(var field in new[]{share,days,appearances,upfront,instalments})field.RegisterValueChangedCallback(_=>refreshCost());
            foreach(var field in new[]{loan,pre,recall})field.RegisterValueChangedCallback(_=>refreshCost());
            swap.RegisterValueChangedCallback(_=>{var given=swap.index>0&&swap.index<=swapPlayers.Count?swapPlayers[swap.index-1]:null;swapNote.style.display=given==null?DisplayStyle.None:DisplayStyle.Flex;if(given==null)return;
                long complement=Career.ExchangeComplement(Database,p,given);fee.value=complement;
                swapNote.text=ClubName(p.team)+" reconnaît à "+given.name+" "+Money((long)(given.value*Core.Career.ExchangeValueShare))+" ("+Mathf.RoundToInt(Core.Career.ExchangeValueShare*100)+" % de sa valeur). Complément en argent attendu : "+(complement>0?Money(complement):"aucun")+", reporté dans l’indemnité. "+given.name+" rejoint "+ClubName(p.team)+" à la signature. Un échange ne vaut que pour un transfert définitif.";});
            void ShowError(string message){error.text=message+" Vos conditions sont conservées : corrigez-les puis renvoyez l’offre.";error.style.display=DisplayStyle.Flex;error.schedule.Execute(()=>{s.ScrollTo(error);error.Focus();});}
            submit=Button(footer,"Envoyer à l’agent",()=>{error.style.display=DisplayStyle.None;RunDecision(()=>{Career.ProposeTransfer(Database,id,fee.value,loan.value?p.wage:Core.Career.WeeklySalary(wage.value),years.intValue,PlayingTimeRoles.All[Mathf.Clamp(role.index,0,PlayingTimeRoles.All.Length-1)],loan.value,bonus.value,clause.value,new MarketTerms{loanWagePercent=loan.value?share.intValue:100,loanEndDay=Career.life.day+days.intValue,optionFee=loan.value?option.value:0,obligationFee=loan.value?obligation.value:0,obligationAppearances=loan.value?appearances.intValue:0,recall=loan.value&&recall.value,upfrontPercent=loan.value||pre.value?100:upfront.intValue,instalments=loan.value||pre.value?0:instalments.intValue},pre.value,exchange:loan.value||pre.value||swap.index<=0||swap.index>swapPlayers.Count?null:swapPlayers[swap.index-1].id);transferDrafts.Remove(id);},ShowError);});submit.name="negotiation-send";submit.AddToClassList("primary");
            restore(resumed?draft.loan:loanPrevious!=null);
            refreshCost();
            // Branché après la restauration : seuls les gestes du joueur créent un brouillon.
            void Keep(){if(loading)return;capture(loan.value?borrowed:permanent);transferDrafts[id]=new TransferDrafts{permanent=permanent,borrowed=borrowed,loan=loan.value,signature=signature};}
            foreach(var field in new[]{fee,wage,bonus,clause,option,obligation})field.RegisterValueChangedCallback(_=>Keep());
            foreach(var field in new[]{years,share,days,appearances,upfront,instalments})field.RegisterValueChangedCallback(_=>Keep());
            foreach(var field in new[]{loan,pre,recall})field.RegisterValueChangedCallback(_=>Keep());
            role.RegisterValueChangedCallback(_=>Keep());
            if(resumed){var note=Row(clubStep,"mk-draft");clubStep.Insert(1,note);Text(note,"Brouillon repris.","muted");
                Button(note,"Repartir de zéro",()=>{transferDrafts.Remove(id);CloseModal();TransferDialog(id);}).name="negotiation-draft-reset";}
        }


        // Étapes visibles d'un même formulaire : la bande du haut saute à la partie voulue et suit la lecture, « Envoyer » reste en bas.
        static VisualElement NegotiationStep(VisualElement parent,string name,string title)
        {
            var step=new VisualElement{name=name};step.AddToClassList("mk-step");parent.Add(step);Text(step,title,"mk-step-title");return step;
        }
        static void NegotiationSteps(VisualElement strip,ScrollView scroll,params (string label,string name,VisualElement step)[] steps)
        {
            var buttons=new List<Button>();int number=0;
            void Mark(int active){for(int i=0;i<buttons.Count;i++)buttons[i].EnableInClassList("active",i==active);}
            foreach(var item in steps){var target=item.step;int index=number++;
                var button=Button(strip,(index+1)+" · "+item.label,()=>{scroll.scrollOffset=new Vector2(0,target.layout.y);Mark(index);});button.name=item.name;button.AddToClassList("mk-step-button");buttons.Add(button);}
            Mark(0);
            scroll.verticalScroller.valueChanged+=y=>{
                float end=scroll.verticalScroller.highValue,line=y+scroll.contentViewport.layout.height*.4f;int active=0;
                for(int i=0;i<steps.Length;i++)if(steps[i].step.layout.y<=line)active=i;
                Mark(end>0&&y>=end-1?steps.Length-1:active);
            };
        }


        void AcademyPage()=>AcademyHub();
        void YouthLoanDialog(string id)
        {
            var panel=Modal("Proposer un prêt · "+Database.Find(id).name);panel.name="outgoing-loan-form";var s=Scroll(panel);
            var parent=Career.Contract(Database,id);Text(s,"Échéance du contrat parent : "+Core.Career.Epoch.AddDays(parent.until).ToString("dd MMM yyyy",French)+(parent.estimated?" · estimation de jeu":""),"muted");
            var mode=new DropdownField("Destinations",new List<string>{"Pistes recommandées","Tous les clubs éligibles"},0);mode.name="outgoing-loan-mode";s.Add(mode);
            var search=new TextField("Rechercher un club, pays ou ligue");search.name="outgoing-loan-search";s.Add(search);
            var opponent=new DropdownField("Club emprunteur",new List<string>{"Aucun club"},0);opponent.name="outgoing-loan-club";s.Add(opponent);
            var selection=Text(s,"","muted");selection.name="outgoing-loan-selection";var advice=Text(s,"","notice");advice.name="outgoing-loan-advice";
            long loanValue=Database.Find(id).value;long loanCap=NumberStepping.NiceCeiling(Math.Max(1000000L,loanValue*3));
            var wage=new NumberField("Part du salaire payée par le club d’accueil",NumberSpec.Percent(0,100).Preset("Moitié",50).Preset("Tout",100)){value=50};wage.name="outgoing-loan-share";s.Add(wage);
            var fee=new NumberField("Indemnité demandée",NumberSpec.Euro(0,loanCap).Zero("Aucune").NoRelative());fee.name="outgoing-loan-fee";s.Add(fee);var days=new NumberField("Durée du prêt",LoanDaysSpec(parent)){value=LoanDefaultDays(parent)};days.name="outgoing-loan-days";s.Add(days);
            var option=new NumberField("Option d’achat",NumberSpec.Euro(0,loanCap).Zero("Aucune").Preset("Valeur du joueur",loanValue).NoRelative());option.name="outgoing-loan-option";s.Add(option);var obligation=new NumberField("Obligation d’achat",NumberSpec.Euro(0,loanCap).Zero("Aucune").Preset("Valeur du joueur",loanValue).NoRelative());obligation.name="outgoing-loan-obligation";s.Add(obligation);var count=new NumberField("Apparitions qui déclenchent l’obligation",NumberSpec.Count(0,50,"matchs").Zero("Automatique").NoMax());count.name="outgoing-loan-appearances";s.Add(count);var recall=new Toggle("Clause de rappel, incompatible avec obligation");recall.name="outgoing-loan-recall";s.Add(recall);
            var minutes=new DropdownField("Temps de jeu garanti",new List<string>{LoanClauses.Label(0),LoanClauses.Label(LoanClauses.Rotation),LoanClauses.Label(LoanClauses.Starter)},0);minutes.name="outgoing-loan-minutes";s.Add(minutes);Text(s,"Avec une clause, le club d’accueil refuse s’il ne compte pas faire jouer le joueur ; s’il ne la tient pas, il paie tout le salaire et vous pouvez rappeler le joueur.","footnote");
            var duration=Text(s,"","muted");duration.name="outgoing-loan-end-date";var shareError=Text(s,"","notice");shareError.name="outgoing-loan-share-error";
            Text(s,"Recommandations selon ce joueur, ses postes, la concurrence et les moyens simulés du club. Les minutes sont une estimation par rencontre jouée, jamais une garantie de titularisation ou une révélation du potentiel.","footnote");
            string selected=null;bool loading=false;var reports=new List<LoanProspect>();var pickerIds=new List<string>();
            MarketTerms Terms()=>new MarketTerms{loanWagePercent=wage.intValue,loanEndDay=Career.life.day+days.intValue,optionFee=option.value,obligationFee=obligation.value,obligationAppearances=count.intValue,recall=recall.value,minutesClause=minutes.index==2?LoanClauses.Starter:minutes.index==1?LoanClauses.Rotation:0};
            var submit=Button(s,"Soumettre le prêt",()=>RunDecision(()=>Career.ProposeOutgoingLoan(Database,id,selected,fee.value,Terms())));submit.name="outgoing-loan-send";
            var leagues=Database.leagues.ToDictionary(l=>l.id);
            string ClubLabel(LoanProspect report){leagues.TryGetValue(report.club.league??"",out var league);return report.club.name+" · "+(league?.country??"")+" · "+(league?.name??report.club.league);}
            Action updateAdvice=()=>{
                var report=reports.FirstOrDefault(r=>r.club.id==selected);bool validShare=wage.value>=0&&wage.value<=100;
                duration.text=LoanDurationText(parent,days.intValue);duration.EnableInClassList("notice",!LoanDurationValid(parent,days.intValue));shareError.style.display=validShare?DisplayStyle.None:DisplayStyle.Flex;shareError.text="Pourcentage invalide : indiquez une prise en charge entre 0 et 100 %.";
                submit.SetEnabled(PlayerManagementAvailable&&!parent.IsLoan&&LoanDurationValid(parent,days.intValue)&&validShare&&report!=null);
                if(report==null){advice.text="Aucun club admissible avec au moins onze joueurs. Élargissez votre base de données.";return;}
                advice.text="Poste envisagé : "+FrenchFootballPositions.Label(report.role)+" · "+report.competition+" joueur(s) déjà capables d’y évoluer. "+(report.levelCompatible?"Niveau compatible avec les critères du club.":"Écart de niveau : le club ou le joueur devrait refuser.")+"\n"+(report.affordable?"Coût proposé compatible avec l’enveloppe simulée.":"Coût ou obligation au-dessus des moyens estimés ; réduisez les conditions.")+"\n"+(report.calendarLoaded?"Temps de jeu projeté : environ "+report.estimatedMinutesPerMatch+" minutes par rencontre réellement jouée, sous réserve de disponibilité et de concurrence.":"Pas de rencontre programmée dans la durée proposée : aucune minute de match ne sera inventée pour la progression.");
                if(Terms().minutesClause>report.estimatedMinutesPerMatch)advice.text+="\nClause de temps de jeu au-dessus du temps de jeu projeté : ce club devrait refuser.";
            };
            Action updatePicker=()=>{
                var pool=mode.index==0?reports.Take(12):reports.AsEnumerable();var matches=pool.Where(r=>MessageContains(ClubLabel(r),search.value)).ToList();
                var current=reports.FirstOrDefault(r=>r.club.id==selected);var visible=current==null?matches:new[]{current}.Concat(matches.Where(r=>r.club.id!=selected)).ToList();
                loading=true;pickerIds=visible.Select(r=>r.club.id).ToList();opponent.choices=visible.Select(ClubLabel).DefaultIfEmpty("Aucun club").ToList();opponent.SetValueWithoutNotify(opponent.choices[0]);loading=false;
                selection.text=matches.Count+" résultat(s) · "+reports.Count+" clubs éligibles au total"+(current==null?"":" · sélection conservée : "+current.club.name);updateAdvice();
            };
            Action refresh=()=>{reports=Career.LoanClubRecommendations(Database,id,Terms(),fee.value);if(selected==null&&reports.Count>0)selected=reports[0].club.id;updatePicker();};
            opponent.RegisterValueChangedCallback(e=>{if(loading||opponent.index<0||opponent.index>=pickerIds.Count)return;selected=pickerIds[opponent.index];updatePicker();});
            mode.RegisterValueChangedCallback(e=>updatePicker());search.RegisterValueChangedCallback(e=>updatePicker());days.RegisterValueChangedCallback(e=>refresh());wage.RegisterValueChangedCallback(e=>refresh());fee.RegisterValueChangedCallback(e=>refresh());obligation.RegisterValueChangedCallback(e=>refresh());minutes.RegisterValueChangedCallback(e=>updateAdvice());refresh();
        }
        const int ExchangePickerRows=20;   // joueurs proposés dans la liste « Joueur proposé en échange »
        string financeTab="Budget";
        void FinancePage()
        {
            Heading(content,"Finances");var w0=Career.world;
            StatStrip(content,"finance-overview",("trésorerie",Money(Career.life.cash),Career.life.cash<0?ToneRed:ToneLime),("dette",Money(w0.debt),w0.debt>0?ToneOrange:null),
                ("salaires / mois",Money(Core.Career.MonthlySalary(Career.Payroll(Database))),null),("transferts",Money(Career.TransferBudget),null));
            TabStrip(content,new[]{"Budget","Billetterie","Partenaires","Groupe","Comptabilité"}.Select(t=>(t,t,"finance-tab-"+t)).ToArray(),financeTab,tab=>{financeTab=tab;Build();}).name="finance-tabs";
            if(financeTab=="Partenaires"){SponsorshipWorkspace(content);return;} // liste et proposition ont chacune leur défilement
            var s=Scroll(content);s.name="finance-workspace";var w=Career.world;
            if(financeTab=="Billetterie"){FinanceTicketControls(s);return;}
            if(financeTab=="Groupe"){GroupWorkspace(s);return;}
            if(financeTab=="Budget"){
            // Déplié : enveloppes à gauche, évolution de la trésorerie et coût du personnel à droite.
            var (main,aside)=SplitColumns(s,"finance-budget-columns");
            FinanceMonthCard(main);
            var budget=Career.BudgetSummary(Database);var limits=SectionCard(main,"Ce que vous pouvez engager",name:"finance-budget-explanation");
            var tiles=Row(limits,"tl-tile-grid");
            Tile(tiles,"Disponible pour les transferts",Money(budget.transferAvailable),"limite : "+budget.limitingFactor,warning:budget.transferAvailable<=0);
            Tile(tiles,"Marge salariale / mois",Money(budget.monthlyWageRoom),"après les arrivées signées",warning:budget.monthlyWageRoom<0);
            Tile(tiles,"Après engagements",Money(budget.cashRemaining),"trésorerie disponible",warning:budget.cashRemaining<0);
            Tile(tiles,"Enveloppe de la direction",Money(budget.policyRemaining),"restante");
            long cap=Core.Career.MonthlySalary(Career.WageBudget),used=budget.monthlyPayroll+budget.monthlyReservedWages;
            Meter(limits,"Salaires engagés / plafond",cap>0?(float)used/cap:1f,Money(used)+" / "+Money(cap),cap>0&&used>cap?ToneRed:used>cap*FinanceWageAlert?ToneOrange:ToneLime).name="finance-wage-meter";
            // Comptabilité détaillée repliée : l'état ouvert est mémorisé avec le défilement.
            var detail=new Foldout{text="Détail des engagements",value=false,name="finance-budget-detail"};limits.Add(detail);
            KeyValue(detail,"Trésorerie",Money(budget.cash));KeyValue(detail,"Réserve de fonctionnement",Money(budget.reserve));KeyValue(detail,"Achats déjà engagés",Money(budget.committedPurchases));
            KeyValue(detail,"Obligations d’achat de prêts",Money(budget.loanObligations));KeyValue(detail,"Salaires actuels / mois",Money(budget.monthlyPayroll));KeyValue(detail,"Réservés aux arrivées signées / mois",Money(budget.monthlyReservedWages));
            Text(detail,"Obligations d’achat de prêts déjà incluses dans les limites ci-dessus ; ne pas les déduire à nouveau.","footnote");
            Text(detail,"La trésorerie n’est pas une autorisation de tout dépenser. Les deux plafonds s’appliquent ensemble ; ce bilan n’est pas une prévision complète de trésorerie.","footnote");
            FinanceTrendCard(aside);
            var employment=Career.AnnualEmploymentCosts(Database);var payroll=SectionCard(aside,"Le coût du personnel",name:"finance-payroll");
            KeyValue(payroll,"Total personnel / mois",Money(employment.Total/12),ToneViolet);
            var staffDetail=new Foldout{text="Détail du coût",value=false,name="finance-payroll-detail"};payroll.Add(staffDetail);
            KeyValue(staffDetail,"Joueurs · brut / mois",Money(employment.playersGross/12));KeyValue(staffDetail,"Joueurs · cotisations projetées / mois",Money(employment.playerContributions/12));
            KeyValue(staffDetail,"Staff sous contrat · brut / mois",Money(employment.staffGross/12));KeyValue(staffDetail,"Staff · cotisations projetées / mois",Money(employment.staffContributions/12));
            KeyValue(staffDetail,"Autres personnels / mois",Money(employment.otherPersonnel/12));
            Text(staffDetail,"Plafond des salaires bruts joueurs : "+Money(Core.Career.MonthlySalary(Career.WageBudget))+" / mois. Il tient compte des coûts employeur.","muted");
            Text(staffDetail,Career.OperatingCostSource(Database),"footnote");
            return;}
            // Comptabilité : flux et dette à droite (en haut en plié), journal des mouvements à gauche.
            var (journal,side)=SplitColumns(s,"finance-ledger-columns");if(compact)side.SendToBack();
            var recent=Career.life.ledger.Where(i=>i.day>Career.life.day-30&&i.day<=Career.life.day).ToArray();
            var flows=SectionCard(side,"Flux des 30 derniers jours",name:"finance-flows");var flow=Row(flows,"tl-tile-grid");flow.AddToClassList("metric-grid");
            Tile(flow,"Encaissé",Money(recent.Where(i=>i.amount>0).Sum(i=>i.amount)),"30 derniers jours");Tile(flow,"Décaissé",Money(-recent.Where(i=>i.amount<0).Sum(i=>i.amount)),"30 derniers jours");
            long net=recent.Sum(i=>i.amount);Tile(flow,"Solde des flux",Money(net),"Hors solde de départ",warning:net<0);
            if(w.debt>0){var repay=SectionCard(side,"Dette",name:"finance-debt");KeyValue(repay,"Dette restante",Money(w.debt),ToneOrange);long payable=Math.Min(w.debt,Math.Max(0,Career.life.cash));long suggested=Math.Min(w.debt,Math.Max(0,Career.life.cash/10));
                var debt=new NumberField("Montant à rembourser",NumberSpec.Euro(0,Math.Max(1,w.debt)).Recommend(suggested,"10 % de la trésorerie").Preset("Tout ce qui est possible",payable).NoRelative()){value=suggested,name="finance-debt-amount"};repay.Add(debt);
                void DebtHint(){long left=Career.life.cash-debt.value;debt.SetHint("Trésorerie après remboursement : "+Money(left)+" · dette restante : "+Money(Math.Max(0,w.debt-debt.value))+".",left<0?"bad":left<Career.life.cash/10?"warn":null);}
                debt.RegisterValueChangedCallback(_=>DebtHint());DebtHint();
                Button(repay,"Rembourser la dette",()=>RunDecision(()=>Career.RepayDebt(debt.value))).AddToClassList("primary");}
            FinanceTrendCard(side);
            var ledger=SectionCard(journal,"Mouvements comptables",name:"finance-ledger");
            if(Career.life.ledger.Count==0)Text(ledger,"Aucun mouvement enregistré pour le moment. Les paiements et recettes apparaîtront ici au fil de la carrière.","empty-state");
            foreach(var item in Career.life.ledger.TakeLast(35).Reverse()){var row=Row(ledger,"tl-table-row");Text(row,Touchline.Core.Career.Epoch.AddDays(item.day).ToString("dd MMM",French),"tl-cell-date");Text(row,item.label,"tl-cell-grow");var amount=Text(row,Money(item.amount),"tl-kv-value");amount.AddToClassList(item.amount<0?"tl-text-red":"tl-text-lime");}
            Text(ledger,Career.life.financeSource,"footnote");
        }
        // Ce qui a changé ce mois-ci : flux des trente derniers jours, regroupés par nature (Core/FinanceMonth).
        void FinanceMonthCard(VisualElement parent)
        {
            var month=FinanceMonth.Summarize(Career.life.ledger,Career.life.day);
            var card=SectionCard(parent,"Ce qui a changé ce mois-ci",name:"finance-month");
            if(month.moves.Count==0){Text(card,"Aucun mouvement sur les "+FinanceMonth.WindowDays+" derniers jours.","muted");return;}
            KeyValue(card,"Solde des "+FinanceMonth.WindowDays+" derniers jours",(month.Net>0?"+":"")+Money(month.Net),month.Net<0?ToneRed:ToneLime,"finance-month-net");
            KeyValue(card,"Encaissé / décaissé",Money(month.income)+" / "+Money(month.spent));
            foreach(var move in month.moves)KeyValue(card,move.label+(move.count>1?" ("+move.count+")":""),(move.amount>0?"+":"")+Money(move.amount),move.amount<0?ToneRed:ToneLime).AddToClassList("finance-month-move");
        }
        const float FinanceFullHouse=.9f;   // part de remplissage considérée comme un stade plein (jauge citron)
        const float FinanceWageAlert=.9f;   // part du plafond salarial au-delà de laquelle la jauge passe à l'orange
        const int FinanceTrendWeeks=12;
        const float FinanceTrendHeadroom=.5f; // marge sous le minimum (part de l'amplitude) pour la base du graphique     // semaines affichées sur le graphique de trésorerie
        // Graphique : solde en fin de semaine sur les douze dernières semaines (reconstitué depuis le journal).
        void FinanceTrendCard(VisualElement parent)
        {
            var card=SectionCard(parent,"Évolution de la trésorerie",name:"finance-trend");
            var series=FixtureOutlook.WeeklyBalance(Career.life.cash,Career.life.ledger,Career.life.day,FinanceTrendWeeks);
            var labels=Enumerable.Range(0,series.Count).Select(i=>Core.Career.Epoch.AddDays(Career.life.day-7*(series.Count-1-i)).ToString("dd/MM",French)).Select((l,i)=>(series.Count-1-i)%4==0?l:"").ToList();
            // Base sous le minimum de la période : la variation reste lisible même quand le solde est très supérieur aux mouvements.
            float low=series.Min(),high=series.Max(),baseline=low>0?Mathf.Max(0,low-(high-low)*FinanceTrendHeadroom-1):0;
            BarChart(card,"finance-trend-chart",series.Select(v=>(float)v).ToList(),labels,baseline);
            long first=series[0],last=series[series.Count-1];
            KeyValue(card,"Variation sur "+FinanceTrendWeeks+" semaines",(last-first>=0?"+":"")+Money(last-first),last>=first?ToneLime:ToneRed);
            Text(card,"Solde en fin de semaine, reconstitué depuis les mouvements comptables.","tl-hint");
        }
        void FinanceTicketControls(VisualElement s)
        {
            var card=Card(s);Text(card,"Le stade et ses supporters","section-title");
            Text(card,"Tarif actuel : "+Career.world.ticket+" € · affluence estimée : "+(Career.Occupancy*100).ToString("0")+" % · recette nette : "+Money(Career.GateIncome()),"muted");
            Meter(card,"Affluence estimée",Career.Occupancy,(Career.Occupancy*100).ToString("0")+" %",Career.Occupancy>=FinanceFullHouse?ToneLime:ToneBlue).name="finance-occupancy";
            var price=new NumberField("Nouveau prix moyen du billet",NumberSpec.Euro(5,250).WithStep(1).Recommend(Career.world.ticket,"Tarif actuel").NoMax()){value=Career.world.ticket,name="finance-ticket-price"};card.Add(price);
            var preview=Text(card,"","section-title");preview.name="finance-ticket-preview";var effect=Text(card,"","muted");effect.name="finance-ticket-effect";
            var timing=Text(card,"","muted");var apply=PlayerManagementButton(card,"Appliquer ce tarif",()=>RunDecision(()=>Career.SetTicketPrice(price.intValue)));apply.name="finance-ticket-apply";apply.AddToClassList("primary");
            void Refresh(){
                if(price.value<5||price.value>250){preview.text="Choisissez un prix de 5 à 250 €.";effect.text="";timing.text="";apply.SetEnabled(false);return;}
                var f=Career.PreviewTicketPrice(price.intValue);preview.text="Aperçu : "+(f.occupancy*100).ToString("0")+" % de remplissage · "+Money(f.netIncome)+" nets / rencontre";
                effect.text=f.supporterTrustChange<0?"Hausse supérieure à 25 % : confiance des supporters "+f.supporterTrustChange.ToString("0")+" points. Cet effet est inclus dans l’aperçu.":"Pas de baisse immédiate de confiance liée à ce changement.";
                bool ready=f.availableDay<=Career.life.day;timing.text=ready?"Tarif modifiable aujourd’hui. Aucun changement avant confirmation.":"Prochain changement possible le "+Core.Career.Epoch.AddDays(f.availableDay).ToString("dd MMM yyyy",French)+".";
                apply.SetEnabled(PlayerManagementAvailable&&ready&&price.value!=Career.world.ticket);
            }
            price.RegisterValueChangedCallback(_=>Refresh());Refresh();
            Text(card,"Estimation de jeu pour une rencontre à domicile au tarif normal, hors multiplicateur de compétition. L’affluence future reste variable. Une modification par semaine.","footnote");
        }
        void PressPage()=>ContextualPressPage();
        void ManagerPage()
        {
            var page=CareerPageRoot("career-page");
            CareerTabs(page,new[]{("Poste","Poste","career-tab-poste"),("Vie","Vie du club","career-tab-vie"),("Archives","Archives","career-tab-archives")},managerTab,k=>managerTab=k,(zone,key)=>{
                var s=Scroll(zone);s.name="career-"+key.ToLowerInvariant();
                if(key=="Vie"){ShowClubNews(s);return;}
                if(key=="Archives"){Heading(s,"Archives des saisons");foreach(var h in Career.world.honours.Where(h=>h.club==Career.club).Reverse())Text(s,h.year+" · "+Career.CompetitionName(Database,h.competition));ShowClubHistory(s);return;}
                var (main,aside)=SplitColumns(s,"career-columns");
                var card=Card(main);card.name="career-summary";Text(card,Career.manager+" · "+ManagerStatusText.French(Career.world.managerStatus),"section-title");Text(card,"Réputation : "+Career.life.reputation.ToString("0")+" · Confiance du conseil : "+Career.life.boardTrust.ToString("0")+" %");Text(card,"Propriétaire : "+Career.world.owner,"muted");
                Text(card,Core.Career.ReputationTier(Career.life.reputation),"muted");
                ShowJobOffers(main);
                if(Career.world.managerStatus=="dismissed"){Text(main,"De nouveaux postes deviennent accessibles sept jours après votre départ.","muted");foreach(var c in Database.clubs.Where(c=>c.id!=Career.club&&c.playable&&c.annualRevenue<=Career.life.revenue*1.5).Take(20))Button(main,"Postuler · "+c.name,()=>RunDecision(()=>Career.TakeJob(Database,c.id)));}
                ShowBoardObjective(aside);ResignControl(aside);
            });
        }
        void SettingsPage()
        {
            var (body,actions)=KitScreen(content,"settings");body.parent.AddToClassList("cr-page");
            SettingsControls(body,false);
            Button(actions,"Menu principal",ReturnToLaunchMenu).name="settings-main-menu";
            var save=Button(actions,"Sauvegarder maintenant",()=>{Save();Message(lastCareerSaveSucceeded?"Votre carrière est enregistrée.":"La sauvegarde a échoué. Votre partie reste ouverte.");});save.name="manager-save-now";save.AddToClassList("primary");
        }
        // Réglages par sections repliables, les mêmes dans la carrière et au menu principal ; les sources vont dans Crédits seulement.
        void SettingsControls(VisualElement s,bool fromLaunch)
        {
            var display=SettingsSection(s,"affichage","Affichage");
            var interfaceScale=new DropdownField("Taille de l’interface",new List<string>{"Compacte","Standard","Grande"},PlayerPrefs.GetInt("interface-size",1));display.Add(interfaceScale);
            interfaceScale.RegisterValueChangedCallback(e=>{PlayerPrefs.SetInt("interface-size",interfaceScale.index);PlayerPrefs.Save();});
            Text(display,"L’interface s’adapte à l’écran ouvert ou fermé. Ce réglage change les textes et les commandes, indépendamment de la qualité 3D.","muted");
            var motion=new Toggle("Réduire les animations de l’interface"){value=!MotionEnabled};display.Add(motion);motion.RegisterValueChangedCallback(e=>{PlayerPrefs.SetInt("reduce-motion",e.newValue?1:0);PlayerPrefs.Save();root.EnableInClassList("reduce-motion",e.newValue);});

            var match=SettingsSection(s,"match","Match");var budget=GetComponent<RenderBudget>();var quality=new DropdownField("Rendu 3D",new List<string>{"Auto · s'adapte à l'appareil","Performance · 30 images/s","Équilibré · 60 images/s","Qualité · 60 images/s"},RenderBudget.ProfileIndex);quality.name="settings-render-profile";match.Add(quality);quality.RegisterValueChangedCallback(e=>{budget.SetProfile(quality.index);var label=s.Q<Label>("match-performance-summary");if(label!=null)label.text=MatchPerformanceText();});
            Text(match,"Auto choisit le niveau selon l'appareil et baisse seul les ombres, l'antialiasing et le post-traitement si le match n'est pas fluide.","muted");
            var weatherEffects=new Toggle("Météo visible dans le match (pluie, ciel couvert)"){value=MatchWeatherView.Enabled};weatherEffects.name="settings-weather-effects";match.Add(weatherEffects);weatherEffects.RegisterValueChangedCallback(e=>{PlayerPrefs.SetInt(MatchWeatherView.PreferenceKey,e.newValue?1:0);PlayerPrefs.Save();}); // pris en compte au prochain match
            var immersion=new Toggle("Immersion d’avant-match (caméra bord terrain, interview, vestiaire)"){value=ImmersionEnabled};immersion.name="settings-immersion";match.Add(immersion);immersion.RegisterValueChangedCallback(e=>{PlayerPrefs.SetInt(ImmersionPreferenceKey,e.newValue?1:0);PlayerPrefs.Save();});
            var moments=new Toggle("Mises en scène des grands moments (Ballon d’Or, affiches, trophées)"){value=BigMomentsEnabled};moments.name="settings-big-moments";match.Add(moments);moments.RegisterValueChangedCallback(e=>{PlayerPrefs.SetInt(BigMomentsKey,e.newValue?1:0);PlayerPrefs.Save();});

            var sound=SettingsSection(s,"son","Son");
            AudioSettingsControls(sound);
            var volume=new NumberField("Volume des hymnes",NumberSpec.Percent(0,100).WithStep(5).Zero("Muet")){value=Mathf.RoundToInt(PlayerPrefs.GetFloat("music-volume",.55f)*100f),name="settings-music-volume"};sound.Add(volume);volume.RegisterValueChangedCallback(e=>{float level=Mathf.Clamp01(e.newValue/100f);PlayerPrefs.SetFloat("music-volume",level);if(anthem!=null)anthem.volume=level;});

            NotificationSettings(SettingsSection(s,"notifications","Notifications"));

            var data=SettingsSection(s,"donnees","Données et diagnostic");
            Button(data,"Éditeur de données (joueurs, clubs, maillots)",ShowDataEditor).name="settings-data-editor";
            Button(data,"Pack de logos (habillage TV)",LogoPackScreen).name="settings-logo-pack";
            var perfOverlay=new Toggle("Afficher les mesures de fluidité pendant le match"){value=PlayerPrefs.GetInt(PerfMonitor.PreferenceKey,0)==1};perfOverlay.name="settings-perf-overlay";data.Add(perfOverlay);perfOverlay.RegisterValueChangedCallback(e=>PerfMonitor.SetPreference(e.newValue));
            Text(data,"Dernières images en match","section-title");Text(data,MatchPerformanceText()).name="match-performance-summary";Text(data,"Les pauses et les menus ne remplacent pas cette mesure. Changer de qualité ou lancer un nouveau match réinitialise l’échantillon.","muted");
            Button(data,"Copier le diagnostic",()=>{GUIUtility.systemCopyBuffer=MatchDiagnostic;Message("Diagnostic copié.");});Button(data,"Exporter le diagnostic",()=>{System.IO.File.WriteAllText(System.IO.Path.Combine(Application.persistentDataPath,"performance.txt"),MatchDiagnostic);Message("Diagnostic enregistré dans le dossier du jeu.");});Button(data,"Copier le journal de mesures",()=>{GUIUtility.systemCopyBuffer=PerfMonitor.ReadJournal();Message("Journal copié. S’il est vide, activez l’affichage des mesures puis jouez un match.");}).name="perf-journal-copy";Button(data,"Signaler un problème",ReportProblem).name="report-problem";

            var credits=SettingsSection(s,"credits","Crédits");
            Button(credits,"Crédits des photos (joueurs, stades, villes)",PhotoCreditsScreen).name="settings-photo-credits";
            Text(credits,"Parcours réels des joueurs : Transfermarkt, jeu de données salimt/football-datasets (instantané de septembre 2025).","muted");
            Text(credits,"Plongeons : DataDivingGoalkeepers — Rafael Monteiro et collaborateurs (2022), GPL-3.0. Coordonnées adaptées et recalées sur le contact du jeu. Sources : github.com/rafaellmmonteiro/DataDivingGoalkeepers ; conversion fournie dans le projet Touchline.","muted");
            Text(credits,"The 100STYLE Dataset — Ian Mason, Sebastian Starke, Taku Komura. Licence CC BY 4.0. Captures adaptées, mises à l’échelle et mélangées pour Touchline.","muted");
            Text(credits,"www.ianxmason.com/100style/ · creativecommons.org/licenses/by/4.0/","muted");
            Text(credits,"Captures complémentaires : CMU Graphics Lab, conversion BVH de Bruce Hahne. Modèle humain, pondérations, textures de peau, yeux et cheveux : MakeHuman Community, CC0. Corps génériques, sans ressemblance 3D vérifiée avec les joueurs réels.","muted");
        }
        void ShowJobOffers(VisualElement s)
        {
            Text(s,"Identité de jeu : "+Career.Philosophy+" · Performance au-delà du budget : "+Career.Overperformance(Database).ToString("0.00"),"muted");
            foreach(var o in Career.approaches.Where(o=>o.status=="open"&&o.until>=Career.life.day&&o.club!=Career.club).OrderBy(o=>o.until)){var c=Card(s);Text(c,"Approche · "+ClubName(o.club),"section-title");Text(c,o.reason);Text(c,"Compatibilité : "+o.fit.ToString("0")+" % · Salaire proposé : "+Money(Core.Career.MonthlySalary(o.weeklySalary))+" / mois · réponse au plus tard "+AgreementDate(o.until),"muted");var accept=Button(c,"Accepter le poste",()=>Confirm("Rejoindre "+ClubName(o.club)+" ?","Vous quittez votre poste actuel et prenez en charge les moyens du nouveau club, à la même date.",()=>RunDecision(()=>Career.AnswerApproach(Database,o.club,true))));accept.SetEnabled(CareerApproachActionsAvailable);Button(c,"Décliner",()=>RunDecision(()=>Career.AnswerApproach(Database,o.club,false))).SetEnabled(CareerApproachActionsAvailable);}
        }
    }
}
