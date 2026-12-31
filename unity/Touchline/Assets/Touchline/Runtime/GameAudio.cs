using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Sons du jeu : ambiance de stade (boucle de foule dont le volume suit l'intensité, boucle « excitée », sons ponctuels pour
    // but, occasion, stupeur, applaudissements, sifflets, chants selon le score et l'enjeu), sifflet de l'arbitre, frappes, musique douce des menus. La logique est dans
    // Core/CrowdAudioModel ; ici seulement la lecture. Sons générés (tools/Audio/make_audio.py), voir docs/AUDIO.md.
    public sealed partial class TouchlineApp
    {
        public const string AudioMuteKey="audio-mute",CrowdVolumeKey="audio-crowd",EffectsVolumeKey="audio-effects",MenuMusicKey="audio-menu-music";
        const float DefaultCrowdVolume=.7f,DefaultEffectsVolume=.8f,DefaultMenuMusicVolume=.4f;
        const float CrowdLoopMax=.55f,ExcitedLoopMax=.7f;   // gains maximaux des boucles avant le réglage joueur
        const float CueMinInterval=.6f;                     // s réelles entre deux mêmes sons ponctuels (match accéléré)
        const float FadeRate=1.5f;                          // 1/s : fondu des boucles
        AudioSource crowdLoop,excitedLoop,fxSource,crowdFxSource,menuMusic;CrowdAudioModel crowdModel;MatchState crowdMatch;
        readonly Dictionary<AudioCue,float> cueLastPlayed=new Dictionary<AudioCue,float>();
        static readonly Dictionary<string,AudioClip> audioClips=new Dictionary<string,AudioClip>();
        static AudioClip Clip(string name){if(!audioClips.TryGetValue(name,out var c)){c=Resources.Load<AudioClip>("Audio/"+name);audioClips[name]=c;}return c;}
        static bool AudioMuted=>PlayerPrefs.GetInt(AudioMuteKey,0)==1;
        AudioSource MakeSource(string clip,bool loop){var s=gameObject.AddComponent<AudioSource>();s.playOnAwake=false;s.spatialBlend=0;s.loop=loop;s.volume=0;s.clip=clip==null?null:Clip(clip);return s;}
        void EnsureAudio()
        {
            if(crowdLoop!=null)return;
            crowdLoop=MakeSource("tl_crowd_loop",true);excitedLoop=MakeSource("tl_crowd_excited_loop",true);menuMusic=MakeSource("tl_menu_music",true);
            fxSource=MakeSource(null,false);crowdFxSource=MakeSource(null,false);
        }
        static void Fade(AudioSource s,float target,float dt)
        {
            if(s==null||s.clip==null)return;s.volume=Mathf.MoveTowards(s.volume,target,FadeRate*dt);
            if(target>0&&!s.isPlaying)s.Play();else if(s.volume<=0&&s.isPlaying)s.Pause();
        }
        void GameAudioUpdate()
        {
            if(applicationSuspended||VisualValidation)return;
            EnsureAudio();float dt=Time.unscaledDeltaTime;bool muted=AudioMuted;
            bool inMatch=!launchMenuVisible&&!delegatingMatch&&page=="Match"&&arena!=null&&Career.match!=null&&!arena.QuietPresentation;
            float crowdVol=muted?0:PlayerPrefs.GetFloat(CrowdVolumeKey,DefaultCrowdVolume),fxVol=muted?0:PlayerPrefs.GetFloat(EffectsVolumeKey,DefaultEffectsVolume);
            float musicVol=muted?0:PlayerPrefs.GetFloat(MenuMusicKey,DefaultMenuMusicVolume);
            bool anthemOn=anthem!=null&&anthem.isPlaying;
            Fade(menuMusic,inMatch||anthemOn?0:musicVol,dt);
            if(!inMatch){Fade(crowdLoop,0,dt);Fade(excitedLoop,0,dt);crowdMatch=null;return;}
            var m=Career.match;
            if(crowdMatch!=m){crowdMatch=m;crowdModel=new CrowdAudioModel(m.seed);crowdModel.Sync(m);CrowdContext(crowdModel,m);}
            var cues=crowdModel.Step(m,arena.Paused?0:dt);
            float calm=arena.Paused||m.halfTime?.35f:1f; // la foule baisse pendant la pause et la mi-temps
            Fade(crowdLoop,crowdModel.Level*CrowdLoopMax*crowdVol*calm,dt);Fade(excitedLoop,crowdModel.Excitement*ExcitedLoopMax*crowdVol*calm,dt);
            float now=Time.unscaledTime;
            foreach(var c in cues){
                if(cueLastPlayed.TryGetValue(c.cue,out var last)&&now-last<CueMinInterval)continue;cueLastPlayed[c.cue]=now;
                switch(c.cue){
                    case AudioCue.Goal:crowdFxSource.PlayOneShot(Clip("tl_crowd_goal"),crowdVol*c.strength);break;
                    case AudioCue.Chance:crowdFxSource.PlayOneShot(Clip("tl_crowd_swell"),crowdVol*c.strength);break;
                    case AudioCue.Boo:crowdFxSource.PlayOneShot(Clip("tl_crowd_boo"),crowdVol*c.strength);break;
                    case AudioCue.Chant:PlayCrowd(ChantClip(c.variant),crowdVol*c.strength);break;
                    case AudioCue.Ooh:PlayCrowd(Clip("tl_crowd_ooh"),crowdVol*c.strength);break;
                    case AudioCue.Applause:PlayCrowd(Clip("tl_crowd_applause"),crowdVol*c.strength);break;
                    case AudioCue.Jeers:PlayCrowd(Clip("tl_crowd_whistles"),crowdVol*c.strength);break;
                    case AudioCue.Whistle:fxSource.PlayOneShot(Clip(c.strength>=1?"tl_whistle_long":"tl_whistle_short"),fxVol*.6f);break;
                    case AudioCue.Kick:fxSource.PlayOneShot(Clip("tl_kick"),fxVol*c.strength);break;
                }
            }
        }
        // Chant selon le moment (Core/CrowdAudioModel) ; un fichier absent ramène au chant d'origine.
        static AudioClip ChantClip(int variant)=>(variant==CrowdAudioModel.ChantPush?Clip("tl_chant_push"):variant==CrowdAudioModel.ChantHymn?Clip("tl_chant_hymn"):variant==CrowdAudioModel.ChantAway?Clip("tl_chant_away"):null)??Clip("tl_chant");
        void PlayCrowd(AudioClip clip,float volume){if(clip!=null&&volume>0)crowdFxSource.PlayOneShot(clip,volume);}
        // Contexte du public, lu une fois au début du match : remplissage attendu du stade du club (à domicile) et enjeu de l'affiche.
        void CrowdContext(CrowdAudioModel model,MatchState m)
        {
            if(Career.world==null||m.homeSquad.Count>0)return;   // match de sélection : valeurs neutres
            var f=Career.world.fixtures.FirstOrDefault(x=>x.id==Career.world.activeFixture);if(f==null)return;
            model.occupancy=f.home==Career.club&&!f.neutral?Mathf.Clamp01(Career.Occupancy):(float)BroadcastFacts.ExpectedOccupancy;
            model.stakes=CrowdAudioModel.StakesOf(BigMatch.Reasons(Career,Database,f).Count);
        }
        void AudioSettingsControls(VisualElement s)
        {
            var mute=new Toggle("Couper tous les sons du jeu"){value=AudioMuted,name="settings-audio-mute"};s.Add(mute);mute.RegisterValueChangedCallback(e=>{PlayerPrefs.SetInt(AudioMuteKey,e.newValue?1:0);PlayerPrefs.Save();});
            void Slide(string label,string key,float fallback,string id){var sl=new NumberField(label,NumberSpec.Percent(0,100).WithStep(5).Zero("Muet")){value=Mathf.RoundToInt(PlayerPrefs.GetFloat(key,fallback)*100f),name=id};s.Add(sl);sl.RegisterValueChangedCallback(e=>PlayerPrefs.SetFloat(key,Mathf.Clamp01(e.newValue/100f)));}
            Slide("Volume de l’ambiance du stade",CrowdVolumeKey,DefaultCrowdVolume,"settings-audio-crowd");
            Slide("Volume des effets (sifflet, ballon)",EffectsVolumeKey,DefaultEffectsVolume,"settings-audio-effects");
            Slide("Volume de la musique des menus",MenuMusicKey,DefaultMenuMusicVolume,"settings-audio-music");
        }
    }
}
