using System;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public partial class ProfessionalTests
    {
        [Test] public void StartsPromiseToAnIncomingPlayerBecomesATrackedPromiseAndRaisesAgentTrustWhenKept()
        {
            c.ProposeTransfer(db,"p24",120000,600,3,"starter");var promise=c.MakeAgentPromise(db,"p24",AgentPromiseKinds.Starts,3);
            Assert.AreEqual("pending",promise.status);Days(2);c.SignTransfer(db,"p24");
            Assert.AreEqual("open",promise.status);var record=c.Promises().First(r=>r.id==promise.record);Assert.AreEqual(PromiseKinds.Starts,record.kind);Assert.AreEqual(3,record.target);
            float before=c.life.agentTrust;c.life.players.First(x=>x.id=="p24").appearances=record.baseline+3;Days(1);
            Assert.AreEqual("kept",promise.status);Assert.AreEqual(before+AgentPromiseKinds.KeptAgentTrust,c.life.agentTrust,.001f);
        }
        [Test] public void ReleasePromiseNotHonouredHurtsThePlayerAndAgentTrust()
        {
            var promise=c.MakeAgentPromise(db,"p5",AgentPromiseKinds.Release,0,30);promise.due=c.life.day;
            var person=c.life.players.First(x=>x.id=="p5");float morale=person.morale,trust=c.life.agentTrust;Days(1);
            Assert.AreEqual("broken",promise.status);Assert.Less(person.morale,morale);Assert.AreEqual(trust+AgentPromiseKinds.BrokenAgentTrust,c.life.agentTrust,.001f);
        }
        [Test] public void ReleasePromiseIsKeptWhenThePlayerLeaves()
        {
            var promise=c.MakeAgentPromise(db,"p5",AgentPromiseKinds.Release);db.Find("p5").team="c1";Days(1);
            Assert.AreEqual("kept",promise.status);Assert.Greater(c.life.agentTrust,60f);
        }
        [Test] public void AgentPromisesAreValidated()
        {
            Assert.Throws<InvalidOperationException>(()=>c.MakeAgentPromise(db,"p24",AgentPromiseKinds.Starts,3));
            Assert.Throws<InvalidOperationException>(()=>c.MakeAgentPromise(db,"p24",AgentPromiseKinds.Release));
            c.MakeAgentPromise(db,"p5",AgentPromiseKinds.Release);
            Assert.Throws<InvalidOperationException>(()=>c.MakeAgentPromise(db,"p5",AgentPromiseKinds.Release));
            Assert.Throws<ArgumentException>(()=>c.MakeAgentPromise(db,"p5",AgentPromiseKinds.Starts+"x"));
        }
    }
}
