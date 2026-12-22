using System;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Finances > Partenaires : maillots 2026-27 (couleurs et texte simple du sponsor, aucun logo), contrats en cours,
    // offres reçues et négociation (montant, durée, bonus, exclusivité) avec risque de retrait affiché.
    // Une carte par emplacement à gauche, la proposition choisie à droite (en fenêtre en plié), actions en barre fixe.
    public sealed partial class TouchlineApp
    {
        string sponsorSlotTab="Tous";

        // Saisie non envoyée, conservée si l'on change d'offre, ferme la fenêtre, plie ou déplie.
        sealed class SponsorDraft{public long amount,title,europe,survival;public int years;public bool exclusive;}
        readonly System.Collections.Generic.Dictionary<CommercialDeal,SponsorDraft> sponsorDrafts=new System.Collections.Generic.Dictionary<CommercialDeal,SponsorDraft>();
        CommercialDeal sponsorSelected;

        bool OfferActionable(CommercialDeal d)=>d!=null&&Career.world.sponsors.Contains(d)&&OpenOffer(d)&&!Career.SponsorSlotLocked(d.slot);
        // Offre affichée à droite : la dernière choisie, sinon la première de l'emplacement demandé, sinon la première reçue.
        CommercialDeal CurrentOffer()
        {
            if(OfferActionable(sponsorSelected)&&(sponsorSlotTab=="Tous"||sponsorSelected.slot==sponsorSlotTab))return sponsorSelected;
            var open=SponsorSlots.All.SelectMany(slot=>Career.world.sponsors.Where(d=>d.slot==slot&&OfferActionable(d))).ToList();
            return sponsorSelected=open.FirstOrDefault(d=>d.slot==sponsorSlotTab)??open.FirstOrDefault();
        }

        void SponsorshipWorkspace(VisualElement parent)
        {
            var (list,detail)=KitMasterDetail(parent,"sponsor-workspace");
            var s=Scroll(list);s.name="sponsor-list";s.AddToClassList("sp-list");
            var summary=new VisualElement{name="sponsor-summary"};s.Add(summary);
            long annual=SponsorSlots.All.Select(Career.ActiveSponsor).Where(d=>d!=null).Sum(d=>d.annual);
            KeyValue(summary,"Revenus des partenaires / an",Money(annual),ToneViolet,"sponsor-metrics");
            var selected=detail!=null?CurrentOffer():null;
            foreach(var slot in SponsorSlots.All)SponsorSlotCard(s,slot,selected,detail);
            var more=new Foldout{text="Tenues et stade",value=false,name="sponsor-kits-fold"};s.Add(more);
            KeyValue(more,"Stade",Career.StadiumDisplayName(Database)+(Career.ActiveSponsor(SponsorSlots.Naming)!=null?" (naming)":""),name:"sponsor-stadium");
            KitPreview(more,Career.CurrentKits(Database));
            Text(more,"Marques réelles citées en texte simple ; montants, offres et durées sont simulés.","footnote");
            if(detail!=null)SponsorDetail(detail,selected);
        }
        void SponsorDetail(VisualElement detail,CommercialDeal d)
        {
            detail.Clear();
            if(d==null){KitEmpty(detail,"Aucune offre à étudier","Les marques font leurs propositions chaque mois et à l’approche d’une échéance.");return;}
            SponsorOfferCard(detail,d);
        }
        void SponsorOfferWindow(CommercialDeal d)
        {
            var panel=Modal(Core.Career.SponsorBrandName(d));panel.name="sponsor-sheet";panel.AddToClassList("mk-sheet");panel.AddToClassList("sp-sheet");SponsorOfferCard(panel,d);
        }

        bool OpenOffer(CommercialDeal d)=>(d.status=="offer"||d.status=="accepted"||d.status=="counter")&&(d.offerUntil==0||d.offerUntil>=Career.life.day);

        void KitPreview(VisualElement parent,ClubKits kits)
        {
            var card=Card(parent);card.name="sponsor-kits";Text(card,"Tenues "+(kits.season??"2026-27"),"section-title");
            var row=Row(card,"sponsor-kit-row");row.style.flexWrap=Wrap.Wrap;
            void One(string label,KitSpec k){if(k==null)return;
                var col=new VisualElement();col.style.alignItems=Align.Center;col.style.marginRight=12;col.style.marginBottom=8;row.Add(col);
                var shirt=new VisualElement{name="kit-shirt"};shirt.style.width=96;shirt.style.height=84;shirt.style.backgroundColor=Hex(k.primary);
                shirt.style.borderTopLeftRadius=shirt.style.borderTopRightRadius=14;shirt.style.justifyContent=Justify.Center;shirt.style.overflow=Overflow.Hidden;col.Add(shirt);
                KitPattern(shirt,k);
                var sponsor=new Label(string.IsNullOrEmpty(k.sponsorText)?"":k.sponsorText){name="kit-sponsor-text"};sponsor.style.color=Hex(k.sponsorTextColor);sponsor.style.unityTextAlign=TextAnchor.MiddleCenter;
                sponsor.style.fontSize=11;sponsor.style.whiteSpace=WhiteSpace.Normal;sponsor.style.unityFontStyleAndWeight=FontStyle.Bold;shirt.Add(sponsor);
                var shorts=new VisualElement();shorts.style.width=72;shorts.style.height=26;shorts.style.backgroundColor=Hex(k.shorts);col.Add(shorts);
                var socks=new VisualElement();socks.style.width=56;socks.style.height=12;socks.style.marginTop=3;socks.style.backgroundColor=Hex(k.socks);col.Add(socks);
                var l=new Label(label);l.AddToClassList("muted");col.Add(l);}
            One("Domicile",kits.home);One("Extérieur",kits.away);One("Third",kits.third);One("Gardien",kits.goalkeeper);
        }
        // Motif dessiné par bandes de couleur secondaire (rendu indicatif, pas une reproduction du maillot officiel).
        static void KitPattern(VisualElement shirt,KitSpec k)
        {
            var layer=new VisualElement();layer.style.position=UnityEngine.UIElements.Position.Absolute;layer.style.left=layer.style.top=layer.style.right=layer.style.bottom=0;layer.pickingMode=PickingMode.Ignore;
            var sec=Hex(k.secondary);
            switch(k.pattern){
                case "rayures":layer.style.flexDirection=FlexDirection.Row;for(int i=0;i<6;i++){var b=new VisualElement();b.style.flexGrow=1;if(i%2==1)b.style.backgroundColor=sec;layer.Add(b);}break;
                case "cerceaux":for(int i=0;i<6;i++){var b=new VisualElement();b.style.flexGrow=1;if(i%2==1)b.style.backgroundColor=sec;layer.Add(b);}break;
                case "moitie":layer.style.flexDirection=FlexDirection.Row;layer.Add(new VisualElement{style={flexGrow=1}});var h=new VisualElement();h.style.flexGrow=1;h.style.backgroundColor=sec;layer.Add(h);break;
                case "manches":layer.style.flexDirection=FlexDirection.Row;var a=new VisualElement();a.style.width=18;a.style.backgroundColor=sec;layer.Add(a);layer.Add(new VisualElement{style={flexGrow=1}});var z=new VisualElement();z.style.width=18;z.style.backgroundColor=sec;layer.Add(z);break;
                case "diagonale":var d=new VisualElement();d.style.position=UnityEngine.UIElements.Position.Absolute;d.style.width=150;d.style.height=22;d.style.left=-26;d.style.top=30;d.style.rotate=new Rotate(new Angle(-35f,AngleUnit.Degree));d.style.backgroundColor=sec;layer.Add(d);break;
                case "bandes-epaules":var top=new VisualElement();top.style.height=14;top.style.backgroundColor=sec;layer.Add(top);break;
                default:return;
            }
            shirt.Add(layer);
        }
        static Color Hex(string hex)=>ColorUtility.TryParseHtmlString(hex??"#FFFFFF",out var c)?c:Color.white;

        void SponsorSlotCard(VisualElement parent,string slot,CommercialDeal selected,VisualElement detail)
        {
            var w=Career.world;var card=new VisualElement{name="sponsor-slot-"+slot};card.AddToClassList("tl-card");card.AddToClassList("sp-slot");parent.Add(card);
            var active=Career.ActiveSponsor(slot);bool locked=Career.SponsorSlotLocked(slot);
            var open=w.sponsors.Where(d=>d.slot==slot&&OpenOffer(d)).ToArray();
            var head=Row(card,"tl-section-head");Text(head,SponsorSlots.Label(slot),"tl-section-title");
            if(!locked&&open.Length>0)Badge(head,open.Length==1?"1 offre":open.Length+" offres",ToneOrange);
            if(active!=null){
                Text(card,Core.Career.SponsorBrandName(active)+" · "+Money(active.annual)+" / an","body-text");
                Text(card,"Échéance "+Core.Career.Epoch.AddDays(active.until).ToString("dd MMM yyyy",French)+(active.exclusive?" · exclusivité sectorielle":""),"muted");
                string bonus=BonusLine(active);if(bonus!="")Text(card,bonus,"muted");
                if(active.until-Career.life.day<=SponsorMarket.RenewalWindowDays)Text(card,"Renouvellement ouvert.","muted");
            }else Text(card,"Emplacement libre.","muted");
            var next=w.sponsors.FirstOrDefault(d=>d.slot==slot&&d.status=="signed"&&d.startDay>Career.life.day);
            if(next!=null)Text(card,"Signé : "+Core.Career.SponsorBrandName(next)+" à partir du "+Core.Career.Epoch.AddDays(next.startDay).ToString("dd MMM yyyy",French)+" ("+Money(next.annual)+" / an).","muted");
            foreach(var offer in open){
                if(locked){Text(card,"Offre de "+Core.Career.SponsorBrandName(offer)+" en attente : emplacement sous contrat.","footnote");continue;}
                var target=offer;int index=w.sponsors.IndexOf(offer);Button row=null;
                row=ListItem(card,Core.Career.SponsorBrandName(offer)+" · "+OfferState(offer),Money(OfferAmount(offer))+" / an · "+offer.years+" ans",()=>{
                    sponsorSelected=target;sponsorSlotTab="Tous";
                    if(detail==null){SponsorOfferWindow(target);return;}
                    parent.Query(className:"sp-offer-row").ForEach(x=>x.EnableInClassList("selected",x==row));SponsorDetail(detail,target);
                },name:"sponsor-offer-row-"+index);
                row.AddToClassList("sp-offer-row");row.EnableInClassList("selected",offer==selected);
            }
            long cost=active!=null?Career.SponsorTerminationCost(active):0;
            if(cost>0){var stop=Button(card,"Résilier ("+Money(cost)+")",()=>Confirm("Résilier "+Core.Career.SponsorBrandName(active)+" ?","Indemnité de "+Money(cost)+". L’emplacement redevient libre.",()=>RunDecision(()=>Career.TerminateSponsor(w.sponsors.IndexOf(active)))));stop.name="sponsor-terminate-"+slot;stop.AddToClassList("sp-terminate");}
        }
        static long OfferAmount(CommercialDeal d)=>d.asking>0?d.asking:d.annual;
        static string OfferState(CommercialDeal d)=>d.status=="accepted"?"accord de principe":d.status=="counter"?"contre-proposition":d.incumbent?"renouvellement":"nouvelle offre";
        static string BonusLine(CommercialDeal d)
        {
            var p=new System.Collections.Generic.List<string>();if(d.bonusTitle>0)p.Add("titre "+Money(d.bonusTitle));if(d.bonusEurope>0)p.Add("Europe "+Money(d.bonusEurope));if(d.bonusSurvival>0)p.Add("maintien "+Money(d.bonusSurvival));
            if(d.relegationRelease)p.Add("sortie en cas de relégation");return p.Count==0?"":"Bonus et clauses : "+string.Join(" · ",p);
        }

        void SponsorOfferCard(VisualElement parent,CommercialDeal d)
        {
            var w=Career.world;int index=w.sponsors.IndexOf(d);
            var (box,actions)=KitScreen(parent,"sponsor-offer-"+index);
            Text(box,Core.Career.SponsorBrandName(d)+" · "+SponsorSlots.Label(d.slot),"section-title");
            if(!string.IsNullOrEmpty(d.sector))Text(box,d.sector+(string.IsNullOrEmpty(d.country)?"":", "+d.country),"muted");
            Text(box,OfferState(d)[0].ToString().ToUpper(French)+OfferState(d).Substring(1)+" : "+Money(OfferAmount(d))+" / an sur "+d.years+" ans"+(d.offerUntil>0?", jusqu’au "+Core.Career.Epoch.AddDays(d.offerUntil).ToString("dd MMM",French):""),"body-text").name="sponsor-terms-"+index;
            string terms=BonusLine(d);if(terms!="")Text(box,terms,"muted");
            if(Career.life.day<d.counterDay)Text(box,"Réponse reçue : nouvelle proposition possible dans "+(d.counterDay-Career.life.day)+" j.","footnote");
            // Champs de nombre : montant avec repère « proposition », durée en boutons, primes repliées (€ ou % du montant).
            long proposal=OfferAmount(d);
            int maxYears=d.slot==SponsorSlots.Naming?10:5;
            if(!sponsorDrafts.TryGetValue(d,out var draft))sponsorDrafts[d]=draft=new SponsorDraft{amount=proposal,years=Math.Max(1,Math.Min(maxYears,d.years)),title=d.bonusTitle,europe=d.bonusEurope,survival=d.bonusSurvival,exclusive=d.exclusive};
            long annualCap=NumberStepping.NiceCeiling(Math.Max(Math.Max(proposal*2,d.ceiling>0?d.ceiling*2:0),1000000L));
            var amount=new NumberField("Montant annuel demandé",NumberSpec.Euro(1000,annualCap).Recommend(proposal,"Proposition")){value=draft.amount,name="sponsor-amount-"+index};box.Add(amount);
            var years=new NumberField("Durée du contrat",NumberSpec.Years(1,maxYears)).Segmented();years.value=draft.years;years.name="sponsor-years-"+index;box.Add(years);
            var clauses=new Foldout{value=false,name="sponsor-clauses"};box.Add(clauses);
            int level=SponsorMarket.ClubLevel(Career.life.revenue,Career.life.reputation);
            NumberField Bonus(string label,long current,long offered,float chance,string occasion,string key)
            {
                var spec=NumberSpec.Euro(0,NumberStepping.NiceCeiling(Math.Max(annualCap,Math.Max(current,offered)))).Zero("Aucun");if(offered>0)spec.Recommend(offered,"Proposition");
                var f=new NumberField(label,spec).PercentOf(()=>amount.value);f.value=current;f.name="sponsor-bonus-"+key+"-"+index;clauses.Add(f);
                void Hint(){f.SetHint(f.value<=0?"Aucun versement.":"Versé "+occasion+". Chance estimée pour votre niveau de club : "+(chance*100).ToString("0")+" %, coût attendu "+Money((long)(f.value*chance))+".");}
                f.RegisterValueChangedCallback(_=>Hint());Hint();return f;
            }
            var title=Bonus("Bonus titre",draft.title,d.bonusTitle,SponsorMarket.TitleChance(level),"si vous êtes champion","title");
            var europe=Bonus("Bonus qualification européenne",draft.europe,d.bonusEurope,SponsorMarket.EuropeChance(level),"en cas de qualification européenne","europe");
            var survival=Bonus("Bonus maintien",draft.survival,d.bonusSurvival,SponsorMarket.SurvivalChance(level),"si le club se maintient","survival");
            var exclusive=new Toggle("Exclusivité dans le secteur ("+(string.IsNullOrEmpty(d.sector)?"secteur":d.sector)+")"){value=draft.exclusive,name="sponsor-exclusive-"+index};clauses.Add(exclusive);
            void Refresh(){
                draft.amount=amount.value;draft.years=years.intValue;draft.title=title.value;draft.europe=europe.value;draft.survival=survival.value;draft.exclusive=exclusive.value;
                int count=(title.value>0?1:0)+(europe.value>0?1:0)+(survival.value>0?1:0);
                clauses.text="Primes et exclusivité ("+count+" prime"+(count>1?"s":"")+(exclusive.value?", exclusivité":"")+")";
                float r=SponsorMarket.PreviewRisk(d,amount.value,years.intValue,title.value,europe.value,survival.value,exclusive.value,level);
                amount.SetHint(d.ceiling<=0?null:r<=0?"La marque devrait accepter ces conditions.":"Au-delà de son budget : contre-proposition probable, risque de retrait "+(r*100).ToString("0")+" %.",d.ceiling<=0?null:r<=0?"ok":"warn");}
            amount.RegisterValueChangedCallback(_=>Refresh());years.RegisterValueChangedCallback(_=>Refresh());title.RegisterValueChangedCallback(_=>Refresh());
            europe.RegisterValueChangedCallback(_=>Refresh());survival.RegisterValueChangedCallback(_=>Refresh());exclusive.RegisterValueChangedCallback(_=>Refresh());Refresh();
            var decline=Button(actions,"Refuser",()=>RunDecision(()=>{Career.DeclineSponsor(index);sponsorDrafts.Remove(d);}));decline.name="sponsor-decline-"+index;
            var negotiate=Button(actions,"Contre-proposer",()=>{
                bool sent=false;RunDecision(()=>{Career.NegotiateSponsor(index,amount.value,years.intValue,title.value,europe.value,survival.value,exclusive.value);sent=true;sponsorDrafts.Remove(d);});
                if(!sent)return;
                if(d.status=="withdrawn")Message(Core.Career.SponsorBrandName(d)+" met fin aux discussions : la demande dépassait trop son budget.");
                else if(!shellPlan.twoPane)SponsorOfferWindow(d);
            });negotiate.name="sponsor-negotiate-"+index;negotiate.SetEnabled(Career.life.day>=d.counterDay);
            // Accepter signe les conditions affichées en tête (celles de la marque), pas la saisie en cours.
            var sign=Button(actions,"Accepter",()=>RunDecision(()=>{Career.SignSponsor(index);sponsorDrafts.Remove(d);}));sign.AddToClassList("primary");sign.name="sponsor-sign-"+index;
        }
    }
}
