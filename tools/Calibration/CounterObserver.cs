using System;
using System.Collections.Generic;
using Touchline.Core;

namespace Touchline.Analysis
{
    // Contre-attaques : ballon gagné par une équipe dont le moteur déclenche la contre-attaque (counterOn) en jeu ouvert face à un bloc engagé (au moins CommittedMin joueurs de champ adverses
    // dépassés par le ballon, récupéré avant OwnHalfMax), puis tir de l'équipe qui a récupéré dans les ShotWindow s.
    // Lecture seule : ne modifie pas l'état et ne consomme aucun hasard.
    public sealed class CounterObserver
    {
        public const float ShotWindow=10;     // délai maximal entre la récupération et le tir (s)
        public const int CommittedMin=5;      // joueurs de champ adverses dépassés par le ballon pour parler de bloc engagé
        public const float OwnHalfMax=10;     // le ballon est gagné au plus à cette abscisse (m, repère du vainqueur) : sinon ce n'est pas une contre-attaque
        public const float ThirdX=17.5f;       // le ballon atteint le dernier tiers (m, repère du vainqueur)
        public int AllShots,ShotsSoonAfterTurnover,Counters,CounterShots,CounterThird,CounterLost;
        sealed class Pending { public int side;public float time;public bool shot,third,lost; }
        readonly List<Pending> pending=new List<Pending>();
        readonly Func<int,int> direction;readonly Func<int,bool> counterOn;readonly int onlySide;
        float prevTurnover=-100;int seen;

        public CounterObserver(Func<int,int> direction,Func<int,bool> counterOn,int onlySide=-1){this.direction=direction;this.counterOn=counterOn;this.onlySide=onlySide;} // onlySide : ne suit que les contre-attaques de ce camp (-1 = les deux)

        public void Sample(MatchState state)
        {
            for(int i=seen;i<state.events.Count;i++){
                var e=state.events[i];
                if(e.kind!="shot")continue;
                AllShots++;if(state.clock-state.turnoverAt<ShotWindow)ShotsSoonAfterTurnover++;
                foreach(var p in pending)if(p.side==e.side&&!p.shot)p.shot=true;
            }
            seen=state.events.Count;
            foreach(var p in pending){if(state.ball.side==p.side&&state.ball.position.x*direction(p.side)>=ThirdX)p.third=true;if(state.ball.owner!=null&&state.ball.side!=p.side)p.lost=true;}
            for(int i=pending.Count-1;i>=0;i--){
                var p=pending[i];
                if(state.clock-p.time<ShotWindow&&!state.halfTime&&!state.finished)continue;
                if(p.shot)CounterShots++;if(p.third)CounterThird++;if(p.lost)CounterLost++;
                pending.RemoveAt(i);
            }
            if(state.turnoverAt!=prevTurnover&&state.turnoverAt>=0&&state.ball.owner!=null){
                prevTurnover=state.turnoverAt;
                int side=state.ball.side,dirW=direction(side);var bx=state.ball.position.x*dirW;
                if((onlySide<0||side==onlySide)&&bx<=OwnHalfMax&&counterOn(side)&&Committed(state,side,dirW,bx)){Counters++;pending.Add(new Pending{side=side,time=state.clock});}
            }
            else if(state.turnoverAt<0)prevTurnover=state.turnoverAt;
        }

        static bool Committed(MatchState state,int side,int dirW,float bx)
        {
            // Adversaire engagé : au moins CommittedMin joueurs de champ adverses devant le ballon du point de vue de leur attaque, donc dépassés par le porteur.
            int passed=0;
            foreach(var a in state.actors)if(!a.sentOff&&a.side!=side&&a.slot>0&&a.position.x*dirW<bx-2)passed++;
            return passed>=CommittedMin;
        }
    }
}
