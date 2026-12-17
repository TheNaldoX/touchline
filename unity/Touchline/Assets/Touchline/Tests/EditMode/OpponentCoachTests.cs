using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // IA adverse en match (remplacements) et pressing ordonné (un presseur, un couvreur).
    public sealed class OpponentCoachTests
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static Database Db()=>new Database{
            leagues=new[]{new LeagueData{id="fra.1",name="Ligue de test"}},
            clubs=Enumerable.Range(0,4).Select(i=>new ClubData{id="c"+i,name="Club "+i,league="fra.1",playable=true,annualRevenue=10000000}).ToArray(),
            players=Enumerable.Range(0,96).Select(i=>new PlayerData{id="p"+i,name="Joueur "+i,team="c"+(i/24),age=29,rating=70,potential=75,fitness=100,morale=75,wage=500,value=100000,
                position=i%24<2?"GB":i%24<10?"DEF":i%24<18?"MIL":"ATT",positions=new[]{i%24<2?"GK":i%24<4?"LB":i%24<6?"RB":i%24<10?"CB":i%24<14?"CM":i%24<16?"DM":i%24<18?"LW":i%24<20?"RW":"ST"}}).ToArray()};
        static MatchSimulation Sim(Database db)
        {
            var c=new Career{club="c0"};c.lineup=Career.Select(db,"c0",c.tactic);var sim=MatchSimulation.Create(db,c,"c1",11,2700);sim.State.professionalRules=true;return sim;
        }
        static void Call(MatchSimulation sim,string name)=>typeof(MatchSimulation).GetMethod(name,Private).Invoke(sim,null);
        static void Stoppage(MatchState m,int minute){m.clock=minute*m.SecondsPerMinute;m.restart=5;m.awayReviewAt=0;m.awayTacticalReviewAt=m.clock+600;}

        [Test] public void InjuredOpponentKeeperIsReplacedByAKeeper()
        {
            var db=Db();var sim=Sim(db);var m=sim.State;Stoppage(m,30);
            var keeper=m.actors[11];Assert.AreEqual(0,keeper.slot);string old=keeper.id;keeper.injured=true;
            Call(sim,"ReviewOpponent");
            Assert.AreNotEqual(old,keeper.id);Assert.IsTrue(db.Find(keeper.id).Goalkeeper);Assert.IsFalse(keeper.injured);
        }
        [Test] public void BookedOpponentDefenderIsWithdrawnLateButNotEarly()
        {
            var db=Db();var sim=Sim(db);var m=sim.State;
            var defender=m.actors.First(a=>a.side==1&&a.slot>0&&m.awayTactic.withoutBall[a.slot].y<MatchSimulation.AiBookedRoleDepth);
            defender.yellows=1;string old=defender.id;
            Stoppage(m,MatchSimulation.AiBookedFromMinute-15);Call(sim,"ReviewOpponent");Assert.AreEqual(old,defender.id,"trop tôt pour sortir un joueur averti");
            Stoppage(m,MatchSimulation.AiBookedFromMinute+10);Call(sim,"ReviewOpponent");Assert.AreNotEqual(old,defender.id);
        }
        [Test] public void OpponentDownToTenDropsItsLineAndRisk()
        {
            var db=Db();var full=Sim(db);var ten=Sim(db);
            foreach(var sim in new[]{full,ten}){var m=sim.State;m.clock=30*m.SecondsPerMinute;m.awayTacticalReviewAt=0;m.awayReviewAt=m.clock+600;}
            ten.State.actors[15].sentOff=true;
            Call(full,"ReviewOpponent");Call(ten,"ReviewOpponent");
            Assert.Less(ten.State.awayTactic.line,full.State.awayTactic.line);Assert.Less(ten.State.awayTactic.mentality,full.State.awayTactic.mentality);
        }
        [Test] public void NoThirdDefenderMarksACarrierAlreadyPressedAndCovered()
        {
            // Pas de 0,1 s sur dix minutes de jeu (hors des 27 derniers mètres) : quand presseur et couvreur sont déjà sur le porteur,
            // aucun autre défenseur ne le prend au marquage (il garde son adversaire direct).
            var db=Db();var sim=Sim(db);var m=sim.State;
            var first=(int[])typeof(MatchSimulation).GetField("firstPress",Private).GetValue(sim);var cover=(int[])typeof(MatchSimulation).GetField("coverPress",Private).GetValue(sim);
            int checkedTicks=0,violations=0;
            for(int k=0;k<6000&&!m.finished;k++){
                if(m.halfTime)sim.ResumeHalf();sim.Advance(.1);
                var owner=m.actors.FirstOrDefault(a=>a.id==m.ball.owner);if(owner==null||m.restart>0)continue;
                int side=1-owner.side;if(owner.slot==0||first[side]<0||cover[side]<0)continue;
                if(owner.previous.x*sim.Direction(side)< -25)continue; // près de son but, le marquage de surface (CloseGoalSideMark) garde la main
                bool doubled=Point.Distance(m.actors[first[side]].previous,owner.previous)<MatchSimulation.CarrierDoubledRange&&Point.Distance(m.actors[cover[side]].previous,owner.previous)<MatchSimulation.CarrierDoubledRange;
                if(!doubled)continue;checkedTicks++;
                if(m.actors.Any(a=>a.side==side&&a.intent=="mark-carrier"))violations++;
            }
            Assert.Greater(checkedTicks,50);Assert.AreEqual(0,violations);
        }
    }
}
