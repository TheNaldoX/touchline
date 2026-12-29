using System;

namespace Touchline.Core
{
    // Lot « match v2 » : un joueur sans ballon voit les corps sur sa route (voir docs/MATCH_TACTIQUE.md, lot 5).
    // Avant : deux joueurs loin du ballon se percutaient à pleine vitesse (marqueur sur son attaquant, courses croisées) et la
    // résolution des contacts annulait leur vitesse en un pas : 843 sauts de vitesse au contact par match, dont 716 à plus de 2 m du ballon.
    // Désormais : le joueur freine à temps pour s'arrêter à côté du corps visé, ou le contourne si sa destination est plus loin.
    // Les duels pour le ballon (porteur, réception, ballon libre, centre) ne sont pas concernés : leurs contacts et leurs fautes restent.
    public sealed partial class MatchSimulation
    {
        public static bool BodyAvoidanceEnabled=true;
        public const float AvoidRange=3.5f;                       // m : au-delà, un corps n'est pas encore un obstacle
        public const float AvoidClearance=BodySeparation+.25f;    // m : distance entre deux corps que l'évitement cherche à garder
        public const float AvoidBeyond=0f;                        // m : destination à plus de AvoidClearance + cette marge du corps = le joueur le contourne au lieu de s'arrêter
        public const float AvoidSidestepShare=.75f;               // part (0-1) de la vitesse freinée reportée sur le côté : contourner un corps coûte de l'allure (à 1, les attaquants passaient les marqueurs sans ralentir : 3,06 buts par match)
        public static bool TeammateBallBodyAvoided=true;
        static bool ContestsBall(Actor p)=>p.intent=="carry"||p.intent=="receive"||p.intent=="loose-ball"||p.intent=="sweep"||p.intent=="attack-cross"||p.intent=="duel";
        Point AvoidBodies(Actor p,Actor carrier,Point target,Point desired,float maxSpeed)
        {
            // Arrêts de jeu exclus : les places y sont imposées (tireur, mur, distance réglementaire) et la reprise attend que chacun y soit.
            // Un tireur freiné devant un corps arrêté sur sa place bloquait la reprise jusqu'à la mi-temps.
            if(!BodyAvoidanceEnabled||State.restart>0||p.slot==0||p==carrier||p.action!="run"&&p.action!="idle"||ContestsBall(p))return desired;
            float braking=3+Skill(p,"acceleration")*.055f;bool changed=false;
            foreach(var o in State.actors){
                // Un adversaire qui joue le ballon se dispute au contact ; un partenaire qui le porte, le frappe ou le recoit se contourne comme tout autre corps.
                if(o==p||o.sentOff||(o==carrier||ContestsBall(o))&&(o.side!=p.side||!TeammateBallBodyAvoided))continue;
                var r=o.position-p.position;float d=r.Length;if(d>AvoidRange||d<.02f)continue;
                var n=r/d;if(Point.Dot(desired,n)<=0)continue; // le joueur ne va pas vers ce corps : c'est à l'autre de l'éviter
                if(Point.Dot(target-p.position,n)<d-AvoidClearance)continue; // la destination est atteinte avant ce corps
                // Un joueur qui arme sa frappe ou prepare sa remise va s'arreter sur place : il compte deja comme un corps immobile.
                var w=o.actionTime>0&&o.action=="kick"||PreparingFootDelivery(o)?desired:desired-o.velocity;float closing=Point.Dot(w,n);if(closing<=0)continue;
                float safe=(float)Math.Sqrt(2*braking*Math.Max(0,d-AvoidClearance));if(closing<=safe)continue;
                // Les deux trajectoires passent-elles vraiment l'une sur l'autre ?
                float w2=Point.Dot(w,w);if(w2<.0001f)continue;float miss=(r-w*(Point.Dot(r,w)/w2)).Length;if(miss>=AvoidClearance)continue;
                bool beyond=Point.Distance(target,o.position)>AvoidClearance+AvoidBeyond;
                // Déjà au contact : il cesse de pousser un corps qui occupe sa destination (mur, marquage serré) ; si sa destination est plus loin,
                // le contact se règle comme avant (freiné ici sans contournement, un tireur restait bloqué derrière un coéquipier arrêté).
                if(d<=AvoidClearance&&beyond)continue;
                float excess=closing-safe;desired-=n*excess;changed=true;
                if(beyond){
                    // Contournement du côté où le joueur passe déjà ; face à face, chacun prend sa droite.
                    var side=new Point(n.z,-n.x);float lateral=Point.Dot(w,side);desired+=side*((lateral< -.05f?-1:1)*excess*AvoidSidestepShare);
                }
            }
            if(changed&&desired.Length>maxSpeed)desired=desired.Normalized*maxSpeed;
            return desired;
        }
    }
}
