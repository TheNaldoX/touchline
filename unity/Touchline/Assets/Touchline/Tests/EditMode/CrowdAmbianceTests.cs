using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Ambiance sonore du match : stupeur, applaudissements, sifflets du public et choix du chant selon le score et l'enjeu.
    public class CrowdAmbianceTests
    {
        static MatchState Match(int venue=0)
        {
            var m=new MatchState{venueSide=venue};m.ball.position=new Point(0,0);return m;
        }
        static CrowdAudioModel Crowd(MatchState m,float stakes=0,uint seed=9){var c=new CrowdAudioModel(seed){stakes=stakes};c.Sync(m);c.Step(m,.01f);return c;}
        static List<AudioCueEvent> After(CrowdAudioModel c,MatchState m,string kind,int side,float xg=0){m.events.Add(new MatchEvent{kind=kind,side=side,time=m.clock,xg=xg});return c.Step(m,.02f);}

        [Test] public void ANearMissMakesTheStadiumGasp()
        {
            var m=Match();var c=Crowd(m);
            var post=After(c,m,"woodwork",0,.1f);Assert.IsTrue(post.Any(x=>x.cue==AudioCue.Ooh));Assert.IsTrue(post.Any(x=>x.cue==AudioCue.Chance),"la clameur d'origine reste");
            Assert.IsFalse(After(c,m,"shot",0,.05f).Any(x=>x.cue==AudioCue.Ooh),"tir sans danger : pas de stupeur");
            float home=After(c,m,"save",0,.4f).Single(x=>x.cue==AudioCue.Ooh).strength,away=After(c,m,"woodwork",1,.4f).Single(x=>x.cue==AudioCue.Ooh).strength;
            Assert.Greater(home,.5f);Assert.Less(away,1f);
        }
        [Test] public void TheHomeKeeperIsApplaudedAndVisitorsWastingTimeAreWhistled()
        {
            var m=Match();var c=Crowd(m);
            Assert.IsTrue(After(c,m,"save",1,.3f).Any(x=>x.cue==AudioCue.Applause&&x.side==0));Assert.IsFalse(After(c,m,"save",0,.3f).Any(x=>x.cue==AudioCue.Applause));
            m.clock=80*m.SecondsPerMinute;m.score[1]=1;
            Assert.IsTrue(After(c,m,"substitution",1).Any(x=>x.cue==AudioCue.Jeers));Assert.IsTrue(After(c,m,"substitution",0).Any(x=>x.cue==AudioCue.Applause));
            m.score[1]=0;Assert.IsFalse(After(c,m,"substitution",1).Any(x=>x.cue==AudioCue.Jeers),"sans avance, un changement adverse n'est pas sifflé");
            Assert.IsTrue(After(c,m,"penalty",1).Any(x=>x.cue==AudioCue.Jeers));Assert.IsFalse(After(c,m,"penalty",0).Any(x=>x.cue==AudioCue.Jeers));
        }
        [Test] public void AHomeSideTwoDownIsWhistledByItsOwnCrowd()
        {
            var m=Match();var c=Crowd(m);m.score[1]=2;m.clock=61*m.SecondsPerMinute;int jeers=0;
            float step=m.SecondsPerMinute/20f;
            for(int i=0;i<500;i++){m.clock+=step;jeers+=c.Step(m,.5f).Count(x=>x.cue==AudioCue.Jeers);}   // 25 minutes de match
            Assert.That(jeers,Is.InRange(2,6));
            var calm=Match();var quiet=Crowd(calm);calm.clock=61*calm.SecondsPerMinute;jeers=0;for(int i=0;i<500;i++){calm.clock+=step;jeers+=quiet.Step(calm,.5f).Count(x=>x.cue==AudioCue.Jeers);}
            Assert.AreEqual(0,jeers);
            m.score[1]=3;m.events.Add(new MatchEvent{kind="goal",side=1,time=m.clock});Assert.IsTrue(c.Step(m,.02f).Any(x=>x.cue==AudioCue.Jeers),"troisième but d'écart : bronca");
        }
        [Test] public void ABigFixtureOpensWithTheHymnAndReactsLouder()
        {
            var m=Match();var big=new CrowdAudioModel(4){stakes=1};big.Sync(m);var first=big.Step(m,.02f);
            Assert.IsTrue(first.Any(x=>x.cue==AudioCue.Chant&&x.variant==CrowdAudioModel.ChantHymn));
            var o=Match();var plain=new CrowdAudioModel(4);plain.Sync(o);Assert.IsFalse(plain.Step(o,.02f).Any(x=>x.cue==AudioCue.Chant));
            float loud=After(big,m,"penalty",1).Single(x=>x.cue==AudioCue.Jeers).strength,usual=After(plain,o,"penalty",1).Single(x=>x.cue==AudioCue.Jeers).strength;Assert.Greater(loud,usual);
            m.clock=80*m.SecondsPerMinute;Assert.Greater(CrowdAudioModel.Target(m,1,1)-CrowdAudioModel.Target(m,1,0),CrowdAudioModel.StakesLevel+.05f,"fin serrée d'une affiche");
        }
        [Test] public void TheChantFollowsTheScore()
        {
            HashSet<int> Variants(int homeGoals,int awayGoals,float fromMinute,float stakes)
            {
                var m=Match();m.score[0]=homeGoals;m.score[1]=awayGoals;m.clock=fromMinute*m.SecondsPerMinute;m.ball.position=new Point(40,0);var c=Crowd(m,stakes,11);var seen=new HashSet<int>();
                for(int i=0;i<4000&&m.clock<89*m.SecondsPerMinute;i++){m.clock+=m.SecondsPerMinute/20f;foreach(var x in c.Step(m,.5f))if(x.cue==AudioCue.Chant)seen.Add(x.variant);}
                return seen;
            }
            CollectionAssert.Contains(Variants(0,1,30,0),CrowdAudioModel.ChantPush);
            CollectionAssert.Contains(Variants(1,0,76,0),CrowdAudioModel.ChantHymn);
            CollectionAssert.AreEquivalent(new[]{CrowdAudioModel.ChantClassic},Variants(0,0,10,0).Where(v=>v!=CrowdAudioModel.ChantPush).ToArray());
            CollectionAssert.DoesNotContain(Variants(1,0,10,0),CrowdAudioModel.ChantAway);
        }
        [Test] public void TheAwayEndSingsWhenItsTeamLeadsAStunnedStadium()
        {
            var m=Match();var c=Crowd(m,0,5);m.score[1]=1;m.clock=20*m.SecondsPerMinute;m.events.Add(new MatchEvent{kind="goal",side=1,time=m.clock});c.Step(m,.02f);int away=0;
            for(int i=0;i<400;i++){m.clock+=m.SecondsPerMinute/20f;away+=c.Step(m,.2f).Count(x=>x.cue==AudioCue.Chant&&x.variant==CrowdAudioModel.ChantAway&&x.side==1);}
            Assert.Greater(away,0);
        }
        [Test] public void ADrawIsPolitelyApplaudedAndANeutralGroundTakesNoSide()
        {
            var m=Match();var c=Crowd(m);Assert.IsTrue(After(c,m,"fulltime",0).Any(x=>x.cue==AudioCue.Applause));
            var n=Match(-1);var neutral=Crowd(n);n.clock=80*n.SecondsPerMinute;n.score[1]=1;
            Assert.IsFalse(After(neutral,n,"substitution",1).Any());Assert.IsFalse(After(neutral,n,"penalty",1).Any(x=>x.cue==AudioCue.Jeers));Assert.IsFalse(After(neutral,n,"fulltime",0).Any(x=>x.cue==AudioCue.Applause));
        }
    }
}
