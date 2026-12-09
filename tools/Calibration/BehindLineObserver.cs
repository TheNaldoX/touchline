using System;
using System.Collections.Generic;
using Touchline.Core;

namespace Touchline.Analysis
{
    // Suit les réceptions contrôlées derrière la ligne défensive : première issue dans les 5 s (tir, passe, balle perdue,
    // conduite sans tir) et buts du receveur. Lecture seule : ne modifie pas l'état et ne consomme aucun hasard.
    public sealed class BehindLineObserver
    {
        public const float FollowSeconds=5;        // fenêtre de suivi après la réception (s)
        public const float MinAttackDepth=20;      // le receveur doit être au moins à cette distance de son propre but (m)
        public const float MinShotAngle=.15f;      // angle sous lequel le but est vu depuis le receveur (rad) : en dessous, tirer n'est pas une option réaliste
        public const float MaxLateral=20.15f;      // largeur de la surface de réparation (m) : au-delà, le receveur est sur un côté et centre plutôt que de tirer
        public static readonly string[] OutcomeLabels={"tir","passe","balle perdue","conduite sans tir"};
        public readonly int[] Outcomes=new int[4];
        public int Receptions,Shots,Goals;
        sealed class Pending { public int side,outcome=-1;public string player;public float time;public bool shot; }
        readonly List<Pending> pending=new List<Pending>();
        readonly Func<int,int> direction;
        string prevOwner,prevKind,prevFrom;int prevSide=-1,seen;

        public BehindLineObserver(Func<int,int> direction){this.direction=direction;}

        static bool Delivery(string kind)=>kind=="pass"||kind=="through"||kind=="cross"||kind=="cutback"||kind=="switch";

        public void Sample(MatchState state)
        {
            for(int i=seen;i<state.events.Count;i++){
                var e=state.events[i];
                foreach(var p in pending){
                    if(e.side!=p.side||e.player!=p.player)continue;
                    if(e.kind=="shot"){p.shot=true;if(p.outcome<0)p.outcome=0;}
                    else if(e.kind=="goal"&&p.shot)Goals++;
                    else if(p.outcome<0&&Delivery(e.kind))p.outcome=1;
                }
            }
            seen=state.events.Count;
            var holder=state.ball.owner;
            foreach(var p in pending)if(p.outcome<0&&holder!=null&&holder!=p.player)foreach(var a in state.actors)if(a.id==holder&&a.side!=p.side){p.outcome=2;break;}
            for(int i=pending.Count-1;i>=0;i--){
                var p=pending[i];
                if(state.clock-p.time<FollowSeconds&&!state.halfTime&&!state.finished)continue;
                if(p.shot)Shots++;
                Outcomes[p.outcome<0?3:p.outcome]++;
                pending.RemoveAt(i);
            }
            bool received=holder!=null&&prevOwner==null&&prevFrom!=holder&&Delivery(prevKind);
            if(received)foreach(var a in state.actors){
                if(a.id!=holder||a.side!=prevSide||a.slot==0||a.sentOff)continue;
                int dir=direction(a.side);float x=a.position.x*dir,depth=Math.Max(.5f,52.5f-x),z=a.position.z;
                bool behind=x>=MinAttackDepth&&Math.Abs(z)<=MaxLateral&&Math.Abs(Math.Atan2(3.66f-z,depth)-Math.Atan2(-3.66f-z,depth))>=MinShotAngle;
                if(behind)foreach(var d in state.actors)if(!d.sentOff&&d.side!=a.side&&d.slot>0&&d.position.x*dir>x){behind=false;break;}
                if(behind){Receptions++;pending.Add(new Pending{side=a.side,player=a.id,time=state.clock});}
                break;
            }
            prevOwner=holder;prevKind=state.ball.kind;prevFrom=state.ball.from;prevSide=state.ball.side;
        }
    }
}
