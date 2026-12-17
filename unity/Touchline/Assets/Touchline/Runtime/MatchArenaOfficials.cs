using UnityEngine;
using Touchline.Core;

namespace Touchline
{
    public sealed partial class MatchArena
    {
        // Arbitre central : un joueur procédural en noir, hors de la liste des 22 acteurs (ombres de contact, LOD et caméras inchangés).
        PlayerView refereeView;readonly RefereeMovement refereeMovement=new RefereeMovement();Actor refereeActor;
        void BuildReferee(Transform parent)
        {
            var data=new PlayerData{id="referee",name="Arbitre",position="CM",preferredFoot="Right",heightCm=178};
            var go=new GameObject("Referee");go.transform.SetParent(parent);refereeView=go.AddComponent<PlayerView>();
            refereeView.Build(data,0,5,MatchKit.Plain(new Color(.04f,.04f,.05f)));
            refereeActor=new Actor{id="referee",side=0,slot=5,action="idle"};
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
