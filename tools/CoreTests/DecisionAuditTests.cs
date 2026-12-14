using NUnit.Framework;
using Touchline.Core;
using Touchline.Analysis;

namespace Touchline.Tests
{
    public class DecisionAuditTests
    {
        static Actor A(string id,int side,int slot,float x,float z)=>new Actor{id=id,side=side,slot=slot,position=new Point(x,z)};
        static int Dir(int side)=>side==0?1:-1;
        [Test] public void FreeBackwardPassIsCounted()
        {
            // Le passeur à (0,0) sans pression joue en arrière vers un coéquipier marqué alors qu'un autre est libre à 15 m devant.
            var m=new MatchState{phase="play",actors=new[]{A("p",0,5,0,0),A("back",0,3,-12,0),A("free",0,9,15,5),A("opp",1,4,-12,1),A("d1",1,2,40,20),A("d2",1,3,45,-20)},
                ball=new BallState{kind="pass",from="p",start=new Point(0,0),end=new Point(-12,0),duration=1,elapsed=.1f,side=0}};
            var o=new DecisionAuditObserver(Dir);o.Sample(m);
            Assert.AreEqual(1,o.Counts[0]);
        }
        [Test] public void BackwardPassWithoutFreeForwardOptionIsNotCounted()
        {
            var m=new MatchState{phase="play",actors=new[]{A("p",0,5,0,0),A("back",0,3,-12,0),A("opp",1,4,-12,1)},
                ball=new BallState{kind="pass",from="p",start=new Point(0,0),end=new Point(-12,0),duration=1,elapsed=.1f,side=0}};
            var o=new DecisionAuditObserver(Dir);o.Sample(m);
            Assert.AreEqual(0,o.Counts[0]);
        }
        [Test] public void OffsideTeammateIsNotAFreeForwardOption()
        {
            // Coup franc : le seul partenaire libre devant est hors-jeu (derniers adversaires à x=5 et x=8, lui à x=15) : la passe en arrière est logique.
            var m=new MatchState{phase="play",actors=new[]{A("p",0,5,0,0),A("back",0,3,-12,0),A("off",0,9,15,5),A("opp",1,4,-12,1),A("d1",1,2,5,20),A("d2",1,3,8,-20)},
                ball=new BallState{kind="pass",from="p",start=new Point(0,0),end=new Point(-12,0),duration=1,elapsed=.1f,side=0}};
            var o=new DecisionAuditObserver(Dir);o.Sample(m);
            Assert.AreEqual(0,o.Counts[0]);
        }
        [Test] public void WidthStretchesDefenceSwitchesAndIsNeutralAtHalf()
        {
            Assert.AreEqual(1f,MatchSimulation.DefensiveShiftFactor(.5f),1e-6f);
            Assert.AreEqual(1f,MatchSimulation.DefensiveSpreadFactor(.5f),1e-6f);
            Assert.Less(MatchSimulation.DefensiveShiftFactor(.8f),MatchSimulation.DefensiveShiftFactor(.2f));   // attaque large : la défense glisse moins vers le ballon
            Assert.Greater(MatchSimulation.DefensiveSpreadFactor(.8f),MatchSimulation.DefensiveSpreadFactor(.2f)); // et s'écarte
            Assert.AreEqual(0f,MatchSimulation.SwitchBonus(.5f,1f),1e-6f);
            Assert.Greater(MatchSimulation.SwitchBonus(.8f,1f),MatchSimulation.SwitchBonus(.8f,.3f)); // côté encombré : changement d'aile plus tentant
            Assert.Less(MatchSimulation.SwitchBonus(.2f,1f),0f);                                      // attaque étroite : on garde le ballon du même côté
        }
        [Test] public void GoalEventCarriesTheAssisterAndOldEventsStayValid()
        {
            var events=new System.Collections.Generic.List<MatchEvent>{
                new MatchEvent{kind="goal",player="a",assist="b"},new MatchEvent{kind="goal",player="a"},new MatchEvent{kind="shot",player="c"}};
            var lines=MatchContributions.Count(events);
            Assert.AreEqual(2,lines["a"].goals);Assert.AreEqual(1,lines["b"].assists);Assert.IsFalse(lines.ContainsKey("c"));
            var back=UnityEngine.JsonUtility.FromJson<MatchEvent>("{\"kind\":\"goal\",\"player\":\"a\"}"); // ancienne sauvegarde sans passeur
            Assert.IsNull(back.assist);
            var round=UnityEngine.JsonUtility.FromJson<MatchEvent>(UnityEngine.JsonUtility.ToJson(events[0]));
            Assert.AreEqual("b",round.assist);
        }
        [Test] public void CounterModeLastsLongEnoughToReachTheShootingZone()
        {
            Assert.Greater(MatchSimulation.TransitionWindow,5f);
            Assert.LessOrEqual(MatchSimulation.TransitionWindow,10f);
        }
        [Test] public void MentalityAttackLeversStayProportionate()
        {
            Assert.LessOrEqual(Tactic.MentalityDepthShift,2f);
            // Frappes lointaines : borne haute levée (fix/mentalite-equilibre) ; un seuil plus bas fait tirer l'offensive sur des occasions moins bonnes (xG net matchup 0,33 -> 0,21), voir OffensiveMentalityShootsEarlierFromDistance.
            Assert.LessOrEqual(MatchSimulation.LongShotMentalityShift,.025f);
        }
        [Test] public void RunnerIsAnAttackerMovingTowardTheDefendersGoal()
        {
            var runner=new Actor{velocity=new Point(-6,0)};var still=new Actor{velocity=new Point(-1,0)};var away=new Actor{velocity=new Point(6,0)};
            Assert.IsTrue(MatchSimulation.IsRunner(runner,1));
            Assert.IsFalse(MatchSimulation.IsRunner(still,1));
            Assert.IsFalse(MatchSimulation.IsRunner(away,1));
        }
        [Test] public void DefenderNearARunnerAimsGoalSideOfTheAnticipatedPosition()
        {
            // Défenseur de l'équipe dir=1 (son but à x négatif côté repère du moteur : un coureur adverse se déplace vers x décroissant).
            var def=new Actor{position=new Point(10,0)};var runner=new Actor{position=new Point(8,0),velocity=new Point(-6,0)};
            var q=MatchSimulation.RunnerInterception(def,runner,new Point(10,0),1,false);
            float spot=8-6*MatchSimulation.RunnerLeadSeconds-MatchSimulation.RunnerGoalSide;
            Assert.AreEqual(10+(spot-10)*MatchSimulation.RunnerInterceptPull,q.x,.001f);
            Assert.AreEqual("track-runner",def.intent);
            var far=new Actor{position=new Point(30,0),velocity=new Point(-6,0)};var def2=new Actor{position=new Point(10,0)};
            Assert.AreEqual(10f,MatchSimulation.RunnerInterception(def2,far,new Point(10,0),1,false).x,.001f);
            Assert.AreEqual(10f,MatchSimulation.RunnerInterception(def2,runner,new Point(10,0),1,true).x,.001f,"un marquage de surface garde sa cible");
        }
        [Test] public void FullBackOverlapsOnlyAWideNonFullBackCarrierOnHisFlank()
        {
            var behind=new Point(5,18);var wing=new Point(25,22);
            var o=MatchSimulation.OverlapTarget("LB","support",20f,80f,behind,wing,"LW");
            Assert.IsTrue(o.HasValue);
            Assert.Greater(o.Value.x,wing.x,"le latéral dépasse le porteur");
            Assert.Greater(o.Value.z,wing.z,"par l'extérieur");
            Assert.IsFalse(MatchSimulation.OverlapTarget("LB","defend",20f,80f,behind,wing,"LW").HasValue);
            Assert.IsFalse(MatchSimulation.OverlapTarget("CB","support",50f,80f,behind,wing,"LW").HasValue);
            Assert.IsFalse(MatchSimulation.OverlapTarget("LB","support",20f,80f,behind,wing,"RB").HasValue,"pas deux latéraux ensemble");
            Assert.IsFalse(MatchSimulation.OverlapTarget("LB","support",20f,80f,behind,new Point(25,-22),"LW").HasValue,"porteur du côté opposé");
            Assert.IsFalse(MatchSimulation.OverlapTarget("LB","support",20f,30f,behind,wing,"LW").HasValue,"latéral épuisé");
        }
        [Test] public void CornerPlanCoversAllRoutinesAndSkewsWithCrossing()
        {
            Assert.AreEqual("central",MatchSimulation.ChooseCornerPlan(0f,50f));
            Assert.AreEqual("short",MatchSimulation.ChooseCornerPlan(.999f,50f));
            Assert.AreEqual("near",MatchSimulation.ChooseCornerPlan(MatchSimulation.CornerPlanCentral+.001f,50f));
            Assert.AreEqual("far",MatchSimulation.ChooseCornerPlan(MatchSimulation.CornerPlanCentral+MatchSimulation.CornerPlanNear+.001f,50f));
            // Un très bon centreur vise plus souvent le second poteau : même tirage, plan différent à la frontière.
            float edge=MatchSimulation.CornerPlanCentral-.005f;
            Assert.AreEqual("central",MatchSimulation.ChooseCornerPlan(edge,50f));
            Assert.AreNotEqual("central",MatchSimulation.ChooseCornerPlan(edge,95f));
            Assert.Greater(MatchSimulation.CornerPlanCentral,.5f,"corners variés mais le centre reste la base");
        }
        [Test] public void CornerDefenceGuardsGrowFromManToZonal()
        {
            Assert.AreEqual(0,MatchSimulation.ZoneGuardCount("auto"));
            Assert.AreEqual(0,MatchSimulation.ZoneGuardCount("man"));
            Assert.Less(MatchSimulation.ZoneGuardCount("mixed"),MatchSimulation.ZoneGuardCount("zonal"));
        }
        [Test] public void OffensiveMentalityShootsEarlierFromDistance()
        {
            // Mentalité à la FM : l'offensive tente plus de frappes lointaines (occasions plus nombreuses mais moins bonnes), la prudente attend une meilleure occasion ; neutre inchangée.
            float bold=MatchSimulation.LongShotPatienceFor(new Tactic{mentality=1f}),careful=MatchSimulation.LongShotPatienceFor(new Tactic{mentality=0f}),neutral=MatchSimulation.LongShotPatienceFor(new Tactic{mentality=.5f});
            Assert.AreEqual(MatchSimulation.LongShotPatience,neutral,1e-6f,"réglage neutre identique (calibration principale intacte)");
            Assert.Less(bold,neutral);Assert.Greater(careful,neutral);
            Assert.GreaterOrEqual(careful-bold,.015f,"écart assez grand pour baisser la qualité des tirs offensifs (.003 avant : effet nul)");
            Assert.Greater(bold,0f,"une frappe sans aucune chance n'est jamais préférée");
        }
        [Test] public void OffensiveMentalityPushesTheRestDefenceUp()
        {
            // Exposition à la FM : seule une mentalité offensive avance l'arrière-garde avec le ballon (espace derrière elle) ; neutre et prudente inchangées.
            Assert.AreEqual(0f,MatchSimulation.RestDefenceAdvance(new Tactic{mentality=.5f}),1e-6f);
            Assert.AreEqual(0f,MatchSimulation.RestDefenceAdvance(new Tactic{mentality=0f}),1e-6f);
            Assert.AreEqual(MatchSimulation.MentalityRestDefenceAdvance,MatchSimulation.RestDefenceAdvance(new Tactic{mentality=1f}),1e-5f);
            Assert.Greater(MatchSimulation.RestDefenceAdvance(new Tactic{mentality=.8f}),3f,"avancée visible à 0,8 (m)");
        }
        [Test] public void CountersCarryCloserBeforeShooting()
        {
            // Contre-attaque : frapper au-delà de ~26 m ne marque presque jamais (~1 %), le porteur lancé doit approcher.
            Assert.LessOrEqual(MatchSimulation.TransitionShootMax,26f);
            Assert.Greater(MatchSimulation.TransitionShootMin,15f);
        }
        [Test] public void MentalityShiftsPassRiskAndSparesCrosses()
        {
            var bold=new Tactic{mentality=1f};var careful=new Tactic{mentality=0f};var neutral=new Tactic{mentality=.5f};
            Assert.AreEqual(0f,MatchSimulation.MentalityRiskShift(neutral,"pass"),1e-5f);
            Assert.Greater(MatchSimulation.MentalityRiskShift(bold,"pass"),0f,"seuil abaissé");
            Assert.Less(MatchSimulation.MentalityRiskShift(careful,"through"),0f,"seuil relevé");
            Assert.AreEqual(0f,MatchSimulation.MentalityRiskShift(bold,"cross"));
            // Borne passée de .15 à .25 : le coût de la mentalité offensive doit être visible (matchup Mentalité : différence de buts +0,44 -> ~+0,37, réussite des passes -1 -> -2,3 points) ; au-delà, les passes perdues deviendraient dominantes.
            Assert.LessOrEqual(MatchSimulation.MentalityRiskSafety,.25f);
        }
        [Test] public void FreeKickRangeGrowsWithTheTakersSkill()
        {
            Assert.AreEqual(MatchSimulation.FreeKickShotRange,MatchSimulation.FreeKickAutoRange(MatchSimulation.FreeKickRangeReferenceSkill),1e-4f);
            Assert.Greater(MatchSimulation.FreeKickAutoRange(90),MatchSimulation.FreeKickAutoRange(40));
            Assert.Less(MatchSimulation.FreeKickAutoRange(100),MatchSimulation.FreeKickExtendedRange+1,"un spécialiste ne dépasse pas la portée « frapper »");
        }
        [Test] public void MentalityShiftsTheBlockWithTheBallByTheDeclaredDepth()
        {
            var calm=new Tactic{mentality=.2f};var bold=new Tactic{mentality=.8f};
            float gap=bold.Position(5,true,0).x-calm.Position(5,true,0).x;
            Assert.AreEqual(.6f*Tactic.MentalityDepthShift,gap,.001f);
            Assert.LessOrEqual(Tactic.MentalityDepthShift,4f,"cost proportionate : l'avancée du bloc reste modeste");
        }
        [Test] public void ConstantsKeepTheCorrectionsBounded()
        {
            Assert.Greater(MatchSimulation.BackwardPassCost,0);
            Assert.GreaterOrEqual(MatchSimulation.CarryCrowdReactCount,2);
            Assert.LessOrEqual(MatchSimulation.RunnerPullExtra,.5f);
        }
    }
}
