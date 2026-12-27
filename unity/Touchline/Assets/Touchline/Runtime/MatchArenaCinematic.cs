using Touchline.Core;
using UnityEngine;

namespace Touchline
{
    // Cinématique pré-calculée d'un but (GoalCinematic) : jouée après le ralenti, avant la célébration filmée dans le
    // stade. Présentation seulement : le match reste figé (comme pendant le ralenti), la caméra 3D est coupée le temps
    // de la vidéo. Sans fichier pour l'ambiance du match, réglage coupé ou lecture en panne : rien ne change.
    public sealed partial class MatchArena
    {
        GoalCinematic goalClip;MatchEvent goalClipEvent;bool goalClipShown,goalClipCameraWasOn;
        bool cineFloodlit;MatchKit[] cineKits;
        public bool GoalClipActive=>goalClip!=null&&goalClip.Active;
        public bool GoalClipShown=>GoalClipActive&&goalClipShown;
        // Films CI : cinématique de but de l'équipe `side`, depuis l'état courant, sans célébration ensuite.
        public bool FilmGoalClip(int side){return Ready&&Simulation!=null&&StartGoalClip(new MatchEvent{kind="goal",side=side});}

        bool StartGoalClip(MatchEvent goal)
        {
            if(!CeremoniesAllowed||!Application.isPlaying||!GoalCinematic.Enabled||Viewport==null||!Viewport.Bound||cineKits==null||goal.side<0||goal.side>1)return false;
            var size=Viewport.NativeSize();if(size.x<16||size.y<16)return false;
            goalClip??=gameObject.AddComponent<GoalCinematic>();var kit=cineKits[goal.side];
            if(!goalClip.Play(GoalCinematic.ClipName(cineFloodlit),kit.shirt,GoalCinematic.Secondary(kit.shirt,kit.trim),size.x,size.y,Time.unscaledTime))return false;
            goalClipEvent=goal;goalClipShown=false;return true;
        }
        // Vrai tant que la cinématique tient l'image.
        bool AdvanceGoalClip()
        {
            if(!GoalClipActive)return false;
            if(!goalClip.Tick(Time.unscaledTime)){EndGoalClip(true);return true;}
            if(goalClip.HasFrame&&!goalClipShown){
                // Première image prête : la vidéo remplace la vue 3D (aucun écran noir pendant la préparation).
                goalClipShown=true;goalClipCameraWasOn=MatchCamera.enabled;MatchCamera.enabled=false;Viewport.ShowOverride(goalClip.Output);Grade?.Cut();
            }
            return true;
        }
        void EndGoalClip(bool celebrate)
        {
            var goal=goalClipEvent;goalClipEvent=null;goalClip?.Stop();
            if(goalClipShown){goalClipShown=false;Viewport?.ShowOverride(null);MatchCamera.enabled=goalClipCameraWasOn;Grade?.Cut();cameraReset=true;}
            if(celebrate&&goal!=null&&CeremoniesOn&&!QuietPresentation&&Simulation.State.phase=="goal")StartGoalCelebration(goal);
        }
    }
}
