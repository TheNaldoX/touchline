using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Touchline.Core;

namespace Touchline
{
    // Parcours QA « histoire du club » (-qa-scenario=saison, branche qa/saison…) : remplit trois saisons d'historique puis photographie chaque onglet.
    public sealed partial class TouchlineApp
    {
        IEnumerator QaSeasonRoutine(QaMetrics metrics,string pass)
        {
            var c=Career;var squad=Database.Squad(c.club).OrderByDescending(p=>p.rating).Take(14).ToList();var league=c.world.divisions.FirstOrDefault(d=>d.clubs.Contains(c.club))?.id??"";
            for(int y=0;y<3;y++){
                int year=c.world.year-3+y;
                for(int m=0;m<30;m++)c.RecordClubMatch(Database,new Fixture{id="qa"+y+"-"+m,league=league,home=c.club,away=Database.clubs.First(x=>x.id!=c.club&&x.league==Database.clubs.First(k=>k.id==c.club).league).id,hg=1+m%4,ag=m%2,played=true},squad.Take(11).Select((p,i)=>new PlayerMatchLine{id=p.id,minutes=90,goals=i>=8&&m%3==0?1:0}).ToList());
                c.RecordBook(c.club).seasons.Add(new ClubSeasonRecord{year=year,league=league,rank=y==1?1:3+y,teams=20,points=60+y*9,won=17+y,draw=9,lost=12-y*2,gf=55+y*4,ga=40-y*3,cup=y==1?"Coupe nationale":null});
                if(y==1){c.world.honours.Add(new Honour{year=year,club=c.club,competition=league});c.RecordManagerHonour(league);}
                var cer=new SeasonCeremony{year=year,league=league,best=new StoryPick{player=squad[0].id,club=c.club,value=7.4f},scorer=new StoryPick{player=squad[1].id,club=c.club,value=19},young=new StoryPick{player=squad[2].id,club=c.club,value=7.0f}};
                cer.xi.AddRange(squad.Take(11).Select(p=>p.id));cer.ballonTop.AddRange(squad.Take(5).Select((p,i)=>new StoryPick{player=p.id,club=c.club,value=9-i}));cer.ballon=cer.ballonTop[0];c.Story.ceremonies.Add(cer);
                c.Story.archive.Add(new SeasonArchive{year=year,league=league,champion=y==1?c.club:Database.clubs.First(x=>x.id!=c.club&&x.league==Database.clubs.First(k=>k.id==c.club).league).id,second=c.club,scorer=squad[1].id,scorerClub=c.club,scorerGoals=19+y});
            }
            QaProbe.Mark("SAISON","legends="+c.ClubLegends(c.club,99).Count+" trophies="+c.TrophyRoom(c.club).Count);
            foreach(var (key,label,name) in StoryTabs){var k=key;yield return QaScreen("histoire-"+k,()=>{storyTab=k;Navigate("Histoire du club");});}
            metrics.Report(pass);
            QaProbe.Mark("DONE","ok");
        }
    }
}
