using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Recrutement > Listes : tableau du marché, conditions de la liste respectées pour le club géré, clause de temps de jeu, rappels.
    public sealed class MarketBoardTests
    {
        Database db;Career c;
        static string[] Pos(int i)=>new[]{i==0||i==13?"GK":i<10?"CB":i<20?"CM":"ST"};
        Database MakeDb()=>new Database{leagues=new[]{new LeagueData{id="fra.1",name="L1"},new LeagueData{id="fra.2",name="L2",tier=2}},
            clubs=Enumerable.Range(0,8).Select(i=>new ClubData{id="c"+i,name="Club "+i,league=i<4?"fra.1":"fra.2",playable=true,annualRevenue=40000000+i*2000000}).ToArray(),
            players=Enumerable.Range(0,8*27).Select(i=>{int k=i%27;return new PlayerData{id="p"+i,name="Alex "+i,team="c"+(i/27),age=19+k%14,position=k==0||k==13?"GB":k<10?"DEF":k<20?"MIL":"ATT",positions=Pos(k),rating=48+(26-k)*1.1f+(i/27)%3,potential=75,value=300000+(26-k)*120000,wage=900+(26-k)*150,fitness=100,morale=75,
                attributes=new[]{new AttributeValue{key="shortPassing",value=65},new AttributeValue{key="sprintSpeed",value=65}}};}).ToArray()};
        int Day(int year,int month,int day)=>(int)(new DateTime(year,month,day)-Career.Epoch).TotalDays;
        Career MakeCareer(Database d,int year=2026,int month=6,int dayOfMonth=16){var k=new Career{club="c0"};k.lineup=Career.Select(d,k.club,k.tactic);k.EnsureWorld(d);k.world.year=year;k.life.day=Day(year,month,dayOfMonth);k.world.transferListings.Clear();k.world.listingDone.Clear();k.world.listingStats.Clear();return k;}
        [SetUp] public void Setup(){db=MakeDb();c=MakeCareer(db);}
        TransferListing Put(string player,bool loan,long asking=0,int minutes=0,long option=0)
        {
            var p=db.Find(player);var l=new TransferListing{player=player,club=p.team,window="2026-E",loan=loan,reason=loan?TransferListRules.ReasonYouth:TransferListRules.ReasonSurplus,listedDay=c.life.day,until=c.life.day+60,value=p.value,asking=asking,
                loanEndDay=loan?c.life.day+200:0,wagePercent=loan?50:0,minutes=minutes,optionFee=option};
            c.world.transferListings.Add(l);return l;
        }
        void PlayedMatches(int n){for(int i=0;i<n;i++)c.world.fixtures.Add(new Fixture{id="t"+i,league="fra.1",home="c0",away="c1",day=c.life.day-1-i,played=true});}

        [Test] public void BoardFiltersByKindPositionAgePriceAndLeague()
        {
            var gk=db.Squad("c1").First(p=>p.Goalkeeper);var mid=db.Squad("c5").First(p=>p.position=="MIL");var young=db.Squad("c2").OrderBy(p=>p.age).First();
            Put(gk.id,false,4000000);Put(mid.id,false,600000);Put(young.id,true,0,LoanClauses.Rotation);
            var counts=c.MarketBoardCounts();Assert.AreEqual(2,counts.sales);Assert.AreEqual(1,counts.loans);Assert.AreEqual(0,counts.mine);
            var f=new MarketBoardFilter();var rows=c.MarketBoard(db,f,50,out int total);Assert.AreEqual(2,total);Assert.AreEqual(gk.id,rows[0].player.id,"tri par prix décroissant");
            Assert.AreEqual("4.0 M€".Replace('.',','),rows[0].terms);
            f.group="Gardiens";Assert.AreEqual(1,c.MarketBoard(db,f,50,out total).Count);f.Reset();
            f.price="1 M€ et moins";Assert.AreEqual(mid.id,c.MarketBoard(db,f,50,out total).Single().player.id);f.Reset();
            f.league=MarketBoardFilter.MyLeague;Assert.AreEqual(gk.id,c.MarketBoard(db,f,50,out total).Single().player.id);f.league="fra.2";Assert.AreEqual(mid.id,c.MarketBoard(db,f,50,out total).Single().player.id);f.Reset();
            f.search="club 5";Assert.AreEqual(mid.id,c.MarketBoard(db,f,50,out total).Single().player.id);Assert.AreEqual(1,f.ActiveCount);f.Reset();
            f.kind=MarketBoardFilter.Loans;var loan=c.MarketBoard(db,f,50,out total).Single();Assert.AreEqual(young.id,loan.player.id);StringAssert.Contains("50 % du salaire",loan.terms);StringAssert.Contains("45 min",loan.terms);
            f.age="30 ans et plus";Assert.AreEqual(0,c.MarketBoard(db,f,50,out total).Count);
            f.Reset();f.kind=MarketBoardFilter.Sales;Assert.AreEqual(1,c.MarketBoard(db,f,1,out total).Count);Assert.AreEqual(2,total,"le total ignore la coupe");
            CollectionAssert.AreEquivalent(new[]{"fra.1","fra.2"},c.MarketBoardLeagues(db));
        }
        [Test] public void MovesListAiTransfersAndRunningLoans()
        {
            var sold=db.Squad("c5").First();c.world.aiTransfers.Add(new AiTransferRecord{player=sold.id,seller="c5",buyer="c6",year=c.world.year,day=c.life.day-3,fee=700000});
            c.world.aiTransfers.Add(new AiTransferRecord{player=db.Squad("c6").First().id,seller="c6",buyer="c7",year=c.world.year-1,fee=1});
            var lent=db.Squad("c1").Last();c.world.contracts.RemoveAll(e=>e.player==lent.id);c.world.contracts.Add(new Employment{player=lent.id,club="c2",parent="c1",until=c.life.day+800,loanUntil=c.life.day+150,terms=new MarketTerms{loanEndDay=c.life.day+150}});lent.team="c2";
            var all=c.MarketMoves(db,MarketBoardFilter.All,MarketBoardFilter.All,50,out int total);Assert.AreEqual(2,total,"la saison précédente n'est pas listée");
            Assert.IsTrue(all.Any(m=>m.player==sold.id&&!m.loan&&m.fee==700000&&m.from=="c5"&&m.to=="c6"));Assert.IsTrue(all.Any(m=>m.player==lent.id&&m.loan&&m.until==c.life.day+150));
            Assert.AreEqual(1,c.MarketMoves(db,MarketBoardFilter.All,"Prêts",50,out total).Count);
            Assert.AreEqual(lent.id,c.MarketMoves(db,MarketBoardFilter.MyLeague,MarketBoardFilter.All,50,out total).Single().player);
            Assert.AreEqual(0,c.MarketMoves(db,MarketBoardFilter.MyClub,MarketBoardFilter.All,50,out total).Count);
        }
        [Test] public void ListedLoanIsGrantedOnItsPostedTermsAndCarriesClauseAndRecall()
        {
            c.life.cash=500000000;var target=db.Squad("c5").OrderBy(p=>p.rating).Skip(3).First();target.age=20;
            c.world.contracts.RemoveAll(e=>e.player==target.id);c.world.contracts.Add(new Employment{player=target.id,club="c5",until=c.life.day+900,wage=target.wage});
            var l=Put(target.id,true,0,LoanClauses.Rotation);
            c.RequestListedLoan(db,target.id);var offer=c.world.offers.Last(o=>o.player==target.id);Assert.IsTrue(offer.loan);Assert.AreEqual(50,offer.terms.loanWagePercent);
            ManagementTestKit.Days(c,db,2);Assert.AreEqual("accepted",offer.status,"les conditions affichées sont acceptées sans surcoût");Assert.AreEqual(0,offer.fee);
            c.SignTransfer(db,target.id);var e2=c.world.contracts.First(e=>e.player==target.id);
            Assert.AreEqual("c0",target.team);Assert.AreEqual("c5",e2.parent);Assert.AreEqual(LoanClauses.Rotation,e2.terms.minutesClause);Assert.IsTrue(e2.terms.recall);
            Assert.AreEqual(2,l.status);Assert.AreEqual("c0",l.buyer);Assert.IsNull(c.ListingFor(target.id));
            Assert.IsTrue(c.LoanBook(db).Any(r=>r.incoming&&r.player.id==target.id&&r.clause.StartsWith("Rotation")));
        }
        [Test] public void ListedSalePriceCapsWhatTheSellerAsksFromTheManagedClub()
        {
            Assert.IsTrue(Career.ListedLoanTermsMet(new TransferListing{loan=true,wagePercent=50,loanEndDay=300,value=1000000},new MarketTerms{loanWagePercent=50,loanEndDay=300}));
            Assert.IsFalse(Career.ListedLoanTermsMet(new TransferListing{loan=true,wagePercent=50,loanEndDay=300,value=1000000},new MarketTerms{loanWagePercent=40,loanEndDay=300}),"part de salaire inférieure");
            Assert.IsFalse(Career.ListedLoanTermsMet(new TransferListing{loan=true,wagePercent=50,loanEndDay=300,value=1000000},new MarketTerms{loanWagePercent=50,loanEndDay=300,optionFee=500000}),"option sous la valeur");
            Assert.IsFalse(Career.ListedLoanTermsMet(new TransferListing{loan=true,wagePercent=50,loanEndDay=300,obligationFee=900000},new MarketTerms{loanWagePercent=50,loanEndDay=300}),"obligation retirée");
            Assert.Throws<ArgumentException>(()=>c.ProposeTransfer(db,db.Squad("c5").First().id,0,1000,1,"rotation",true,terms:new MarketTerms{loanWagePercent=50,loanEndDay=c.life.day+100,minutesClause=30}),"clause de temps de jeu inconnue");
        }
        [Test] public void BorrowedPlayerLeftOutIsWarnedThenRecalledInJanuary()
        {
            c=MakeCareer(db,2026,12,1);var p=db.Squad("c5").Last();c.world.contracts.RemoveAll(e=>e.player==p.id);p.team="c0";c.life.players.Add(new PlayerLife{id=p.id});
            var loan=new Employment{player=p.id,club="c0",parent="c5",until=c.life.day+900,joined=c.life.day-60,loanUntil=c.life.day+190,terms=new MarketTerms{loanEndDay=c.life.day+190,minutesClause=LoanClauses.Rotation,recall=true}};c.world.contracts.Add(loan);
            PlayedMatches(5);c.LoanClauseDayForTests(db);Assert.AreEqual(0,loan.clauseWarnDay,"pas de jugement avant huit matchs");
            PlayedMatches(12);int mails=c.life.messages.Count;c.LoanClauseDayForTests(db);
            Assert.AreEqual(c.life.day,loan.clauseWarnDay);Assert.AreEqual(mails+1,c.life.messages.Count);StringAssert.Contains("Temps de jeu",c.life.messages.Last().subject);
            var status=c.BorrowedClauseStatus(loan);Assert.IsFalse(status.respected);Assert.AreEqual(12,status.matches);Assert.AreEqual(4,status.required);
            Assert.AreEqual(5,LoanClauses.RequiredMatches(LoanClauses.Rotation,13));Assert.AreEqual(6,LoanClauses.RequiredMatches(LoanClauses.Starter,12));Assert.AreEqual(7,LoanClauses.RequiredMatches(LoanClauses.Starter,13));Assert.AreEqual(0,LoanClauses.RequiredMatches(0,20));
            c.LoanClauseDayForTests(db);Assert.AreEqual(mails+1,c.life.messages.Count,"un seul avertissement");
            c.life.day=Day(2027,1,5);c.LoanClauseDayForTests(db);
            Assert.IsTrue(loan.clauseBreached);Assert.AreEqual(c.life.day,loan.loanUntil,"le prêteur met fin au prêt");StringAssert.Contains("Rappel",c.life.messages.Last().subject);
        }
        [Test] public void BorrowedPlayerWhoPlaysKeepsHisLoan()
        {
            c=MakeCareer(db,2026,12,1);var p=db.Squad("c5").Last();c.world.contracts.RemoveAll(e=>e.player==p.id);p.team="c0";c.life.players.Add(new PlayerLife{id=p.id,appearances=6});
            var loan=new Employment{player=p.id,club="c0",parent="c5",until=c.life.day+900,joined=c.life.day-60,loanUntil=c.life.day+190,terms=new MarketTerms{loanEndDay=c.life.day+190,minutesClause=LoanClauses.Rotation,recall=true}};c.world.contracts.Add(loan);
            PlayedMatches(12);int mails=c.life.messages.Count;c.LoanClauseDayForTests(db);c.life.day=Day(2027,1,5);c.LoanClauseDayForTests(db);
            Assert.AreEqual(0,loan.clauseWarnDay);Assert.IsFalse(loan.clauseBreached);Assert.AreEqual(mails,c.life.messages.Count);Assert.Greater(loan.loanUntil,c.life.day);
        }
        [Test] public void HostClubThatBenchesALoaneePaysTheWholeWageAndRecallOpens()
        {
            var p=db.Squad("c0").Last();c.world.contracts.RemoveAll(e=>e.player==p.id);p.team="c5";
            var loan=new Employment{player=p.id,club="c5",parent="c0",until=c.life.day+900,loanUntil=c.life.day+190,terms=new MarketTerms{loanEndDay=c.life.day+190,loanWagePercent=50,minutesClause=LoanClauses.Rotation}};c.world.contracts.Add(loan);
            c.OutgoingLoanClauseReviewForTests(db,loan,p,20,3);Assert.IsFalse(loan.clauseBreached);Assert.AreEqual(50,loan.terms.loanWagePercent);
            c.OutgoingLoanClauseReviewForTests(db,loan,p,70,2);Assert.AreEqual(1,loan.clauseShort,"des matchs joués effacent une partie du retard");
            c.OutgoingLoanClauseReviewForTests(db,loan,p,20,3);
            Assert.IsTrue(loan.clauseBreached);Assert.AreEqual(100,loan.terms.loanWagePercent);Assert.IsTrue(loan.terms.recall);Assert.IsTrue(c.LoanRecallAllowed(loan),"mercato d'été ouvert");
            StringAssert.Contains("non respectée",c.life.messages.Last().subject);Assert.IsTrue(c.LoanBook(db).Single(r=>!r.incoming).clauseBroken);
        }
        [Test] public void AiLenderRecallsItsPlayerWhenALineFallsToItsMinimum()
        {
            int Run(bool shortLine)
            {
                db=MakeDb();c=MakeCareer(db,2027,1,2);var lent=db.Squad("c1").Where(p=>p.position=="ATT").Last();c.world.contracts.RemoveAll(e=>e.player==lent.id);lent.team="c6";
                var loan=new Employment{player=lent.id,club="c6",parent="c1",until=c.life.day+900,loanUntil=c.life.day+160,terms=new MarketTerms{loanEndDay=c.life.day+160,recall=true,minutesClause=LoanClauses.Rotation},parentConditions=new LoanContractConditions{source=Career.ListingLoanSource}};c.world.contracts.Add(loan);
                if(shortLine)foreach(var p in db.Squad("c1").Where(p=>p.position=="ATT").Skip(Career.AiMinForwards))p.team="free";
                int recalled=0;c.listingEvent=(kind,l)=>{if(kind=="recalled")recalled++;};
                for(int d=2;d<=6;d++){c.life.day=Day(2027,1,d);c.LoanClauseDayForTests(db);}
                Assert.AreEqual(recalled==1,loan.loanUntil<=c.life.day);return recalled;
            }
            Assert.AreEqual(0,Run(false),"le prêteur a assez d'attaquants");
            Assert.AreEqual(1,Run(true),"le prêteur est tombé au minimum d'attaquants");
        }
        [Test] public void OlderSaveWithoutClauseFieldsLoadsAndRuns()
        {
            c.ListingStageForTests(db,"2026-E/open");Assert.Greater(c.world.transferListings.Count,0);
            var lent=db.Squad("c1").Last();c.world.contracts.RemoveAll(e=>e.player==lent.id);c.world.contracts.Add(new Employment{player=lent.id,club="c0",parent="c1",until=c.life.day+800,loanUntil=c.life.day+150,terms=new MarketTerms{loanEndDay=c.life.day+150}});lent.team="c0";
            string json=UnityEngine.JsonUtility.ToJson(c.world);
            foreach(var field in new[]{"minutes","minutesClause","clauseShort","clauseWarnDay","recalled","day"})json=System.Text.RegularExpressions.Regex.Replace(json,"\""+field+"\":-?\\d+,?","");
            json=System.Text.RegularExpressions.Regex.Replace(json,"\"clauseBreached\":(true|false),?","").Replace(",}","}");
            StringAssert.DoesNotContain("minutesClause",json);StringAssert.DoesNotContain("clauseBreached",json);
            c.world=UnityEngine.JsonUtility.FromJson<CareerWorld>(json);
            Assert.Greater(c.world.transferListings.Count,0);Assert.AreEqual(0,c.world.transferListings[0].minutes);
            Assert.DoesNotThrow(()=>{c.TransferListDayForTests(db);c.MarketBoard(db,new MarketBoardFilter{kind=MarketBoardFilter.All},50,out _);c.MarketMoves(db,MarketBoardFilter.All,MarketBoardFilter.All,50,out _);});
            Assert.IsTrue(c.LoanBook(db).Any(r=>r.incoming&&r.clause=="Aucune clause de temps de jeu"));
            var any=c.world.transferListings.FirstOrDefault(l=>l.loan&&l.Active);if(any!=null)StringAssert.DoesNotContain("min par match",c.ListingLabel(any.player));
        }
    }
}
