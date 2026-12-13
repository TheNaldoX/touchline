using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Rôles, consignes de frappe/risque, combinaisons de coups de pied arrêtés,
    // plans tactiques enregistrés et travail individuel.
    public sealed class TacticsOffMatchTests
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static Database Db()=>new Database{players=Enumerable.Range(0,40).Select(i=>new PlayerData{id="to"+i,name="T"+i,team=i<20?"a":"b",position=i%20==0?"GB":i%20<5?"DEF":i%20<9?"MIL":"ATT",rating=70+(i%7)}).ToArray()};
        static MatchSimulation Sim(Database db,Career c,uint seed=17){c.lineup=Career.Select(db,"a",c.tactic);var sim=MatchSimulation.Create(db,c,"b",seed,2700);sim.State.professionalRules=true;return sim;}
        static T Call<T>(object target,string name,params object[] args)=>(T)target.GetType().GetMethod(name,Private).Invoke(target,args);

        [Test]
        public void StandardRoleHasNoEffect()
        {
            var e=TacticalRoles.Effect(new Slot("ST",50,80));
            Assert.AreEqual(0,e.advance);Assert.AreEqual(1,e.width);Assert.AreEqual(1,e.shot);Assert.AreEqual(1,e.runBehind);Assert.AreEqual(0,e.press);Assert.AreEqual(1,e.keeperDepth);
        }

        [Test]
        public void RolesAreOfferedOnlyForTheirPosition()
        {
            var t=new Tactic();
            Assert.IsTrue(TacticalRoles.Allowed("ST","false9"));Assert.IsFalse(TacticalRoles.Allowed("CB","false9"));
            Assert.Throws<System.ArgumentException>(()=>TacticalRoles.SetRole(t,2,"poacher"));
            TacticalRoles.SetRole(t,9,"poacher");Assert.AreEqual("poacher",t.withoutBall[9].playerRole);
        }

        [Test]
        public void FullBackRolesChangeHeightAndWidthInPossession()
        {
            var db=Db();var c=new Career{club="a"};var sim=Sim(db,c);var lb=sim.State.actors[1];var q=new Point(-10,20);
            var neutral=Call<Point>(sim,"RoleShape",lb,q,true);
            c.tactic.withoutBall[1].playerRole="wing-back";var wing=Call<Point>(sim,"RoleShape",lb,q,true);
            c.tactic.withoutBall[1].playerRole="inverted";var inverted=Call<Point>(sim,"RoleShape",lb,q,true);
            Assert.Greater(wing.x,neutral.x+5);Assert.Greater(System.Math.Abs(wing.z),System.Math.Abs(neutral.z));
            Assert.Less(System.Math.Abs(inverted.z),System.Math.Abs(neutral.z)*.5f);
        }

        [Test, Category("Slow"), Timeout(1800000)] // 47 matchs : dépasse les 180 s par défaut d'Unity sur un runner CI à 2 cœurs
        public void ShootMoreInstructionProducesMoreShots()
        {
            // Tirs des trois joueurs concernés seulement, sur quarante-huit matchs (six étaient trop peu après un changement de ligne/pressing) : le total
            // d'équipe sur deux matchs était trop bruité pour trancher.
            int Shots(int shooting){int total=0;System.Threading.Tasks.Parallel.ForEach(new uint[]{3,5,7,11,13,19,23,29,31,37,41,43,47,53,59,61,67,71,73,79,83,89,97,101,103,107,109,113,127,131,137,139,149,151,157,163,167,173,179,181,191,193,197,199,211,223,227},seed=>{var db=Db();var c=new Career{club="a"};for(int i=8;i<=10;i++)c.tactic.withoutBall[i].shooting=shooting;var sim=Sim(db,c,seed);var ids=sim.State.actors.Where(p=>p.side==0&&p.slot>=8).Select(p=>p.id).ToHashSet();sim.PlayToEnd();int n=sim.State.events.Count(e=>e.kind=="shot"&&e.side==0&&e.player!=null&&ids.Contains(e.player));System.Threading.Interlocked.Add(ref total,n);});return total;}
            int more=Shots(1),less=Shots(-1);Assert.Greater(more,less,more+" vs "+less);
        }

        [Test]
        public void CornerDefenceSettingIsCopiedAndHasLabelsForEveryCode()
        {
            var t=new Tactic();t.setPieces.cornerDefence="zonal";
            Assert.AreEqual("zonal",t.Copy().setPieces.cornerDefence);
            Assert.AreEqual("auto",new SetPieceRoutine().cornerDefence);
            Assert.AreEqual(SetPieceRoutine.CornerDefenceCodes.Length,SetPieceRoutine.CornerDefenceLabels.Length);
            Assert.AreEqual(SetPieceRoutine.CornerDefenceCodes.Length,SetPieceRoutine.CornerDefenceTradeOffs.Length);
        }

        [Test]
        public void DesignatedCornerTakerIsUsedWhenOnThePitch()
        {
            var db=Db();var c=new Career{club="a"};var sim=Sim(db,c);var chosen=sim.State.actors[6];c.tactic.setPieces.cornerTaker=chosen.id;
            sim.State.phase="corner";sim.State.restartSide=0;sim.State.restartTaker=null;sim.State.ball=new BallState{position=new Point(52.5f,33.8f)};
            var taker=Call<Actor>(sim,"RestartTaker");Assert.AreEqual(chosen.id,taker.id);
        }

        [Test]
        public void NearPostRoutineSendsPlayersToTheNearPost()
        {
            var db=Db();var c=new Career{club="a"};c.tactic.setPieces.corner="near";var sim=Sim(db,c);
            sim.State.phase="corner";sim.State.restartSide=0;sim.State.ball=new BallState{position=new Point(sim.Direction(0)*52.5f,33.8f)};
            var taker=Call<Actor>(sim,"RestartTaker");int near=0;
            foreach(var p in sim.State.actors.Take(11)){if(p==taker||p.slot==0)continue;var args=new object[]{p,taker,new Point()};bool placed=(bool)sim.GetType().GetMethod("CornerPosition",Private).Invoke(sim,args);var q=(Point)args[2];
                if(placed&&q.x*sim.Direction(0)>46&&q.z>0)near++;}
            Assert.GreaterOrEqual(near,1);
            Assert.Greater(Call<Point>(sim,"CornerAim",taker).z,0);
        }

        [Test]
        public void CornerRoutineSendsOnlyOneRunnerCloserThanHistoricDepth()
        {
            // Une combinaison change la cible, pas la profondeur de départ des autres
            // (placés tous près du but, ils marquaient +0,3 but par match après corner).
            foreach(var routine in new[]{"near","far"}){
                var db=Db();var c=new Career{club="a"};c.tactic.setPieces.corner=routine;var sim=Sim(db,c);
                sim.State.phase="corner";sim.State.restartSide=0;sim.State.ball=new BallState{position=new Point(sim.Direction(0)*52.5f,33.8f)};
                var taker=Call<Actor>(sim,"RestartTaker");int close=0;
                foreach(var p in sim.State.actors.Take(11)){if(p==taker||p.slot==0)continue;var args=new object[]{p,taker,new Point()};bool placed=(bool)sim.GetType().GetMethod("CornerPosition",Private).Invoke(sim,args);var q=(Point)args[2];
                    if(placed&&q.x*sim.Direction(0)>52.5f-MatchSimulation.CornerRunDepth+.1f)close++;}
                Assert.AreEqual(1,close,routine);
            }
        }

        [Test]
        public void DefaultRoutineKeepsHistoricCornerPlacement()
        {
            var db=Db();var c=new Career{club="a"};var sim=Sim(db,c);
            sim.State.phase="corner";sim.State.restartSide=0;sim.State.ball=new BallState{position=new Point(52.5f,33.8f)};var taker=Call<Actor>(sim,"RestartTaker");
            foreach(var p in sim.State.actors){var args=new object[]{p,taker,new Point()};Assert.IsFalse((bool)sim.GetType().GetMethod("CornerPosition",Private).Invoke(sim,args));}
        }

        [Test]
        public void SavedPlanRestoresInstructionsRolesAndShape()
        {
            var db=Db();var c=new Career{club="a"};c.lineup=Career.Select(db,"a",c.tactic);c.tactic.mentality=.9f;c.tactic.withoutBall[9].playerRole="false9";c.tactic.withoutBall[8].instruction=PlayerInstructions.StayWide;c.SaveTacticPlan(1,"Attaque");
            c.tactic.mentality=.2f;c.tactic.withoutBall[9].playerRole="";c.ChangeTacticalFormation(db,"4-4-2");
            c.ApplyTacticPlan(db,1);
            Assert.AreEqual("4-3-3",c.tactic.formation);Assert.AreEqual(.9f,c.tactic.mentality,1e-5f);Assert.AreEqual("false9",c.tactic.withoutBall[9].playerRole);Assert.AreEqual(PlayerInstructions.StayWide,c.tactic.withoutBall[8].instruction);Assert.AreEqual("Attaque",c.TacticPlans()[1].name);
            Assert.Throws<System.InvalidOperationException>(()=>c.ApplyTacticPlan(db,2));
        }

        [Test]
        public void IndividualTrainingSpeedsUpGrowth()
        {
            var c=new Career{club="a",life=new ClubLife()};c.life.players.Add(new PlayerLife{id="young"});
            Assert.AreEqual(1f,Call<float>(c,"IndividualGrowth","young"));
            c.SetIndividualTraining("young","finishing");Assert.AreEqual("finishing",c.IndividualTrainingOf("young"));
            Assert.AreEqual(IndividualTrainingFocus.Growth,Call<float>(c,"IndividualGrowth","young"));
            Assert.Throws<System.ArgumentException>(()=>c.SetIndividualTraining("young","juggling"));
        }
    }
}
