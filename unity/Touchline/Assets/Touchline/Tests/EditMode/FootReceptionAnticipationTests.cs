using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Le pied du receveur part avant le contact : lecture du vol d'une passe basse (Runtime/FootReceptionAnticipation.cs).
    public class FootReceptionAnticipationTests
    {
        // Passe au sol de 12 m (1 s de vol) vers un receveur a l'arret en (12,0).
        static MatchState Pass(float elapsed,out Actor receiver)
        {
            var passer=new Actor{id="p",side=0,slot=5,position=new Point(0,0),previous=new Point(0,0)};
            receiver=new Actor{id="r",side=0,slot=8,position=new Point(12,0),previous=new Point(12,0),action="idle"};
            var opponent=new Actor{id="o",side=1,slot=4,position=new Point(30,10),previous=new Point(30,10)};
            return new MatchState{phase="play",restart=0,actors=new[]{passer,receiver,opponent},
                ball=new BallState{kind="pass",from="p",to="r",side=0,start=new Point(0,0),end=new Point(12,0),elapsed=elapsed,duration=1,startHeight=.11f,endHeight=.11f,position=new Point(12*elapsed,0)}};
        }
        [Test] public void FootOnlyPreparesInTheLastFourTenthsOfASecond()
        {
            var early=FootReceptionAnticipationSample.From(Pass(.40f,out var a),a,1);Assert.IsFalse(early.active,"ballon a 7 m : trop tot");
            var late=FootReceptionAnticipationSample.From(Pass(.70f,out var b),b,1);Assert.IsTrue(late.active);
            Assert.That(late.eta,Is.InRange(.20f,.26f),"ballon a 8,4 m, a portee (0,85 m) dans 0,23 s");
            Assert.LessOrEqual(Point.Distance(late.point,b.position),FootReceptionAnticipationSample.Reach+.01f);
            Assert.That(late.offset.x,Is.EqualTo(late.point.x-b.position.x).Within(.001f),"receveur a l'arret : le point vise est celui du terrain");
            var later=FootReceptionAnticipationSample.From(Pass(.85f,out var c),c,1);Assert.IsTrue(later.active);Assert.Less(later.eta,late.eta,"le delai diminue quand le ballon approche");
        }
        [Test] public void MovingReceiverMeetsTheBallAhead()
        {
            var m=Pass(.70f,out var r);r.action="run";r.velocity=new Point(0,4);m.ball.end=new Point(12,1.2f);
            var s=FootReceptionAnticipationSample.From(m,r,1);Assert.IsTrue(s.active);Assert.Greater(s.point.z,.5f,"le point d'arrivee suit la course du receveur");
            Assert.LessOrEqual(s.offset.Length,FootReceptionAnticipationSample.Reach+.01f,"le pied vise le ballon par rapport au joueur a l'arrivee, a portee de jambe");
            Assert.Less(System.Math.Abs(s.offset.z),System.Math.Abs(s.point.z-r.position.z)+.001f);
        }
        [Test] public void HighBallContestedBallAndOtherTargetsAreLeftToTheirOwnGestures()
        {
            var m=Pass(.70f,out var r);m.ball.loft=3;Assert.IsFalse(FootReceptionAnticipationSample.From(m,r,1).active,"ballon haut : poitrine, cuisse ou tete");
            m=Pass(.70f,out r);m.actors[2].position=new Point(12.8f,0);Assert.IsFalse(FootReceptionAnticipationSample.From(m,r,1).active,"adversaire au contact : duel");
            m=Pass(.70f,out r);m.ball.to="p";Assert.IsFalse(FootReceptionAnticipationSample.From(m,r,1).active,"passe pour un autre joueur");
            m=Pass(.70f,out r);m.ball.goalAttempt=true;Assert.IsFalse(FootReceptionAnticipationSample.From(m,r,1).active,"tir");
            m=Pass(.70f,out r);r.action="kick";Assert.IsFalse(FootReceptionAnticipationSample.From(m,r,1).active,"joueur deja dans un geste");
            m=Pass(.70f,out r);r.slot=0;Assert.IsFalse(FootReceptionAnticipationSample.From(m,r,1).active,"gardien");
        }
    }
}
