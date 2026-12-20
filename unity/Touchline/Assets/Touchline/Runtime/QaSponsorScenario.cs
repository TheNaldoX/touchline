using System;
using System.Collections;
using System.Linq;
using Touchline.Core;

namespace Touchline
{
    // Parcours QA « partenariats » (-qa-scenario=sponsors, branche qa/sponsor…) : maillots, emplacements, offre négociée.
    public sealed partial class TouchlineApp
    {
        IEnumerator QaSponsorRoutine(QaMetrics metrics,string pass)
        {
            var c=Career;string failure=null;
            QaProbe.Mark("SPONSORS","club="+c.club+" shirt="+Core.Career.SponsorBrandName(c.ActiveSponsor(SponsorSlots.Shirt))+" stadium="+c.StadiumDisplayName(Database)+" offers="+c.world.sponsors.Count(d=>d.status=="offer"));
            yield return QaScreen("sponsors-tous",()=>{financeTab="Partenaires";sponsorSlotTab="Tous";Navigate("Finances");});
            yield return QaScreen("sponsors-maillot",()=>{financeTab="Partenaires";sponsorSlotTab=SponsorSlots.Shirt;Navigate("Finances");});
            var offer=c.world.sponsors.FirstOrDefault(d=>d.status=="offer"&&!c.SponsorSlotLocked(d.slot));
            if(offer!=null){
                yield return QaScreen("sponsors-offre",()=>{financeTab="Partenaires";sponsorSlotTab=offer.slot;Navigate("Finances");});
                try{c.NegotiateSponsor(c.world.sponsors.IndexOf(offer),(long)(offer.annual*1.15f),offer.years,offer.bonusTitle,offer.bonusEurope,offer.bonusSurvival,true);}catch(Exception e){failure=FriendlyError(e);QaProbe.Mark("ERROR","négociation : "+e.Message);}
                QaProbe.Mark("SPONSORS","after="+offer.status+" asking="+offer.asking);
                yield return QaScreen("sponsors-reponse",()=>{financeTab="Partenaires";sponsorSlotTab=offer.slot;Navigate("Finances");});
            }else QaProbe.Mark("SPONSORS","no open offer");
            yield return QaScreen("sponsors-messages",()=>Navigate("Messages"));
            metrics.Report(pass);
            QaProbe.Mark("DONE",failure==null?"ok":"failed");
        }
    }
}
