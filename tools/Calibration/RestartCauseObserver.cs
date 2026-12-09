using System;
using System.Collections.Generic;
using Touchline.Core;

namespace Touchline.Analysis
{
    // Classe chaque remise en jeu de la phase observée (touche, corner…) selon l'origine du ballon libre qui l'a provoquée : type de vol ou duel,
    // événement associé (interception, dégagement…) et distance de la cible à la ligne de touche.
    // Lecture seule : ne modifie pas l'état et ne consomme aucun hasard.
    public sealed class RestartCauseObserver
    {
        public readonly Dictionary<string,int> Causes=new Dictionary<string,int>(),Onsets=new Dictionary<string,int>();
        const float WideZ=28f; // cible à moins de 6 m de la ligne de touche (m)
        readonly string phase;
        public RestartCauseObserver(string phase){this.phase=phase;}
        string prevPhase,prevKind,prevOwner,looseOrigin;Point prevEnd;float prevSpeed;int seen;

        static void Add(Dictionary<string,int> d,string k)=>d[k]=d.TryGetValue(k,out int n)?n+1:1;

        public void Sample(MatchState state)
        {
            string eventKind=null;
            for(int i=seen;i<state.events.Count;i++){var k=state.events[i].kind;if(k=="miscontrol"||k=="interception"||k=="block"||k=="tackle"||k=="clearance"||k=="header")eventKind=k;}
            seen=state.events.Count;
            if(state.phase==phase&&prevPhase!=phase)Add(Causes,prevOwner!=null?"conduite":prevKind=="loose"?"loose<-"+(looseOrigin??"?"):prevKind??"?");
            prevPhase=state.phase;
            if(state.phase==phase)return;
            if(state.ball.kind=="loose"&&prevKind!="loose"){
                looseOrigin=prevOwner!=null?"duel":prevKind+"/"+(eventKind??(Math.Abs(prevEnd.z)>WideZ?"cible-large":"cible-axe"))+(prevSpeed>14?"/rapide":"/lente");
                Add(Onsets,looseOrigin);
            }
            if(state.ball.kind!="loose"){prevEnd=state.ball.end;prevSpeed=state.ball.velocity.Length;}
            prevKind=state.ball.kind;prevOwner=state.ball.owner;
        }
    }
}
