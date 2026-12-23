using System.Linq;
using NUnit.Framework;
using Touchline.Core;
namespace Touchline.Tests {
 public class InboxThreadsTests {
  Career c;
  [SetUp] public void Setup(){
   c=new Career{club="a",world=new CareerWorld(),life=new ClubLife{day=4,nextFixture=int.MaxValue,cash=1000000}};
   foreach(var id in new[]{"p","q","r"})c.life.players.Add(new PlayerLife{id=id});
   int serial=0;
   void Injury(string player){c.life.medical.Add(new MedicalCase{id=++serial,player=player,opened=3,treatment="pending",remaining=7});}
   Injury("p");Injury("q");
   c.life.messages.Add(new ClubMessage{id=10,player="p",action="medical",reference="medical/1",sender="Staff médical",subject="Blessure"});
   c.life.messages.Add(new ClubMessage{id=11,player="p",action="talk",sender="Adjoint",subject="Note plus récente"});
   c.life.messages.Add(new ClubMessage{id=12,player="q",action="medical",reference="medical/2",sender="Staff médical",subject="Blessure"});
   c.life.messages.Add(new ClubMessage{id=13,player="r",action="scout",sender="Recruteur",subject="Rapport",read=true});
   c.life.messages.Add(new ClubMessage{id=14,sender="Presse locale",subject="Rumeur"});
  }
  [Test] public void ThreadShowsThePendingDecisionBeforeNewerRoutineMail(){
   var thread=c.InboxThreads("Tous").Single(t=>t.key=="player/p");
   Assert.AreEqual(10,thread.shown.id);Assert.AreEqual(11,thread.latest.id);Assert.AreEqual(2,thread.count);Assert.AreEqual(2,thread.unread);Assert.IsTrue(thread.decision);
   Assert.IsTrue(c.InboxThreads("Tous").Take(2).All(t=>t.decision));
  }
  [Test] public void EveryThreadBelongsToExactlyOneFamily(){
   int all=c.InboxThreads("Tous").Count;
   Assert.AreEqual(all,new[]{"Transferts","Joueurs","Club"}.Sum(f=>c.InboxThreads(f).Count));
   Assert.AreEqual("player/r",c.InboxThreads("Transferts").Single().key);
   Assert.AreEqual(14,c.InboxThreads("Club").Single().shown.id);
   Assert.AreEqual(2,c.InboxThreads("À traiter").Count);
  }
  [Test] public void SearchKeepsWholeThreadCounts(){
   var thread=c.InboxThreads("Tous",m=>m.id==11).Single();Assert.AreEqual(2,thread.count);
  }
  [Test] public void NextPendingThreadLoopsAndStopsWhenNothingElseWaits(){
   var pending=c.InboxThreads("À traiter");
   Assert.AreEqual(pending[0].key,c.NextPendingThread(null).key);
   Assert.AreEqual(pending[1].key,c.NextPendingThread(pending[0].key).key);
   Assert.AreEqual(pending[0].key,c.NextPendingThread(pending[1].key).key);
   c.life.medical[0].treatment="conservative";
   Assert.AreEqual("player/q",c.NextPendingThread("player/p").key);
   Assert.IsNull(c.NextPendingThread("player/q"));
   c.life.medical[1].treatment="conservative";
   Assert.IsNull(c.NextPendingThread(null));
  }
 }
}
