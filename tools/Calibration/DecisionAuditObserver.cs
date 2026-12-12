using System;
using System.Collections.Generic;
using Touchline.Core;

namespace Touchline.Analysis
{
    // Compte les décisions peu logiques d'un match. Lecture seule : ne modifie pas l'état et ne consomme aucun hasard.
    // Chaque critère est un indice heuristique (pas une vérité) : il sert à comparer avant/après sur les mêmes matchs.
    public sealed class DecisionAuditObserver
    {
        public static readonly string[] Labels={
            "passe en arrière alors qu'un partenaire libre est devant",
            "tir d'angle fermé alors qu'un partenaire est libre dans la surface",
            "conduite dans >=2 adversaires alors qu'un partenaire est libre",
            "dégagement sans pression",
            "passe vers une zone bondée (>=3 adversaires)",
            "gardien sorti trop loin sans danger",
            "défenseur statique qui perd son coureur"};
        public readonly int[] Counts=new int[7];
        public const float NoPressure=5f;          // adversaire le plus proche du joueur au-delà de cette distance (m) = pas de pression
        public const float FreeMate=4f;            // un partenaire est « libre » si l'adversaire le plus proche est au-delà (m)
        public const float ForwardGain=8f;         // un partenaire est « nettement devant » s'il est au moins à cette avance (m)
        public const float WideAngle=.20f;         // angle du but (rad) en dessous duquel le tir est d'angle fermé
        public const float CrowdRadius=5f;         // zone d'un récepteur (m)
        public const float KeeperSafeOff=8f;      // distance à sa ligne (m) au-delà de laquelle une sortie sans danger est suspecte
        public const float CoolDown=3f;            // délai minimal entre deux comptages du même acteur (s)
        readonly Func<int,int> direction;
        readonly Dictionary<string,float> last=new Dictionary<string,float>();
        string key;int seen;

        public DecisionAuditObserver(Func<int,int> direction){this.direction=direction;}

        static float NearestOpp(MatchState m,int side,Point p)
        {
            float n=99;foreach(var o in m.actors)if(!o.sentOff&&o.side!=side&&o.slot>0)n=Math.Min(n,Point.Distance(o.position,p));return n;
        }
        bool Gate(string k,float clock,float cool=CoolDown)
        {
            if(last.TryGetValue(k,out var t)&&clock-t<cool)return false;last[k]=clock;return true;
        }
        // Un partenaire libre (outfield), à au moins minForward devant de 'from', à portée de passe.
        bool FreeForward(MatchState m,Actor from,Point origin,float minForward,float maxDistance,bool inBox,int dir)
        {
            float first=-100,second=-100;
            foreach(var o in m.actors)if(!o.sentOff&&o.side!=from.side){float x=o.position.x*dir;if(x>first){second=first;first=x;}else if(x>second)second=x;}
            float offside=Math.Max(0,Math.Max(origin.x*dir,second)); // même ligne que le moteur : un partenaire hors-jeu n'est pas une option
            foreach(var t in m.actors){
                if(t.sentOff||t.side!=from.side||t.slot<=0||t.id==from.id||t.position.x*dir>offside+.1f)continue;
                float fwd=(t.position.x-origin.x)*dir,d=Point.Distance(t.position,origin);
                if(fwd<minForward||d>maxDistance||d<3)continue;
                if(inBox&&(t.position.x*dir<36||Math.Abs(t.position.z)>20.15f))continue;
                if(NearestOpp(m,t.side,t.position)<FreeMate)continue;
                if(LaneBlocked(m,from.side,origin,t.position))continue;
                return true;
            }
            return false;
        }
        static bool LaneBlocked(MatchState m,int side,Point a,Point b)
        {
            foreach(var o in m.actors){
                if(o.sentOff||o.side==side||o.slot<=0)continue;
                float u=MatchSimulation.Projection(a,b,o.position);if(u<.05f||u>.95f)continue;
                if(Point.Distance(o.position,Point.Lerp(a,b,u))<2f)return true;
            }
            return false;
        }

