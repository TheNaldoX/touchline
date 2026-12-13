using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Presse : journalistes et titres avec leur position envers le manager (-100 hostile, +100 favorable). Les reponses en conference de presse
    // et les resultats la font bouger ; les rumeurs de transfert sur vos joueurs (clubs interesses) pesent sur leur moral.
    public partial class Career
    {
        public const float MediaStanceScale=1.5f,MediaStanceMax=100;
        public const int RumourDays=21,RumourTopPlayers=8,MediaFeedMax=80,RumourMaxLive=6;
        public const float RumourBaseChance=.12f,RumourWindowFactor=2f,RumourOffWindowFactor=.4f;   // chance hebdomadaire par joueur cible
        public const float RumourMoodPerStrength=2f,RumourMoodCap=6f,RumourUnsettledMood=2.5f;     // points d'humeur perdus par rumeur ; seuil a partir duquel le joueur est perturbe
        const float StanceDecayPerWeek=.03f,MatchStanceWin=1.2f,MatchStanceLoss=1.5f,MatchStanceDraw=.2f;
        static readonly string[,] Outlets={{"Le Quotidien du Foot","5","30"},{"Radio Tribune","4","60"},{"Foot Direct","3","85"},{"La Gazette du Stade","2","20"},{"Hebdo Sport","3","40"}};
        static readonly string[] JournalistNames={"Claire Dumont","Thomas Verel","Nadia Berthier","Hugo Lazard","Sophie Marchetti","Karim Delorme","Julie Pastor","Maxime Roux","Inès Calmels","Olivier Brandt"};

        public MediaState Media(){var m=MatchLife()?.media;if(m!=null&&m.journalists.Count==0)SeedJournalists(m);return m;}
        void SeedJournalists(MediaState m)
        {
            for(int i=0;i<Outlets.GetLength(0);i++){
                uint h=MixedIdentity("journalist/"+club+"/"+i);
                m.journalists.Add(new Journalist{id="j"+i,name=JournalistNames[(int)(h%(uint)JournalistNames.Length)],outlet=Outlets[i,0],reach=int.Parse(Outlets[i,1]),sensational=int.Parse(Outlets[i,2])/100f,stance=(int)(h>>8)%41-20});
            }
        }
        public static string StanceLabel(float stance)=>stance>=50?"Admirateur":stance>=20?"Favorable":stance>-20?"Neutre":stance>-50?"Critique":"Hostile";
        // Position moyenne de la presse, pondérée par la portée des titres.
        public float MediaClimate(){var m=Media();return m==null||m.journalists.Count==0?0:m.journalists.Sum(j=>j.stance*j.reach)/m.journalists.Sum(j=>j.reach);}

        // Effet d'une reponse (ton) sur un journaliste : les sensationnalistes aiment l'ambition et la polemique, les mesures la retenue.
        public static float ToneAppeal(string tone,Journalist j,string phase,int result)
        {
            float measured=1-j.sensational;bool loss=phase=="after"&&result<0;
            switch(tone){
                case "calm":return measured*2f-j.sensational*.5f;
                case "ambition":return j.sensational*2f+measured*.5f-(loss?1.5f:0);
                case "protect":return 1f+(loss?.8f:0)-(j.stance<-30?.7f:0);
                case PressDepth.Praise:return measured*2.5f-j.sensational*.5f;
                default:return j.sensational*3f-measured*2.5f-(j.stance>30?1f:0);   // critiquer l'arbitrage fait du bruit mais fache les mesures
            }
        }
        void MediaReact(PressContext context,string[] answers)
        {
            var m=Media();if(m==null||answers==null||answers.Length==0)return;
            float resultShift=context.phase=="after"?context.result>0?.5f:context.result<0?-.7f:0:0;Journalist biggest=null;float bigDelta=0;
            foreach(var j in m.journalists){
                float d=answers.Average(a=>ToneAppeal(a,j,context.phase,context.result))*MediaStanceScale+resultShift;
                j.stance=Mathx.Clamp(j.stance+d,-MediaStanceMax,MediaStanceMax);
                if(biggest==null||Math.Abs(d)*j.reach>Math.Abs(bigDelta)*biggest.reach){biggest=j;bigDelta=d;}
            }
            if(biggest!=null)Publish("press",biggest,Headline(biggest,bigDelta>=0?"warm":"cold",context.fixture?.id),null,null,bigDelta);
        }
        string Headline(Journalist j,string mood,string salt)
        {
            string[] warm={"« Un discours qui rassure le vestiaire »","« Le manager trouve les mots justes »","« Une conférence de presse qui fait du bien »"};
            string[] cold={"« Des déclarations qui détonnent »","« Le manager sème le doute »","« Une sortie qui agace »"};
            var set=mood=="warm"?warm:cold;return j.name+" · "+set[(int)(MixedIdentity("headline/"+j.id+"/"+salt+"/"+life.day)%(uint)set.Length)];
        }
        void Publish(string kind,Journalist j,string headline,string player,string clubId,float strength)
        {
            var m=Media();m.feed.Add(new MediaItem{day=life.day,kind=kind,journalist=j.name,outlet=j.outlet,headline=headline,player=player,club=clubId,strength=strength});
            if(m.feed.Count>MediaFeedMax)m.feed.RemoveRange(0,m.feed.Count-MediaFeedMax);
        }

        // ---- rumeurs de transfert ----
        // Clubs IA les plus interesses par un joueur : meme filtre que RecruitmentRival (moyens, niveau proche), tries par une cle stable.
        public List<ClubData> InterestedClubs(Database db,PlayerData p,int max)
        {
            var found=new List<(ClubData t,uint key)>();
            foreach(var team in db.clubs){
                if(team.id==club||team.id==p.team||team.annualRevenue*AiTransferShare<p.value*RivalFeePremium)continue;
                float strength=AiStrength(db,team.id);if(strength<=0)continue;float seen=AiPerceivedLevel(team,p);
                if(seen<strength-2||seen>strength+8)continue;found.Add((team,StableIdentity("rival/"+team.id+"/"+p.id+"/"+world.year)));
            }
            return found.OrderBy(f=>f.key).Take(max).Select(f=>f.t).ToList();
        }
        public IEnumerable<Rumour> LiveRumours(string player=null)=>(Media()?.rumours??new List<Rumour>()).Where(r=>r.Live(life.day)&&!r.denied&&(player==null||r.player==player));
        public float RumourMoodValue(string id)
        {
            float sum=LiveRumours(id).Sum(r=>r.strength)*RumourMoodPerStrength;if(sum<=0)return 0;
            float ambition=.6f+PersonalityTrait(id,Ambition)/20f;return -Math.Min(RumourMoodCap,sum*ambition);
        }
        public bool Unsettled(string id)=>Media()?.unsettled.Contains(id)==true;

        Rumour PublishRumour(Database db,PlayerData p,ClubData interested,Journalist j,float strength,string salt)
        {
            var m=Media();var r=new Rumour{id=m.nextRumour++,day=life.day,until=life.day+RumourDays,player=p.id,club=interested.id,journalist=j.name,strength=Mathx.Clamp(strength,.1f,1f)};
            m.rumours.Add(r);Publish("rumour",j,j.outlet+" : "+interested.name+" suivrait "+p.name+" de près.",p.id,interested.id,r.strength);
            var life_p=life.players.FirstOrDefault(x=>x.id==p.id);if(life_p!=null)life_p.morale=Mathx.Clamp(life_p.morale-r.strength*1.5f,10,100);   // petit choc immediat ; l'humeur porte le reste
            if(m.rumours.Count>MediaFeedMax)m.rumours.RemoveAll(x=>!x.Live(life.day)&&m.rumours.Count>MediaFeedMax);
            return r;
        }
        Journalist RumourJournalist(MediaState m,string key)
        {
            var pool=m.journalists.OrderByDescending(j=>(j.sensational+.2f)*(1+MixedIdentity(key+j.id)%100/100f)).First();return pool;
        }
        // Rumeur hebdomadaire sur les meilleurs joueurs du club ; les joueurs ambitieux ou deja fragiles sont perturbes.
        void WeeklyRumours(Database db)
        {
            var m=Media();int week=life.day/7;
            foreach(var p in db.Squad(club).OrderByDescending(x=>x.value).ThenBy(x=>x.id,StringComparer.Ordinal).Take(RumourTopPlayers)){
                if(m.rumours.Count(r=>r.Live(life.day)&&!r.denied)>=RumourMaxLive||LiveRumours(p.id).Any())continue;
                var j=RumourJournalist(m,p.id+"/"+week);float chance=RumourBaseChance*(WindowOpen?RumourWindowFactor:RumourOffWindowFactor)*(.5f+j.sensational);
                if(MixedIdentity("rumour/"+p.id+"/"+week)%1000>=chance*1000)continue;
                var interested=InterestedClubs(db,p,3);if(interested.Count==0)continue;
                var who=interested[(int)(MixedIdentity("rumourclub/"+p.id+"/"+week)%(uint)interested.Count)];
                PublishRumour(db,p,who,j,.3f+MixedIdentity("rumourpower/"+p.id+"/"+week)%700/1000f+j.sensational*.2f,"w");
            }
        }
        // Chaque semaine : joueurs perturbes (humeur plombee par les rumeurs), fin des rumeurs expirees.
        void UpdateUnsettled(Database db)
        {
            var m=Media();var before=new HashSet<string>(m.unsettled);m.unsettled.Clear();
            foreach(var p in db.Squad(club))if(RumourMoodValue(p.id)<=-RumourUnsettledMood)m.unsettled.Add(p.id);
            foreach(var id in m.unsettled.Where(id=>!before.Contains(id)))
                Mail("Agent de "+db.Find(id).name,"Les rumeurs le perturbent",db.Find(id).name+" est déconcentré par les rumeurs de départ. Un entretien individuel ou un démenti public pourrait le rassurer.",id,"talk");
        }
        // Dementi public : possible si la presse vous suit encore ; la rumeur ne pese plus sur l'humeur.
        public void DenyRumour(Database db,int rumourId)
        {
            OffPitch();var m=Media();var r=m.rumours.FirstOrDefault(x=>x.id==rumourId);if(r==null||!r.Live(life.day)||r.denied)throw new InvalidOperationException("Cette rumeur n’est plus d’actualité.");
            var j=m.journalists.FirstOrDefault(x=>x.name==r.journalist)??m.journalists[0];
            if(j.stance<-MediaStanceMax/2)throw new InvalidOperationException(j.name+" ("+j.outlet+") ne relaiera pas votre démenti : la presse vous est trop hostile.");
            r.denied=true;j.stance=Mathx.Clamp(j.stance+1,-MediaStanceMax,MediaStanceMax);
            Publish("press",j,j.outlet+" : le club dément tout contact pour "+db.Find(r.player)?.name+".",r.player,r.club,0);
            UpdateUnsettled(db);
        }

        // Jour de cloture : une rumeur de derniere minute peut apparaitre chaque heure.
        void MediaDeadlineHour(Database db,int hour)
        {
            var m=Media();if(MixedIdentity(DeadlineKey(hour,"rum"))%100>=25)return;
            var p=db.Squad(club).OrderByDescending(x=>x.value).ThenBy(x=>x.id,StringComparer.Ordinal).Take(RumourTopPlayers).OrderBy(x=>MixedIdentity(DeadlineKey(hour,"rp/"+x.id))).FirstOrDefault();if(p==null)return;
            var interested=InterestedClubs(db,p,3);if(interested.Count==0)return;var who=interested[(int)(MixedIdentity(DeadlineKey(hour,"rc"))%(uint)interested.Count)];
            var live=LiveRumours(p.id).FirstOrDefault();var j=RumourJournalist(m,p.id+"/dl"+hour);
            if(live!=null){live.strength=Math.Min(1f,live.strength+.2f);live.until=Math.Max(live.until,life.day+RumourDays);}else PublishRumour(db,p,who,j,.5f+j.sensational*.3f,"dl");
            Tick("rumour","Selon "+j.outlet+", "+who.name+" tenterait un coup de poker pour "+p.name+" avant la fermeture.",p.id,who.id);
        }

        // Tick quotidien : chaque semaine, position de la presse selon les resultats, rumeurs, joueurs perturbes.
        void MediaDay(Database db)
        {
            if(world==null||life==null||world.managerStatus!="employed")return;var m=Media();int week=life.day/7;
            if(m.lastWeek==week)return;m.lastWeek=week;
            var recent=world.fixtures.Where(f=>f.played&&(f.home==club||f.away==club)&&f.day>life.day-7&&f.day<=life.day&&f.league!="friendly").ToList();
            foreach(var j in m.journalists){
                float delta=0;foreach(var f in recent){int own=f.home==club?f.hg:f.ag,other=f.home==club?f.ag:f.hg;
                    delta+=own>other?MatchStanceWin:own<other?-MatchStanceLoss*(j.stance>30?.6f:j.stance<-30?1.3f:1f):-MatchStanceDraw;}
                j.stance=Mathx.Clamp(j.stance*(1-StanceDecayPerWeek)+delta,-MediaStanceMax,MediaStanceMax);
            }
            if(recent.Count>0){var top=m.journalists.OrderByDescending(j=>j.reach).First();Publish("report",top,top.name+" · "+(MediaClimate()>=20?"« Le club tient son cap »":MediaClimate()<=-20?"« Le manager sous pression »":"« Un bilan hebdomadaire contrasté »"),null,null,MediaClimate());}
            WeeklyRumours(db);UpdateUnsettled(db);
        }
        public void MediaDayForTests(Database db)=>MediaDay(db);
        public void WeeklyRumoursForTests(Database db)=>WeeklyRumours(db);
    }
}
