using System;
using Touchline.Core;
namespace Touchline
{
    // Passe basse en vol vers ce joueur : quand et où le ballon arrivera à portée de son pied. Lecture du vol affiché, pas une prédiction
    // du résultat : le moteur ne commence l'action « control » qu'au contact, le pied doit partir avant (PlayerView.FootReceptionReadiness).
    public struct FootReceptionAnticipationSample
    {
        public const float Horizon=.40f;   // s : le pied se prépare au plus tôt 0,4 s avant l'arrivée du ballon
        public const float Reach=.85f;     // m : portée du pied autour du joueur (celle du geste de contrôle)
        public const float MaxHeight=.45f; // m : plus haut, le ballon n'est pas amorti du pied près du sol
        const float Probe=.025f;           // s : pas de lecture du vol
        public bool active;public float eta,height;public Point point,offset,flightStart;public string source; // offset : ballon par rapport au joueur à l'arrivée (m, repère du terrain)
        public bool Same(FootReceptionAnticipationSample other)=>active==other.active&&eta==other.eta&&height==other.height&&point.x==other.point.x&&point.z==other.point.z&&offset.x==other.offset.x&&offset.z==other.offset.z&&source==other.source&&flightStart.x==other.flightStart.x&&flightStart.z==other.flightStart.z;
        public static FootReceptionAnticipationSample From(MatchState match,Actor actor,float alpha)
        {
            var b=match.ball;
            if(actor.slot==0||actor.sentOff||actor.injured||match.restart>0||match.phase!="play"||(actor.action!="run"&&actor.action!="idle")||
               !string.IsNullOrEmpty(b.owner)||b.held||b.to!=actor.id||b.side!=actor.side||b.elapsed<0||b.duration<=0||b.goalAttempt||
               !(b.kind=="pass"||b.kind=="through"||b.kind=="cutback"||b.kind=="switch"||b.kind=="cross"))return default;
            // Un duel au contact garde ses propres gestes.
            if(match.actors!=null)foreach(var other in match.actors)if(other!=actor&&!other.sentOff&&other.side!=actor.side&&Point.Distance(other.position,actor.position)<1.35f)return default;
            float a=Math.Max(0,Math.Min(1,alpha)),elapsed=Math.Max(0,b.elapsed-(1-a)*MatchSimulation.Step),flight=Math.Max(.1f,b.duration);
            var current=Point.Lerp(actor.previous,actor.position,a);
            for(float eta=0;eta<=Horizon+.0001f;eta+=Probe){
                float u=Math.Max(0,Math.Min(1,(elapsed+eta)/flight));
                var ball=Point.Lerp(b.start,b.end,u);
                var body=current+actor.velocity*eta;
                if(Point.Distance(ball,body)>Reach)continue;
                float height=b.startHeight+(b.endHeight-b.startHeight)*u+(float)Math.Sin(Math.PI*u)*b.loft;
                if(height>MaxHeight)return default;
                return new FootReceptionAnticipationSample{active=true,eta=eta,height=height,point=ball,offset=ball-body,source=b.from,flightStart=b.start};
            }
            return default;
        }
    }
}
