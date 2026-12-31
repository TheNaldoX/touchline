using System;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Gestes rapides de « À faire aujourd'hui » : une touche applique la règle existante, rien d'autre.
    public class TodayDeskTests
    {
        Database db;Career c;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureWorld(db);c.EnsureLife(db);}

        [Test] public void NothingPendingOffersNoQuickAction()
        {
            foreach(var m in c.life.messages)m.read=true;
            foreach(var key in new[]{Career.TodayMedical,Career.TodayInbox,Career.TodayStory,Career.TodayStaff,Career.TodayFacilities,"payroll","inconnu"})Assert.AreEqual(0,c.TodayQuicks(db,key).Count,key);
            Assert.Throws<InvalidOperationException>(()=>c.ResolveToday(db,Career.TodayMedical,"conservative"));
        }
        [Test] public void OneTouchStartsConservativeCareForEveryPendingCase()
        {
            var a=c.OpenInjury(db,c.lineup[9],"muscle");var b=c.OpenInjury(db,c.lineup[8],"bruise");long cash=c.life.cash;
            var quick=c.TodayQuicks(db,Career.TodayMedical).Single();Assert.IsNull(quick.confirm);
            string done=c.ResolveToday(db,quick.key,quick.choice);
            Assert.AreEqual("conservative",a.treatment);Assert.AreEqual("conservative",b.treatment);Assert.AreEqual(cash,c.life.cash);StringAssert.Contains("2 joueurs",done);
            Assert.AreEqual(0,c.TodayQuicks(db,Career.TodayMedical).Count);
        }
        [Test] public void MarkingAllReadCanBeUndone()
        {
            foreach(var m in c.life.messages)m.read=true;
            c.Mail("Adjoint","Premier","x",null,"info");c.Mail("Adjoint","Second","y",null,"info");var before=c.life.messages.Where(m=>!m.read).Select(m=>m.id).ToArray();Assert.AreEqual(2,before.Length);
            c.ResolveToday(db,Career.TodayInbox,"read");Assert.IsTrue(c.life.messages.All(m=>m.read));
            c.RestoreUnread(before);CollectionAssert.AreEqual(before,c.life.messages.Where(m=>!m.read).Select(m=>m.id).ToArray());
        }
        [Test] public void StoryChoicesAreOfferedAndTheFirstIsPrimary()
        {
            var s=c.EnsureStories();var e=new StoryEvent{id=++s.serial,day=c.life.day,due=c.life.day+2,kind=StoryRules.Echo,title="Vos propos reviennent",text="x",options=new[]{"own","soften"}};s.events.Add(e);
            var quicks=c.TodayQuicks(db,Career.TodayStory);CollectionAssert.AreEqual(new[]{"own","soften"},quicks.Select(q=>q.choice).ToArray());
            Assert.IsTrue(quicks[0].primary);Assert.IsFalse(quicks[1].primary);Assert.IsTrue(quicks.All(q=>q.confirm==null&&!string.IsNullOrEmpty(q.label)));
            c.ResolveToday(db,Career.TodayStory,"soften");Assert.AreNotEqual("open",e.status);Assert.AreEqual("soften",e.choice);
            Assert.Throws<InvalidOperationException>(()=>c.ResolveToday(db,Career.TodayStory,"soften"));
        }
        [Test] public void MoneyDecisionsCarryAConfirmationText()
        {
            c.life.projects.Add(new FacilityProject{kind="medical",status="approved",level=2,cost=400000,contribution=150000});
            var quick=c.TodayQuicks(db,Career.TodayFacilities).Single();StringAssert.Contains("250",quick.confirm);long cash=c.life.cash;
            c.ResolveToday(db,quick.key,quick.choice);Assert.AreEqual("building",c.life.projects.Last().status);Assert.AreEqual(cash-250000,c.life.cash);
        }
        [Test] public void OpenPromisesComeWithTheManagersWord()
        {
            Assert.IsNull(c.TodayOpenPromises());c.life.day=40;
            var list=c.Promises();list.Add(new PromiseRecord{id=1,player=c.lineup[3],kind=PromiseKinds.Role,made=c.life.day,due=c.life.day+40});list.Add(new PromiseRecord{id=2,player=c.lineup[4],kind=PromiseKinds.Sale,made=c.life.day,due=c.life.day+5});
            var p=c.TodayOpenPromises();Assert.AreEqual(2,p.count);Assert.AreEqual(c.lineup[4],p.firstPlayer);Assert.IsTrue(p.urgent,"échéance dans la semaine");Assert.AreEqual(c.ManagerWord().label,p.word);
            list[1].due=c.life.day+60;Assert.IsFalse(c.TodayOpenPromises().urgent);
            for(int i=0;i<3;i++)list.Add(new PromiseRecord{id=10+i,player=c.lineup[5],kind=PromiseKinds.Starts,status="broken",made=c.life.day-30,due=c.life.day-2,resolved=c.life.day-1});
            Assert.Less(c.ManagerWord().score,WordRules.Doubted);Assert.IsTrue(c.TodayOpenPromises().urgent,"parole entamée");
        }
        [Test] public void RecentMarketMovesOfTheLeagueAreListedNewestFirst()
        {
            c.life.day=40;Assert.AreEqual(0,c.TodayMarketMoves(db).Count);
            c.world.aiTransfers.Add(new AiTransferRecord{player=db.Squad("c1")[0].id,seller="c1",buyer="c2",year=c.world.year,day=c.life.day-2,fee=2000000});
            c.world.aiTransfers.Add(new AiTransferRecord{player=db.Squad("c2")[0].id,seller="c2",buyer="c3",year=c.world.year,day=c.life.day,fee=500000});
            c.world.aiTransfers.Add(new AiTransferRecord{player=db.Squad("c3")[0].id,seller="c3",buyer="c1",year=c.world.year,day=c.life.day-30,fee=900000});
            var moves=c.TodayMarketMoves(db);Assert.AreEqual(2,moves.Count,"le mouvement d'il y a un mois n'est plus une nouvelle");Assert.AreEqual(c.life.day,moves[0].day);Assert.AreEqual("c2",moves[0].from);
        }
        [Test] public void NoQuickActionDuringAMatchOrASuspension()
        {
            c.OpenInjury(db,c.lineup[9],"muscle");c.life.managerBanUntil=c.life.day+3;
            Assert.AreEqual(0,c.TodayQuicks(db,Career.TodayMedical).Count);
            Assert.AreEqual(1,c.TodayQuicks(db,Career.TodayInbox).Count,"lire un message reste possible pendant une suspension");
        }
    }
}
