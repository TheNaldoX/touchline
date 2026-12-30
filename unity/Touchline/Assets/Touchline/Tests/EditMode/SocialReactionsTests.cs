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
            Assert.AreEqual(1,old.social.posts.Count);Assert.IsNotNull(old.social.squad);Assert.AreEqual(0,old.social.squad.Count);Assert.AreEqual(0,old.social.storySeen);
            old.lineup=Career.Select(db,old.club,old.tactic);old.EnsureWorld(db);old.EnsureLife(db);ManagementTestKit.Days(old,db,2);
            Assert.AreEqual(0,old.social.posts.Count(p=>p.topic=="transfert"));Assert.Greater(old.social.squad.Count,0);
        }
        [Test] public void FiltersSortWhoSpeaks()
        {
            var posts=new[]{new SocialPost{kind="fan"},new SocialPost{kind="journalist"},new SocialPost{kind="pundit"},new SocialPost{kind=SocialReactions.Rival},new SocialPost{kind="club"}};
            Assert.AreEqual(5,posts.Count(p=>SocialReactions.Matches(p,"tous")));Assert.AreEqual(2,posts.Count(p=>SocialReactions.Matches(p,"presse")));
            Assert.AreEqual(1,posts.Count(p=>SocialReactions.Matches(p,SocialReactions.Rival)));Assert.AreEqual("Mercato",SocialReactions.TopicLabel("transfert"));
        }
    }
}
