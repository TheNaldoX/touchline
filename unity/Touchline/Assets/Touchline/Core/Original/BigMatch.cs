using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Affiche d'un grand match : dit pourquoi la rencontre compte (derby, rivalité née dans la carrière, finale, choc du haut
    // de tableau) et raconte les confrontations réellement jouées dans la partie. Rien n'est tiré au sort ni inventé :
    // sans raison, pas de dossier ; sans confrontation passée, le tableau le dit.
    public static class BigMatch
    {
        public const int SummitRank=3;          // rang au plus des deux clubs pour un choc du haut de tableau
        public const int SummitMinPlayed=6;     // matchs joués au moins par chaque club avant de parler de choc
        public const int MeetingsShown=5;       // dernières confrontations listées
        public const int FormMinApps=3;         // matchs au moins pour citer une note moyenne

        static string Club(Database db,string id)=>db.clubs.FirstOrDefault(x=>x.id==id)?.name??id;
        public static int SeasonOf(int day){var d=Career.Epoch.AddDays(day);return d.Month>=6?d.Year:d.Year-1;}

        // Confrontations jouées dans la carrière entre les deux clubs, de la plus récente à la plus ancienne.
        public static List<Fixture> Meetings(Career c,Fixture upcoming)
        {
            if(c?.world==null||upcoming==null)return new List<Fixture>();string a=upcoming.home,b=upcoming.away;
            return (c.world.history??new List<Fixture>()).Concat(c.world.fixtures??new List<Fixture>())
                .Where(f=>f!=null&&f.played&&f.id!=upcoming.id&&f.league!="friendly"&&(f.home==a&&f.away==b||f.home==b&&f.away==a))
                .GroupBy(f=>f.id+"/"+f.day).Select(g=>g.Last()).OrderByDescending(f=>f.day).ThenByDescending(f=>f.id,StringComparer.Ordinal).ToList();
        }

        // Raisons qui font de la rencontre une affiche, la plus forte d'abord ; liste vide = match ordinaire.
        public static List<string> Reasons(Career c,Database db,Fixture f)
        {
            var reasons=new List<string>();if(c?.world==null||db==null||f==null||f.league=="friendly"||f.home!=c.club&&f.away!=c.club)return reasons;
            string rival=f.home==c.club?f.away:f.home;
            if(f.knockout&&f.neutral)reasons.Add("Finale : "+c.CompetitionName(db,f.league)+".");
            var record=c.RivalryWith(rival);
            if(StoryRules.IsDerby(Club(db,f.home),Club(db,f.away))||record?.origin=="derby")reasons.Add("Derby.");
            else if(record!=null&&record.heat>=StoryRules.StoryHeat)reasons.Add(record.origin=="transfert"?"Rivalité née d’un transfert.":"Rivalité née d’une lourde défaite : l’heure de la revanche.");
            if(!f.knockout){
                var table=c.Table(f.league);int h=table.FindIndex(t=>t.club==f.home),a=table.FindIndex(t=>t.club==f.away);
                if(h>=0&&a>=0&&h<SummitRank&&a<SummitRank&&table[h].played>=SummitMinPlayed&&table[a].played>=SummitMinPlayed)
                    reasons.Add("Choc du haut de tableau : "+Showcases.Ordinal(Math.Min(h,a)+1)+" contre "+Showcases.Ordinal(Math.Max(h,a)+1)+", "+Math.Abs(table[h].points-table[a].points)+" point(s) d’écart.");
            }
            return reasons;
        }

        static string Score(Database db,Fixture f)=>Club(db,f.home)+" "+f.hg+"-"+f.ag+" "+Club(db,f.away)+(f.penHome+f.penAway>0?" (tab "+f.penHome+"-"+f.penAway+")":"");
        static bool Won(Fixture f,string club)
        {
            int gf=f.home==club?f.hg:f.ag,ga=f.home==club?f.ag:f.hg;if(gf!=ga)return gf>ga;
            if(f.penHome==f.penAway)return false;return (f.home==club)==(f.penHome>f.penAway);
        }

        public static Showcase Dossier(Career c,Database db,Fixture f)
        {
            var reasons=Reasons(c,db,f);if(reasons.Count==0)return null;
            string me=c.club,rival=f.home==me?f.away:f.home;string home=Club(db,f.home),away=Club(db,f.away);
            var show=new Showcase{key="affiche/"+f.id,title="L’affiche · "+c.CompetitionName(db,f.league)};
            string venue=!string.IsNullOrEmpty(f.venue)?f.venue:db.clubs.FirstOrDefault(x=>x.id==f.home)?.stadium;
            var bill=new ShowSlide{eyebrow=c.CompetitionName(db,f.league).ToUpperInvariant(),title=reasons[0].StartsWith("Finale")?"La finale.":reasons[0]=="Derby."?"Le derby.":reasons[0].StartsWith("Choc")?"Le choc.":"Un match à part.",
                club=f.home,rival=f.away,highlight=true,text=string.IsNullOrEmpty(venue)?null:(f.neutral?"Terrain neutre : ":"")+venue+"."};
            bill.lines.AddRange(reasons);show.slides.Add(bill);

            var meetings=Meetings(c,f);
            var past=new ShowSlide{eyebrow="LES CONFRONTATIONS DE VOTRE CARRIÈRE",title=meetings.Count==0?"Une première.":meetings.Count+(meetings.Count>1?" matchs déjà joués.":" match déjà joué."),club=f.home,rival=f.away};
            if(meetings.Count==0)past.text=home+" et "+away+" ne se sont encore jamais rencontrés en match officiel depuis le début de votre carrière.";
            else{
                int w=meetings.Count(m=>Won(m,me)),l=meetings.Count(m=>Won(m,rival)),d=meetings.Count-w-l;
                int gf=meetings.Sum(m=>m.home==me?m.hg:m.ag),ga=meetings.Sum(m=>m.home==me?m.ag:m.hg);
                past.Figure("Victoires "+Club(db,me),w.ToString()).Figure("Nuls",d.ToString()).Figure("Victoires "+Club(db,rival),l.ToString()).Figure("Buts",gf+" - "+ga);
                past.lines.AddRange(meetings.Take(MeetingsShown).Select(m=>Showcases.Season(SeasonOf(m.day))+" · "+c.CompetitionName(db,m.league)+" · "+Score(db,m)));
                int streak=0;foreach(var m in meetings){if(Won(m,rival))break;streak++;}
                int drought=0;foreach(var m in meetings){if(Won(m,me))break;drought++;}
                var biggest=meetings.OrderByDescending(m=>Math.Abs(m.hg-m.ag)).ThenByDescending(m=>m.day).First();
                var notes=new List<string>();
                if(streak>=3)notes.Add(Club(db,me)+" reste sur "+streak+" confrontations sans défaite.");
                else if(drought>=3)notes.Add(Club(db,me)+" n’a plus battu "+Club(db,rival)+" depuis "+drought+" confrontations.");
                if(Math.Abs(biggest.hg-biggest.ag)>=3)notes.Add("Plus large écart : "+Score(db,biggest)+" ("+Showcases.Season(SeasonOf(biggest.day))+").");
                past.text=notes.Count>0?string.Join(" ",notes):null;
            }
            show.slides.Add(past);

            var record=c.RivalryWith(rival);
            if(record!=null){
                string origin=record.origin=="derby"?"Un derby.":record.origin=="transfert"?"Une rivalité née d’un transfert.":"Une rivalité née d’une lourde défaite.";
                var feud=new ShowSlide{eyebrow="LA RIVALITÉ",title=origin,club=rival,text="Depuis la saison "+Showcases.Season(SeasonOf(record.since))+"."+(record.stance=="fire"?" La dernière fois, vous aviez chauffé le vestiaire.":record.stance=="calm"?" La dernière fois, vous aviez demandé de garder la tête froide.":"")};
                feud.Figure("Intensité",Math.Round(record.heat)+" / 100").Figure("Vos victoires",record.wins.ToString()).Figure("Vos défaites",record.losses.ToString());
                show.slides.Add(feud);
            }

            var men=new ShowSlide{eyebrow="LES HOMMES FORTS DE LA SAISON",title="À surveiller.",club=f.home,rival=f.away};
            var lines=c.SeasonStatLines(db).Where(x=>x.apps>0).ToList();
            foreach(string club in new[]{f.home,f.away}){
                var own=lines.Where(x=>x.club==club).ToList();
                var scorer=own.Where(x=>x.goals>0).OrderByDescending(x=>x.goals).ThenByDescending(x=>x.assists).ThenBy(x=>x.id,StringComparer.Ordinal).FirstOrDefault();
                var rated=own.Where(x=>x.apps>=FormMinApps&&x.id!=scorer?.id).OrderByDescending(x=>x.Rating).ThenBy(x=>x.id,StringComparer.Ordinal).FirstOrDefault();
                if(scorer!=null)men.lines.Add(Club(db,club)+" · "+(db.Find(scorer.id)?.name??scorer.id)+" : "+scorer.goals+" but"+(scorer.goals>1?"s":"")+" en "+scorer.apps+" match"+(scorer.apps>1?"s":""));
                if(rated!=null)men.lines.Add(Club(db,club)+" · "+(db.Find(rated.id)?.name??rated.id)+" : note moyenne "+rated.Rating.ToString("0.00").Replace('.',','));
            }
            if(men.lines.Count>0)show.slides.Add(men);
            return show;
        }
    }
}
