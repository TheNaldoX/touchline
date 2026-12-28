using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Groupe de clubs : rachat d'un club plus petit, placement de jeunes, transferts au tarif du groupe, bilan annuel et revente.
    // Règle de jeu simplifiée (pas une copie d'un règlement réel). Formules et limites : docs/FRONT_OFFICE.md, « Groupe de clubs ».
    [Serializable] public class OwnedClub
    {
        public string club;public int sinceDay,sinceYear;
        public long price,invested,dividends,covered;      // cumuls depuis le rachat (prix payé, apports, remontées, déficits couverts)
        public long instalment;public int instalmentsLeft; // paiement échelonné : annuité restante et nombre d'annuités
        public int movesYear=-1,moves;                     // transferts internes de la saison en cours
        public long lastNet;public int lastNetYear=-1;     // solde du dernier bilan annuel pour le club propriétaire
        public List<string> placed=new List<string>();     // jeunes placés
    }
    public sealed class GroupAnnual
    {
        public long operating,dividend,cover,structure,synergy;
        public long Net=>dividend+synergy-cover-structure;
    }
    public sealed class GroupOffer
    {
        public ClubData club;public long valuation,price,upfront,instalment;public bool instalments;public BoardVerdict verdict;
    }
    public sealed class GroupReviewContext
    {
        public BoardContext board;public long targetRevenue,price,upfront,instalment;public int owned;
        public bool alreadyOwned,sameClub,sameDivision,sameEurope,unpaidInstalments;public FairPlayLevel fairPlay;
    }

    public static class ClubGroup
    {
        public const int MaxOwned=2;                         // clubs détenus au plus
        public const float MaxRevenueShare=.5f;              // un club racheté pèse au plus la moitié de nos recettes
        // Montants en arithmétique entière (pourcentages) : mêmes euros sur toutes les plateformes.
        public const int RevenuePercent=120,SquadValuePercent=25; // valeur = 1,2 x recettes + 25 % de la valeur de l'effectif - dette
        public const int ControlPercent=115;                 // prix d'achat : valeur + prime de contrôle de 15 %
        public const int ResalePercent=90;                   // revente : 90 % de la valeur
        public const int ForcedSalePercent=80;               // cession imposée par la règle de multipropriété : 80 %
        public const float MaxPriceShare=.8f;                // prix maximal accepté par le conseil (part de nos recettes)
        public const float MinConfidence=60;                 // confiance du conseil requise (0-100)
        public const float ReserveShare=.10f;                // trésorerie à garder après le versement (part de nos recettes)
        public const int InstalmentUpfrontPercent=40,InstalmentTotalPercent=104; // paiement échelonné : 40 % comptant, total majoré de 4 %
        public const float MaxInstalmentShare=.06f;          // annuité maximale d'un paiement échelonné (part de nos recettes)
        public const int InstalmentCount=2;                  // annuités restantes, payées en fin de saison
        public const int DividendPercent=50;                 // part du résultat positif remontée au propriétaire
        public const int SubsidiaryReservePercent=10;        // trésorerie que le club détenu garde avant toute remontée (% de ses recettes)
        public const int StructurePerMille=10;               // frais de structure du groupe (pour mille des recettes du club détenu)
        public const int SynergyPerMille=15;                 // sponsors et boutique communs (pour mille des recettes du club détenu)
        public const int CapitalPercent=5;                   // un apport en capital = 5 % des recettes du club détenu
        public const int MaxPlaced=6,PlacedMinAge=18,PlacedMaxAge=23; // jeunes placés par club détenu, âges admis
        public const int PlacedMinutes=70;                   // minutes par match garanties à un jeune placé
        public const float PlacedGrowth=1.25f;               // progression d'un jeune placé (x celle d'un prêt ordinaire)
        public const float PlacedLevelGap=12;                // écart de note toléré sous le niveau du club détenu
        public const int PlacedWagePercent=50;               // part du salaire payée par le club détenu
        public const int GroupFeePercent=90;                 // transfert interne : 90 % de la valeur du joueur, sans négociation
        public const int MaxMovesPerSeason=3;                // transferts internes par saison et par club détenu
        public const int MinSquad=18,MinKeepers=2;           // effectif et gardiens laissés à chaque club
        public const int GroupContractYears=3;               // contrat signé lors d'un transfert interne
        public const int EuropeBlock=36,EuropeBlocks=3;      // places par compétition européenne, nombre de compétitions

        public static long Valuation(long revenue,long debt,long squadValue)=>Math.Max(revenue/10,revenue*RevenuePercent/100+squadValue*SquadValuePercent/100-debt);
        public static long PurchasePrice(long valuation)=>valuation*ControlPercent/100;
        public static long ResalePrice(long valuation)=>valuation*ResalePercent/100;
        public static long ForcedSalePrice(long valuation)=>valuation*ForcedSalePercent/100;
        public static long TotalPrice(long price,bool instalments)=>instalments?price*InstalmentTotalPercent/100:price;
        public static long Upfront(long total,bool instalments)=>instalments?total*InstalmentUpfrontPercent/100:total;
        public static long Instalment(long total)=>total*(100-InstalmentUpfrontPercent)/100/InstalmentCount;
        public static long CapitalAmount(long revenue)=>Math.Max(10000,revenue*CapitalPercent/100);
        public static long GroupFee(long playerValue)=>playerValue*GroupFeePercent/100;

        // Accord du conseil pour un rachat : tous les blocages sont listés, le premier sert de titre.
        public static BoardVerdict Review(GroupReviewContext c)
        {
            var v=new BoardVerdict();long rev=Math.Max(1,c.board.annualRevenue);bool majority=c.board.stakePercent>=FrontOfficeBoard.MajorityStake;
            void Block(string title,string text){v.titles.Add(title);v.blockers.Add(text);}
            if(c.sameClub)Block("club invalide","un club ne se rachète pas lui-même");
            if(c.alreadyOwned)Block("déjà dans le groupe","ce club appartient déjà au groupe");
            if(c.owned>=MaxOwned)Block("groupe complet","le groupe est limité à "+MaxOwned+" clubs détenus");
            if(c.targetRevenue>rev*MaxRevenueShare)Block("club trop grand","ses recettes dépassent "+(int)(MaxRevenueShare*100)+" % des vôtres");
            if(c.sameDivision)Block("même championnat","deux clubs d'un même groupe ne peuvent pas disputer le même championnat");
            if(c.sameEurope)Block("même compétition européenne","deux clubs d'un même groupe ne peuvent pas disputer la même compétition européenne");
            if(c.unpaidInstalments)Block("rachat précédent non soldé","un rachat précédent n'est pas entièrement payé");
            if(c.price>rev*MaxPriceShare)Block("prix trop élevé","le prix dépasse le plafond de "+((long)(rev*MaxPriceShare)).ToString("N0")+" €");
            if(c.instalment>rev*MaxInstalmentShare)Block("annuités trop lourdes","chaque annuité dépasserait "+(int)(MaxInstalmentShare*100)+" % des recettes");
            if(c.board.cash<0)Block("trésorerie négative","le club est dans le rouge");
            else if(c.board.cash-c.upfront<rev*ReserveShare)Block("trésorerie insuffisante","il faut "+(c.upfront+(long)(rev*ReserveShare)).ToString("N0")+" € en caisse (versement et réserve)");
            if(c.board.debt>rev*FrontOfficeBoard.DebtCeilingShare)Block("dette trop élevée","la dette dépasse "+(int)(FrontOfficeBoard.DebtCeilingShare*100)+" % des recettes");
            float need=MinConfidence-(c.board.stakePercent>=FrontOfficeBoard.StakeConfidenceReliefAt?FrontOfficeBoard.StakeConfidenceRelief:0);
            if(!majority&&c.board.confidence<need)Block("confiance insuffisante","la confiance du conseil est trop faible ("+c.board.confidence.ToString("0")+" / 100, minimum "+need.ToString("0")+")");
            if(c.fairPlay>=FairPlayLevel.Restricted)Block("fair-play financier","le fair-play financier interdit tout investissement tant que le club est en infraction");
            v.approved=v.blockers.Count==0;return v;
        }

        // Bilan annuel d'un club détenu, vu du propriétaire. operating : résultat d'exploitation attendu du club détenu ;
        // subsidiaryCash : sa trésorerie ; ownerSpare : ce que le propriétaire peut verser sans entamer sa réserve.
        public static GroupAnnual Annual(long operating,long revenue,long subsidiaryCash,long ownerSpare)
        {
            var a=new GroupAnnual{operating=operating,structure=revenue*StructurePerMille/1000,synergy=revenue*SynergyPerMille/1000};
            if(operating>0)a.dividend=Math.Max(0,Math.Min(operating*DividendPercent/100,subsidiaryCash-revenue*SubsidiaryReservePercent/100));
            else a.cover=Math.Max(0,Math.Min(-operating,ownerSpare));
            return a;
        }

        // Compétitions européennes : `ranking` est l'ordre de qualification, par blocs de EuropeBlock places.
        // Deux clubs du groupe dans le même bloc : le moins bien classé descend d'une compétition (ou sort d'Europe depuis la dernière)
        // et le premier club hors groupe du bloc suivant prend sa place. Renvoie les clubs déplacés.
        public static List<string> SeparateEurope(List<string> ranking,ICollection<string> group)
        {
            var moved=new List<string>();if(ranking==null||group==null||group.Count<2)return moved;
            for(int block=0;block<EuropeBlocks;block++){
                int start=block*EuropeBlock,end=Math.Min(ranking.Count,start+EuropeBlock);
                while(true){
                    int first=-1,last=-1;for(int i=start;i<end;i++)if(group.Contains(ranking[i])){if(first<0)first=i;else last=i;}
                    if(last<0)break;
                    int target=-1;for(int i=end;i<ranking.Count;i++)if(!group.Contains(ranking[i])){target=i;break;}
                    if(target<0)break;
                    string down=ranking[last];ranking[last]=ranking[target];ranking[target]=down;moved.Add(down);
                }
            }
            return moved;
        }
    }

    public partial class Career
    {
        public IReadOnlyList<OwnedClub> GroupClubs=>frontOffice?.owned??(IReadOnlyList<OwnedClub>)Array.Empty<OwnedClub>();
        public OwnedClub Owned(string id)=>id==null?null:frontOffice?.owned?.FirstOrDefault(o=>o.club==id);
        string DivisionOf(string id)=>world?.divisions?.FirstOrDefault(d=>d.clubs.Contains(id))?.id;
        bool SharesEurope(string a,string b)=>world?.cups?.Any(t=>t.european&&!t.finished&&t.entrants.Contains(a)&&t.entrants.Contains(b))==true;
        AiClubAccount GroupAccount(Database db,string id){EnsureFinancialAccounts(db);return world.aiAccounts.First(a=>a.club==id);}
        static ClubData GroupClubData(Database db,string id)=>db.clubs.FirstOrDefault(c=>c.id==id)??throw new InvalidOperationException("Club inconnu.");
        // Résultat d'exploitation annuel attendu d'un club géré par l'IA (même formule que ProjectedAiOperatingBalance).
        long AiExpectedAnnualResult(AiClubAccount a)
        {
            var team=new ClubData{id=a.club,league=a.projectedLeague,annualRevenue=a.projectedRevenue};
            return a.projectedRevenue-EmploymentProjection(a.projectedLeague,a.projectedGrossPayroll).Total-AnnualOperatingCosts(team,a.projectedFacilityLevels)-(long)(a.operatingDebt*.052);
        }
        public long GroupValuation(Database db,string id,long squadValue=-1)
        {
            var data=GroupClubData(db,id);var a=GroupAccount(db,id);
            return ClubGroup.Valuation(data.annualRevenue,a.operatingDebt+Math.Max(0,-a.cash),squadValue>=0?squadValue:GroupSquadValue(db,id));
        }
        // Valeur de l'effectif propre au club : les joueurs qu'il a reçus en prêt (dont les jeunes placés) appartiennent à un autre club.
        HashSet<string> BorrowedPlayers()=>new HashSet<string>(world.contracts.Where(c=>c.IsLoan).Select(c=>c.player));
        long GroupSquadValue(Database db,string id){var borrowed=BorrowedPlayers();return db.players.Where(p=>p.team==id&&!borrowed.Contains(p.id)).Sum(p=>p.value);}
        // squadValue et fairPlay : valeurs déjà calculées quand plusieurs clubs sont évalués à la suite (GroupCandidates).
        public GroupOffer AcquisitionOffer(Database db,string id,bool instalments,long squadValue=-1,FairPlayVerdict fairPlay=null)
        {
            var s=EnsureFrontOffice(db);var data=GroupClubData(db,id);long valuation=GroupValuation(db,id,squadValue),price=ClubGroup.PurchasePrice(valuation);
            long total=ClubGroup.TotalPrice(price,instalments);
            var offer=new GroupOffer{club=data,valuation=valuation,price=total,instalments=instalments,upfront=ClubGroup.Upfront(total,instalments),instalment=instalments?ClubGroup.Instalment(total):0};
            string own=DivisionOf(club);
            offer.verdict=ClubGroup.Review(new GroupReviewContext{board=BoardContextNow(),targetRevenue=data.annualRevenue,price=price,upfront=offer.upfront,instalment=offer.instalment,owned=s.owned.Count,
                alreadyOwned=Owned(id)!=null,sameClub=id==club,sameDivision=own!=null&&own==DivisionOf(id),sameEurope=SharesEurope(club,id),unpaidInstalments=s.owned.Any(o=>o.instalmentsLeft>0),fairPlay=(fairPlay??FairPlay(db)).level});
            if(data.reserve||!data.playable){offer.verdict.approved=false;offer.verdict.titles.Insert(0,"club non cessible");offer.verdict.blockers.Insert(0,"ce club n'est pas à vendre");}
            return offer;
        }
        public const string GroupScopeHome="Mon pays",GroupScopeAbroad="Étranger",GroupScopeAll="Tous";
        // Clubs que le groupe peut viser : d'abord ceux que la trésorerie permet de payer comptant (les plus grands en tête),
        // puis les suivants par taille croissante. Une seule passe sur les joueurs pour les valeurs d'effectif.
        public List<GroupOffer> GroupCandidates(Database db,string scope,int count)
        {
            var s=EnsureFrontOffice(db);var result=new List<GroupOffer>();if(s==null)return result;
            string country=db.clubs.FirstOrDefault(c=>c.id==club)?.country,own=DivisionOf(club);
            long spare=life.cash-(long)(life.revenue*ClubGroup.ReserveShare);
            var sizes=new Dictionary<string,int>();var values=new Dictionary<string,long>();var borrowed=BorrowedPlayers();
            foreach(var p in db.players){if(p.team==null)continue;sizes[p.team]=sizes.GetValueOrDefault(p.team)+1;if(!borrowed.Contains(p.id))values[p.team]=values.GetValueOrDefault(p.team)+p.value;}
            var pool=db.clubs.Where(k=>k.id!=club&&k.playable&&!k.reserve&&Owned(k.id)==null&&k.annualRevenue<=life.revenue*ClubGroup.MaxRevenueShare&&sizes.GetValueOrDefault(k.id)>=11
                &&DivisionOf(k.id)!=null&&DivisionOf(k.id)!=own&&(scope==GroupScopeAll||(scope==GroupScopeHome)==(k.country==country))).ToList();
            long Estimate(ClubData k)=>ClubGroup.PurchasePrice(ClubGroup.Valuation(k.annualRevenue,0,values.GetValueOrDefault(k.id)));
            var within=pool.Where(k=>Estimate(k)<=spare).OrderByDescending(k=>k.annualRevenue).ThenBy(k=>k.id,StringComparer.Ordinal).Take(Math.Max(1,count*2/3)).ToList();
            var beyond=pool.Where(k=>Estimate(k)>spare).OrderBy(k=>k.annualRevenue).ThenBy(k=>k.id,StringComparer.Ordinal).Take(count-within.Count);
            var fairPlay=FairPlay(db);
            foreach(var k in within.Concat(beyond))result.Add(AcquisitionOffer(db,k.id,false,values.GetValueOrDefault(k.id),fairPlay));
            return result;
        }
        public void AcquireClub(Database db,string id,bool instalments)
        {
            OffPitch();var s=EnsureFrontOffice(db);var offer=AcquisitionOffer(db,id,instalments);
            if(!offer.verdict.approved){
                s.boardRequests.Add(new BoardRequestRecord{day=life.day,kind="rachat",amount=offer.price,status="refused",reason=offer.verdict.Summary});
                throw new InvalidOperationException(offer.verdict.Summary);
            }
            Charge(offer.upfront,"Groupe • rachat de "+offer.club.name);
            s.boardRequests.Add(new BoardRequestRecord{day=life.day,kind="rachat",amount=offer.price,status="approved",reason=""});
            var owned=new OwnedClub{club=id,sinceDay=life.day,sinceYear=world.year,price=offer.price,instalment=offer.instalment,instalmentsLeft=instalments?ClubGroup.InstalmentCount:0};
            // Un satellite affilié devient un club du groupe : ses prêtés restent suivis.
            var sat=s.satellites.FirstOrDefault(x=>x.club==id);if(sat!=null){owned.placed.AddRange(sat.loaned);s.satellites.Remove(sat);}
            s.owned.Add(owned);
            Mail("Présidence","Rachat conclu : "+offer.club.name,offer.club.name+" rejoint le groupe pour "+offer.price.ToString("N0")+" €"+(instalments?" ("+offer.upfront.ToString("N0")+" € versés, puis "+ClubGroup.InstalmentCount+" annuités de "+offer.instalment.ToString("N0")+" € en fin de saison)":"")+". Jeunes placés, transferts internes et bilan annuel se gèrent dans Finances > Groupe.",null,"finance");
        }
        public long OwnedResalePrice(Database db,string id)
        {
            var o=Owned(id);if(o==null)return 0;return ClubGroup.ResalePrice(GroupValuation(db,id));
        }
        long OwnedInstalmentsDue(OwnedClub o)=>o.instalment*o.instalmentsLeft;
        public void SellOwnedClub(Database db,string id)
        {
            OffPitch();var s=EnsureFrontOffice(db);var o=Owned(id)??throw new InvalidOperationException("Ce club n'appartient pas à votre groupe.");
            GroupDispose(db,o,OwnedResalePrice(db,id),"Groupe • cession de ","Cession conclue : ","");
        }
        void GroupDispose(Database db,OwnedClub o,long price,string label,string subject,string why)
        {
            string name=GroupClubData(db,o.club).name;long due=OwnedInstalmentsDue(o);
            Account(price,label+name);if(due>0)Account(-due,"Groupe • solde du rachat de "+name);
            frontOffice.owned.Remove(o);
            Mail("Présidence",subject+name,why+name+" quitte le groupe pour "+price.ToString("N0")+" €"+(due>0?" ; le solde du rachat ("+due.ToString("N0")+" €) est réglé":"")+". Les joueurs placés terminent leur prêt aux conditions signées.",null,"finance");
        }
        public GroupAnnual GroupAnnualForecast(Database db,string id)
        {
            var a=GroupAccount(db,id);var data=GroupClubData(db,id);
            return ClubGroup.Annual(AiExpectedAnnualResult(a),data.annualRevenue,ProjectedAiOperatingBalance(a),Math.Max(0,life.cash-(long)(life.revenue*ClubGroup.ReserveShare)));
        }
        public void InjectCapital(Database db,string id)
        {
            OffPitch();EnsureFrontOffice(db);var o=Owned(id)??throw new InvalidOperationException("Ce club n'appartient pas à votre groupe.");
            var data=GroupClubData(db,id);long amount=ClubGroup.CapitalAmount(data.annualRevenue);
            Charge(amount,"Groupe • apport en capital à "+data.name);GroupFund(db,id,amount,"Apport en capital du groupe");o.invested+=amount;
            Mail("Direction financière","Apport en capital",data.name+" reçoit "+amount.ToString("N0")+" € : sa dette est remboursée en priorité, le reste renforce sa trésorerie et son recrutement.",null,"finance");
        }
        // Argent versé à un club détenu : rembourse sa dette d'abord, puis alimente sa trésorerie.
        void GroupFund(Database db,string id,long amount,string label)
        {
            var a=GroupAccount(db,id);AiEntry(a,amount,label);
            long repay=Math.Min(a.operatingDebt,amount);if(repay>0){AiEntry(a,-repay,"Remboursement de dette • "+label);a.operatingDebt-=repay;}
        }

        // ---- jeunes placés ----
        public string GroupPlacementBlocker(Database db,string player,string id)
        {
            var o=Owned(id);var p=db.Find(player);
            if(o==null)return "Ce club n'appartient pas à votre groupe.";
            if(p==null||p.team!=club||PlayingCareerEnded(p))return "Ce joueur n'est pas dans votre effectif.";
            if(p.age<ClubGroup.PlacedMinAge||p.age>ClubGroup.PlacedMaxAge)return "Le placement concerne les joueurs de "+ClubGroup.PlacedMinAge+" à "+ClubGroup.PlacedMaxAge+" ans.";
            if(!WindowOpen)return "Mercato fermé : placement possible du 15 juin au 1er septembre et en janvier.";
            if(db.Squad(club).Count<=ClubGroup.MinSquad)return "Votre effectif doit garder "+ClubGroup.MinSquad+" joueurs.";
            if(GroupLastKeepers(db,p))return "Votre effectif doit garder "+ClubGroup.MinKeepers+" gardiens.";
            if(o.placed.Count>=ClubGroup.MaxPlaced)return "Ce club accueille déjà "+ClubGroup.MaxPlaced+" joueurs placés.";
            var c=Contract(db,player);if(c.IsLoan||HasActiveLoan(player))return "Ce joueur est déjà prêté.";
            if(GroupPlacementEnd(c)<life.day+28)return "Son contrat se termine trop tôt pour un placement.";
            if(!LoanRecipientAllowed(db,id))return "Ce club ne peut pas accueillir de joueur pour le moment.";
            if(p.rating<Strength(db,id)-ClubGroup.PlacedLevelGap)return "Son niveau est trop éloigné de celui du club pour y jouer.";
            return null;
        }
        bool GroupLastKeepers(Database db,PlayerData p)=>p.Goalkeeper&&db.Squad(p.team).Count(x=>x.Goalkeeper)<=ClubGroup.MinKeepers;
        int GroupPlacementEnd(Employment c)=>Math.Min(c.until,Math.Max(life.day+30,world.seasonEnd-20));
        public void PlaceInGroup(Database db,string player,string id)
        {
            OffPitch();EnsureFrontOffice(db);string blocker=GroupPlacementBlocker(db,player,id);if(blocker!=null)throw new InvalidOperationException(blocker);
            var o=Owned(id);var p=db.Find(player);var c=Contract(db,player);int end=GroupPlacementEnd(c);
            BeforeFinancialTermsChange(db,club,id);CaptureLoanParent(c,p);c.parentUntil=c.until;
            c.terms=new MarketTerms{loanWagePercent=ClubGroup.PlacedWagePercent,loanEndDay=end,recall=true};c.parent=club;c.club=id;c.originalWage=p.wage;c.loanUntil=end;PrepareLoanPurchase(c,3,true);p.team=id;
            AfterFinancialTermsChange(db,club,id);
            var path=world.youth.FirstOrDefault(y=>y.player==player);if(path==null){path=new YouthPath{player=player,group="loan"};world.youth.Add(path);}path.group="loan";StartOutgoingLoanTracking(c,path);
            life.players.RemoveAll(x=>x.id==player);SavePlayer(p);lineup=Select(db,club,tactic);if(!o.placed.Contains(player))o.placed.Add(player);
            Mail("Formation","Jeune placé dans le groupe",p.name+" rejoint "+GroupClubData(db,id).name+" jusqu'à la fin de la saison : temps de jeu garanti, salaire partagé à "+ClubGroup.PlacedWagePercent+" %, rappel possible à chaque mercato.",player,"academy");
        }
        public void RecallFromGroup(Database db,string player)
        {
            var c=world.contracts.FirstOrDefault(x=>x.player==player&&x.parent==club);if(c==null||Owned(c.club)==null)throw new InvalidOperationException("Ce joueur n'est pas placé dans un club du groupe.");
            if(!WindowOpen)throw new InvalidOperationException("Mercato fermé : rappel possible du 15 juin au 1er septembre et en janvier.");
            if(c.terms==null)c.terms=new MarketTerms{loanEndDay=c.loanUntil};c.terms.recall=true;RecallLoan(db,player);
        }
        // Joueurs réellement présents dans le club détenu au titre du groupe.
        public List<PlayerData> GroupPlaced(Database db,string id)
        {
            var o=Owned(id);if(o==null)return new List<PlayerData>();
            return o.placed.Select(db.Find).Where(p=>p!=null&&p.team==id&&world.contracts.Any(c=>c.player==p.id&&c.parent==club)).ToList();
        }
        // Appelés par ReviewOutgoingLoanAppearances : un jeune placé dans un club du groupe joue davantage et progresse plus vite.
        int GroupLoanMinutes(string host,PlayerData p,int minutes)=>Owned(host)==null||p.unavailableDays>0||p.fitness<45?minutes:Math.Max(minutes,ClubGroup.PlacedMinutes);
        float GroupLoanGrowth(string host)=>Owned(host)==null?1f:ClubGroup.PlacedGrowth;

        // ---- transferts internes ----
        int GroupMoves(OwnedClub o)=>o.movesYear==world.year?o.moves:0;
        void GroupCountMove(OwnedClub o){if(o.movesYear!=world.year){o.movesYear=world.year;o.moves=0;}o.moves++;}
        public int GroupMovesLeft(string id){var o=Owned(id);return o==null?0:Math.Max(0,ClubGroup.MaxMovesPerSeason-GroupMoves(o));}
        public long GroupFee(Database db,string player)=>ClubGroup.GroupFee(db.Find(player)?.value??0);
        public string GroupBuyBlocker(Database db,string player)
        {
            var p=db.Find(player);var o=Owned(p?.team);
            if(p==null||o==null||PlayingCareerEnded(p))return "Ce joueur n'appartient pas à un club du groupe.";
            if(!WindowOpen)return "Mercato fermé : transfert possible du 15 juin au 1er septembre et en janvier.";
            if(p.age<18)return "Les transferts de mineurs sont exclus.";
            if(HasActiveLoan(player))return "Ce joueur est prêté : attendez son retour.";
            if(GroupMoves(o)>=ClubGroup.MaxMovesPerSeason)return "Trois transferts internes au plus par saison avec ce club.";
            if(db.Squad(o.club).Count<=ClubGroup.MinSquad)return "Ce club doit garder "+ClubGroup.MinSquad+" joueurs.";
            if(GroupLastKeepers(db,p))return "Ce club doit garder "+ClubGroup.MinKeepers+" gardiens.";
            long fee=GroupFee(db,player);
            if(fee>TransferBudget)return "Budget de transferts insuffisant ("+fee.ToString("N0")+" € requis).";
            if(fee+p.wage*2>life.cash)return "La trésorerie ne couvre pas l'indemnité.";
            if(Payroll(db)+ReservedWages+p.wage>Math.Max(WageBudget,Payroll(db)))return "La masse salariale dépasserait le plafond du conseil.";
            if(world.offers.Any(x=>x.player==player&&OfferForManagedClub(x)&&(x.status=="pending"||x.status=="accepted"||x.status=="scheduled")))return "Une négociation est déjà ouverte pour ce joueur.";
            return null;
        }
        public void BuyFromGroup(Database db,string player)
        {
            OffPitch();EnsureFrontOffice(db);string blocker=GroupBuyBlocker(db,player);if(blocker!=null)throw new InvalidOperationException(blocker);
            var p=db.Find(player);var o=Owned(p.team);long fee=GroupFee(db,player),spent=life.fairPlaySpent;
            EnforceFairPlay(db,fee);
            var offer=new TransferOffer{player=player,seller=p.team,destination=club,joinDay=life.day,terms=new MarketTerms{loanEndDay=Math.Min(world.seasonEnd,life.day+365)},fee=fee,wage=p.wage,years=ClubGroup.GroupContractYears,role="rotation",status="accepted",due=life.day,attempts=1};
            world.offers.Add(offer);
            try{SignTransfer(db,player);}catch{world.offers.Remove(offer);life.fairPlaySpent=spent;throw;}
            GroupCountMove(o);
        }
        // Un club détenu ne prend qu'un joueur utile à son groupe de 18 et dans ses moyens ; l'indemnité est plafonnée par sa trésorerie.
        public long GroupSaleFee(Database db,string player,string id)
        {
            var p=db.Find(player);if(p==null||Owned(id)==null)return 0;var a=GroupAccount(db,id);var data=GroupClubData(db,id);
            long available=Math.Max(0,ProjectedAiOperatingBalance(a)-AiCommitted(id)-data.annualRevenue/40);
            return Math.Min(ClubGroup.GroupFee(p.value),available);
        }
        public string GroupSaleBlocker(Database db,string player,string id)
        {
            var o=Owned(id);var p=db.Find(player);
            if(o==null)return "Ce club n'appartient pas à votre groupe.";
            if(p==null||p.team!=club||PlayingCareerEnded(p))return "Ce joueur n'est pas dans votre effectif.";
            if(!WindowOpen)return "Mercato fermé : transfert possible du 15 juin au 1er septembre et en janvier.";
            if(p.age<18)return "Les transferts de mineurs sont exclus.";
            if(Contract(db,player).IsLoan||HasActiveLoan(player))return "Un joueur prêté ne peut pas être cédé.";
            if(db.Squad(club).Count<=ClubGroup.MinSquad)return "Votre effectif doit garder "+ClubGroup.MinSquad+" joueurs.";
            if(GroupLastKeepers(db,p))return "Votre effectif doit garder "+ClubGroup.MinKeepers+" gardiens.";
            if(GroupMoves(o)>=ClubGroup.MaxMovesPerSeason)return "Trois transferts internes au plus par saison avec ce club.";
            var squad=db.Squad(id);var core=squad.OrderByDescending(x=>x.rating).Take(ClubGroup.MinSquad).ToList();
            if(squad.Count>=AiSquadTargetMax+2)return "L'effectif de ce club est complet.";
            if(core.Count>=ClubGroup.MinSquad&&p.rating<core[core.Count-1].rating)return "Ce joueur n'apporterait rien à l'effectif de ce club.";
            EnsureFinancialAccounts(db);
            if(ClubWeeklyPayrolls(db)[id]+p.wage>AiGrossWageCeiling(GroupClubData(db,id)))return "Son salaire dépasse les moyens de ce club.";
            return null;
        }
        public void SellToGroup(Database db,string player,string id)
        {
            OffPitch();EnsureFrontOffice(db);string blocker=GroupSaleBlocker(db,player,id);if(blocker!=null)throw new InvalidOperationException(blocker);
            var p=db.Find(player);var o=Owned(id);long fee=GroupSaleFee(db,player,id);string name=GroupClubData(db,id).name;
            ReceiveNpcTransfer(db,id,fee,"Cession de "+p.name+" • groupe");SettlePermanentDepartureGrowth(p);p.team=id;Contract(db,p.id).club=id;AfterFinancialTermsChange(db,club,id);
            life.players.RemoveAll(x=>x.id==p.id);SavePlayer(p);lineup=Select(db,club,tactic);GroupCountMove(o);
            Mail("Secrétariat","Transfert interne",p.name+" rejoint "+name+" pour "+fee.ToString("N0")+" €.",p.id,"transfer");
        }

        // ---- cycle annuel ----
        // Tick mensuel (FrontOfficeMonth) : la liste des placés suit les retours de prêt.
        void GroupMonth(Database db)
        {
            var s=frontOffice;if(s?.owned==null)return;
            foreach(var o in s.owned)o.placed.RemoveAll(id=>db.Find(id)?.team!=o.club);
        }
        // Début de NewSeason, avant l'enregistrement du fair-play : remontées, déficits couverts, frais et annuités.
        // Le coût net du groupe s'ajoute aux dépenses comptées par le fair-play financier de la saison.
        void GroupSeasonEnd(Database db)
        {
            var s=frontOffice;if(s?.owned==null||s.owned.Count==0||s.foClub!=club)return;
            foreach(var o in s.owned.ToList()){
                var data=db.clubs.FirstOrDefault(c=>c.id==o.club);if(data==null){s.owned.Remove(o);continue;}
                BeforeFinancialTermsChange(db,o.club);var a=GroupAccount(db,o.club);
                var r=ClubGroup.Annual(AiExpectedAnnualResult(a),data.annualRevenue,a.cash,Math.Max(0,life.cash-(long)(life.revenue*ClubGroup.ReserveShare)));
                if(r.dividend>0){AiEntry(a,-r.dividend,"Remontée au groupe");Account(r.dividend,"Groupe • remontée de "+data.name);o.dividends+=r.dividend;}
                if(r.cover>0){Account(-r.cover,"Groupe • déficit couvert de "+data.name);GroupFund(db,o.club,r.cover,"Déficit couvert par le groupe");o.covered+=r.cover;}
                Account(r.synergy,"Groupe • sponsors et boutique communs, "+data.name);Account(-r.structure,"Groupe • frais de structure, "+data.name);
                long paid=0;if(o.instalmentsLeft>0){paid=o.instalment;Account(-paid,"Groupe • annuité du rachat de "+data.name);o.instalmentsLeft--;}
                AfterFinancialTermsChange(db,o.club);
                o.lastNet=r.Net;o.lastNetYear=world.year;if(r.Net<0)life.fairPlaySpent+=-r.Net;
                Mail("Direction financière","Bilan du groupe : "+data.name,"Résultat du club : "+r.operating.ToString("N0")+" €. Remontée "+r.dividend.ToString("N0")+" €, sponsors et boutique communs "+r.synergy.ToString("N0")+" €, frais de structure "+r.structure.ToString("N0")+" €"+(r.cover>0?", déficit couvert "+r.cover.ToString("N0")+" €":"")+(paid>0?", annuité du rachat "+paid.ToString("N0")+" €":"")+". Solde pour votre club : "+(r.Net-paid).ToString("N0")+" €.",null,"finance");
            }
        }
        // Après les montées et descentes : deux clubs du groupe dans le même championnat, cession imposée.
        void GroupDivisionCheck(Database db)
        {
            var s=frontOffice;if(s?.owned==null||s.owned.Count==0||s.foClub!=club)return;string own=DivisionOf(club);if(own==null)return;
            foreach(var o in s.owned.Where(o=>DivisionOf(o.club)==own).ToList())
                GroupDispose(db,o,ClubGroup.ForcedSalePrice(GroupValuation(db,o.club)),"Groupe • cession imposée de ","Cession imposée : ","Les deux clubs disputeront le même championnat, ce que la règle de multipropriété interdit. ");
        }
        // ScheduleEurope : sépare les clubs du groupe qualifiés pour la même compétition.
        void GroupSeparateEurope(Database db,List<string> ranking)
        {
            var s=frontOffice;if(s?.owned==null||s.owned.Count==0||s.foClub!=club)return;
            var group=new HashSet<string>(s.owned.Select(o=>o.club)){club};
            foreach(var id in ClubGroup.SeparateEurope(ranking,group)){
                int at=ranking.IndexOf(id);string where=at>=0&&at<ClubGroup.EuropeBlock*ClubGroup.EuropeBlocks?CompetitionName(db,new[]{"ucl","uel","uecl"}[at/ClubGroup.EuropeBlock]):"aucune compétition européenne";
                Mail("Secrétariat sportif","Multipropriété : "+GroupClubData(db,id).name+" reversé","Deux clubs du groupe étaient qualifiés pour la même compétition européenne. Le moins bien classé, "+GroupClubData(db,id).name+", est reversé : "+where+".",null,"finance");
            }
        }
        public void GroupSeasonEndForTests(Database db)=>GroupSeasonEnd(db);
        public void GroupDivisionCheckForTests(Database db)=>GroupDivisionCheck(db);
        public void GroupSeparateEuropeForTests(Database db,List<string> ranking)=>GroupSeparateEurope(db,ranking);
    }
}
