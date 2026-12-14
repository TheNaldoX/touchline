using System.Linq;
using System.Text;
using NUnit.Framework;
using Touchline.Core;
using UnityEngine;
namespace Touchline.Tests
{
    // Diagnostic temporaire (branche diag seulement).
    public class DiagAnim4Tests
    {
        [TestCase(182,-1,90f,"lowerleg01.L")]
        public void Restart(int height,int side,float heading,string bone)
        {
            int fps=120;var go=new GameObject("diag");var sb=new StringBuilder();
            try{
                var view=go.AddComponent<PlayerView>();view.Build(new PlayerData{id="slide-run",heightCm=height},0,2,Color.white);
                var actor=new Actor{slot=2,action="idle"};view.DebugState=view.FootLockState;for(int i=0;i<20;i++)view.Render(actor,1,1f/fps);
                var j=go.GetComponentsInChildren<Transform>().Single(b=>b.name==bone);var prev=go.transform.InverseTransformPoint(j.position);
                var ball=new Vector3(side*.12f,.11f,.14f);var direction=new Vector3(Mathf.Sin(heading*Mathf.Deg2Rad),0,Mathf.Cos(heading*Mathf.Deg2Rad));
                string lastTrace="";float best=0;string bestText="";PlayerView.DebugBone=bone;
                for(int frame=0;frame<=fps*3;frame++){
                    float time=frame/(float)fps;actor.previous=actor.position;
                    if(time<MatchSimulation.SlidingDuelDuration){actor.action="idle";actor.actionKind="";actor.actionTime=0;actor.position=new Point();actor.velocity=new Point();}
                    else{float running=Mathf.Max(0,time-1.8f),speed=Mathf.Min(4.8f,running*6),d=running<=.8f?3*running*running:1.92f+(running-.8f)*4.8f;
                        actor.action=running>0?"run":"idle";actor.actionKind="";actor.actionTime=0;actor.angle=running>0?heading*Mathf.Deg2Rad:0;
                        actor.velocity=new Point(direction.x*speed,direction.z*speed);actor.position=new Point(direction.x*d,direction.z*d);}
                    actor.stride+=Point.Distance(actor.previous,actor.position);
                    PlayerView.DebugTrace=new StringBuilder();view.Render(actor,1,1f/fps,ball);string trace=PlayerView.DebugTrace.ToString();PlayerView.DebugTrace=null;
                    var local=go.transform.InverseTransformPoint(j.position);float v=Vector3.Distance(prev,local)*fps;prev=local;
                    if(time>=1.7f&&time<=2.35f&&v>best){best=v;bestText=$"frame={frame} t={time:F3} v={v:F2} yaw={go.transform.eulerAngles.y:F1}\nPREV {lastTrace}\nCUR {trace}";}
                    lastTrace=trace;
                }
                TestContext.WriteLine(bestText);
            }finally{Object.DestroyImmediate(go);PlayerView.DebugTrace=null;}
            Assert.Fail("diag");
        }
        [TestCase(205)]
        public void Thigh(int stature)
        {
            var go=new GameObject("diag thigh");
            try{
                bool left=true;string kind=MatchSimulation.ThighControl;
                var view=go.AddComponent<PlayerView>();view.Build(new PlayerData{id="body-control",heightCm=stature,preferredFoot="Left"},0,9,Color.white);view.DebugState=view.FootLockState;
                PlayerView.DebugBone="lowerleg01.L";
                float height=stature*.01f*.52f,duration=MatchSimulation.BodyControlDuration(kind);
                var actor=new Actor{slot=9,action="control",actionKind=kind,actionSequence=1,actionHeight=height,actionTarget=new Point(.12f,.30f)};
                var point=new Vector3(actor.actionTarget.x,height,.30f);float best=0;string bestText="",lastTrace="";Vector3 last=default;
                for(int frame=0;frame<=80;frame++){
                    float time=frame*.01f;actor.actionTime=Mathf.Max(0,duration-time);if(time>duration)actor.action="idle";
                    var ball=new BallState{setupHeight=height,controlDuration=duration,controlElapsed=time};
                    var ballPoint=Vector3.Lerp(point,new Vector3(point.x,.11f,.4f),MatchSimulation.BodyControlProgress(actor,ball));
                    PlayerView.DebugTrace=new StringBuilder();view.Render(actor,1,.01f,ballPoint);string trace=PlayerView.DebugTrace.ToString();PlayerView.DebugTrace=null;
                    var touch=view.ThighContactPosition(left);float d=frame>0?Vector3.Distance(touch,last):0;last=touch;
                    if(d>best){best=d;bestText=$"frame={frame} step={d:F3} touch={touch}\nPREV {lastTrace}\nCUR {trace}";}
                    lastTrace=trace;
                }
                TestContext.WriteLine(bestText);
            }finally{Object.DestroyImmediate(go);PlayerView.DebugTrace=null;}
            Assert.Fail("diag");
        }
        [TestCase(215,1)]
        public void SlideRecovery(int height,int side)
        {
            int fps=120;var go=new GameObject("diag rec");
            try{
                var view=go.AddComponent<PlayerView>();view.Build(new PlayerData{id="slide-recovery",heightCm=height},0,2,Color.white);view.DebugState=view.FootLockState;
                var actor=new Actor{slot=2,action="idle"};for(int i=0;i<30;i++)view.Render(actor,1,1f/fps);
                var j=go.GetComponentsInChildren<Transform>().Single(b=>b.name=="lowerleg01.L");var prev=j.position;PlayerView.DebugBone="lowerleg01.L";
                var ball=new Vector3(side*.12f,.11f,.14f);actor.action="slide";actor.actionKind=MatchSimulation.SlidingDuel;actor.actionSequence=1;actor.actionContactTime=MatchSimulation.SlidingDuelContact;actor.diveSide=side;actor.actionTarget=new Point(ball.x,ball.z);actor.actionHeight=.11f;
                string lastTrace="";float best=0;string bestText="";
                for(int frame=0;frame<=fps*2;frame++){
                    float time=frame/(float)fps;actor.actionTime=Mathf.Max(0,MatchSimulation.SlidingDuelDuration-time);if(time>MatchSimulation.SlidingDuelDuration)actor.action="idle";
                    PlayerView.DebugTrace=new StringBuilder();view.Render(actor,1,1f/fps,ball);string trace=PlayerView.DebugTrace.ToString();PlayerView.DebugTrace=null;
                    float v=Vector3.Distance(prev,j.position)*fps;prev=j.position;
                    if(time>=.48f&&v>best){best=v;bestText=$"frame={frame} t={time:F3} v={v:F2}\nPREV {lastTrace}\nCUR {trace}";}
                    lastTrace=trace;
                }
                TestContext.WriteLine(bestText);
            }finally{Object.DestroyImmediate(go);PlayerView.DebugTrace=null;}
            Assert.Fail("diag");
        }
        [TestCase(182,60,1)]
        public void SlidePauseUnused(int height,int fps,int side)
        {
            var go=new GameObject("diag slide");var sb=new StringBuilder();
            try{
                var view=go.AddComponent<PlayerView>();view.Build(new PlayerData{id="slide-pause",heightCm=height},0,3,Color.blue);
                var actor=new Actor{id="slide-pause",slot=3,action="run",velocity=new Point(0,4)};float dt=1f/fps;
                for(int i=0;i<fps;i++){actor.previous=actor.position;actor.position+=actor.velocity*dt;view.Render(actor,1,dt);}
                actor.previous=actor.position;actor.velocity=new Point();actor.action="slide";actor.actionKind=MatchSimulation.SlidingDuel;actor.actionSequence=1;actor.diveSide=side;actor.actionTime=MatchSimulation.SlidingDuelDuration;actor.actionContactTime=MatchSimulation.SlidingDuelContact;
                var ball=new Vector3(actor.position.x,0,actor.position.z)+new Vector3(side*.12f,.11f,.65f);actor.actionTarget=new Point(ball.x,ball.z);actor.actionHeight=ball.y;
                sb.Append($"actor={actor.position.x:F3},{actor.position.z:F3} root={go.transform.position} ball={ball}\n");
                for(int f=0;f<20;f++)view.Render(actor,1,dt,ball);
                float elapsed=0;int k=0;
                while(elapsed<MatchSimulation.SlidingDuelContact){float next=Mathf.Min(MatchSimulation.SlidingDuelContact,elapsed+dt);actor.actionTime=MatchSimulation.SlidingDuelDuration-next;view.Render(actor,1,next-elapsed,ball);elapsed=next;
                    if(k++%3==0)sb.Append($"t={elapsed:F3} root={go.transform.position.z:F3} yaw={go.transform.eulerAngles.y:F1} boot={view.BootContactPosition(side>0)} footL={view.FootPosition(true)} footR={view.FootPosition(false)}\n");}
                sb.Append($"miss={Vector3.Distance(view.BootContactPosition(side>0),ball):F3}");
                TestContext.WriteLine(sb.ToString());
            }finally{Object.DestroyImmediate(go);}
            Assert.Fail("diag");
        }
        [TestCase(false)]
        public void Plant(bool left)
        {
            var go=new GameObject("diag plant");var sb=new StringBuilder();
            try{
                var view=go.AddComponent<PlayerView>();view.Build(new PlayerData{id="support-continuity",heightCm=182,preferredFoot=left?"Left":"Right"},0,9,Color.white);
                var actor=new Actor{id="support-continuity",slot=9,action="run",velocity=new Point(0,3.5f)};
                for(int frame=0;frame<50;frame++){actor.previous=actor.position;actor.position+=actor.velocity/60;view.Render(actor,1,1f/60);}
                var support=view.FootPosition(!left);actor.previous=actor.position;actor.velocity=new Point();actor.action="kick";actor.actionKind="pass";actor.actionSequence=1;
                var ball=new Vector3(actor.position.x,.11f,actor.position.z+.42f);actor.actionTarget=new Point(ball.x,ball.z);actor.actionHeight=ball.y;
                bool kickName=PlayerView.HumanSidesSwapped?!left:left;PlayerView.DebugBone=kickName?"foot.R":"foot.L";view.DebugState=view.FootLockState;
                sb.Append($"support0={support} root={go.transform.position} other={view.FootPosition(left)}\n");
                for(int frame=0;frame<=18;frame++){
                    actor.actionTime=.64f-frame*.01f;PlayerView.DebugTrace=new StringBuilder();view.Render(actor,1,.01f,ball);
                    var s=view.FootPosition(!kickName);if(true)sb.Append($"f{frame} slide={Vector3.ProjectOnPlane(s-support,Vector3.up).magnitude:F3} sup={s} root={go.transform.position.z:F3} | {PlayerView.DebugTrace}\n");PlayerView.DebugTrace=null;
                }
                TestContext.WriteLine(sb.ToString());
            }finally{Object.DestroyImmediate(go);PlayerView.DebugTrace=null;}
            Assert.Fail("diag");
        }
    }
}
