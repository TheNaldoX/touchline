using System;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Sortie du tunnel avant le générique TV (réglage « Immersion d'avant-match ») : vue du stade plein écran
    // (MatchArena.StartWalkout, horloge de la scène comme l'interview 3D), bandeau du diffuseur, « Passer » d'un tap.
    public sealed partial class TouchlineApp
    {
        Image walkoutScreen;string walkoutPlayedFor;
        bool ShowWalkout(MatchState m,Action done)
        {
            if(arena==null||!arena.Ready||m==null)return false;
            var scene=OpenScene("imm-walkout",done);
            if(!arena.StartWalkout(HomeHalfSign(m)>=0?1:-1,null)){CloseScene(false);return false;}
            arena.CeremonySeek(0);scene.AddToClassList("imm-scene-3d");
            var screen=new Image{name="imm-walkout-screen",scaleMode=ScaleMode.StretchToFill,pickingMode=PickingMode.Ignore};screen.AddToClassList("imm-screen");scene.Insert(0,screen);
            walkoutScreen=screen;arena.BindViewport(screen);
            var id=MatchIdentity(m);var dock=new VisualElement{pickingMode=PickingMode.Ignore};dock.AddToClassList("imm-dock");scene.Add(dock);
            var third=LowerThird(dock,id,"ENTRÉE DES JOUEURS",ClubName(m.home)+" – "+ClubName(m.away));TvIn(third,.6f,.5f,new Vector2(-110,0));
            sceneCleanup=()=>{walkoutScreen=null;if(arena==null)return;arena.SkipCeremony();arena.CeremonyRelease();var surface=root.Q<Image>("match-viewport");if(surface!=null)arena.BindViewport(surface);};
            ApplyScene();return true;
        }
        void WalkoutApply(float t)
        {
            if(arena==null||!arena.CeremonyActive){CloseScene(true);return;}
            if(arena.Viewport!=null&&!arena.Viewport.BoundTo(walkoutScreen))arena.BindViewport(walkoutScreen); // page du match reconstruite (rotation, pli)
            arena.CeremonySeek(t);if(t>=arena.CeremonyLength)CloseScene(true);
        }
        // Films CI : cérémonies du match en cours à un instant donné (s) ; kind = walkout | but | fin.
        bool FilmCeremony(string kind)
        {
            if(arena==null||!arena.Ready)return false;var m=Career.match;
            if(kind=="walkout")return ShowWalkout(m,null);
            return arena.FilmCeremony(kind);
        }
        void FilmCeremonySeek(float t){if(walkoutScreen!=null)TvSceneSeek(t);else arena?.CeremonySeek(t);}
        float FilmCeremonyLength()=>arena!=null&&arena.CeremonyActive?arena.CeremonyLength:0;
    }
}
