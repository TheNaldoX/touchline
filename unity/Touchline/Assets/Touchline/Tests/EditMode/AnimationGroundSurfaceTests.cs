using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    public class AnimationGroundSurfaceTests
    {
        [TestCase(30,160)] [TestCase(60,160)] [TestCase(120,160)]
        [TestCase(30,205)] [TestCase(60,205)] [TestCase(120,205)]
        public void FallingHandSupportRemainsAboveTurfAndStillWhenPaused(int fps,int stature)
        {
            var go=new GameObject("Falling fingers");var mesh=new Mesh();try{
                var view=go.AddComponent<PlayerView>();view.Build(new PlayerData{id="falling-hands",heightCm=stature},0,6,Color.white);
                var actor=new Actor{slot=6,action="idle"};for(int i=0;i<fps/2;i++)view.Render(actor,1,1f/fps);
                var skin=go.GetComponentInChildren<SkinnedMeshRenderer>();var weights=skin.sharedMesh.boneWeights;
                for(int i=0;i<=fps*2.4f;i++){
                    float time=i/(float)fps;actor.action=time<MatchSimulation.ContactFallDuration?"fall":"idle";actor.actionKind="tackled-fall";actor.actionSequence=1;actor.actionTime=Mathf.Max(0,MatchSimulation.ContactFallDuration-time);
                    string state=JsonUtility.ToJson(actor);view.Render(actor,1,1f/fps);
                    skin.BakeMesh(mesh,true);var vertices=mesh.vertices;
                    for(int v=0;v<vertices.Length;v++)if(skin.bones[weights[v].boneIndex0].name.StartsWith("finger"))
                        Assert.GreaterOrEqual(skin.transform.TransformPoint(vertices[v]).y,-.025f,"Visible finger penetrates at "+time);
                    var left=go.GetComponentsInChildren<Transform>();var positions=new Vector3[left.Length];for(int b=0;b<left.Length;b++)positions[b]=left[b].position;
                    for(int pause=0;pause<5;pause++)view.Render(actor,1,0);
                    for(int b=0;b<left.Length;b++)if(left[b].name.StartsWith("finger"))Assert.Less(Vector3.Distance(positions[b],left[b].position),.003f,"Paused finger moved at "+time);
                    Assert.AreEqual(state,JsonUtility.ToJson(actor));Assert.AreEqual(Vector3.zero,go.transform.position);
                }
            }finally{Object.DestroyImmediate(mesh);Object.DestroyImmediate(go);}
        }
        [TestCase(-1,30,160)] [TestCase(1,30,205)]
        [TestCase(-1,60,185)] [TestCase(1,60,185)]
        [TestCase(-1,120,205)] [TestCase(1,120,160)]
        public void CapturedDiveKeepsShoulderSleevesAboveTurfWithoutMovingActor(int side,int hz,int stature)
        {
            bool mode=PlayerView.UseMecanim;PlayerView.UseMecanim=true;
            var go=new GameObject("Keeper shoulder contact");var baked=new Mesh();
            try{
                var view=go.AddComponent<PlayerView>();view.Build(new PlayerData{id="shoulder-clearance",heightCm=stature},0,0,Color.yellow);
                var actor=new Actor{slot=0,action="idle"};float dt=1f/hz;
                for(int i=0;i<hz;i++)view.Render(actor,1,dt);
                actor.action="dive";actor.actionKind="save-catch";actor.actionSequence=1;
                actor.actionContactTime=.18f;actor.actionTarget=new Point(side*1.1f,.42f);actor.actionHeight=.22f;actor.diveSide=side;
                var skin=go.GetComponentInChildren<SkinnedMeshRenderer>();var weights=skin.sharedMesh.boneWeights;
                float lowest=100;int samples=0;
                for(int frame=0;frame<=hz;frame++){
                    actor.actionTime=MatchSimulation.KeeperDiveDuration-frame*dt;view.Render(actor,1,dt,new Vector3(side*1.1f,.22f,.42f));
                    Assert.Less(go.transform.position.sqrMagnitude,.000001f,"Visual ground contact must not displace the simulated actor");
                    skin.BakeMesh(baked,true);var vertices=baked.vertices;
                    for(int v=0;v<vertices.Length;v++)if(skin.bones[weights[v].boneIndex0].name.StartsWith("upperarm01")){
                        lowest=Mathf.Min(lowest,skin.transform.TransformPoint(vertices[v]).y);samples++;
                    }
                }
                Assert.Greater(samples,0);Assert.GreaterOrEqual(lowest,-.002f,"Sleeve surface below pitch");
            }finally{Object.DestroyImmediate(baked);Object.DestroyImmediate(go);PlayerView.UseMecanim=mode;}
        }
        [TestCase(-1,30,160)] [TestCase(1,30,205)]
        [TestCase(-1,60,185)] [TestCase(1,60,185)]
        [TestCase(-1,120,205)] [TestCase(1,120,160)]
        public void DiveRecoveryKeepsTheShinSurfaceAbovePitch(int side,int hz,int stature)
        {
            bool mode=PlayerView.UseMecanim;PlayerView.UseMecanim=true;
            var go=new GameObject("Keeper shin clearance");var baked=new Mesh();
            try{
                var view=go.AddComponent<PlayerView>();view.Build(new PlayerData{id="surface-dive",heightCm=stature},0,0,Color.yellow);
                var actor=new Actor{slot=0,action="idle"};float dt=1f/hz;
                for(int i=0;i<20;i++)view.Render(actor,1,.02f);
                actor.actionSequence=1;actor.actionKind="save-catch";actor.actionContactTime=.18f;
                actor.actionTarget=new Point(side*1.1f,.42f);actor.actionHeight=.22f;actor.diveSide=side;
                var skin=go.GetComponentInChildren<SkinnedMeshRenderer>();var weights=skin.sharedMesh.boneWeights;var bones=skin.bones;
                float lowest=float.PositiveInfinity;int samples=0;
                for(int frame=0;frame<=3*hz;frame++){
                    float t=frame*dt;actor.action=t<=MatchSimulation.KeeperDiveDuration?"dive":"idle";actor.actionTime=Mathf.Max(0,MatchSimulation.KeeperDiveDuration-t);
                    view.Render(actor,1,dt,new Vector3(side*1.1f,.22f,.42f));
                    if(t<.6f)continue; // Recovery, after the ball contact; full-body coverage remains in the test below.
                    skin.BakeMesh(baked,true);var vertices=baked.vertices;
                    for(int v=0;v<vertices.Length;v++){
                        if(!bones[weights[v].boneIndex0].name.StartsWith("lowerleg"))continue;
                        lowest=Mathf.Min(lowest,skin.transform.TransformPoint(vertices[v]).y);samples++;
                    }
                }
                Assert.Greater(samples,0);TestContext.WriteLine("Recovery shin surface minimum: "+lowest+" m");
                Assert.GreaterOrEqual(lowest,-.025f,"The shin must not sink into the pitch during recovery");
            }finally{Object.DestroyImmediate(baked);Object.DestroyImmediate(go);PlayerView.UseMecanim=mode;}
        }
        [TestCase(30)] [TestCase(60)] [TestCase(120)]
        public void ThrowRecoveryKeepsBootsAbovePitch(int hz)
        {
            var go=new GameObject("Throw support regression");
            try{
                var view=go.AddComponent<PlayerView>();view.Build(new PlayerData{id="surface-throw",heightCm=180},0,9,Color.white);
                var actor=new Actor{slot=9,action="idle"};float dt=1f/hz;
                for(int i=0;i<hz;i++)view.Render(actor,1,dt);
                actor.actionSequence=1;actor.actionKind="throw";actor.actionContactTime=.5f;actor.actionHeight=1.8f;actor.actionTarget=new Point(.1f,.42f);
                var meshes=go.GetComponentsInChildren<MeshFilter>();float lowest=100;string part="";float when=0;
                for(int i=0;i<2*hz;i++){
                    float t=i*dt;actor.action=t<=1.1f?"throw":"idle";actor.actionTime=Mathf.Max(0,1.1f-t);view.Render(actor,1,dt,new Vector3(.1f,1.8f,.42f));
                    foreach(var mesh in meshes)Measure(mesh.sharedMesh.vertices,mesh.transform.localToWorldMatrix,mesh.name,t,ref lowest,ref part,ref when);
                }
                Assert.GreaterOrEqual(lowest,-.025f,"Boot below pitch at "+when+"s: "+part);
            }finally{Object.DestroyImmediate(go);}
        }
        [TestCase("kick",1,.11f)] [TestCase("header",1,2.05f)] [TestCase("throw",1,1.8f)]
        [TestCase("tackle",1,.11f)] [TestCase("miscontrol",1,.11f)] [TestCase("hurt",1,.11f)]
        [TestCase("dive",1,.22f)] [TestCase("dive",-1,.22f)]
        [TestCase("dive",1,1.1f)] [TestCase("dive",-1,1.1f)]
        [TestCase("dive",1,2.2f)] [TestCase("dive",-1,2.2f)]
        [TestCase("keeper-roll",1,.24f)] [TestCase("keeper-throw",1,1.78f)]
        [TestCase("control",1,.11f)] [TestCase("block",1,.4f)] [TestCase("block",1,1.1f)]
        [TestCase("claim",1,.7f)] [TestCase("keeper-hold",1,1.1f)]
        [TestCase("place-ball",1,.11f)] [TestCase("keeper-rise",1,1.1f)]
        [TestCase("idle",1,.11f)] [TestCase("run",1,.11f)] [TestCase("pivot",1,.11f)]
        [TestCase("dive",1,.22f,160)] [TestCase("dive",-1,.22f,205)]
        [TestCase("miscontrol",1,.11f,205)] [TestCase("keeper-roll",1,.24f,160)]
        [TestCase("dive",1,.22f,185,true)] [TestCase("dive",-1,.22f,185,true)]
        [TestCase("dive",1,1.1f,185,true)] [TestCase("dive",-1,1.1f,185,true)]
        [TestCase("dive",-1,.22f,160,true)] [TestCase("dive",1,2.2f,205,true)]
        [TestCase("tackle",1,.11f,160,false,true)] [TestCase("tackle",-1,.11f,205,false,true)]
        [TestCase("header",1,1.85f,160)] [TestCase("header",1,2.25f,205)]
        [TestCase("control-chest",1,1.25f,160)] [TestCase("control-chest",-1,1.60f,205)]
        [TestCase("control-thigh",1,.83f,160)] [TestCase("control-thigh",-1,1.07f,205)]
        [TestCase("fall",1,.11f,160)] [TestCase("fall",-1,.11f,205)]
        [TestCase("slide",1,.11f,160)] [TestCase("slide",-1,.11f,205)]
        [TestCase("aerial-contest",1,1.8f,160)] [TestCase("aerial-contest",-1,2.25f,205)]
        public void RenderedBodyAndBootSurfacesStayAboveThePitch(string action,int side,float height,int playerHeight=0,bool parry=false,bool withdrawn=false)
        {
            var go=new GameObject("Surface clearance "+action);var baked=new Mesh();
            try{
                bool keeper=action=="dive"||action=="claim"||action=="place-ball"||action.StartsWith("keeper-");var view=go.AddComponent<PlayerView>();
                view.Build(new PlayerData{id="surface-"+action,heightCm=playerHeight>0?playerHeight:keeper?185:180},0,keeper?0:9,Color.white);
                var actor=new Actor{slot=keeper?0:9,action="idle"};for(int i=0;i<20;i++)view.Render(actor,1,.02f);
                float duration=action=="dive"?MatchSimulation.KeeperDiveDuration:action=="throw"?1.1f:action=="hurt"?2:action=="tackle"?.75f:MatchSimulation.HandDistribution(action)?1.08f:action=="miscontrol"?.4f:action=="control"?.3f:action=="block"?.45f:action=="claim"?.8f:action=="place-ball"?MatchSimulation.KeeperPlaceDuration:action=="keeper-rise"?MatchSimulation.KeeperRiseDuration:action=="keeper-hold"||action=="idle"||action=="run"||action=="pivot"?3:.64f;
                actor.action=action;actor.actionKind=action=="dive"?(parry||height>2?"save-parry":"save-catch"):action=="tackle"?MatchSimulation.StandingDuel:action=="kick"?"pass":action;
                actor.actionSequence=1;actor.diveSide=side;actor.actionContactTime=action=="dive"?.18f:action=="tackle"?.2f:action=="header"?.12f:action=="throw"?.5f:.48f;
                actor.actionTarget=new Point(action=="dive"?side*1.1f:action=="tackle"?side*.85f:action.StartsWith("keeper-")?-.2f:.1f,.42f);actor.actionHeight=height;
                if(action==MatchSimulation.ChestControl||action==MatchSimulation.ThighControl){actor.action="control";duration=MatchSimulation.BodyControlDuration(action);actor.actionTarget=new Point(side*.12f,.3f);}
                if(action=="fall")duration=MatchSimulation.ContactFallDuration;
                if(action=="slide"){duration=MatchSimulation.SlidingDuelDuration;actor.actionTarget=new Point(side*.12f,.85f);}
                var skins=go.GetComponentsInChildren<SkinnedMeshRenderer>();var boots=go.GetComponentsInChildren<MeshFilter>();float lowest=100;string lowestPart="";float lowestTime=0;
                for(int frame=0;frame<=130;frame++){
                    float time=frame*.02f;actor.actionTime=Mathf.Max(0,duration-time);if(time>duration)actor.action="idle";
                    if(withdrawn&&time>=.1f){actor.tackleWithdrawFrom=.65f;actor.actionTime=Mathf.Max(0,MatchSimulation.TackleRecovery*.35f-(time-.1f));if(actor.actionTime<=0)actor.action="idle";}
                    if(action=="run"){actor.velocity=new Point(0,3);actor.previous=actor.position;actor.position+=actor.velocity*.02f;actor.stride+=.06f;}
                    if(action=="pivot"){actor.action="idle";actor.angle=Mathf.Min(time,1)*Mathf.PI;}
                    var ball=new Vector3(actor.actionTarget.x,height,actor.actionTarget.z);
                    if(action==MatchSimulation.ChestControl||action==MatchSimulation.ThighControl){var controlled=new BallState{setupHeight=height,controlDuration=duration,controlElapsed=time};ball=Vector3.Lerp(ball,new Vector3(ball.x,.11f,.4f),MatchSimulation.BodyControlProgress(actor,controlled));}
                    if(MatchSimulation.HandDistribution(action)&&time<=.48f){var setup=new BallState{kind=action,setupStart=new Point(0,.36f),setupHeight=1.1f,start=actor.actionTarget,startHeight=height,end=new Point(0,18)};var p=MatchSimulation.KeeperDistributionPreparation(setup,time/.48f,out float y);ball=new Vector3(p.x,y,p.z);}
                    if(action=="place-ball")ball.y=Mathf.Lerp(1.1f,.11f,Mathf.SmoothStep(0,1,time/duration));
                    view.Render(actor,1,.02f,ball);
                    if(frame%5!=0)continue;
                    foreach(var skin in skins){
                        skin.BakeMesh(baked,true);var vertices=baked.vertices;float before=lowest;
                        Measure(vertices,skin.transform.localToWorldMatrix,skin.name,time,ref lowest,ref lowestPart,ref lowestTime);
                        if(lowest<before){
                            int index=0;float heightMin=float.PositiveInfinity;
                            for(int v=0;v<vertices.Length;v++){float y=skin.transform.TransformPoint(vertices[v]).y;if(y<heightMin){heightMin=y;index=v;}}
                            var weight=skin.sharedMesh.boneWeights[index];
                            lowestPart+=" / "+skin.bones[weight.boneIndex0].name;
                        }
                    }
                    foreach(var boot in boots)Measure(boot.sharedMesh.vertices,boot.transform.localToWorldMatrix,boot.name,time,ref lowest,ref lowestPart,ref lowestTime);
                }
                TestContext.WriteLine(action+" minimum surface height "+lowest+" m at "+lowestTime+" s ("+lowestPart+")");
                Assert.GreaterOrEqual(lowest,parry?-.002f:-.025f,"Visible geometry below pitch: "+lowestPart+" at "+lowestTime+" seconds");
            }finally{Object.DestroyImmediate(baked);Object.DestroyImmediate(go);}
        }
        static void Measure(Vector3[] vertices,Matrix4x4 matrix,string part,float time,ref float lowest,ref string lowestPart,ref float lowestTime)
        {
            foreach(var vertex in vertices){float y=matrix.MultiplyPoint3x4(vertex).y;if(y<lowest){lowest=y;lowestPart=part;lowestTime=time;}}
        }
    }
}
