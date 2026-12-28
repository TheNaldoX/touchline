using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Touchline
{
    // Buteur qui marche (entre ReceiveMaxSpeed et ArmsOutMinSpeed) : avant, aucun geste (les gestes a l'arret font des pas sur place, la course
    // bras ecartes glisse a cette allure). Le haut du corps du poing leve (« Celebration Fist Pump ») est pose sur les jambes de la locomotion
    // par un calque masque (buste, tete, bras, doigts). Le calque n'existe que pendant le geste : le graphe des autres joueurs ne change pas.
    public sealed partial class PlayerView
    {
        const string WalkingCelebrationKey="(marche) Celebration Fist Pump"; // repere du choix, pas un clip
        const float WalkingCelebrationEntry=.3f; // s : fondu d'entree du calque
        static AvatarMask upperBodyMask;
        static AvatarMask UpperBodyMask{get{
            if(upperBodyMask==null){
                upperBodyMask=new AvatarMask();
                for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++){
                    var part=(AvatarMaskBodyPart)i;
                    upperBodyMask.SetHumanoidBodyPartActive(part,part==AvatarMaskBodyPart.Body||part==AvatarMaskBodyPart.Head||part==AvatarMaskBodyPart.LeftArm||part==AvatarMaskBodyPart.RightArm||part==AvatarMaskBodyPart.LeftFingers||part==AvatarMaskBodyPart.RightFingers);
                }
            }
            return upperBodyMask;}}
        AnimationPlayableOutput mecanimOutput;AnimationLayerMixerPlayable upperLayer;AnimationClipPlayable upperPlayable;
        float upperWeight,upperEntryTime;
        public float WalkingCelebrationWeight=>upperLayer.IsValid()?upperWeight:0;
        public string MecanimUpperClip=>upperLayer.IsValid()&&upperWeight>0?WalkingCelebrationKey:null;

        void WalkingCelebration(bool wanted,float reactionTime,float dt,bool reset)
        {
            if(wanted&&!upperLayer.IsValid()){
                upperPlayable=AnimationClipPlayable.Create(mecanimGraph,MecanimClips[FistPumpClip]);upperPlayable.SetApplyFootIK(false);upperPlayable.SetSpeed(0);
                upperLayer=AnimationLayerMixerPlayable.Create(mecanimGraph,2);
                mecanimGraph.Connect(mecanimMixer,0,upperLayer,0);mecanimGraph.Connect(upperPlayable,0,upperLayer,1);
                upperLayer.SetInputWeight(0,1);upperLayer.SetLayerMaskFromAvatarMask(1,UpperBodyMask);
                mecanimOutput.SetSourcePlayable(upperLayer);
                upperEntryTime=reset?0:reactionTime;upperWeight=0;
            }
            if(!upperLayer.IsValid())return;
            if(wanted){
                float elapsed=Mathf.Max(0,reactionTime-upperEntryTime);
                upperWeight=Mathf.SmoothStep(0,1,elapsed/WalkingCelebrationEntry)*(1-Mathf.SmoothStep(0,1,(reactionTime-CelebrationFadeStart)/CelebrationFadeLength));
                upperPlayable.SetTime(Mathf.Clamp(elapsed,0,(float)upperPlayable.GetAnimationClip().length-.001f));
            }else upperWeight=reset?0:Mathf.MoveTowards(upperWeight,0,Mathf.Max(0,dt)/ActionFadeOut);
            upperLayer.SetInputWeight(1,upperWeight);
            if(!wanted&&upperWeight<=0){
                mecanimOutput.SetSourcePlayable(mecanimMixer);
                mecanimGraph.Disconnect(upperLayer,0);mecanimGraph.Disconnect(upperLayer,1);
                upperPlayable.Destroy();upperLayer.Destroy();
            }
        }
    }
}