        public void Sample(MatchState m)
        {
            if(m.halfTime||m.finished)return;
            for(int i=seen;i<m.events.Count;i++){
                var e=m.events[i];
                var from=Array.Find(m.actors,a=>a.id==e.player);if(from==null||from.sentOff)continue;
                int dir=direction(from.side);
                if(e.kind=="shot"&&from.slot>0)
                {
                    float depth=Math.Max(.5f,52.5f-e.position.x*dir),z=e.position.z;
                    float open=(float)Math.Abs(Math.Atan2(3.66f-z,depth)-Math.Atan2(-3.66f-z,depth));
                    if(open<WideAngle&&depth<24&&FreeForward(m,from,e.position,-2,25,true,dir))Counts[1]++;
                }
                else if(e.kind=="clearance")
                {
                    float need=from.slot==0?NoPressure*1.6f:NoPressure;
                    if(NearestOpp(m,from.side,e.position)>need)Counts[3]++;
                }
            }
            seen=m.events.Count;
            var b=m.ball;
            bool delivery=b.kind=="pass"||b.kind=="switch"||b.kind=="through";
            if(delivery&&b.duration>0&&b.elapsed<.25f){
                string k=b.from+b.start.x+b.start.z;
                if(k!=key){
                    key=k;var from=Array.Find(m.actors,a=>a.id==b.from);
                    if(from!=null&&from.slot>0&&!from.sentOff){
                        int dir=direction(from.side);float fwd=(b.end.x-b.start.x)*dir;
                        if(b.kind=="pass"&&fwd<-3&&NearestOpp(m,from.side,b.start)>FreeMate
                           &&FreeForward(m,from,b.start,ForwardGain,30,false,dir)&&NearestOpp(m,from.side,b.end)<FreeMate*1.5f)Counts[0]++;
                        int crowd=0;foreach(var o in m.actors)if(!o.sentOff&&o.side!=from.side&&o.slot>0&&Point.Distance(o.position,b.end)<CrowdRadius)crowd++;
                        if(crowd>=3&&b.end.x*dir>-30&&FreeForward(m,from,b.start,-5,28,false,dir))Counts[4]++;
                    }
                }
            }
            foreach(var a in m.actors){
                if(a.sentOff)continue;int dir=direction(a.side);
                if(a.id==b.owner&&a.slot>0&&a.velocity.Length>=3f){
                    int ahead=0;foreach(var o in m.actors){
                        if(o.sentOff||o.side==a.side||o.slot<=0)continue;
                        var rel=o.position-a.position;if(rel.Length<3f&&Point.Dot(rel,a.velocity)>.5f*rel.Length*a.velocity.Length)ahead++;}
                    if(ahead>=2&&FreeForward(m,a,a.position,-3,25,false,dir)&&Gate("c"+a.id,m.clock,6f))Counts[2]++;
                }
                if(a.slot==0){
                    float off=a.position.x*dir+52.5f;
                    if(off>KeeperSafeOff&&!string.IsNullOrEmpty(b.owner)&&Gate("k"+a.id,m.clock)){
                        var owner=Array.Find(m.actors,x=>x.id==b.owner);
                        if(owner!=null&&owner.side!=a.side&&Point.Distance(owner.position,a.position)>22&&Point.Distance(b.position,a.position)>22)Counts[5]++;
                    }
                }
                else if(a.id!=b.owner&&!string.IsNullOrEmpty(b.owner)){
                    var owner=Array.Find(m.actors,x=>x.id==b.owner);if(owner==null||owner.side!=a.side)continue;
                    int ad=dir;float x=a.position.x*ad;
                    if(a.velocity.x*ad<2.5f||a.velocity.Length<6f||x<30||x>46)continue;
                    bool goalside=false,statik=false;
                    foreach(var d in m.actors){
                        if(d.sentOff||d.side==a.side||d.slot<=0)continue;float dist=Point.Distance(d.position,a.position);
                        if(dist<10f&&d.position.x*ad>x-.5f)goalside=true;
                        else if(dist<5f&&d.velocity.Length<2f)statik=true;
                    }
                    if(!goalside&&statik&&Gate("r"+a.id,m.clock,6f))Counts[6]++;
                }
            }
        }
    }
}
