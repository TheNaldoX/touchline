using System;
using System.Collections.Generic;

namespace Touchline.Core
{
    public enum AudioCue { Goal, Chance, Boo, Whistle, Kick, Chant }
    public struct AudioCueEvent { public AudioCue cue;public float strength;public int side;
        public AudioCueEvent(AudioCue cue,float strength,int side){this.cue=cue;this.strength=strength;this.side=side;} }

    // Ambiance sonore d'un match : calcule, à partir de l'état du match seulement, le niveau continu de la foule
    // et les sons ponctuels à jouer (but, occasion, sifflets, coup de sifflet, frappe, chant). Logique pure : Unity ne fait
    // que lire les sorties. Le hasard (sifflets, chants) vient d'un générateur à graine propre : le moteur ne bouge pas.
    public sealed class CrowdAudioModel
    {
        public const float BaseLevel=.22f;           // foule calme (0–1)
        public const float LateMatchLevel=.10f;      // gain progressif jusqu'à la 90e minute
        public const float AttackLevel=.20f;         // ballon dans la moitié adverse près du but (part maximale)
        public const float TightFinishLevel=.10f;    // écart ≤ 1 but après la 75e minute
        public const float AttackFromX=28f;          // m du centre : début de la montée près d'un but (but à 52,5 m)
        public const float GoalLineX=52.5f;          // m
        public const float ChanceExcitement=.55f,GoalExcitement=1f;   // excitation ajoutée (0–1)
        public const float ExcitementDecay=.22f;     // 1/s : retour au calme (≈ 4,5 s)
        public const float LevelRise=1.2f,LevelFall=.5f;   // 1/s : lissage du volume de base
        public const float ChantFirstMinute=4f,ChantEveryMinutes=9f,ChantJitterMinutes=4f,ChantMinLevel=.28f,ChantQuietAfterGoal=8f; // min de match / s
        public const float BooShotChance=.5f,WhistleOnFoulBooChance=.45f;
        readonly uint seed;uint rng;int seen;float level=BaseLevel,excitement,nextChant=-1,lastGoalClock=-1000;
        public float Level=>level;                   // volume cible de la boucle de foule (0–1)
        public float Excitement=>excitement;         // volume de la boucle « foule excitée » (0–1)
        // À appeler pour un match déjà commencé (chargement) : les événements passés ne sont pas rejoués.
        public void Sync(MatchState m){seen=m?.events.Count??0;}
        public CrowdAudioModel(uint seed){this.seed=seed;rng=seed==0?1u:seed;}
        float Next(){rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;return (rng&0xFFFFFF)/16777216f;}   // xorshift32, 0–1
        public static float Target(MatchState m)
        {
            float minute=Math.Min(m.Minute,90),progress=minute/90f;float t=BaseLevel+LateMatchLevel*progress;
            float depth=Math.Abs(m.ball.position.x);t+=AttackLevel*Mathx.Clamp((depth-AttackFromX)/(GoalLineX-AttackFromX),0,1);
            if(minute>=75&&Math.Abs(m.score[0]-m.score[1])<=1)t+=TightFinishLevel;
            return Mathx.Clamp(t,0,1);
        }
        // `dt` : secondes réelles écoulées ; renvoie les sons ponctuels apparus depuis le dernier appel.
        public List<AudioCueEvent> Step(MatchState m,float dt)
        {
            var cues=new List<AudioCueEvent>();if(m==null)return cues;
            if(seen>m.events.Count)seen=m.events.Count;
            while(seen<m.events.Count){var e=m.events[seen++];int venue=m.venueSide;
                switch(e.kind){
                    case "goal":excitement=GoalExcitement;lastGoalClock=m.clock;cues.Add(new AudioCueEvent(AudioCue.Goal,1,e.side));cues.Add(new AudioCueEvent(AudioCue.Whistle,.6f,e.side));break;
                    case "shot":case "save":case "woodwork":
                        float xg=Mathx.Clamp(e.xg,0,.8f);float strength=Mathx.Clamp(.4f+xg*1.5f,.4f,1);
                        excitement=Math.Max(excitement,ChanceExcitement*strength/1f);cues.Add(new AudioCueEvent(AudioCue.Kick,.8f,e.side));cues.Add(new AudioCueEvent(AudioCue.Chance,strength,e.side));
                        if(e.kind=="shot"&&e.side==venue&&Next()<BooShotChance)cues.Add(new AudioCueEvent(AudioCue.Boo,.35f,e.side));   // déception : tir manqué du club qui reçoit
                        break;
                    case "yellow":case "red":case "penalty":cues.Add(new AudioCueEvent(AudioCue.Whistle,1,e.side));cues.Add(new AudioCueEvent(AudioCue.Boo,e.kind=="red"?1:.8f,e.side));break;
                    case "foul":case "offside":cues.Add(new AudioCueEvent(AudioCue.Whistle,.8f,e.side));if(Next()<WhistleOnFoulBooChance)cues.Add(new AudioCueEvent(AudioCue.Boo,.5f,e.side));break;
                    case "kickoff":case "interval":cues.Add(new AudioCueEvent(AudioCue.Whistle,1,e.side));break;
                }
            }
            float target=Target(m);level+=(target-level)*Math.Min(1,(target>level?LevelRise:LevelFall)*dt);
            excitement=Math.Max(0,excitement-ExcitementDecay*dt);
            float minute=m.clock/m.SecondsPerMinute;
            if(nextChant<0)nextChant=ChantFirstMinute+Next()*ChantJitterMinutes;
            if(!m.finished&&!m.halfTime&&minute>=nextChant){
                bool quiet=m.clock-lastGoalClock<ChantQuietAfterGoal||level<ChantMinLevel&&excitement<.1f;
                if(!quiet){cues.Add(new AudioCueEvent(AudioCue.Chant,.6f+.3f*Next(),m.venueSide));nextChant=minute+ChantEveryMinutes+Next()*ChantJitterMinutes;}
                else nextChant=minute+1f;   // on réessaie une minute plus tard
            }
            return cues;
        }
    }
}
