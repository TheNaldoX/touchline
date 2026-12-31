using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Demandes des joueurs selon leur personnalité, promesses de place de titulaire et de départ, parole du manager, suites d'une rupture.
    public class PlayerDemandTests
    {
        Database db;Career c;
        [SetUp] public void Setup()
        {
            db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureManagement();c.EnsureStories();c.life.players.ForEach(p=>p.lastTalk=-100);
            ManagementTestKit.Days(c,db,1);
        }
        string Player(string personality,Func<PlayerData,bool> extra=null)=>c.life.players.Select(p=>db.Find(p.id)).First(d=>d.team==c.club&&!d.Goalkeeper&&c.CareerPersonality(d.id)==personality&&(extra==null||extra(d))).id;
        void Matches(int n){c.life.matches+=n;for(int i=0;i<n;i++)c.world.fixtures.Add(new Fixture{id="dm"+c.world.fixtures.Count,league="fra.1",home=c.club,away="c2",day=c.life.day,hg=1,ag=0,played=true});}
        void PlayAll(params string[] except){foreach(var p in c.life.players)if(!except.Contains(p.id))p.appearances+=100;}
        StoryEvent Demand(string kind)=>c.OpenStories().FirstOrDefault(e=>e.kind==kind);

        [Test] public void BenchedAmbitiousRegularAsksForAStartingPlaceAndThePromiseIsTracked()
        {
            string id=Player("Ambitieux");db.Find(id).rating=90;c.world.contracts.First(x=>x.player==id).joined=c.life.day-1;
            Matches(8);PlayAll(id);c.DemandWeekForTests(db);
            var story=Demand(DemandRules.Role);Assert.IsNotNull(story,"demande attendue");Assert.AreEqual(id,story.player);
            Assert.AreEqual(3,StoryRules.Options(DemandRules.Role).Length);StringAssert.Contains("titulaire",story.text);
            c.DemandWeekForTests(db);Assert.AreEqual(1,c.OpenStories().Count(e=>DemandRules.Handles(e.kind)),"une seule demande à la fois");
            c.ResolveStory(db,story.id,DemandRules.Promise);
            var promise=c.OpenPromises(id).Single();Assert.AreEqual(PromiseKinds.Role,promise.kind);Assert.AreEqual(PromiseKinds.RoleSharePercent,promise.target);
            // Six matchs, deux apparitions : promesse rompue à l'échéance ; un ambitieux demande alors à partir.
            Matches(6);c.Person(id).appearances+=2;StringAssert.Contains("2 apparition(s) sur 6",c.PromiseProgress(db,promise));
            c.PromiseDayForTests(db);Assert.AreEqual("open",promise.status,"jugée à l'échéance seulement");
            c.life.day=promise.due;c.PromiseDayForTests(db);
            Assert.AreEqual("broken",promise.status);Assert.AreEqual("requested",c.DepartureFor(id)?.status);
            Assert.Greater(c.DistrustUntil(id),c.life.day);Assert.Throws<InvalidOperationException>(()=>c.MakePromise(db,id,PromiseKinds.Starts,2),"il ne croit plus les promesses");
            StringAssert.Contains("1 rompue",c.PromiseMemory(db,id));
        }
        [Test] public void StartingPlaceKeptWhenHePlaysMostMatches()
        {
            string id=Player("Exigeant");var p=c.Person(id);float trust=p.trust;
            var promise=c.MakePromise(db,id,PromiseKinds.Role,0);Matches(5);p.appearances+=3;
            c.life.day=promise.due;c.PromiseDayForTests(db);
            Assert.AreEqual("kept",promise.status);Assert.Greater(p.trust,trust+PromiseKinds.MadeTrust+PromiseKinds.KeptTrust,"un exigeant apprécie la parole tenue");
            Assert.AreEqual(0,c.DistrustUntil(id));
        }
        [Test] public void StartingPlaceWaitsWhenTooFewMatchesWerePlayed()
        {
            string id=Player("Collectif");var promise=c.MakePromise(db,id,PromiseKinds.Role,0);int due=promise.due;Matches(2);
            c.life.day=due;c.PromiseDayForTests(db);Assert.AreEqual("open",promise.status);Assert.AreEqual(due+PromiseKinds.RoleExtendDays,promise.due);
        }
        [Test] public void DeparturePromiseIsKeptByListingOrSaleAndBrokenOtherwise()
        {
            string id=Player("Collectif");c.life.day=(int)(new DateTime(2026,7,1)-Career.Epoch).TotalDays;
            var promise=c.MakePromise(db,id,PromiseKinds.Sale,0);Assert.AreEqual(c.WindowCloseDay,promise.due,"clôture du mercato en cours");
            c.world.transferListings.Add(new TransferListing{player=id,club=c.club,human=true,until=c.life.day+30,listedDay=c.life.day,asking=1000});
            c.PromiseDayForTests(db);Assert.AreEqual(1,promise.target);Assert.AreEqual("open",promise.status);
            c.world.transferListings.Clear();c.life.day=promise.due;c.PromiseDayForTests(db);Assert.AreEqual("kept",promise.status,"proposé pendant le mercato : parole tenue même sans acheteur");

            string other=Player("Réservé");c.life.day=(int)(new DateTime(2026,10,10)-Career.Epoch).TotalDays;c.Person(other).lastTalk=-100;
            var second=c.MakePromise(db,other,PromiseKinds.Sale,0);Assert.AreEqual((int)(new DateTime(2027,1,31)-Career.Epoch).TotalDays,second.due,"prochain mercato : hiver");
            float morale=c.Person(other).morale;c.life.day=second.due;c.PromiseDayForTests(db);
            Assert.AreEqual("broken",second.status);Assert.Less(c.Person(other).morale,morale+PromiseKinds.BrokenMorale-3,"un réservé le vit plus mal");

            string third=Player("Exigeant");c.Person(third).lastTalk=-100;c.life.day=(int)(new DateTime(2027,7,1)-Career.Epoch).TotalDays;
            var sold=c.MakePromise(db,third,PromiseKinds.Sale,0);db.Find(third).team="c2";c.PromiseDayForTests(db);Assert.AreEqual("kept",sold.status,"vendu : parole tenue");
        }
        [Test] public void ManagerWordFollowsKeptAndBrokenPromisesAndFades()
        {
            Assert.AreEqual(WordRules.Start,c.ManagerWord().score);Assert.AreEqual("Parole fiable",c.ManagerWord().label);
            var list=c.Promises();list.Add(new PromiseRecord{id=1,player="x",kind=PromiseKinds.Starts,status="broken",resolved=c.life.day});list.Add(new PromiseRecord{id=2,player="y",kind=PromiseKinds.Starts,status="broken",resolved=c.life.day});
            var word=c.ManagerWord();Assert.AreEqual(2,word.broken);Assert.AreEqual(WordRules.Start-2*WordRules.PerBroken,word.score);Assert.Less(word.score,WordRules.Doubted);
            // Parole entamée : une nouvelle promesse rassure moitié moins.
            string id=Player("Collectif");var p=c.Person(id);float morale=p.morale;c.MakePromise(db,id,PromiseKinds.Starts,2);
            Assert.AreEqual(morale+PromiseKinds.MadeMorale*PromiseKinds.DoubtedMadeShare,p.morale,.01f);
            list.Add(new PromiseRecord{id=90,player="z",kind=PromiseKinds.Starts,status="broken",resolved=c.life.day});
            Assert.Less(c.ManagerWord().score,WordRules.Discredited);float trust=p.trust;c.DemandWeekForTests(db);Assert.AreEqual(trust+WordRules.DiscreditedWeeklyTrust,p.trust,.01f,"le vestiaire doute");
            c.life.day+=WordRules.MemoryDays+1;Assert.AreEqual(0,c.ManagerWord().broken,"oublié après un an");
        }
        [Test] public void UnderpaidLeaderAsksForAContractAndRefusalHurtsByPersonality()
        {
            string id=Player("Exigeant",d=>d.age<=31);var d0=db.Find(id);d0.rating=92;d0.wage=1000;Matches(6);PlayAll();
            c.DemandWeekForTests(db);var story=Demand(DemandRules.Contract);Assert.IsNotNull(story);Assert.AreEqual(id,story.player);
            var p=c.Person(id);float morale=p.morale,trust=p.trust;c.ResolveStory(db,story.id,DemandRules.Refuse);
            Assert.AreEqual(morale-4,p.morale,.01f);Assert.AreEqual(trust-4,p.trust,.01f);
            c.DemandWeekForTests(db);Assert.IsNull(Demand(DemandRules.Contract),"pas de relance avant le délai");
            Assert.AreEqual((-2f,-2f),DemandRules.RefusalEffect("Collectif"));Assert.AreEqual((-5f,-5f),DemandRules.RefusalEffect("Ambitieux"));
        }
        [Test] public void AmbitiousStarWantsOutNearTheWindowAndFilesARequestWhenRefused()
        {
            string id=c.life.players.Select(p=>db.Find(p.id)).First(d=>!d.Goalkeeper&&c.CareerPersonality(d.id)=="Ambitieux"&&Career.PersonalityTrait(d.id,Career.Ambition)>=DemandRules.SaleAmbition).id;
            db.Find(id).rating=95;c.life.day=(int)(new DateTime(2026,12,10)-Career.Epoch).TotalDays;Matches(6);PlayAll();
            c.DemandWeekForTests(db);var story=Demand(DemandRules.Sale);Assert.IsNotNull(story);Assert.AreEqual(id,story.player);
            c.life.day=story.due+1;ManagementTestKit.Days(c,db,1);
            Assert.AreEqual("expired",story.status);Assert.AreEqual("requested",c.DepartureFor(id)?.status,"sans réponse : demande de départ");
        }
        [Test] public void ExplanationIsBelievedOnlyWithTrustAndAReliableWord()
        {
            string id=Player("Ambitieux");db.Find(id).rating=90;c.world.contracts.First(x=>x.player==id).joined=c.life.day-1;Matches(8);PlayAll(id);
            var p=c.Person(id);p.trust=70;c.DemandWeekForTests(db);var story=Demand(DemandRules.Role);float morale=p.morale;
            c.ResolveStory(db,story.id,DemandRules.Explain);Assert.Greater(p.morale,morale);Assert.IsFalse(c.OpenPromises(id).Any());
        }
        [Test] public void OlderSaveWithoutTheNewFieldsKeepsItsPromises()
        {
            string id=Player("Collectif");c.MakePromise(db,id,PromiseKinds.Starts,2);
            string json=UnityEngine.JsonUtility.ToJson(c.management);json=System.Text.RegularExpressions.Regex.Replace(json,"\"matches\":-?\\d+,?","").Replace(",}","}");
            StringAssert.DoesNotContain("\"matches\"",json);c.management=UnityEngine.JsonUtility.FromJson<ManagementState>(json);
            Assert.AreEqual(1,c.OpenPromises(id).Count());Assert.AreEqual(0,c.OpenPromises(id).First().matches);
            c.Person(id).appearances+=2;c.PromiseDayForTests(db);Assert.AreEqual("kept",c.Promises().First().status);Assert.AreEqual(1,c.ManagerWord().kept);
            Assert.DoesNotThrow(()=>c.DemandWeekForTests(db));
        }
    }
}
