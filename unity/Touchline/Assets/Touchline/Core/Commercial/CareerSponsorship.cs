using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Partenariats négociables du club géré : contrats de départ réels (KitCatalog), offres entrantes dans la boîte
    // de réception, contre-propositions avec bonus et exclusivité, retrait possible, renouvellement, résiliation.
    public partial class Career
    {
        ClubData SponsorClub(Database db)=>db?.clubs?.FirstOrDefault(c=>c.id==club);
        int SponsorClubLevel=>SponsorMarket.ClubLevel(life.revenue,life.reputation);
        float SponsorAudience()
        {
            var fo=frontOffice;if(fo==null||fo.followers<=0)return 1;
            long baseline=FrontOfficeFans.InitialFollowers(life.revenue,life.reputation);return baseline<=0?1:fo.followers/(float)baseline;
        }
        public long SponsorFairValue(string slot)=>SponsorMarket.FairValue(slot,life.revenue,life.reputation,SponsorAudience(),frontOffice?.recentPoints??1.4f);
        public static string SponsorBrandName(CommercialDeal d)=>!string.IsNullOrEmpty(d?.brand)?d.brand:(d?.name??"").Split('·')[0].Trim();

        // Contrat en cours (déjà commencé, non échu) pour un emplacement.
        public CommercialDeal ActiveSponsor(string slot)=>world?.sponsors.FirstOrDefault(d=>d.slot==slot&&d.status=="signed"&&d.startDay<=life.day&&d.until>life.day);
        // Emplacement verrouillé : un contrat signé court au-delà de la fenêtre de renouvellement, ou un successeur est déjà signé.
        public bool SponsorSlotLocked(string slot)
        {
            if(world==null)return false;
            var signed=world.sponsors.Where(d=>d.slot==slot&&d.status=="signed"&&d.until>life.day).ToList();
            if(signed.Count==0)return false;if(signed.Count>1)return true;
            var only=signed[0];return only.startDay>life.day||only.until-life.day>SponsorMarket.RenewalWindowDays;
        }
        bool SectorLocked(string sector,CommercialDeal except)=>world.sponsors.Any(d=>d!=except&&d.exclusive&&d.status=="signed"&&d.until>life.day&&d.sector==sector&&!string.IsNullOrEmpty(sector));

        void GenerateSponsors(Database db){lastSponsorDb=db;InitialSponsors();}
        void InitialSponsors()
        {
            var facts=KitCatalog.Shared?.Facts(club);
            if(facts==null){LegacyOffers();return;}
            // Contrats de départ : partenaires réels 2026-27, valeur de marché simulée, échéance fictive de 1 à 3 saisons.
            void Start(string slot,string brand)
            {
                if(string.IsNullOrWhiteSpace(brand))return;
                var b=SponsorBrands.Find(brand)??new SponsorBrand{name=brand,sector=slot==SponsorSlots.Kit?SponsorBrands.KitMaker:"",country="",scope='R',level=SponsorClubLevel,clubs=new[]{club}};
                var d=SponsorMarket.Offer(b,slot,SponsorFairValue(slot),SponsorClubLevel,life.day,true,SponsorRoll);
                int seasons=1+(int)(SponsorRoll()*3);d.annual=d.asking=SponsorFairValue(slot);d.status="signed";d.startDay=life.day;
                d.until=Math.Max(life.day+60,world.seasonEnd+365*(seasons-1));d.years=Math.Max(1,(d.until-life.day+364)/365);d.offerUntil=0;
                world.sponsors.Add(d);
            }
            Start(SponsorSlots.Shirt,facts.shirtSponsor);Start(SponsorSlots.Kit,facts.manufacturer);Start(SponsorSlots.Sleeve,facts.sleeveSponsor);Start(SponsorSlots.Naming,facts.namingSponsor);
            foreach(var slot in SponsorSlots.All)if(ActiveSponsor(slot)==null)NewSponsorOffer(slot,false,null);
        }
        // Club sans données sourcées : trois offres par emplacement historique (maillot, équipementier, naming), puis les autres.
        void LegacyOffers()
        {
            foreach(var slot in new[]{SponsorSlots.Shirt,SponsorSlots.Kit,SponsorSlots.Naming})for(int i=0;i<3;i++)NewSponsorOffer(slot,false,null,i);
            foreach(var slot in new[]{SponsorSlots.Sleeve,SponsorSlots.Boards})NewSponsorOffer(slot,false,null);
        }

        List<SponsorBrand> SponsorCandidates(string slot,Database db=null)
        {
            var c=SponsorClub(db??lastSponsorDb)??new ClubData{id=club,country="",league=""};int level=SponsorClubLevel;
            var taken=new HashSet<string>(world.sponsors.Where(d=>d.status=="signed"&&d.until>life.day||IsOpenSponsorOffer(d)).Select(SponsorBrandName));
            var list=SponsorBrands.All.Where(b=>SponsorBrands.Eligible(b,slot,c,level)&&!taken.Contains(b.name)&&!SectorLocked(b.sector,null)).ToList();
            if(list.Count==0)list=SponsorBrands.All.Where(b=>(slot==SponsorSlots.Kit)==b.IsKitMaker&&b.scope=='M'&&!taken.Contains(b.name)).ToList();
            return list;
        }
        bool IsOpenSponsorOffer(CommercialDeal d)=>(d.status=="offer"||d.status=="accepted"||d.status=="counter")&&(d.offerUntil==0||d.offerUntil>=life.day);
        [NonSerialized] Database lastSponsorDb;
        // Générateur à graine propre aux partenariats : n'altère pas la suite aléatoire de la carrière (matchs, mercato).
        float SponsorRoll(){if(world.sponsorSeed==0)world.sponsorSeed=unchecked((uint)life.seed*2654435761u)|1u;return FrontOfficeRng.Next(ref world.sponsorSeed);}

        CommercialDeal NewSponsorOffer(string slot,bool mail,SponsorBrand forced,int rank=0)
        {
            var pool=forced!=null?new List<SponsorBrand>{forced}:SponsorCandidates(slot);if(pool.Count==0)return null;
            var b=pool[(int)(SponsorRoll()*pool.Count)%pool.Count];
            var d=SponsorMarket.Offer(b,slot,SponsorFairValue(slot),SponsorClubLevel,life.day,forced!=null,SponsorRoll);
            if(rank>0){d.annual=(long)(d.annual*(1+rank*.06f));d.asking=d.annual;d.years=d.preferredYears=Math.Min(5,d.years+rank);}
            if(mail)d.offerUntil=life.day+SponsorMarket.OfferValidityDays;else d.offerUntil=0; // offres de départ : sans échéance
            world.sponsors.Add(d);
            if(mail)Mail("Direction commerciale",(forced!=null?"Renouvellement proposé : ":"Offre de partenariat : ")+b.name,
                b.name+" ("+b.sector+", "+b.country+") propose "+d.annual.ToString("N0")+" € par an sur "+d.years+" ans pour l'emplacement « "+SponsorSlots.Label(slot)+" »"
                +(d.exclusive?", avec exclusivité dans son secteur":"")+". Offre valable "+SponsorMarket.OfferValidityDays+" jours : négociez dans Finances > Partenaires.",null,"finance");
            return d;
        }

        // Tick mensuel : renouvellements, nouvelles offres, offres périmées.
        public void SponsorMonth(Database db)
        {
            lastSponsorDb=db;
            foreach(var d in world.sponsors.Where(d=>IsOpenSponsorOffer(d)==false&&(d.status=="offer"||d.status=="accepted"||d.status=="counter")))d.status="withdrawn";
            world.sponsors.RemoveAll(d=>(d.status=="withdrawn"||d.status=="declined")&&d.offerUntil>0&&d.offerUntil<life.day-120);
            foreach(var slot in SponsorSlots.All){
                if(SponsorSlotLocked(slot))continue;
                var active=ActiveSponsor(slot);var open=world.sponsors.Where(d=>d.slot==slot&&IsOpenSponsorOffer(d)).ToList();
                if(active!=null&&!open.Any(o=>SponsorBrandName(o)==SponsorBrandName(active))){
                    var b=SponsorBrands.Find(SponsorBrandName(active))??new SponsorBrand{name=SponsorBrandName(active),sector=active.sector,country=active.country,scope='R',level=SponsorClubLevel,clubs=new[]{club}};
                    NewSponsorOffer(slot,true,b);continue;
                }
                if(open.Count<SponsorMarket.MaxOpenOffersPerSlot&&(active==null&&open.Count==0||SponsorRoll()<SponsorMarket.OfferChancePerMonth))NewSponsorOffer(slot,true,null);
            }
        }

        // Contre-proposition du club : montant, durée, bonus (titre, Europe, maintien) et exclusivité.
        public void NegotiateSponsor(int index,long annual,int years,long bonusTitle,long bonusEurope,long bonusSurvival,bool exclusive)
        {
            OffPitch();var d=world.sponsors[index];int maxYears=d.slot==SponsorSlots.Naming?10:5;
            if(d.status=="signed"||d.status=="expired"||d.status=="withdrawn"||d.status=="declined"||life.day<d.counterDay||annual<=0||years<1||years>maxYears||bonusTitle<0||bonusEurope<0||bonusSurvival<0)throw new InvalidOperationException("Cette négociation est indisponible.");
            if(SponsorSlotLocked(d.slot))throw new InvalidOperationException("Cet emplacement est sous contrat.");
            if(exclusive&&SectorLocked(d.sector,d))throw new InvalidOperationException("Un partenaire a déjà l'exclusivité de ce secteur.");
            d.years=years;d.counterDay=life.day+3;
            if(d.ceiling<=0){ // ancienne offre : règle d'origine
                long limit=(long)(d.annual*(1+(world.supporterTrust-50)*.0015f)+(years-2)*d.annual*.02f);
                d.asking=annual;if(annual<=limit)d.status="accepted";else{d.status="counter";d.asking=limit;}
            }else{
                var reply=SponsorMarket.Evaluate(d,annual,years,bonusTitle,bonusEurope,bonusSurvival,exclusive,SponsorClubLevel,SponsorRoll());d.rounds++;
                if(reply.verdict==SponsorVerdict.Withdraw){d.status="withdrawn";Mail("Direction commerciale","Offre retirée",SponsorBrandName(d)+" met fin aux discussions : la demande dépassait trop son budget.",null,"finance");return;}
                d.bonusTitle=bonusTitle;d.bonusEurope=bonusEurope;d.bonusSurvival=bonusSurvival;d.exclusive=exclusive;d.asking=reply.asking;
                d.status=reply.verdict==SponsorVerdict.Accept?"accepted":"counter";d.offerUntil=Math.Max(d.offerUntil,life.day+7);
            }
            Mail("Direction commerciale",d.status=="accepted"?"Proposition acceptée":"Contre-proposition",d.name+" propose "+d.asking.ToString("N0")+" € par an sur "+years+" ans"+BonusText(d)+". Signature disponible dans Finances.",null,"finance",CommercialMessageReference(d));
        }
        static string BonusText(CommercialDeal d)
        {
            var parts=new List<string>();if(d.bonusTitle>0)parts.Add("titre "+d.bonusTitle.ToString("N0")+" €");if(d.bonusEurope>0)parts.Add("Europe "+d.bonusEurope.ToString("N0")+" €");if(d.bonusSurvival>0)parts.Add("maintien "+d.bonusSurvival.ToString("N0")+" €");
            return (parts.Count>0?" (bonus : "+string.Join(", ",parts)+")":"")+(d.exclusive?", exclusivité sectorielle":"");
        }
        public void SignSponsor(int index)
        {
            OffPitch();var d=world.sponsors[index];
            // « offer » : accepter telle quelle la proposition reçue (montant, durée et clauses de la marque).
            if((d.status!="offer"&&d.status!="accepted"&&d.status!="counter")||d.asking<=0||SponsorSlotLocked(d.slot)||(d.offerUntil>0&&d.offerUntil<life.day))throw new InvalidOperationException("Signature indisponible.");
            if(d.exclusive&&SectorLocked(d.sector,d))throw new InvalidOperationException("Un partenaire a déjà l'exclusivité de ce secteur.");
            var current=world.sponsors.FirstOrDefault(x=>x!=d&&x.slot==d.slot&&x.status=="signed"&&x.until>life.day);
            d.status="signed";d.annual=d.asking;d.startDay=current?.until??life.day;d.until=d.startDay+365*d.years;d.terminationFee=d.ceiling>0?(long)(d.annual*SponsorMarket.TerminationShare):0;
            foreach(var o in world.sponsors.Where(o=>o!=d&&o.slot==d.slot&&o.ceiling>0&&IsOpenSponsorOffer(o)))o.status="withdrawn"; // anciennes offres : inchangées, simplement bloquées
            if(d.slot==SponsorSlots.Naming&&frontOffice!=null){frontOffice.stadiumName=NamedStadium(SponsorBrandName(d));frontOffice.namingUntilDay=d.until;}
            Mail("Direction commerciale","Partenariat signé",d.name+(current!=null?" prendra le relais le "+Epoch.AddDays(d.startDay).ToString("dd/MM/yyyy")+".":"")+" : les recettes seront versées chaque semaine. Engagement ferme jusqu’au terme convenu.",null,"finance");
        }
        public void DeclineSponsor(int index){OffPitch();var d=world.sponsors[index];if(!IsOpenSponsorOffer(d))throw new InvalidOperationException("Offre déjà close.");d.status="declined";if(d.offerUntil==0)d.offerUntil=life.day;}
        // Résiliation anticipée : indemnité de 50 % de l'annuité par année restante (arrondie au-dessus).
        public long SponsorTerminationCost(CommercialDeal d)=>d==null||d.status!="signed"?0:d.terminationFee*Math.Max(1,(d.until-life.day+364)/365);
        public void TerminateSponsor(int index)
        {
            OffPitch();var d=world.sponsors[index];if(d.status!="signed"||d.until<=life.day)throw new InvalidOperationException("Aucun contrat actif à résilier.");
            long cost=SponsorTerminationCost(d);Charge(cost,"Résiliation • "+d.name);d.until=Math.Max(d.startDay,life.day);d.status="expired";
            Mail("Direction commerciale","Contrat résilié",d.name+" : indemnité de "+cost.ToString("N0")+" € versée. L'emplacement est libre.",null,"finance");
        }

        // Fin de saison : bonus de performance (titre, qualification européenne, maintien), clause de relégation.
        public const int EuropeRankMax=6; // rang maximal donnant une place européenne dans un championnat de premier niveau
        public void SponsorSeasonEnd(Database db)
        {
            if(world==null)return;var division=world.divisions.FirstOrDefault(d=>d.clubs.Contains(club));if(division==null)return;
            var table=Table(division.id);int rank=table.FindIndex(t=>t.club==club)+1;if(rank<=0)return;int size=table.Count;
            bool topTier=(db?.leagues?.FirstOrDefault(l=>l.id==division.id)?.tier??1)==1;
            foreach(var d in world.sponsors.Where(d=>d.status=="signed"&&d.startDay<=life.day&&d.until>life.day).ToArray()){
                long bonus=(rank==1?d.bonusTitle:0)+(topTier&&rank<=EuropeRankMax?d.bonusEurope:0)+(rank<=size-3?d.bonusSurvival:0);
                if(bonus>0)Account(bonus,"Bonus de performance • "+d.name);
                if(rank>size-3&&d.relegationRelease){d.until=life.day+1;Mail("Direction commerciale","Clause de relégation",d.name+" active sa clause de sortie : le contrat s'arrête en fin de saison.",null,"finance");}
            }
        }

        // ---- Affichage : maillots, stade, panneaux ----
        public ClubKits CurrentKits(Database db,string clubId=null)
        {
            clubId??=club;var catalog=KitCatalog.Shared;
            var kits=catalog?.Get(clubId)??KitCatalog.Estimated(clubId,db?.clubs?.FirstOrDefault(c=>c.id==clubId)?.color);
            if(clubId!=club||world==null)return kits;
            return KitCatalog.WithSponsors(kits,SponsorBrandName(ActiveSponsor(SponsorSlots.Shirt)),SponsorBrandName(ActiveSponsor(SponsorSlots.Sleeve)));
        }
        static string NamedStadium(string brand)=>string.IsNullOrEmpty(brand)?null:brand+" Stadium";
        public string StadiumDisplayName(Database db)
        {
            var c=db?.clubs?.FirstOrDefault(x=>x.id==club);string stadium=c?.stadium??"Stade du club";
            var naming=ActiveSponsor(SponsorSlots.Naming);string original=KitCatalog.Shared?.Facts(club)?.namingSponsor;
            if(naming!=null){var brand=SponsorBrandName(naming);if(!string.IsNullOrEmpty(original)&&brand==original)return stadium;return frontOffice?.stadiumName??NamedStadium(brand);}
            if(!string.IsNullOrEmpty(original)){var plain=stadium.Replace(original,"").Trim(' ','-','·');return plain.Length>2?plain:"Stade du club";}
            return stadium;
        }
        // Textes des panneaux d'un match (club recevant) : partenaires actifs du club géré, sinon partenaires réels connus.
        public string[] MatchBannerTexts(Database db,Fixture f)
        {
            string home=f?.home??club;var list=new List<string>();
            if(home==club&&world!=null){
                foreach(var slot in new[]{SponsorSlots.Boards,SponsorSlots.Shirt,SponsorSlots.Kit,SponsorSlots.Naming,SponsorSlots.Sleeve,SponsorSlots.Shorts}){var d=ActiveSponsor(slot);if(d!=null)list.Add(SponsorBrandName(d));}
            }else{
                var facts=KitCatalog.Shared?.Facts(home);if(facts!=null)list.AddRange(new[]{facts.shirtSponsor,facts.manufacturer,facts.namingSponsor,facts.sleeveSponsor});
            }
            var c=db?.clubs?.FirstOrDefault(x=>x.id==home);list.Add(c?.name??"Touchline");
            return list.Where(t=>!string.IsNullOrWhiteSpace(t)).Distinct().ToArray();
        }
        // Marque réelle choisie pour le naming du Front Office (remplace les noms inventés).
        string PickNamingBrand()
        {
            var pool=SponsorCandidates(SponsorSlots.Naming);
            if(pool.Count==0)return "Arena";var b=pool[(int)(FrontOfficeRng.Next(ref frontOffice.seed)*pool.Count)%pool.Count];return b.name;
        }
    }
}
