using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Échanges de joueurs : complément en argent affiché, offre d'un club de l'IA avec un joueur en contrepartie, échange entre clubs de l'IA.
    public sealed class ExchangeMarketTests
    {
        Database db;Career c;
        static string[] Pos(int i)=>new[]{i==0||i==13?"GK":i<10?"CB":i<20?"CM":"ST"};
        Database MakeDb()=>new Database{leagues=new[]{new LeagueData{id="fra.1",name="L1"},new LeagueData{id="fra.2",name="L2",tier=2}},
            clubs=Enumerable.Range(0,8).Select(i=>new ClubData{id="c"+i,name="Club "+i,league=i<4?"fra.1":"fra.2",playable=true,annualRevenue=40000000+i*2000000}).ToArray(),
            players=Enumerable.Range(0,8*27).Select(i=>{int k=i%27;return new PlayerData{id="p"+i,name="Alex "+i,team="c"+(i/27),age=19+k%12,position=k==0||k==13?"GB":k<10?"DEF":k<20?"MIL":"ATT",positions=Pos(k),rating=48+(26-k)*1.1f+(i/27)%3,potential=75,value=300000+(26-k)*120000,wage=900+(26-k)*150,fitness=100,morale=75,
                attributes=new[]{new AttributeValue{key="shortPassing",value=65},new AttributeValue{key="sprintSpeed",value=65}}};}).ToArray()};
        Career MakeCareer(Database d){var k=new Career{club="c0"};k.lineup=Career.Select(d,k.club,k.tactic);k.EnsureWorld(d);k.world.year=2026;k.life.day=(int)(new DateTime(2026,7,1)-Career.Epoch).TotalDays;k.world.transferListings.Clear();k.world.listingDone.Clear();k.world.listingStats.Clear();return k;}
        [SetUp] public void Setup(){db=MakeDb();c=MakeCareer(db);c.TransferListDayForTests(db);foreach(var a in c.world.aiAccounts)a.cash=60000000;c.life.cash=50000000;}
        TransferListing List(PlayerData p,long asking,bool human=false){var l=new TransferListing{player=p.id,club=p.team,window="2026-E",reason=human?TransferListRules.ReasonHuman:TransferListRules.ReasonSurplus,human=human,listedDay=c.life.day,lastCutDay=c.life.day,until=c.life.day+50,value=p.value,asking=asking};c.world.transferListings.Add(l);return l;}
        PlayerData Mid(string club,int skip=6)=>db.Squad(club).Where(p=>p.position=="MIL").Skip(skip).First();
        PlayerData Forward(string club)=>db.Squad(club).Where(p=>p.position=="ATT").First();

        [Test] public void ComplementFollowsTheListedPriceAndTheCreditOfTheGivenPlayer()
        {
            var target=Mid("c5",2);var given=db.Squad("c0").OrderByDescending(p=>p.rating).First();
            Assert.AreEqual((long)(target.value*1.05f),c.ExpectedTransferFee(db,target));
            List(target,target.value/2);Assert.AreEqual(target.value/2,c.ExpectedTransferFee(db,target),"le prix affiché plafonne la demande");
            Assert.IsTrue(c.ExchangeAcceptable(db,given,"c5"));long credit=(long)(given.value*Career.ExchangeValueShare);
            Assert.AreEqual(Math.Max(0,target.value/2-credit),c.ExchangeComplement(db,target,given));
            var candidates=c.ExchangeCandidates(db,target.id,5);Assert.AreEqual(5,candidates.Count);Assert.AreEqual(given.id,candidates[0].id,"les plus chers d'abord");
            Assert.AreEqual(0,c.ExchangeCandidates(db,db.Squad("c0").First().id,5).Count,"pas d'échange pour un joueur du club");
        }
        [Test] public void AiClubOffersOneOfItsPlayersPlusCashForAListedPlayerAndTheSwapIsSigned()
        {
            foreach(var p in db.Squad("c0"))p.rating-=12;
            var sold=Mid("c0");sold.rating=82;sold.value=200000;var listing=List(sold,200000,true);
            foreach(var p in db.players.Where(p=>p.team!="c0"&&p.position=="ATT"))p.value=150000;
            c.ProposeSaleExchangeForTests(db,sold.id);
            var offer=c.world.offers.Last(o=>o.player==sold.id);Assert.AreEqual("sale",offer.status);Assert.IsFalse(string.IsNullOrEmpty(offer.exchange));
            var given=db.Find(offer.exchange);string buyer=offer.seller;Assert.AreEqual(buyer,given.team);Assert.AreNotEqual("MIL",given.position,"un autre poste que celui recherché");
            Assert.AreEqual(listing.asking,offer.fee+offer.exchangeCredit,"argent et joueur font le prix demandé");Assert.AreEqual((long)(given.value*Career.ExchangeValueShare),offer.exchangeCredit);Assert.Greater(offer.fee,0);
            StringAssert.Contains("échange",c.life.messages.Last().subject);
            long cash=c.life.cash;int size=db.Squad("c0").Count;c.AcceptSale(db,offer);
            Assert.AreEqual(buyer,sold.team);Assert.AreEqual("c0",given.team);Assert.AreEqual(cash+offer.fee,c.life.cash);Assert.AreEqual(size,db.Squad("c0").Count);
            Assert.IsTrue(c.life.players.Any(x=>x.id==given.id));Assert.IsFalse(c.life.players.Any(x=>x.id==sold.id));
            var contract=c.world.contracts.First(e=>e.player==given.id);Assert.AreEqual("c0",contract.club);Assert.Greater(contract.until,c.life.day+300);
            var move=c.MarketMoves(db,MarketBoardFilter.MyClub,"Transferts",20,out _).First(m=>m.player==sold.id);Assert.AreEqual(given.name,move.swap);
        }
        [Test] public void ManagedClubCanAskForCashInsteadOfTheExchange()
        {
            foreach(var p in db.Squad("c0"))p.rating-=12;
            var sold=Mid("c0");sold.rating=82;sold.value=200000;List(sold,200000,true);
            foreach(var p in db.players.Where(p=>p.team!="c0"&&p.position=="ATT"))p.value=150000;
            c.ProposeSaleExchangeForTests(db,sold.id);var offer=c.world.offers.Last(o=>o.player==sold.id);string given=offer.exchange;long total=offer.fee+offer.exchangeCredit;
            c.RequestCashSale(db,offer);Assert.IsNull(offer.exchange);Assert.AreEqual(total,offer.fee);Assert.AreEqual(0,offer.exchangeCredit);
            Assert.Throws<InvalidOperationException>(()=>c.RequestCashSale(db,offer));
            string buyer=offer.seller;c.AcceptSale(db,offer);Assert.AreEqual(buyer,db.Find(given).team,"le joueur proposé reste chez l'acheteur");
            // Acheteur sans argent : l'échange est sa seule proposition.
            var second=Mid("c0",5);second.rating=83;second.value=200000;List(second,200000,true);c.ProposeSaleExchangeForTests(db,second.id);
            var o2=c.world.offers.Last(o=>o.player==second.id);c.world.aiAccounts.First(a=>a.club==o2.seller).cash=0;
            var error=Assert.Throws<InvalidOperationException>(()=>c.RequestCashSale(db,o2));StringAssert.Contains("seule proposition",error.Message);Assert.IsNotNull(o2.exchange);
        }
        [Test] public void ExchangeFallsThroughWhenTheOfferedPlayerLeft()
        {
            foreach(var p in db.Squad("c0"))p.rating-=12;
            var sold=Mid("c0");sold.rating=82;sold.value=200000;List(sold,200000,true);
            foreach(var p in db.players.Where(p=>p.team!="c0"&&p.position=="ATT"))p.value=150000;
            c.ProposeSaleExchangeForTests(db,sold.id);var offer=c.world.offers.Last(o=>o.player==sold.id);db.Find(offer.exchange).team="c7"==offer.seller?"c6":"c7";
            Assert.Throws<InvalidOperationException>(()=>c.AcceptSale(db,offer));Assert.AreEqual("c0",sold.team,"rien n'est signé");
        }
        [Test] public void TwoAiClubsSwapListedPlayersTheyEachNeed()
        {
            // c1 manque d'attaquants, c5 manque de milieux : chacun a listé le joueur que l'autre recherche.
            foreach(var p in db.Squad("c1").Where(p=>p.position=="ATT").Skip(2))p.team="free";
            foreach(var p in db.Squad("c5").Where(p=>p.position=="MIL").Skip(4))p.team="free";
            var mid=Mid("c1",3);mid.rating=70;var forward=Forward("c5");forward.rating=70;
            var l1=List(mid,2000000);var l2=List(forward,1700000);
            long cash1=c.world.aiAccounts.First(a=>a.club=="c1").cash,cash5=c.world.aiAccounts.First(a=>a.club=="c5").cash;int s1=db.Squad("c1").Count,s5=db.Squad("c5").Count;
            int swaps=0;c.listingEvent=(kind,l)=>{if(kind=="swap")swaps++;};
            Assert.IsTrue(c.SwapListingForTests(db,mid.id));
            Assert.AreEqual("c5",mid.team);Assert.AreEqual("c1",forward.team);Assert.AreEqual(1,swaps);Assert.AreEqual(1,l1.status);Assert.AreEqual(1,l2.status);
            Assert.AreEqual(s1,db.Squad("c1").Count);Assert.AreEqual(s5,db.Squad("c5").Count);
            var records=c.world.aiTransfers.Where(t=>t.swap!=null).ToList();Assert.AreEqual(2,records.Count);Assert.AreEqual(forward.id,records.First(t=>t.player==mid.id).swap);
            long agents=records.Sum(t=>t.agentFee);long now1=c.world.aiAccounts.First(a=>a.club=="c1").cash,now5=c.world.aiAccounts.First(a=>a.club=="c5").cash;
            Assert.AreEqual(cash1+cash5-agents,now1+now5,"seuls les honoraires d'agent sortent des deux clubs");
            Assert.AreEqual(300000,(now1-cash1)+records.First(t=>t.player==forward.id).agentFee,"c1 reçoit le complément (2,0 M€ contre 1,7 M€)");
            Assert.AreEqual(forward.name,c.MarketMoves(db,MarketBoardFilter.All,"Transferts",20,out _).First(m=>m.player==mid.id).swap);
        }
        [Test] public void NoSwapWhenTheComplementIsTooLargeOrNeedsAreNotMutual()
        {
            foreach(var p in db.Squad("c1").Where(p=>p.position=="ATT").Skip(2))p.team="free";
            foreach(var p in db.Squad("c5").Where(p=>p.position=="MIL").Skip(4))p.team="free";
            var mid=Mid("c1",3);mid.rating=70;var forward=Forward("c5");forward.rating=70;
            List(mid,2000000);var cheap=List(forward,300000);
            Assert.IsFalse(c.SwapListingForTests(db,mid.id),"complément au-delà de 60 % du prix");
            cheap.asking=1800000;foreach(var p in db.players.Where(p=>p.team=="free"&&p.position=="ATT"))p.team="c1";forward.rating=50;
            Assert.IsFalse(c.SwapListingForTests(db,mid.id),"c1 a retrouvé ses attaquants et celui-ci n'entre pas dans son onze");Assert.AreEqual("c1",mid.team);
        }
        [Test] public void OlderSaveWithoutExchangeFieldsLoads()
        {
            c.world.offers.Add(new TransferOffer{player=Mid("c0").id,seller="c5",destination="c0",fee=1000,status="sale",due=c.life.day+3});
            c.world.aiTransfers.Add(new AiTransferRecord{player=Mid("c5").id,seller="c5",buyer="c6",year=c.world.year,fee=5});
            string json=UnityEngine.JsonUtility.ToJson(c.world);
            json=System.Text.RegularExpressions.Regex.Replace(json,"\"(swap|exchange)\":\"[^\"]*\",?","");json=System.Text.RegularExpressions.Regex.Replace(json,"\"(exchangeCredit|swaps)\":-?\\d+,?","").Replace(",}","}");
            StringAssert.DoesNotContain("exchangeCredit",json);StringAssert.DoesNotContain("\"swap\"",json);
            c.world=UnityEngine.JsonUtility.FromJson<CareerWorld>(json);
            var offer=c.world.offers.Last();Assert.IsTrue(string.IsNullOrEmpty(offer.exchange));Assert.AreEqual(0,offer.exchangeCredit);
            Assert.DoesNotThrow(()=>{c.MarketMoves(db,MarketBoardFilter.All,MarketBoardFilter.All,20,out _);c.TransferListDayForTests(db);});
            Assert.IsNull(c.MarketMoves(db,MarketBoardFilter.All,"Transferts",20,out _).First().swap);
        }
    }
}
