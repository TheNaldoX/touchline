using System;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Finances > Partenaires : maillots 2026-27 (couleurs et texte simple du sponsor, aucun logo), contrats en cours,
    // offres reçues et négociation (montant, durée, bonus, exclusivité) avec risque de retrait affiché.
    public sealed partial class TouchlineApp
    {
        string sponsorSlotTab="Tous";

        void SponsorshipWorkspace(VisualElement s)
        {
            var w=Career.world;var kits=Career.CurrentKits(Database);
            Heading(s,"Partenariats");
            Text(s,"Marques réelles citées en texte simple ; montants, offres et durées sont simulés. Un contrat actif par emplacement.","muted");
            // Filtres en tête : une offre filtrée apparaît sans défiler, même plié.
            TabStrip(s,new[]{"Tous"}.Concat(SponsorSlots.All).Select(t=>(t,t=="Tous"?"Tous":SponsorSlots.Label(t),"sponsor-slot-"+t)).ToArray(),sponsorSlotTab,t=>{sponsorSlotTab=t;Build();}).name="sponsor-slot-tabs";
            // Vue d'ensemble dépliée : emplacements à gauche, revenus, stade et tenues à droite (en haut en plié).
            VisualElement slots=s;
            if(sponsorSlotTab=="Tous"){
                var (main,aside)=SplitColumns(s,"sponsor-columns");if(compact)aside.SendToBack();slots=main;
                var summary=SectionCard(aside,"Revenus commerciaux",name:"sponsor-summary");var metrics=Row(summary,"tl-tile-grid");metrics.name="sponsor-metrics";
                long annual=SponsorSlots.All.Select(Career.ActiveSponsor).Where(d=>d!=null).Sum(d=>d.annual);
                Tile(metrics,"Par an",Money(annual),SponsorSlots.All.Count(x=>Career.ActiveSponsor(x)!=null)+" emplacements sur "+SponsorSlots.All.Length);
                int offers=w.sponsors.Count(d=>OpenOffer(d)&&!Career.SponsorSlotLocked(d.slot));Tile(metrics,"Offres",offers.ToString(),"à étudier",warning:offers>0);
                KeyValue(summary,"Stade",Career.StadiumDisplayName(Database)+(Career.ActiveSponsor(SponsorSlots.Naming)!=null?" (naming)":""),name:"sponsor-stadium");
                KitPreview(aside,kits);
            }
            foreach(var slot in SponsorSlots.All.Where(x=>sponsorSlotTab=="Tous"||sponsorSlotTab==x))SponsorSlotCard(slots,slot);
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
            Text(card,string.IsNullOrEmpty(kits.source)?"":"Source : "+PublicSource(kits.source),"footnote");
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

        void SponsorSlotCard(VisualElement parent,string slot)
        {
            var w=Career.world;var card=Card(parent);card.name="sponsor-slot-"+slot;
            Text(card,SponsorSlots.Label(slot),"section-title");
            var active=Career.ActiveSponsor(slot);
            if(active!=null){
                Text(card,Core.Career.SponsorBrandName(active)+(string.IsNullOrEmpty(active.sector)?"":" · "+active.sector+(string.IsNullOrEmpty(active.country)?"":", "+active.country)),"body-text");
                Text(card,Money(active.annual)+" / an · jusqu’au "+Core.Career.Epoch.AddDays(active.until).ToString("dd MMM yyyy",French)+(active.exclusive?" · exclusivité sectorielle":""),"muted");
                string bonus=BonusLine(active);if(bonus!="")Text(card,bonus,"muted");
                if(active.until-Career.life.day<=SponsorMarket.RenewalWindowDays)Text(card,"Fenêtre de renouvellement ouverte : le partenaire et des concurrents peuvent faire une offre.","notice");
                long cost=Career.SponsorTerminationCost(active);
                if(cost>0){var stop=Button(card,"Résilier ("+Money(cost)+")",()=>Confirm("Résilier "+Core.Career.SponsorBrandName(active)+" ?","Indemnité de "+Money(cost)+". L’emplacement redevient libre.",()=>RunDecision(()=>Career.TerminateSponsor(w.sponsors.IndexOf(active)))));stop.name="sponsor-terminate-"+slot;}
            }else Text(card,"Emplacement libre.","muted");
            var next=w.sponsors.FirstOrDefault(d=>d.slot==slot&&d.status=="signed"&&d.startDay>Career.life.day);
            if(next!=null)Text(card,"Signé : "+Core.Career.SponsorBrandName(next)+" à partir du "+Core.Career.Epoch.AddDays(next.startDay).ToString("dd MMM yyyy",French)+" ("+Money(next.annual)+" / an).","muted");
            bool locked=Career.SponsorSlotLocked(slot);
            foreach(var d in w.sponsors.Where(d=>d.slot==slot&&OpenOffer(d)).ToArray()){
                if(locked){Text(card,"Offre de "+Core.Career.SponsorBrandName(d)+" en attente : emplacement sous contrat.","footnote");continue;}
                SponsorOfferCard(card,d);
            }
        }
        static string BonusLine(CommercialDeal d)
        {
            var p=new System.Collections.Generic.List<string>();if(d.bonusTitle>0)p.Add("titre "+Money(d.bonusTitle));if(d.bonusEurope>0)p.Add("Europe "+Money(d.bonusEurope));if(d.bonusSurvival>0)p.Add("maintien "+Money(d.bonusSurvival));
            if(d.relegationRelease)p.Add("sortie en cas de relégation");return p.Count==0?"":"Bonus et clauses : "+string.Join(" · ",p);
        }

        void SponsorOfferCard(VisualElement parent,CommercialDeal d)
        {
            var w=Career.world;int index=w.sponsors.IndexOf(d);
            var box=new VisualElement{name="sponsor-offer-"+index};box.AddToClassList("card");box.AddToClassList("sponsor-offer");parent.Add(box);
            string state=d.status=="accepted"?"Accord de principe":d.status=="counter"?"Contre-proposition":d.incumbent?"Renouvellement":"Nouvelle offre";
            Text(box,Core.Career.SponsorBrandName(d)+" · "+state,"section-title");
            if(!string.IsNullOrEmpty(d.sector))Text(box,d.sector+(string.IsNullOrEmpty(d.country)?"":", "+d.country),"muted");
            Text(box,"Proposition : "+Money(d.asking>0?d.asking:d.annual)+" / an sur "+d.years+" ans"+(d.offerUntil>0?" · valable jusqu’au "+Core.Career.Epoch.AddDays(d.offerUntil).ToString("dd MMM",French):""),"body-text");
            string bonus=BonusLine(d);if(bonus!="")Text(box,bonus,"muted");
            var amount=new LongField("Montant annuel (€)"){value=d.asking>0?d.asking:d.annual};box.Add(amount);
            int maxYears=d.slot==SponsorSlots.Naming?10:5;var years=new SliderInt("Durée (ans)",1,maxYears){value=Math.Max(1,Math.Min(maxYears,d.years)),showInputField=true};box.Add(years);
            var title=new LongField("Bonus titre (€)"){value=d.bonusTitle};var europe=new LongField("Bonus qualification européenne (€)"){value=d.bonusEurope};var survival=new LongField("Bonus maintien (€)"){value=d.bonusSurvival};
            box.Add(title);box.Add(europe);box.Add(survival);
            var exclusive=new Toggle("Exclusivité dans le secteur ("+(string.IsNullOrEmpty(d.sector)?"secteur":d.sector)+")"){value=d.exclusive};box.Add(exclusive);
            var risk=new Label();risk.AddToClassList("notice");risk.name="sponsor-risk-"+index;box.Add(risk);
            int level=SponsorMarket.ClubLevel(Career.life.revenue,Career.life.reputation);
            void Refresh(){float r=SponsorMarket.PreviewRisk(d,amount.value,years.value,title.value,europe.value,survival.value,exclusive.value,level);
                risk.text=d.ceiling<=0?"":r<=0?"La marque devrait accepter ces conditions.":"Au-delà de son budget : contre-proposition probable, risque de retrait "+(r*100).ToString("0")+" %.";}
            amount.RegisterValueChangedCallback(_=>Refresh());years.RegisterValueChangedCallback(_=>Refresh());title.RegisterValueChangedCallback(_=>Refresh());
            europe.RegisterValueChangedCallback(_=>Refresh());survival.RegisterValueChangedCallback(_=>Refresh());exclusive.RegisterValueChangedCallback(_=>Refresh());Refresh();
            var actions=Row(box,"inbox-thread-actions");actions.style.flexWrap=Wrap.Wrap;
            var negotiate=Button(actions,"Proposer",()=>RunDecision(()=>Career.NegotiateSponsor(index,amount.value,years.value,title.value,europe.value,survival.value,exclusive.value)));negotiate.name="sponsor-negotiate-"+index;
            negotiate.SetEnabled(Career.life.day>=d.counterDay);if(Career.life.day<d.counterDay)Text(box,"Réponse reçue : nouvelle proposition possible dans "+(d.counterDay-Career.life.day)+" j.","footnote");
            if(d.status=="accepted"||d.status=="counter"){var sign=Button(actions,"Signer à "+Money(d.asking)+" / an",()=>RunDecision(()=>Career.SignSponsor(index)));sign.AddToClassList("primary");sign.name="sponsor-sign-"+index;}
            var decline=Button(actions,"Refuser",()=>RunDecision(()=>Career.DeclineSponsor(index)));decline.name="sponsor-decline-"+index;
        }
    }
}
