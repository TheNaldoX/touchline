using UnityEngine;
using Touchline.Core;

namespace Touchline
{
    public sealed partial class MatchArena
    {
        // Arbitre central : un joueur procédural en noir, hors de la liste des 22 acteurs (ombres de contact, LOD et caméras inchangés).
        PlayerView refereeView;readonly RefereeMovement refereeMovement=new RefereeMovement();Actor refereeActor;
        public Vector3? RefereePosition=>refereeView!=null?refereeView.transform.position:(Vector3?)null; // plans de film sur l'arbitre
        void BuildReferee(Transform parent)
        {
            var data=new PlayerData{id="referee",name="Arbitre",position="CM",preferredFoot="Right",heightCm=178};
            var go=new GameObject("Referee");go.transform.SetParent(parent);refereeView=go.AddComponent<PlayerView>();
            refereeView.Build(data,0,5,MatchKit.Plain(new Color(.04f,.04f,.05f)));
            refereeActor=new Actor{id="referee",side=0,slot=5,action="idle"};
        }
        // Remplaçants qui s'échauffent le long de la touche (trois silhouettes en chasubles jaunes).
        const int WarmupCount=3;PlayerView[] warmupViews;Actor[] warmupActors;Point[] warmupPositions;float warmupClock;
        void BuildWarmup(Transform parent)
        {
            warmupViews=new PlayerView[WarmupCount];warmupActors=new Actor[WarmupCount];warmupPositions=new Point[WarmupCount];
            for(int i=0;i<WarmupCount;i++){
                var data=new PlayerData{id="remplacant"+i,name="Remplaçant",position="CM",preferredFoot="Right",heightCm=172+i*4};
                var go=new GameObject("Substitute "+i);go.transform.SetParent(parent);warmupViews[i]=go.AddComponent<PlayerView>();
                warmupViews[i].Build(data,0,5,MatchKit.Plain(new Color(.95f,.82f,.1f)));
                warmupActors[i]=new Actor{id=data.id,side=0,slot=5,action="idle"};warmupPositions[i]=BenchWarmup.Position(0,i);
            }
        }
        void UpdateWarmup(float dt,bool paused,Vector3 lookAt)
        {
            if(warmupViews==null)return;
            if(!paused&&dt>0)warmupClock+=dt;
            for(int i=0;i<WarmupCount;i++){
                var before=warmupPositions[i];warmupPositions[i]=BenchWarmup.Position(warmupClock,i);
                var actor=warmupActors[i];actor.previous=paused?warmupPositions[i]:before;actor.position=warmupPositions[i];
                actor.velocity=paused||dt<=0?new Point():(warmupPositions[i]-before)/dt;
                if(actor.velocity.Length>.3f)actor.angle=(float)System.Math.Atan2(actor.velocity.x,actor.velocity.z);
                actor.action=actor.velocity.Length>.3f?"run":"idle";
                warmupViews[i].Render(actor,1,paused?1:dt,lookAt,default);
            }
        }
        void UpdateReferee(MatchState m,float dt,bool paused,Vector3 lookAt)
        {
            if(refereeView==null||m==null)return;
            var before=refereeMovement.position;
            refereeMovement.Step(m.ball.position,m.ball.velocity,paused?0:dt); // en pause, l'arbitre reste en place
            refereeActor.previous=before;refereeActor.position=refereeMovement.position;refereeActor.velocity=refereeMovement.velocity;refereeActor.angle=refereeMovement.angle;
            refereeActor.action=refereeMovement.velocity.Length>.4f?"run":"idle";
            refereeView.Render(refereeActor,1,paused?1:dt,lookAt,default);
        }
    }
}
