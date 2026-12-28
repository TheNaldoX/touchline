using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Centre des données, section Marché : ressemblance, comparateur, pépites, affaires, besoins, ventes ; historique sans double compte.
    public class RecruitmentDeskTests
    {
        Database db;Career c;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);}

        void Simulate(int rounds=6)
        {
            int id=0;foreach(var home in new[]{"c1","c2","c3"})foreach(var away in new[]{"c1","c2","c3"})if(home!=away)for(int r=0;r<rounds;r++){
                var f=new Fixture{id="rd"+id++,league="fra.1",home=home,away=away,day=1};c.world.fixtures.Add(f);c.SimulateFixture(db,f);}
        }
        static MarketPlayer M(string id,string group,int age,float adjusted,long value,long price,int contractDays=900,bool listed=false)=>
            new MarketPlayer{id=id,name=id,club="x",group=group,age=age,adjusted=adjusted,note=adjusted,value=value,price=price,contractDays=contractDays,listed=listed,minutes=900};

        [Test] public void PastSeasonOfTheManagedClubIsCountedOnce()
        {
            int year=c.world.year;
            c.playerStats.Add(new PlayerStatLine{id="p3",name="Joueur 3",club="c0",group="DF",season=year,apps=10,minutes=900,goals=4,assists=2,tackles=30,ratingSum=70});
            c.AiSeasonEndForTests(db);
            Assert.IsTrue(c.world.aiDepth.statArchive.Any(r=>r.Contains("|p3|")),"la ligne du club géré est bien archivée");
            var history=c.AnyPlayerStatHistory("p3");
            Assert.AreEqual(1,history.Count);Assert.AreEqual(10,history[0].apps);Assert.AreEqual(900,history[0].minutes);Assert.AreEqual(4,history[0].goals);Assert.AreEqual(2,history[0].assists);
            Assert.AreEqual(30,history[0].tackles);Assert.AreEqual(7f,history[0].Rating,1e-3f);
        }
        [Test] public void MatchesPlayedBeforeTakingTheClubStayInTheHistory()
        {
            int year=c.world.year;
            c.AiAddLinesForTests(db,Enumerable.Range(0,5).Select(_=>new PlayerMatchLine{id="p3",minutes=90,goals=1,rating=7}),"c0",false);
            c.playerStats.Add(new PlayerStatLine{id="p3",name="Joueur 3",club="c0",group="DF",season=year,apps=10,minutes=900,goals=4,tackles=30,ratingSum=70});
            c.AiSeasonEndForTests(db);
            var history=c.AnyPlayerStatHistory("p3");
            Assert.AreEqual(1,history.Count);Assert.AreEqual(15,history[0].apps);Assert.AreEqual(9,history[0].goals);Assert.AreEqual(1350,history[0].minutes);Assert.AreEqual(30,history[0].tackles);
        }

        [Test] public void SimilarPlayersCarryAScoreFromTheirRankDistance()
        {
            Assert.AreEqual(100f,ScoutFinder.Similarity(0));Assert.AreEqual(88f,ScoutFinder.Similarity(12));Assert.AreEqual(0f,ScoutFinder.Similarity(140));
            Simulate();var players=c.ScoutPlayers(db,false);var me=players.Where(p=>p.group=="FW").OrderByDescending(p=>p.Minutes).First();
            var report=ScoutFinder.Build(players,me,new ScoutQuery{minMinutes=ScoutFinder.MinSampleMinutes});
            Assert.Greater(report.similar.Count,0);Assert.LessOrEqual(report.similar.Count,ScoutFinder.SimilarCount);
            CollectionAssert.AreEqual(report.similar.Take(ScoutFinder.PickCount).Select(x=>x.player.id),report.picks.Select(x=>x.player.id));
            for(int i=0;i<report.similar.Count;i++){
                var s=report.similar[i];Assert.That(s.similarity,Is.InRange(0f,100f));Assert.AreEqual(ScoutFinder.Similarity(s.distance),s.similarity);
                if(i>0)Assert.GreaterOrEqual(report.similar[i-1].similarity,s.similarity);
            }
        }
        [Test] public void ComparatorRanksUpToThreePlayersOfTheSamePosition()
        {
            Simulate();var players=c.ScoutPlayers(db,false);
            var forwards=players.Where(p=>p.group=="FW"&&p.Minutes>=ScoutFinder.MinSampleMinutes).Take(4).Select(p=>p.id).ToList();
            var keeper=players.First(p=>p.group=="GK"&&p.Minutes>=ScoutFinder.MinSampleMinutes).id;
            Assert.GreaterOrEqual(forwards.Count,3);
            var cmp=ScoutFinder.Compare(players,new[]{forwards[0],keeper,forwards[1],forwards[2],forwards[3]});
            Assert.AreEqual("FW",cmp.group);Assert.AreEqual(2,cmp.players.Count,"le gardien est écarté, trois identifiants au plus sont lus");
            cmp=ScoutFinder.Compare(players,forwards);
            Assert.AreEqual(ScoutFinder.CompareMax,cmp.players.Count);Assert.AreEqual(cmp.players.Count,cmp.ranks.Count);
            foreach(var r in cmp.ranks){Assert.AreEqual(cmp.axes.Length,r.Length);foreach(var v in r)Assert.That(v,Is.InRange(0f,100f));}
            Assert.AreEqual(0,ScoutFinder.Compare(players,new[]{"inconnu"}).players.Count);
        }

        [Test] public void GemsAreUnder21AndOutperformTheirValue()
        {
            var pool=new List<MarketPlayer>{M("jeune",  "MF",19,7.4f,1000000,1000000),M("cher","MF",19,7.5f,90000000,90000000),M("adulte","MF",26,7.3f,1200000,1200000),
                M("m1","MF",27,6.2f,20000000,20000000),M("m2","MF",28,6.4f,30000000,30000000),M("m3","MF",29,6.0f,40000000,40000000),M("m4","MF",30,6.6f,50000000,50000000)};
            RecruitmentDesk.RankPool(pool);
            var gems=RecruitmentDesk.Gems(pool);
            CollectionAssert.AreEqual(new[]{"jeune"},gems.Select(g=>g.id));Assert.GreaterOrEqual(gems[0].Gap,PlayerAnalytics.ValueGapGood);
        }
        [Test] public void BargainsNeedAReasonAndADecentOutput()
        {
            var pool=new List<MarketPlayer>{M("liste","FW",27,7.2f,10000000,6000000,900,true),M("contrat","FW",28,7.3f,10000000,5000000,200),M("souscote","FW",25,7.6f,2000000,2000000),
                M("faible","FW",27,5.5f,8000000,3000000,100),M("normal","FW",27,6.9f,30000000,30000000),M("star","FW",27,7.1f,60000000,60000000),M("jeune","FW",19,7.5f,1000000,1000000)};
            RecruitmentDesk.RankPool(pool);
            var all=RecruitmentDesk.Bargains(pool);
            CollectionAssert.AreEquivalent(new[]{"liste","contrat","souscote"},all.Select(b=>b.player.id));
            Assert.AreEqual("listed",all.First(b=>b.player.id=="liste").kind);Assert.AreEqual("contract",all.First(b=>b.player.id=="contrat").kind);Assert.AreEqual("under",all.First(b=>b.player.id=="souscote").kind);
            CollectionAssert.AreEqual(new[]{"contrat"},RecruitmentDesk.Bargains(pool,"contract").Select(b=>b.player.id));
            Assert.IsTrue(RecruitmentDesk.Bargains(pool,"",5500000).All(b=>b.player.price<=5500000));
            for(int i=1;i<all.Count;i++)Assert.GreaterOrEqual(all[i-1].player.Deal,all[i].player.Deal);
            pool.First(p=>p.id=="souscote").levelRatio=.6f;   // championnat bien plus faible
            Assert.IsFalse(RecruitmentDesk.Bargains(pool,"",0,RecruitmentDesk.CloseLevelRatio).Any(b=>b.player.id=="souscote"));Assert.IsTrue(RecruitmentDesk.Bargains(pool).Any(b=>b.player.id=="souscote"));
            Assert.AreEqual("500 k€",ScoutFinder.Money(500000));Assert.AreEqual("25 k€",ScoutFinder.Money(25000));Assert.AreEqual("n.d.",ScoutFinder.Money(0));
        }
        [Test] public void EstimatedPriceFollowsTheListingRule()
        {
            Assert.AreEqual(TransferListRules.AskingPrice(10000000,27,400,5000,false,0),RecruitmentDesk.EstimatedPrice(10000000,27,400,5000));
            Assert.AreEqual(0,RecruitmentDesk.EstimatedPrice(0,27,400,5000));
            Assert.Less(RecruitmentDesk.EstimatedPrice(10000000,27,100,5000),RecruitmentDesk.EstimatedPrice(10000000,27,900,5000));
        }

        [Test] public void SaleAdviceComesFromContractAndAge()
        {
            PlayerData P(int age)=>new PlayerData{id="s",name="S",position="MIL",age=age,value=10000000,wage=5000,rating=70};
            Assert.IsNull(RecruitmentDesk.Sale(P(27),1100),"contrat long, âge stable : rien à signaler");
            var expire=RecruitmentDesk.Sale(P(27),300);Assert.AreEqual("expire",expire.kind);Assert.AreEqual(0,expire.priceNext);Assert.Greater(expire.priceNow,0);
            var extend=RecruitmentDesk.Sale(P(24),500);Assert.AreEqual("extend",extend.kind);Assert.IsTrue(extend.contractCause);Assert.IsFalse(extend.ageCause);
            var sell=RecruitmentDesk.Sale(P(32),800);Assert.AreEqual("sell",sell.kind);Assert.IsTrue(sell.ageCause);Assert.GreaterOrEqual(sell.DropShare,RecruitmentDesk.SaleDropShare);
            Assert.AreEqual(RecruitmentDesk.EstimatedPrice(10000000,33,800-365,5000),sell.priceNext);
            var decline=RecruitmentDesk.Sale(P(31),1500);Assert.AreEqual("decline",decline.kind);
            Assert.IsNull(RecruitmentDesk.Sale(P(27),-1),"contrat inconnu ou prêt : pas de conseil");
            var noValue=P(33);noValue.value=0;Assert.IsNull(RecruitmentDesk.Sale(noValue,800));
        }

        [Test] public void NeedsFlagAgeingLinesAndOfferLeadsWithinBudget()
        {
            var squad=db.Squad("c0");var rivals=new[]{"c1","c2","c3"}.Select(id=>(IList<PlayerData>)db.Squad(id)).ToList();
            foreach(var p in rivals.SelectMany(s=>s).Where(p=>p.position=="MIL"))p.rating=75;   // milieux adverses meilleurs
            var pool=new List<MarketPlayer>{M("a","FW",24,7.2f,4000000,4000000),M("b","FW",25,7.0f,9000000,9000000),M("vieux","FW",31,7.9f,1000000,1000000),M("fin","FW",26,6.8f,9000000,9000000,100),M("mil","MF",24,7.0f,2000000,2000000)};
            var needs=RecruitmentDesk.Needs(squad,_=>900,rivals,pool,5000000,_=>0f);
            Assert.AreEqual(4,needs.Count);
            var fw=needs.First(n=>n.group=="FW");Assert.IsTrue(fw.ageing);Assert.AreEqual(fw.slots,fw.oldStarters);Assert.AreEqual(32f,fw.starterAge);
            CollectionAssert.AreEqual(new[]{"a"},fw.leads.Select(l=>l.id),"dans le budget, 29 ans au plus");Assert.IsFalse(fw.freeLeads);
            var mf=needs.First(n=>n.group=="MF");Assert.IsTrue(mf.weak);Assert.AreEqual(4,mf.rank);Assert.AreEqual(4,mf.clubs);CollectionAssert.AreEqual(new[]{"mil"},mf.leads.Select(l=>l.id));
            var gk=needs.First(n=>n.group=="GK");Assert.AreEqual(0,gk.priority);Assert.AreEqual(0,gk.leads.Count);
            for(int i=1;i<needs.Count;i++)Assert.GreaterOrEqual(needs[i-1].priority,needs[i].priority);
            // Sans budget : seules les fins de contrat sont proposées, et c'est signalé.
            var broke=RecruitmentDesk.Needs(squad,_=>900,rivals,pool,0,_=>0f).First(n=>n.group=="FW");
            CollectionAssert.AreEqual(new[]{"fin"},broke.leads.Select(l=>l.id));Assert.IsTrue(broke.freeLeads);
            // Une piste doit faire mieux que la note de saison des titulaires.
            pool.First(p=>p.id=="a").levelRatio=.5f;Assert.AreEqual(0,RecruitmentDesk.Needs(squad,_=>900,rivals,pool,5000000,_=>0f).First(n=>n.group=="FW").leads.Count(l=>l.id=="a"),"championnat trop faible");pool.First(p=>p.id=="a").levelRatio=1;
            var strict=RecruitmentDesk.Needs(squad,_=>900,rivals,pool,5000000,_=>7.5f).First(n=>n.group=="FW");Assert.AreEqual(0,strict.leads.Count(l=>l.id=="a"));
        }

        [Test] public void MarketPoolUsesTheCareerData()
        {
            Simulate();var pool=c.MarketPool(db,ScoutFinder.MinSampleMinutes);
            Assert.Greater(pool.Count,20);
            foreach(var p in pool){
                Assert.AreNotEqual("c0",p.club);Assert.That(p.ratingPct,Is.InRange(0f,100f));Assert.That(p.valuePct,Is.InRange(0f,100f));Assert.Greater(p.price,0);
                Assert.GreaterOrEqual(p.contractDays,0,"contrat connu : "+p.id);Assert.IsNotNull(p.line);
                Assert.AreEqual(RecruitmentDesk.EstimatedPrice(p.value,p.age,p.contractDays,p.wage),p.price);
            }
            var before=c.world.contracts.Count;var sales=c.SaleAdvices(db);var needs=c.SquadNeeds(db,pool);
            Assert.AreEqual(before,c.world.contracts.Count,"la lecture ne crée aucun contrat");
            Assert.AreEqual(4,needs.Count);Assert.IsTrue(sales.All(s=>db.Find(s.id).team=="c0"));
        }
    }
}
