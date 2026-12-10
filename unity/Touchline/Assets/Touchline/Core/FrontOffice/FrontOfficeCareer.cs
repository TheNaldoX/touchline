using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Liaison Front Office <-> carrière : état persisté, tick mensuel, hooks de match et de saison, actions du manager.
    public partial class Career
    {
        public FrontOfficeState frontOffice;
        static readonly string[] FoChairmen={"Marc Delaunay","Hélène Vasseur","Jean-Paul Roussel","Sophie Marchetti","Antoine Girard"};
        static readonly string[] FoNamingBrands={"Arena Novalys","Horizon Park","Alto Stadium","Stade Meridian"};
        public const int FoMonthDays=FrontOfficeStadium.DaysPerMonth;
        public const float FoConfidenceMoodStep=.01f,FoSupporterTrustBlend=.03f,FoTitleConfidence=10,FoTitleGoodwill=10,FoTitleFollowers=.08f;
        public const int FoBudgetCooldownDays=60;
        public const float FoBudgetRefusalCost=1,FoBudgetAskCost=3;

        public FrontOfficeState EnsureFrontOffice(Database db)
        {
            if(world==null||life==null)return null;
            if(frontOffice==null)frontOffice=new FrontOfficeState();
            var s=frontOffice;
            // Changement de club : l'état propre au club repart de zéro ; la fortune personnelle suit le manager.
            if(!string.IsNullOrEmpty(s.foClub)&&s.foClub!=club){frontOffice=s=new FrontOfficeState{personalFortune=s.personalFortune,fortuneInitialised=true};}
            if(s.groups==null||s.groups.Count==0)s.groups=FrontOfficeFans.DefaultGroups();
            s.boardRequests??=new List<BoardRequestRecord>();s.sponsorObjectives??=new List<SponsorObjective>();s.legends??=new List<LegendRecord>();
            s.works??=new StadiumWorks();s.shop??=new ShopCollection();s.tour??=new PreseasonTour();s.foundation??=new FoundationState();
            s.satellites??=new List<SatelliteClub>();s.election??=new ElectionState();
            if(string.IsNullOrEmpty(s.chairman)){
                var data=db?.clubs?.FirstOrDefault(c=>c.id==club);
                s.ownsGround=data==null||!string.IsNullOrWhiteSpace(data.stadium);
                s.seed=unchecked(life.seed*2654435761u+1013904223u);
                s.chairman=FoChairmen[(int)(FrontOfficeRng.Next(ref s.seed)*FoChairmen.Length)%FoChairmen.Length];
                s.followers=FrontOfficeFans.InitialFollowers(life.revenue,life.reputation);
                s.lastMonth=life.day/FoMonthDays;s.statYear=world.year;s.titlesSeen=ClubTitles();
            }
            if(!s.fortuneInitialised){s.personalFortune=FrontOfficeBoard.InitialFortune(life.revenue);s.fortuneInitialised=true;}
            if(string.IsNullOrEmpty(s.foClub)){s.foClub=club;s.personalFortune+=FrontOfficeBoard.Bonus(life.revenue,FrontOfficeBoard.SigningBonusMonths);}
            return s;
        }
        int ClubTitles()=>world?.honours?.Count(h=>h.club==club)??0;
        int RecentTitles()=>world?.honours?.Count(h=>h.club==club&&h.year>=world.year-FrontOfficeFans.RecentTitleYears)??0;
        float FoReferencePrice=>Mathx.Clamp((float)Math.Sqrt(life.revenue)/400,8,90);

        // Bonus ajouté à l'occupation existante (TicketOccupancy) : réputation, humeur, forme, titres.
        float FrontOfficeAttendanceBonus()
        {
            var s=frontOffice;if(s==null||world==null)return 0;
            return FrontOfficeFans.AttendanceBonus(s.fanMood,life.reputation,s.recentPoints,s.statMatches,RecentTitles());
        }

        public BoardContext BoardContextNow()
        {
            var s=frontOffice;long unpaid=0;
            foreach(var p in life.projects.Where(p=>p.status=="approved"))unpaid+=Math.Max(0,p.cost-p.contribution);
            if(s!=null&&s.works.kind!="none")unpaid+=s.works.suspendedMonths*s.works.installment;
            return new BoardContext{cash=life.cash,debt=world?.debt??0,annualRevenue=life.revenue,unpaidInvestments=unpaid,confidence=life.boardTrust,stakePercent=s?.stakePercent??0};
        }
        static BoardProjectKind FoKind(string facility)=>facility=="stadium"?BoardProjectKind.Stadium:facility=="academy"?BoardProjectKind.Youth:BoardProjectKind.Facilities;

        // Décision du conseil sur une demande d'installations : remplace l'ancienne règle fixe, en expliquant les blocages.
        BoardVerdict FoReviewFacility(FacilityProject project)
        {
            var v=FrontOfficeBoard.Review(FoKind(project.kind),project.cost,BoardContextNow());
            if(frontOffice!=null)frontOffice.boardRequests.Add(new BoardRequestRecord{day=life.day,kind=project.kind,amount=project.cost,status=v.approved?"approved":"refused",reason=v.approved?"":v.Summary});
            return v;
        }

        // ---- demande de budget (montant fixe) ----
        public BoardVerdict RequestBudget(Database db,int multiple)
        {
            OffPitch();var s=EnsureFrontOffice(db);
            if(!FrontOfficeBoard.BudgetMultiples.Contains(multiple))throw new InvalidOperationException("Montant de budget inconnu.");
            var last=s.boardRequests.LastOrDefault(r=>r.kind=="budget");
            if(last!=null&&life.day-last.day<FoBudgetCooldownDays)throw new InvalidOperationException("Une nouvelle demande de budget est possible "+(FoBudgetCooldownDays-(life.day-last.day))+" jour(s) plus tard.");
            long amount=FrontOfficeBoard.BudgetRequestAmount(life.revenue,multiple);var v=FrontOfficeBoard.Review(BoardProjectKind.Budget,amount,BoardContextNow());
            s.boardRequests.Add(new BoardRequestRecord{day=life.day,kind="budget",amount=amount,status=v.approved?"approved":"refused",reason=v.approved?"":v.Summary});
            if(v.approved){Account(amount,"Budget accordé par le conseil");world.debt+=amount/2;life.boardTrust=Mathx.Clamp(life.boardTrust-FoBudgetAskCost,0,100);Mail("Présidence","Budget accordé",s.chairman+" : le conseil vous accorde "+amount.ToString("N0")+" €, dont la moitié est inscrite en dette envers le propriétaire.",null,"direction");}
            else{life.boardTrust=Mathx.Clamp(life.boardTrust-FoBudgetRefusalCost,0,100);Mail("Présidence","Budget refusé : "+(v.titles.Count>0?v.titles[0]:"dossier"),v.Summary,null,"direction");}
            return v;
        }

        // ---- participation au capital ----
        public void BuyStake(Database db,float percentPoints)
        {
            OffPitch();var s=EnsureFrontOffice(db);
            string blocker=FrontOfficeBoard.StakeBlocker(s,life.revenue,world.debt,percentPoints);if(blocker!=null)throw new InvalidOperationException(blocker);
            long price=FrontOfficeBoard.StakePrice(life.revenue,world.debt,percentPoints,s.sellWill);
            s.personalFortune-=price;s.stakePercent+=percentPoints;s.stakeOfferOpen=s.sellWill>=FrontOfficeBoard.SellThreshold;
            Mail("Présidence","Participation au capital","Vous détenez désormais "+s.stakePercent.ToString("0.#")+" % du club ("+price.ToString("N0")+" € versés sur votre fortune personnelle)."+(s.stakePercent>=FrontOfficeBoard.MajorityStake?" Vous êtes actionnaire majoritaire.":s.stakePercent>=FrontOfficeBoard.SecureJobStake?" Votre poste est mieux protégé.":""),null,"direction");
            if(s.stakePercent>=FrontOfficeBoard.MajorityStake){world.owner=manager;s.sellWill=0;}
        }

        // ---- stade ----
        public List<StadiumOption> StadiumExpansions(Database db){var s=EnsureFrontOffice(db);return FrontOfficeStadium.Expansions(s,world.capacity,life.revenue,world.year,life.reputation,BoardContextNow());}
        public StadiumOption NewStadiumOption(Database db){var s=EnsureFrontOffice(db);return FrontOfficeStadium.NewStadium(s,world.capacity,life.revenue,world.year,BoardContextNow(),life.reputation);}
        public List<StadiumOption> StadiumRentals(Database db){var s=EnsureFrontOffice(db);return FrontOfficeStadium.Rentals(s,life.revenue);}
        public List<StadiumOption> NamingOptions(Database db)
        {
            var s=EnsureFrontOffice(db);var trad=FrontOfficeFans.Group(s,"historiques")?.mood??70;
            bool active=world.sponsors.Any(d=>d.slot=="naming"&&d.status=="signed"&&d.until>life.day);
            return FrontOfficeStadium.Naming(s,life.revenue,life.cash,world.debt,trad,life.day,active,life.reputation);
        }
        public void StartStadiumWorks(Database db,string optionId)
        {
            OffPitch();var s=EnsureFrontOffice(db);
            var option=optionId=="new"?NewStadiumOption(db):StadiumExpansions(db).FirstOrDefault(o=>o.id==optionId);
            if(option==null)throw new InvalidOperationException("Option de travaux inconnue.");
            if(option.verdict==Verdict.Blocked)throw new InvalidOperationException(option.reason);
            long installment=option.id=="new"?option.installment:option.clubShare/Math.Max(1,option.months);
            s.works=new StadiumWorks{kind=option.id=="new"?"new":"expansion",totalMonths=option.months,seatsAfter=world.capacity+(option.id=="new"?0:option.seats),startDay=life.day,totalCost=option.cost,installment=installment,councilShare=option.council};
            if(option.id=="new")s.works.seatsAfter=option.seats;
            s.councilSpent+=option.council;
            Mail("Direction des opérations",option.id=="new"?"Chantier du nouveau stade":"Travaux d'agrandissement",option.label+" : "+option.months+" mois de travaux, "+installment.ToString("N0")+" € par mois à la charge du club"+(option.council>0?" ; la ville finance "+option.council.ToString("N0")+" €.":"."),null,"direction");
            if(option.id=="new")FrontOfficeFans.OnTradition(s.groups,-3);
        }
        public void RentStadium(Database db,int seats)
        {
            OffPitch();var s=EnsureFrontOffice(db);var option=StadiumRentals(db).FirstOrDefault(o=>o.id=="rent-"+seats);
            if(option==null)throw new InvalidOperationException("Offre de location inconnue.");if(option.verdict==Verdict.Blocked)throw new InvalidOperationException(option.reason);
            s.rentedCapacity=seats;s.rentAnnual=-option.annualIncome;s.rentUntilDay=life.day+365*FrontOfficeStadium.RentYears;world.capacity=seats;
            Mail("Direction des opérations","Bail signé","Le club loue un stade de "+seats.ToString("N0")+" places pour "+FrontOfficeStadium.RentYears+" ans ("+s.rentAnnual.ToString("N0")+" € par an).",null,"direction");
        }
        public void SignNaming(Database db,int years)
        {
            OffPitch();var s=EnsureFrontOffice(db);var option=NamingOptions(db).FirstOrDefault(o=>o.years==years);
            if(option==null)throw new InvalidOperationException("Durée de naming inconnue.");if(option.verdict==Verdict.Blocked)throw new InvalidOperationException(option.reason);
            string brand=FoNamingBrands[(int)(FrontOfficeRng.Next(ref s.seed)*FoNamingBrands.Length)%FoNamingBrands.Length];
            world.sponsors.RemoveAll(d=>d.slot=="naming"&&d.status!="signed"&&d.status!="expired");
            world.sponsors.Add(new CommercialDeal{name=brand+" · naming · "+years+" ans",slot="naming",status="signed",years=years,annual=option.annualIncome,asking=option.annualIncome,until=life.day+365*years});
            Account(option.upfront,"Prime de signature • naming du stade");s.stadiumName=brand;s.namingUntilDay=life.day+365*years;
            FrontOfficeFans.OnTradition(s.groups,-FrontOfficeStadium.TraditionAnger(years));foreach(var g in s.groups)if(g.id!="historiques")g.mood=Mathx.Clamp(g.mood-FrontOfficeStadium.OtherAnger(years)*.5f,0,100);
            Mail("Direction commerciale","Naming du stade","Le stade devient « "+brand+" » pour "+years+" ans : "+option.annualIncome.ToString("N0")+" € par an et "+option.upfront.ToString("N0")+" € à la signature. Les supporters historiques n'apprécient guère.",null,"direction");
        }

        // ---- fans, boutique, réseaux sociaux ----
        public void LaunchShirtCollection(Database db,string style,int units)
        {
            OffPitch();var s=EnsureFrontOffice(db);
            if(s.shop.active||s.shop.year==world.year&&s.shop.sold>0)throw new InvalidOperationException("Une collection est déjà lancée cette saison.");
            var c=FrontOfficeFans.Launch(world.year,style,units,life.reputation);long cost=c.unitCost*units;Charge(cost,"Collection de maillots • production");
            s.shop=c;var trad=FrontOfficeFans.Group(s,"historiques");if(trad!=null)trad.mood=Mathx.Clamp(trad.mood+FrontOfficeFans.StyleTradition(style),0,100);
            Mail("Boutique du club","Nouvelle collection","Collection "+FrontOfficeFans.StyleLabel(style)+" : "+units.ToString("N0")+" maillots à "+c.unitPrice+" €. Ventes mensuelles dans Direction.",null,"direction");
        }
        public void RunSocialCampaign(Database db)
        {
            OffPitch();var s=EnsureFrontOffice(db);int month=life.day/FoMonthDays;
            if(s.lastSocialMonth==month)throw new InvalidOperationException("Une seule campagne sur les réseaux par mois.");
            Charge((long)(life.revenue*FrontOfficeFans.SocialCampaignShare),"Campagne réseaux sociaux");s.lastSocialMonth=month;s.followers+=(long)(s.followers*FrontOfficeFans.SocialCampaignGain);
        }

        // ---- vie du club ----
        public void BookTour(Database db,string optionId)
        {
            OffPitch();var s=EnsureFrontOffice(db);
            var option=FrontOfficeClubLife.Tours(life.revenue,s.followers,Preseason,s.tour.year==PreparationYear&&s.tour.status!="none"&&s.tour.status!="cancelled",life.reputation).FirstOrDefault(o=>o.id==optionId);
            if(option==null)throw new InvalidOperationException("Tournée inconnue.");if(!option.available)throw new InvalidOperationException(option.reason);
            Charge(option.cost,"Tournée de pré-saison • frais de voyage");
            var tour=new PreseasonTour{year=PreparationYear,destination=option.label,status="booked",cost=option.cost,fee=option.feePerMatch};
            var opponents=db.clubs.Where(c=>c.id!=club&&c.playable&&!c.reserve&&db.Squad(c.id).Count>=11).OrderBy(c=>c.id,StringComparer.Ordinal).ToList();
            int day=life.day+5;
            for(int i=0;i<option.matches&&opponents.Count>0;i++){
                while(world.fixtures.Any(f=>(f.home==club||f.away==club)&&Math.Abs(f.day-day)<2))day++;
                var opp=opponents[(int)(FrontOfficeRng.Next(ref s.seed)*opponents.Count)%opponents.Count];
                var fx=AddFixture("friendly",club,opp.id,day);fx.neutral=true;fx.venue=option.label;tour.fixtureIds.Add(fx.id);day+=FrontOfficeClubLife.TourSpacingDays;
            }
            s.tour=tour;Mail("Direction des opérations","Tournée réservée",option.label+" : "+tour.fixtureIds.Count+" matchs à l'étranger au calendrier. Recette de "+option.feePerMatch.ToString("N0")+" € par match joué.",null,"direction");
        }
        public void SetFoundationContribution(Database db,float percent)
        {
            OffPitch();var s=EnsureFrontOffice(db);if(!FrontOfficeClubLife.ContributionChoices.Contains(percent))throw new InvalidOperationException("Taux de contribution inconnu.");
            s.foundation.contributionPercent=percent;
        }
        public void RunFoundationProject(Database db,string id)
        {
            OffPitch();var s=EnsureFrontOffice(db);var p=FrontOfficeClubLife.FoundationProjects(life.revenue).FirstOrDefault(x=>x.id==id);
            if(p==null)throw new InvalidOperationException("Projet inconnu.");if(s.foundation.fund<p.cost)throw new InvalidOperationException("Le fonds de la fondation ("+s.foundation.fund.ToString("N0")+" €) ne couvre pas ce projet ("+p.cost.ToString("N0")+" €).");
            s.foundation.fund-=p.cost;s.foundation.totalGiven+=p.cost;s.foundation.projects++;s.foundation.level=Math.Min(FrontOfficeClubLife.MaxFoundationLevel,s.foundation.projects/3+1);
            s.cityGoodwill=Mathx.Clamp(s.cityGoodwill+p.goodwill,0,100);foreach(var g in s.groups)g.mood=Mathx.Clamp(g.mood+p.mood,0,100);life.boardTrust=Mathx.Clamp(life.boardTrust+p.board,0,100);
            Mail("Fondation du club",p.label,"Projet financé par le fonds de la fondation : "+p.cost.ToString("N0")+" €. L'image du club progresse dans la ville.",null,"direction");
        }
        public void DoCityGesture(Database db,string id)
        {
            OffPitch();var s=EnsureFrontOffice(db);int month=FrontOfficeClubLife.MonthIndex(life.day);
            if(s.lastGestureMonth==month)throw new InvalidOperationException("Un seul geste pour la ville par mois.");
            var g=FrontOfficeClubLife.Gestures(life.revenue).FirstOrDefault(x=>x.id==id);if(g==null)throw new InvalidOperationException("Geste inconnu.");
            if(g.cost>0)Charge(g.cost,"Geste pour la ville • "+g.label);
            s.lastGestureMonth=month;s.lastGesture=g.label;s.cityGoodwill=Mathx.Clamp(s.cityGoodwill+g.goodwill,0,100);foreach(var grp in s.groups)grp.mood=Mathx.Clamp(grp.mood+g.mood,0,100);
        }

        // ---- hooks ----
        // Appelé par SetTicketPrice avant l'affectation du nouveau prix.
        void FoTicketPriceChanging(int oldPrice,int newPrice){if(frontOffice!=null)FrontOfficeFans.OnPriceChange(frontOffice.groups,oldPrice,newPrice);}

        // Appelé par CommitFixture pour une rencontre du club.
        void FoFixtureCommitted(Fixture f)
        {
            var s=frontOffice;if(s==null||world==null||life==null||f.home!=club&&f.away!=club)return;
            if(f.league=="friendly"){FoTourMatch(f);return;}
            bool home=f.home==club;int own=home?f.hg:f.ag,opp=home?f.ag:f.hg;int pts=own>opp?3:own==opp?1:0;
            FoSeasonRollover();
            s.statMatches++;s.statPoints+=pts;s.recentPoints=FrontOfficeFans.SmoothPoints(s.recentPoints,pts);
            FrontOfficeFans.OnMatch(s.groups,pts);s.fanMood=FrontOfficeFans.AggregateMood(s.groups);
            if(home||f.neutral){
                int cap=(int)(world.capacity*(1+Level("stadium")*.04f));int att=FrontOfficeFans.Attendance(cap,Occupancy,ref s.seed);
                s.lastAttendance=att;if(home){s.statHome++;s.statAttendance+=att;s.statCapacity+=cap;}
            }
            life.boardTrust=Mathx.Clamp(life.boardTrust+(pts==3?FoWinConfidence:0)*(1-Math.Min(.8f,s.stakePercent/100f)),0,100);
        }
        public const float FoWinConfidence=.2f;
        void FoSeasonRollover(){var s=frontOffice;if(s.statYear==world.year)return;s.statYear=world.year;s.statMatches=0;s.statPoints=0;s.statHome=0;s.statAttendance=0;s.statCapacity=0;}

        void FoTourMatch(Fixture f)
        {
            var s=frontOffice;if(s.tour==null||!s.tour.fixtureIds.Contains(f.id))return;
            bool home=f.home==club;int own=home?f.hg:f.ag,opp=home?f.ag:f.hg;int pts=own>opp?3:own==opp?1:0;
            long revenue=FrontOfficeClubLife.TourMatchRevenue(s.tour.fee,pts);Account(revenue,"Tournée de pré-saison • match joué");
            s.tour.played++;s.tour.revenue+=revenue;s.followers+=(long)(s.followers*FrontOfficeClubLife.TourFollowerGain);
            foreach(var p in life.players)p.fitness=Math.Max(15,p.fitness-FrontOfficeClubLife.TourFitnessCost);
            if(s.tour.played>=s.tour.fixtureIds.Count){s.tour.status="done";Mail("Direction des opérations","Bilan de la tournée",s.tour.destination+" : "+s.tour.played+" matchs, "+s.tour.revenue.ToString("N0")+" € de recettes pour "+s.tour.cost.ToString("N0")+" € de frais.",null,"direction");}
        }

        // Appelé par RecordWorldMatch (match réellement joué) : statistiques individuelles pour les légendes.
        void FoMatchPlayed(Database db,Fixture f)
        {
            var s=frontOffice;if(s==null||match==null||f.league=="friendly")return;
            bool home=f.home==club;int conceded=home?f.ag:f.hg;
            foreach(var id in match.used.Distinct()){
                var p=db.Find(id);if(p==null||p.team!=club)continue;
                int goals=match.events.Count(e=>e.kind=="goal"&&e.side==0&&e.player==id&&!(e.text?.Contains("propre but")??false));
                FrontOfficeLegends.Appearance(s.legends,id,p.name,p.position,world.year,goals,0,conceded==0);
            }
        }

        // Tick mensuel appelé par ManagementDay.
        void FrontOfficeMonth(Database db)
        {
            var s=EnsureFrontOffice(db);if(s==null)return;int month=life.day/FoMonthDays;if(month<=s.lastMonth)return;s.lastMonth=month;
            FoSeasonRollover();
            // fortune personnelle
            if(world.managerStatus=="employed")s.personalFortune=FrontOfficeBoard.NextFortune(s.personalFortune,life.revenue);
            // titres récents
            int titles=ClubTitles();bool title=titles>s.titlesSeen;
            if(title){
                int gained=titles-s.titlesSeen;s.titlesSeen=titles;
                s.cityGoodwill=Mathx.Clamp(s.cityGoodwill+FoTitleGoodwill*gained,0,100);FrontOfficeFans.OnTitle(s.groups);
                life.boardTrust=Mathx.Clamp(life.boardTrust+FoTitleConfidence*gained,0,100);life.reputation=Mathx.Clamp(life.reputation+3*gained,0,100);
                s.personalFortune+=FrontOfficeBoard.Bonus(life.revenue,FrontOfficeBoard.TitleBonusMonths)*gained;
                FrontOfficeLegends.Title(s.legends,life.players.Select(p=>p.id));
                Mail("Présidence","Un titre pour la ville","Le titre fait vibrer la ville : supporters, conseil et partenaires sont derrière vous.",null,"direction");
            }
            foreach(var fresh in FrontOfficeLegends.UpdateHall(s.legends,world.year))Mail("Direction","Temple de la renommée",fresh.name+" entre au temple de la renommée du club.",null,"direction");
            // président vendeur
            float debtShare=life.revenue>0?world.debt/(float)life.revenue:0;
            s.sellWill=FrontOfficeBoard.NextSellWill(s.sellWill,life.boardTrust,life.cash<0,debtShare,title,world.owner==manager,ref s.seed);
            bool open=s.sellWill>=FrontOfficeBoard.SellThreshold&&s.stakePercent<FrontOfficeBoard.MajorityStake;
            if(open&&!s.stakeOfferOpen)Mail("Présidence","Le président envisage de vendre",s.chairman+" laisse entendre qu'il céderait des parts du club. Consultez Direction > Conseil.",null,"direction");
            s.stakeOfferOpen=open;
            // stade : chantier, bail, naming
            if(s.works.kind!="none"){
                bool done=FrontOfficeStadium.AdvanceWorks(s.works,life.cash,out long pay,out bool suspended);
                if(pay>0)Account(-pay,"Travaux du stade • mensualité");
                if(suspended)Mail("Direction des opérations","Chantier suspendu","Trésorerie insuffisante pour la mensualité de "+s.works.installment.ToString("N0")+" € : les travaux du stade sont à l'arrêt.",null,"direction");
                if(done){
                    bool isNew=s.works.kind=="new";world.capacity=Math.Max(world.capacity,s.works.seatsAfter);
                    if(isNew){var f=life.facilities.First(x=>x.kind=="stadium");f.level=Math.Min(5,f.level+1);FrontOfficeFans.OnTradition(s.groups,5);s.cityGoodwill=Mathx.Clamp(s.cityGoodwill+5,0,100);}
                    Mail("Direction des opérations",isNew?"Nouveau stade inauguré":"Agrandissement livré","Le stade compte désormais "+world.capacity.ToString("N0")+" places.",null,"direction");
                    s.works=new StadiumWorks();
                }
            }
            if(s.rentedCapacity>0){
                Account(-s.rentAnnual/12,"Loyer du stade");
                if(s.rentUntilDay<=life.day){s.rentedCapacity=0;Mail("Direction des opérations","Fin du bail","Le bail du stade arrive à terme : renégociez dans Direction > Stade.",null,"direction");}
            }
            if(s.namingUntilDay>0&&s.namingUntilDay<=life.day){s.namingUntilDay=0;s.stadiumName=null;}
            // supporters
            float priceRatio=world.ticket/FoReferencePrice;
            FrontOfficeFans.MonthlyMood(s.groups,priceRatio,s.recentPoints);s.fanMood=FrontOfficeFans.AggregateMood(s.groups);
            s.followers=FrontOfficeFans.NextFollowers(s.followers,s.recentPoints,title,s.fanMood,ref s.seed);
            world.supporterTrust=Mathx.Clamp(world.supporterTrust+(s.fanMood-world.supporterTrust)*FoSupporterTrustBlend,0,100);
            life.boardTrust=Mathx.Clamp(life.boardTrust+(s.fanMood-60)*FoConfidenceMoodStep,0,100);
            // boutique
            if(s.shop.active){
                int units=FrontOfficeFans.MonthlySales(s.shop,s.followers,s.fanMood,RecentTitles(),ref s.seed);
                if(units>0)Account(units*(long)s.shop.unitPrice,"Boutique du club • ventes de maillots");
            }
            // fondation
            var fo=s.foundation;long donation=FrontOfficeClubLife.MonthlyContribution(life.revenue,fo.contributionPercent);
            if(donation>0&&life.cash>donation){Account(-donation,"Contribution à la fondation");fo.fund+=donation;}
            fo.fund+=FrontOfficeClubLife.MonthlyFanDonations(s.followers);
            EnsureSponsorObjectives(db);
            FoSatellitesAndElections(db);
        }

        void EnsureSponsorObjectives(Database db)
        {
            var s=frontOffice;var objective=world.boardObjectives?.LastOrDefault(o=>o.club==club&&o.season==world.year);
            int size=world.divisions.FirstOrDefault(d=>d.clubs.Contains(club))?.clubs.Count??20;
            foreach(var d in world.sponsors.Where(d=>d.status=="signed"&&d.until>life.day&&(d.slot=="maillot"||d.slot=="équipementier"||d.slot=="naming")))
                if(!s.sponsorObjectives.Any(o=>o.deal==d.name&&o.season==world.year))
                    s.sponsorObjectives.Add(FrontOfficeFans.Objective(d.name,d.slot,d.annual,world.year,objective?.targetRank??Math.Max(1,size/2),size,Occupancy,s.followers));
            s.sponsorObjectives.RemoveAll(o=>o.season<world.year-3);
        }

        // Appelé par NewSeason avant le changement d'année : objectifs de sponsors, solde de la boutique.
        void FoSeasonEnd(Database db)
        {
            var s=frontOffice;if(s==null||world==null)return;
            var division=world.divisions.FirstOrDefault(d=>d.clubs.Contains(club));int rank=0;
            if(division!=null){var table=Table(division.id);int i=table.FindIndex(t=>t.club==club);rank=i<0?0:i+1;}
            foreach(var o in s.sponsorObjectives.Where(o=>o.season==world.year&&o.status=="open")){
                int progress=FrontOfficeFans.Progress(o,s,rank);bool ok=FrontOfficeFans.Achieved(o,progress);o.status=ok?"achieved":"missed";
                if(ok){Account(o.bonus,"Bonus sponsor • "+o.deal);Mail("Direction commerciale","Objectif sponsor atteint",o.deal+" : « "+o.label+" ». Bonus de "+o.bonus.ToString("N0")+" € versé.",null,"direction");}
                else Mail("Direction commerciale","Objectif sponsor manqué",o.deal+" : « "+o.label+" » n'est pas atteint, pas de bonus cette saison.",null,"direction");
            }
            var target=world.boardObjectives?.LastOrDefault(o=>o.club==club&&o.season==world.year);
            if(target!=null&&rank>0&&rank<=target.targetRank&&world.managerStatus=="employed"){s.personalFortune+=FrontOfficeBoard.Bonus(life.revenue,FrontOfficeBoard.ObjectiveBonusMonths);Mail("Présidence","Prime d'objectif","L'objectif de la saison est atteint : une prime de "+FrontOfficeBoard.Bonus(life.revenue,FrontOfficeBoard.ObjectiveBonusMonths).ToString("N0")+" € rejoint votre fortune personnelle.",null,"direction");}
            long clearance=FrontOfficeFans.ClearStock(s.shop);if(clearance>0)Account(clearance,"Boutique du club • solde de fin de saison");
            if(s.stakePercent<FrontOfficeBoard.MajorityStake){long dividend=FrontOfficeBoard.Dividend(life.cash,life.revenue);if(dividend>0){Account(-dividend,"Dividende aux actionnaires");Mail("Présidence","Dividende de fin de saison","La trésorerie dépasse la réserve de sécurité : "+dividend.ToString("N0")+" € sont versés aux actionnaires. Le conseil laisse en plus une partie de l'excédent aux transferts de la saison.",null,"direction");}}
            foreach(var p in s.legends)if(life.players.Any(x=>x.id==p.id)&&p.lastYear<world.year)p.lastYear=world.year;
            FoElection(db);
        }
    }
}
