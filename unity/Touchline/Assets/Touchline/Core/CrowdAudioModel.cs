using System;
using System.Collections.Generic;

namespace Touchline.Core
{
    // Ooh : stupeur sur une occasion manquée de peu ; Applause : applaudissements ; Jeers : sifflets du public (bronca, gain de temps adverse).
    public enum AudioCue { Goal, Chance, Boo, Whistle, Kick, Chant, Ooh, Applause, Jeers }
    public struct AudioCueEvent { public AudioCue cue;public float strength;public int side;
        public int variant;   // chant : CrowdAudioModel.ChantClassic, ChantPush, ChantHymn ou ChantAway
        public AudioCueEvent(AudioCue cue,float strength,int side,int variant=0){this.cue=cue;this.strength=strength;this.side=side;this.variant=variant;} }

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
        // Chants : classique, encouragement rythmé quand l'équipe reçue court après le score, hymne des grandes affiches ou d'une victoire qui se dessine, parcage visiteur.
        public const int ChantClassic=0,ChantPush=1,ChantHymn=2,ChantAway=3;
        public const float HymnStakes=.6f;            // enjeu à partir duquel l'hymne ouvre le match et revient
        public const float HymnLateMinute=75f;        // minute à partir de laquelle une équipe reçue qui mène chante l'hymne
        public const float AwayChantChance=.5f,AwayChantStrength=.35f;   // le parcage chante quand ses joueurs mènent
        public const float NearMissXg=.2f;            // occasion nette : le stade retient son souffle
        public const float SaveApplauseXg=.15f;       // arrêt du gardien de l'équipe reçue applaudi à partir de cette occasion
        public const float LateMinute=75f;            // fin de match : gain de temps sifflé, résistance applaudie
        public const float BroncaDeficit=2f,BroncaFromMinute=60f,BroncaEveryMinutes=7f;   // équipe reçue menée de deux buts : sifflets réguliers
        public const float RoutDeficit=3f;            // but encaissé qui porte l'écart à trois : bronca immédiate
        public const float StakesReaction=.3f;        // sifflets et applaudissements plus forts à enjeu maximal (part ajoutée)
        public const float TenseFinishStakes=1f;      // fin serrée d'une affiche : gain de niveau doublé à enjeu maximal
        // Contexte du match, fixé au coup d'envoi par l'appelant ; valeurs neutres par défaut (comportement d'avant).
        public float occupancy=1f;                    // remplissage du stade (0–1)
        public float stakes;                          // enjeu de l'affiche (0–1)
        float stunnedUntil=-1000,nextBronca=-1;uint rng2;bool opened;
        // Générateur à part pour les sons ajoutés (stupeur, applaudissements, sifflets, choix du chant) : la suite des tirages d'origine ne bouge pas.
        float Next2(){rng2^=rng2<<13;rng2^=rng2>>17;rng2^=rng2<<5;return (rng2&0xFFFFFF)/16777216f;}
        float Felt(float strength)=>Math.Min(1f,strength*(1+StakesReaction*Mathx.Clamp(stakes,0,1)));
        // Enjeu selon le nombre de raisons qui font de la rencontre une affiche (BigMatch.Reasons) : une raison = .6, deux ou plus = 1.
        public static float StakesOf(int reasons)=>reasons<=0?0:reasons==1?.6f:1f;
        readonly uint seed;uint rng;int seen;float level=BaseLevel,excitement,nextChant=-1,lastGoalClock=-1000;
        public float Level=>level;                   // volume cible de la boucle de foule (0–1)
        public float Excitement=>excitement;         // volume de la boucle « foule excitée » (0–1)
        // À appeler pour un match déjà commencé (chargement) : les événements passés ne sont pas rejoués.
        public void Sync(MatchState m){seen=m?.events.Count??0;}
        public CrowdAudioModel(uint seed){this.seed=seed;rng=seed==0?1u:seed;rng2=(seed^0x9E3779B9u)==0?1u:seed^0x9E3779B9u;}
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
            if(minute>=75&&Math.Abs(m.score[0]-m.score[1])<=1)t+=TightFinishLevel*(1+TenseFinishStakes*Mathx.Clamp(stakes,0,1));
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
                        if(visitors){excitement=Math.Max(excitement,AwayGoalExcitement);stunnedUntil=m.clock+StunMinutes*m.SecondsPerMinute;cues.Add(new AudioCueEvent(AudioCue.Goal,AwayGoalCheer,e.side));   // le stade se tait, seul le parcage chante
                            if(m.score[1-venue]-m.score[venue]>=RoutDeficit)cues.Add(new AudioCueEvent(AudioCue.Jeers,Felt(.9f),venue));}   // la coupe est pleine : bronca
                        else{excitement=GoalExcitement;stunnedUntil=-1000;cues.Add(new AudioCueEvent(AudioCue.Goal,1,e.side));}
                        break;
                    case "shot":case "save":case "woodwork":
                        float xg=Mathx.Clamp(e.xg,0,.8f);float strength=Mathx.Clamp(.4f+xg*1.5f,.4f,1)*(visitors?AwayChanceShare:1);
                        excitement=Math.Max(excitement,ChanceExcitement*strength/1f);cues.Add(new AudioCueEvent(AudioCue.Kick,.8f,e.side));cues.Add(new AudioCueEvent(AudioCue.Chance,strength,e.side));
                        if(e.kind=="shot"&&e.side==venue&&Next()<BooShotChance)cues.Add(new AudioCueEvent(AudioCue.Boo,.35f,e.side));   // déception : tir manqué du club qui reçoit
                        // Occasion nette manquée ou poteau : le stade retient son souffle (moins fort si c'est un soulagement).
                        if(e.kind=="woodwork"||xg>=NearMissXg)cues.Add(new AudioCueEvent(AudioCue.Ooh,Mathx.Clamp((e.kind=="woodwork"?.8f:.5f)+xg,.5f,1)*(visitors?.6f:1),e.side));
                        // Arrêt du gardien de l'équipe reçue : applaudi.
                        if(e.kind=="save"&&visitors&&xg>=SaveApplauseXg)cues.Add(new AudioCueEvent(AudioCue.Applause,Felt(Mathx.Clamp(.45f+xg,.45f,.9f)),venue));
                        break;
                    case "substitution":case "injury":
                        if(!partisan)break;float late=m.clock/m.SecondsPerMinute;int ahead=m.score[1-venue]-m.score[venue];
                        if(visitors&&late>=LateMinute&&ahead>0)cues.Add(new AudioCueEvent(AudioCue.Jeers,Felt(.6f),e.side));   // les visiteurs gagnent du temps
                        else if(!visitors&&e.kind=="substitution")cues.Add(new AudioCueEvent(AudioCue.Applause,.35f,e.side));
                        break;
                    case "block":case "clearance":case "tackle":
                        // Fin de match, court avantage : chaque ballon repoussé par l'équipe reçue est applaudi (une fois sur trois).
                        if(partisan&&!visitors&&m.clock/m.SecondsPerMinute>=LateMinute&&m.score[venue]-m.score[1-venue]==1&&Next2()<.33f)cues.Add(new AudioCueEvent(AudioCue.Applause,Felt(.5f),e.side));
                        break;
                    case "yellow":case "red":case "penalty":
                        cues.Add(new AudioCueEvent(AudioCue.Whistle,1,e.side));
                        if(partisan&&e.kind=="penalty"&&e.side!=venue)cues.Add(new AudioCueEvent(AudioCue.Jeers,Felt(.8f),e.side));   // penalty pour les visiteurs : le stade siffle le tireur
                        if(visitors&&e.kind=="red")cues.Add(new AudioCueEvent(AudioCue.Chance,.8f,e.side));   // expulsion d'un visiteur : le stade exulte
                        else cues.Add(new AudioCueEvent(AudioCue.Boo,(e.kind=="red"?1:.8f)*(visitors?.5f:1),e.side));
                        break;
                    case "foul":case "offside":
                        cues.Add(new AudioCueEvent(AudioCue.Whistle,.8f,e.side));
                        float chance=!partisan?WhistleOnFoulBooChance:e.kind=="offside"?(visitors?0:WhistleOnFoulBooChance):visitors?AwayFoulBooChance:HomeFoulBooChance;
                        if(Next()<chance)cues.Add(new AudioCueEvent(AudioCue.Boo,.5f,e.side));break;
                    case "kickoff":case "interval":cues.Add(new AudioCueEvent(AudioCue.Whistle,1,e.side));
                        if(e.kind=="interval"&&partisan){int gap=m.score[venue]-m.score[1-venue];
                            if(gap>0)cues.Add(new AudioCueEvent(AudioCue.Applause,Felt(.5f),venue));else if(gap<=-BroncaDeficit)cues.Add(new AudioCueEvent(AudioCue.Jeers,Felt(.7f),venue));}
                        break;
                    case "fulltime":
                        if(!partisan)break;int lead=m.score[venue]-m.score[1-venue];
                        if(lead>0){excitement=Math.Max(excitement,FullTimeCheer);cues.Add(new AudioCueEvent(AudioCue.Goal,FullTimeCheer,venue));}
                        else if(lead<0)cues.Add(new AudioCueEvent(AudioCue.Boo,FullTimeBoo,venue));
                        else cues.Add(new AudioCueEvent(AudioCue.Applause,Felt(.5f),venue));   // match nul : applaudissements polis
                        break;
                }
            }
            float target=Target(m,occupancy,stakes);if(m.clock<stunnedUntil)target*=StunLevel;level+=(target-level)*Math.Min(1,(target>level?LevelRise:LevelFall)*dt);
            excitement=Math.Max(0,excitement-ExcitementDecay*dt);
            float minute=m.clock/m.SecondsPerMinute;
            if(nextChant<0)nextChant=ChantFirstMinute+Next()*ChantJitterMinutes;
            // Grande affiche : l'hymne des tribunes ouvre le match.
            if(!opened){opened=true;if(stakes>=HymnStakes&&minute<1f&&!m.finished)cues.Add(new AudioCueEvent(AudioCue.Chant,.9f,m.venueSide,ChantHymn));}
            // Équipe reçue menée de deux buts après l'heure de jeu : le public siffle les siens, à intervalles.
            if(partisan&&!m.finished&&!m.halfTime&&minute>=BroncaFromMinute&&m.score[1-venue]-m.score[venue]>=BroncaDeficit){
                if(nextBronca<0)nextBronca=minute+Next2()*BroncaEveryMinutes;
                else if(minute>=nextBronca){cues.Add(new AudioCueEvent(AudioCue.Jeers,Felt(.6f),venue));nextBronca=minute+BroncaEveryMinutes*(.7f+.6f*Next2());}
            }else nextBronca=-1;
            if(!m.finished&&!m.halfTime&&minute>=nextChant){
                bool quiet=m.clock-lastGoalClock<ChantQuietAfterGoal||m.clock<stunnedUntil||level<ChantMinLevel&&excitement<.1f;
                if(!quiet){
                    int home=partisan?m.score[venue]-m.score[1-venue]:0;float pace=(home>0?ChantLeadFactor:home<=-2?ChantRoutFactor:1)*(1-.3f*Mathx.Clamp(stakes,0,1));
                    int variant=home<0?ChantPush:home>0&&minute>=HymnLateMinute||stakes>=HymnStakes&&Next2()<.5f?ChantHymn:home==0&&minute>=LateMinute?ChantPush:ChantClassic;
                    cues.Add(new AudioCueEvent(AudioCue.Chant,.6f+.3f*Next(),m.venueSide,variant));nextChant=minute+(ChantEveryMinutes+Next()*ChantJitterMinutes)*pace;}
                else{
                    // Stade sonné ou éteint : si les visiteurs mènent, c'est leur parcage qu'on entend.
                    if(partisan&&m.score[1-venue]>m.score[venue]&&m.clock-lastGoalClock>=ChantQuietAfterGoal&&Next2()<AwayChantChance)cues.Add(new AudioCueEvent(AudioCue.Chant,AwayChantStrength,1-venue,ChantAway));
                    nextChant=minute+1f;   // on réessaie une minute plus tard
                }
            }
            return cues;
        }
    }
}
