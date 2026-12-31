using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Fil d'actualité : réactions aux résultats (rivaux, séries, classement) et aux choix (composition, mentalité, départs, prolongations).
    public class SocialReactionsTests
    {
        Database db;Career c;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureWorld(db);c.EnsureLife(db);}
        static SocialMatchFacts Facts(int gf,int ga)=>new SocialMatchFacts{club="Club 0",opponent="Club 1",gf=gf,ga=ga};

        [Test] public void ReactionsAreSeededCappedAndFilled()
        {
            var f=Facts(0,2);f.rivalry=true;f.benchedStar="Joueur 3";f.loseStreak=4;f.rank=18;f.teams=18;f.played=10;f.mentality=.2f;
            var a=SocialReactions.AfterMatch(f,40);var b=SocialReactions.AfterMatch(f,40);
            CollectionAssert.AreEqual(a.Select(p=>p.text).ToList(),b.Select(p=>p.text).ToList());Assert.AreEqual(SocialReactions.MaxReactionsPerMatch,a.Count);
            Assert.IsTrue(a.All(p=>p.handle.StartsWith("@")&&!p.text.Contains("{")&&p.text.Length<=140),"textes complets, assez courts pour que les noms restent touchables");
        }
        [Test] public void ALostDerbyBringsTheOtherStandIn()
        {
            var f=Facts(1,3);f.rivalry=true;var posts=SocialReactions.AfterMatch(f,12);
            var rival=posts.Single(p=>p.kind==SocialReactions.Rival);Assert.AreEqual("joie",rival.tone);StringAssert.Contains("Club 0",rival.text);
            Assert.IsTrue(posts.Any(p=>p.kind=="fan"&&p.topic=="derby"&&p.tone=="colere"));Assert.AreEqual("Tribune adverse",SocialFeed.KindLabel(rival.kind));
        }
        [Test] public void LeavingTheBestPlayerOutIsDiscussedByName()
        {
            var lost=Facts(0,1);lost.benchedStar="Joueur 7";var posts=SocialReactions.AfterMatch(lost,5).Where(p=>p.topic=="composition").ToList();
            Assert.AreEqual(2,posts.Count);Assert.IsTrue(posts.All(p=>p.text.Contains("Joueur 7")));Assert.IsTrue(posts.Any(p=>p.tone=="colere"));
            var won=Facts(2,0);won.benchedStar="Joueur 7";Assert.AreEqual("pundit",SocialReactions.AfterMatch(won,5).Single(p=>p.topic=="composition").kind);
        }
        [Test] public void AnOrdinaryMatchAddsLittle()
        {
            int total=0;for(int day=0;day<40;day++)total+=SocialReactions.AfterMatch(Facts(1,1),day).Count;Assert.AreEqual(0,total,"un nul sans histoire : rien de plus que le compte rendu");
        }
        [Test] public void FactsAreReadFromTheMatch()
        {
            var squad=db.Squad("c0");squad[5].rating=90;squad[20].age=18;
            var f=new Fixture{id="x",league="fra.1",home="c0",away="c1",day=1,played=true,hg=0,ag=2};c.world.fixtures.Add(f);
            var lines=squad.Where(p=>p!=squad[5]).Take(11).Select(p=>new PlayerMatchLine{id=p.id,minutes=90}).ToList();lines.Add(new PlayerMatchLine{id=squad[20].id,minutes=90,reds=1});
            var facts=c.SocialFacts(db,f,null,lines);
            Assert.AreEqual(squad[5].name,facts.benchedStar);Assert.AreEqual(squad[20].name,facts.youngStarter);Assert.AreEqual(squad[20].name,facts.sentOff);
            Assert.AreEqual(0,facts.gf);Assert.AreEqual(2,facts.ga);Assert.AreEqual(1,facts.loseStreak);Assert.AreEqual(0,facts.winStreak);Assert.IsNull(facts.hatTrick);
            lines.Add(new PlayerMatchLine{id=squad[5].id,minutes=25});Assert.IsNull(c.SocialFacts(db,f,null,lines).benchedStar,"entré en jeu : pas laissé sur le banc");
        }
        [Test] public void ADepartureIsNoticedTheNextDayAndOnlyOnce()
        {
            ManagementTestKit.Days(c,db,1);int before=c.social.posts.Count;Assert.AreEqual(0,c.social.posts.Count(p=>p.topic=="transfert"),"premier jour : effectif relevé, rien à commenter");
            var gone=db.Squad("c0").OrderByDescending(p=>p.rating).ThenBy(p=>p.id,System.StringComparer.Ordinal).First();gone.team="c2";
            ManagementTestKit.Days(c,db,1);var posts=c.social.posts.Skip(before).Where(p=>p.topic=="transfert").ToList();
            Assert.AreEqual(3,posts.Count,"un des meilleurs : supporter, journaliste et tribune adverse");Assert.IsTrue(posts.All(p=>p.text.Contains(gone.name)));
            int after=c.social.posts.Count(p=>p.topic=="transfert");ManagementTestKit.Days(c,db,2);Assert.AreEqual(after,c.social.posts.Count(p=>p.topic=="transfert"));
        }
        [Test] public void AContractExtensionIsNotAWelcome()
        {
            ManagementTestKit.Days(c,db,1);string name=db.Squad("c0")[4].name;int before=c.social.posts.Count;
            c.Mail("Secrétariat","Contrat signé",name+" rejoint votre projet.",null,"info");
            var posts=c.social.posts.Skip(before).ToList();Assert.AreEqual(2,posts.Count);Assert.IsTrue(posts.All(p=>p.topic=="contrat"&&p.text.Contains(name)));
            before=c.social.posts.Count;c.Mail("Secrétariat","Contrat signé","Nouveau Venu rejoint votre projet.",null,"info");
            Assert.IsTrue(c.social.posts.Skip(before).All(p=>p.topic=="transfert"));Assert.IsTrue(c.social.posts.Skip(before).Any(p=>p.text.Contains("Club 0")),"nom du club, pas son identifiant");
        }
        [Test] public void OldSavesLoadWithoutTheNewFields()
        {
            var old=JsonUtility.FromJson<Career>("{\"club\":\"c0\",\"social\":{\"serial\":1,\"lastTribuneDay\":3,\"posts\":[{\"id\":1,\"day\":2,\"kind\":\"fan\",\"handle\":\"@a\",\"name\":\"A\",\"text\":\"t\",\"tone\":\"joie\",\"topic\":\"match\"}]}}");
            Assert.AreEqual(1,old.social.posts.Count);Assert.IsNotNull(old.social.squad);Assert.AreEqual(0,old.social.squad.Count);Assert.AreEqual(0,old.social.storySeen);Assert.AreEqual(-1,old.social.marketDay);Assert.AreEqual(-1,old.social.promiseSeen);
            old.lineup=Career.Select(db,old.club,old.tactic);old.EnsureWorld(db);old.EnsureLife(db);ManagementTestKit.Days(old,db,2);
            Assert.AreEqual(0,old.social.posts.Count(p=>p.topic=="transfert"));Assert.Greater(old.social.squad.Count,0);
        }
        [Test] public void ASaleIsReportedWithItsDestinationAndFee()
        {
            c.life.day=30;ManagementTestKit.Days(c,db,1);int before=c.social.posts.Count;var gone=db.Squad("c0")[6];gone.team="c2";
            c.world.offers.Add(new TransferOffer{player=gone.id,seller="c2",status="sold",fee=4500000,due=c.life.day});
            ManagementTestKit.Days(c,db,1);var said=c.social.posts.Skip(before).Where(p=>p.topic=="transfert").ToList();
            Assert.IsTrue(said.Any(p=>p.kind=="journalist"&&p.text.Contains(gone.name)&&p.text.Contains("Club 2")&&p.text.Contains("4,5 M€")),string.Join(" | ",said.Select(p=>p.text)));
        }
        [Test] public void LeagueMovesAreReportedOnceAndARivalBuyerAnswers()
        {
            c.life.day=30;ManagementTestKit.Days(c,db,1);int before=c.social.posts.Count;var p=db.Squad("c2")[0];
            c.EnsureStories().rivalries.Add(new RivalryRecord{rival="c1",origin="derby",heat=60});
            c.world.aiTransfers.Add(new AiTransferRecord{player=p.id,seller="c2",buyer="c1",year=c.world.year,day=c.life.day+1,fee=2000000});
            ManagementTestKit.Days(c,db,1);var said=c.social.posts.Skip(before).Where(x=>x.topic=="transfert").ToList();
            Assert.AreEqual(2,said.Count,string.Join(" | ",said.Select(x=>x.text)));Assert.IsTrue(said.Any(x=>x.kind=="journalist"&&x.text.Contains(p.name)&&x.text.Contains("Club 1")));Assert.IsTrue(said.Any(x=>x.kind==SocialReactions.Rival));
            int count=c.social.posts.Count(x=>x.topic=="transfert");ManagementTestKit.Days(c,db,3);Assert.AreEqual(count,c.social.posts.Count(x=>x.topic=="transfert"));
        }
        [Test] public void AKeptOrBrokenPromiseAndAFallingWordAreCommented()
        {
            c.life.day=30;ManagementTestKit.Days(c,db,1);int before=c.social.posts.Count;string who=db.Squad("c0")[2].name;
            c.Promises().Add(new PromiseRecord{id=50,player=db.Squad("c0")[2].id,kind=PromiseKinds.Role,status="kept",made=c.life.day-20,due=c.life.day,resolved=c.life.day});
            ManagementTestKit.Days(c,db,2);var said=c.social.posts.Skip(before).Where(x=>x.topic=="parole").ToList();
            Assert.AreEqual(1,said.Count(x=>x.text.Contains(who)&&x.tone=="joie"));
            before=c.social.posts.Count;for(int i=0;i<4;i++)c.Promises().Add(new PromiseRecord{id=60+i,player=db.Squad("c0")[3+i].id,kind=PromiseKinds.Starts,status="broken",made=c.life.day-20,due=c.life.day,resolved=c.life.day});
            ManagementTestKit.Days(c,db,2);said=c.social.posts.Skip(before).Where(x=>x.topic=="parole").ToList();
            Assert.IsTrue(said.Any(x=>x.kind=="journalist"&&x.tone=="colere"));Assert.IsTrue(said.Any(x=>x.kind=="pundit"&&x.tone=="colere"),"la parole a changé de palier");
            Assert.IsTrue(said.All(x=>!x.text.Contains("{")&&x.text.Length<=140));Assert.AreEqual("Parole",SocialReactions.TopicLabel("parole"));
        }
        [Test] public void FiltersSortWhoSpeaks()
        {
            var posts=new[]{new SocialPost{kind="fan"},new SocialPost{kind="journalist"},new SocialPost{kind="pundit"},new SocialPost{kind=SocialReactions.Rival},new SocialPost{kind="club"}};
            Assert.AreEqual(5,posts.Count(p=>SocialReactions.Matches(p,"tous")));Assert.AreEqual(2,posts.Count(p=>SocialReactions.Matches(p,"presse")));
            Assert.AreEqual(1,posts.Count(p=>SocialReactions.Matches(p,SocialReactions.Rival)));Assert.AreEqual("Mercato",SocialReactions.TopicLabel("transfert"));
        }
    }
}
