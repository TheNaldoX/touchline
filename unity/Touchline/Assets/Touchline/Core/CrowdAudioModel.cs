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
        // Le public est celui du club qui reçoit (venueSide) ; terrain neutre : deux camps, tout est partagé.
        public const float AwayGoalCheer=.25f;        // part du rugissement quand les visiteurs marquent (parcage seul)
        public const float AwayGoalExcitement=.15f;   // excitation laissée par un but des visiteurs (0–1)
        public const float StunMinutes=2f,StunLevel=.6f;    // minutes de match d'un stade sonné après un but encaissé à domicile ; part du niveau gardée
        public const float AwayAttackShare=.4f;       // part de la montée quand ce sont les visiteurs qui approchent du but
        public const float AwayChanceShare=.5f;       // part de la clameur sur une occasion des visiteurs
        public const float HomeLeadLevel=.05f,HomeRoutLevel=-.08f;   // l'équipe qui reçoit mène ; elle est menée de deux buts ou plus
        public const float StakesLevel=.08f;          // affiche (derby, finale, choc) : gain à enjeu maximal
        public const float EmptyStadiumShare=.55f;    // part du niveau gardée dans un stade vide (linéaire jusqu'à 1 à guichets fermés)
        public const float HomeFoulBooChance=.15f,AwayFoulBooChance=.6f;   // sifflets selon l'équipe fautive
        public const float FullTimeCheer=.7f,FullTimeBoo=.6f;             // réaction du stade au coup de sifflet final
        public const float ChantLeadFactor=.6f,ChantRoutFactor=2.5f;      // délai entre deux chants quand l'équipe reçue mène / coule
        // Contexte du match, fixé au coup d'envoi par l'appelant ; valeurs neutres par défaut (comportement d'avant).
        public float occupancy=1f;                    // remplissage du stade (0–1)
        public float stakes;                          // enjeu de l'affiche (0–1)
        float stunnedUntil=-1000;
        // Enjeu selon le nombre de raisons qui font de la rencontre une affiche (BigMatch.Reasons) : une raison = .6, deux ou plus = 1.
        public static float StakesOf(int reasons)=>reasons<=0?0:reasons==1?.6f:1f;
        readonly uint seed;uint rng;int seen;float level=BaseLevel,excitement,nextChant=-1,lastGoalClock=-1000;
        public float Level=>level;                   // volume cible de la boucle de foule (0–1)
        public float Excitement=>excitement;         // volume de la boucle « foule excitée » (0–1)
        // À appeler pour un match déjà commencé (chargement) : les événements passés ne sont pas rejoués.
        public void Sync(MatchState m){seen=m?.events.Count??0;}
        public CrowdAudioModel(uint seed){this.seed=seed;rng=seed==0?1u:seed;}
        float Next(){rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;return (rng&0xFFFFFF)/16777216f;}   // xorshift32, 0–1
        // Côté qui attaque vers les x positifs (les équipes changent de camp à la mi-temps).
        static int SideAttackingPositive(MatchState m)=>m.clock>=m.HalfDuration?1:0;
        public static float Target(MatchState m)=>Target(m,1f,0f);
        public static float Target(MatchState m,float occupancy,float stakes)
        {
            float minute=Math.Min(m.Minute,90),progress=minute/90f;float t=BaseLevel+LateMatchLevel*progress;
            int venue=m.venueSide;bool partisan=venue==0||venue==1;
            float x=m.ball.position.x,depth=Math.Abs(x);int attacker=x>=0?SideAttackingPositive(m):1-SideAttackingPositive(m);
            t+=AttackLevel*Mathx.Clamp((depth-AttackFromX)/(GoalLineX-AttackFromX),0,1)*(partisan&&attacker!=venue?AwayAttackShare:1);
            if(minute>=75&&Math.Abs(m.score[0]-m.score[1])<=1)t+=TightFinishLevel;
            if(partisan){int lead=m.score[venue]-m.score[1-venue];if(lead>0)t+=HomeLeadLevel;else if(lead<=-2)t+=HomeRoutLevel;}
            t+=StakesLevel*Mathx.Clamp(stakes,0,1);
            t*=EmptyStadiumShare+(1-EmptyStadiumShare)*Mathx.Clamp(occupancy,0,1);
            return Mathx.Clamp(t,0,1);
        }
        // `dt` : secondes réelles écoulées ; renvoie les sons ponctuels apparus depuis le dernier appel.
        public List<AudioCueEvent> Step(MatchState m,float dt)
        {
            var cues=new List<AudioCueEvent>();if(m==null)return cues;
            if(seen>m.events.Count)seen=m.events.Count;
            int venue=m.venueSide;bool partisan=venue==0||venue==1;
            while(seen<m.events.Count){var e=m.events[seen++];bool visitors=partisan&&e.side!=venue;
                switch(e.kind){
                    case "goal":
                        lastGoalClock=m.clock;cues.Add(new AudioCueEvent(AudioCue.Whistle,.6f,e.side));
                        if(visitors){excitement=Math.Max(excitement,AwayGoalExcitement);stunnedUntil=m.clock+StunMinutes*m.SecondsPerMinute;cues.Add(new AudioCueEvent(AudioCue.Goal,AwayGoalCheer,e.side));}   // le stade se tait, seul le parcage chante
                        else{excitement=GoalExcitement;stunnedUntil=-1000;cues.Add(new AudioCueEvent(AudioCue.Goal,1,e.side));}
                        break;
                    case "shot":case "save":case "woodwork":
                        float xg=Mathx.Clamp(e.xg,0,.8f);float strength=Mathx.Clamp(.4f+xg*1.5f,.4f,1)*(visitors?AwayChanceShare:1);
                        excitement=Math.Max(excitement,ChanceExcitement*strength/1f);cues.Add(new AudioCueEvent(AudioCue.Kick,.8f,e.side));cues.Add(new AudioCueEvent(AudioCue.Chance,strength,e.side));
                        if(e.kind=="shot"&&e.side==venue&&Next()<BooShotChance)cues.Add(new AudioCueEvent(AudioCue.Boo,.35f,e.side));   // déception : tir manqué du club qui reçoit
                        break;
                    case "yellow":case "red":case "penalty":
                        cues.Add(new AudioCueEvent(AudioCue.Whistle,1,e.side));
                        if(visitors&&e.kind=="red")cues.Add(new AudioCueEvent(AudioCue.Chance,.8f,e.side));   // expulsion d'un visiteur : le stade exulte
                        else cues.Add(new AudioCueEvent(AudioCue.Boo,(e.kind=="red"?1:.8f)*(visitors?.5f:1),e.side));
                        break;
                    case "foul":case "offside":
                        cues.Add(new AudioCueEvent(AudioCue.Whistle,.8f,e.side));
                        float chance=!partisan?WhistleOnFoulBooChance:e.kind=="offside"?(visitors?0:WhistleOnFoulBooChance):visitors?AwayFoulBooChance:HomeFoulBooChance;
                        if(Next()<chance)cues.Add(new AudioCueEvent(AudioCue.Boo,.5f,e.side));break;
                    case "kickoff":case "interval":cues.Add(new AudioCueEvent(AudioCue.Whistle,1,e.side));break;
                    case "fulltime":
                        if(!partisan)break;int lead=m.score[venue]-m.score[1-venue];
                        if(lead>0){excitement=Math.Max(excitement,FullTimeCheer);cues.Add(new AudioCueEvent(AudioCue.Goal,FullTimeCheer,venue));}
                        else if(lead<0)cues.Add(new AudioCueEvent(AudioCue.Boo,FullTimeBoo,venue));
                        break;
                }
            }
            float target=Target(m,occupancy,stakes);if(m.clock<stunnedUntil)target*=StunLevel;level+=(target-level)*Math.Min(1,(target>level?LevelRise:LevelFall)*dt);
            excitement=Math.Max(0,excitement-ExcitementDecay*dt);
            float minute=m.clock/m.SecondsPerMinute;
            if(nextChant<0)nextChant=ChantFirstMinute+Next()*ChantJitterMinutes;
            if(!m.finished&&!m.halfTime&&minute>=nextChant){
                bool quiet=m.clock-lastGoalClock<ChantQuietAfterGoal||m.clock<stunnedUntil||level<ChantMinLevel&&excitement<.1f;
                if(!quiet){
                    int home=partisan?m.score[venue]-m.score[1-venue]:0;float pace=(home>0?ChantLeadFactor:home<=-2?ChantRoutFactor:1)*(1-.3f*Mathx.Clamp(stakes,0,1));
                    cues.Add(new AudioCueEvent(AudioCue.Chant,.6f+.3f*Next(),m.venueSide));nextChant=minute+(ChantEveryMinutes+Next()*ChantJitterMinutes)*pace;}
                else nextChant=minute+1f;   // on réessaie une minute plus tard
            }
            return cues;
        }
    }
}
