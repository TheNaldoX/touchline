using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Mise en scène d'un grand moment hors action de jeu (cérémonie, affiche, sacre) : une suite de tableaux
    // faits uniquement de l'état de la partie. Logique pure ; Runtime/ShowcaseUI ne fait que les afficher.
    public sealed class ShowFigure { public string label,value; }
    public sealed class ShowSlide
    {
        public string eyebrow,title,text;
        public string player;          // joueur mis en avant (photo si elle existe, sinon initiales)
        public string club,rival;      // écusson(s) : un club seul, ou une affiche club contre rival
        public bool highlight;         // tableau fort (lauréat, trophée)
        public List<ShowFigure> figures=new List<ShowFigure>();
        public List<string> lines=new List<string>();
        public ShowSlide Figure(string label,string value){figures.Add(new ShowFigure{label=label,value=value});return this;}
    }
    public sealed class Showcase
    {
        public string key,title;
        public List<ShowSlide> slides=new List<ShowSlide>();
    }

    public static class Showcases
    {
        public const string GalaPrefix="gala/";
        public const float SlideSeconds=7f;                   // s : durée d'un tableau en défilement automatique
        public static string GalaKey(int year)=>GalaPrefix+year;
        public static string Season(int year)=>year+"/"+(year+1)%100;
        public static string Ordinal(int rank)=>rank==1?"1er":rank+"e";

        // Reconstruit la mise en scène désignée par une clé (file d'attente ou message) ; null si elle n'existe plus.
        public static Showcase Build(Career c,Database db,string key)
        {
            if(c?.world==null||db==null||string.IsNullOrEmpty(key))return null;
            if(key.StartsWith(GalaPrefix,StringComparison.Ordinal)&&int.TryParse(key.Substring(GalaPrefix.Length),out int year))return Gala(c,db,c.CeremonyOf(year));
            return null;
        }

        static string Name(Database db,string id)=>db.Find(id)?.name??id;
        static string Club(Database db,string id)=>db.clubs.FirstOrDefault(x=>x.id==id)?.name??id;
        static ShowSlide PickFigures(ShowSlide s,StoryPick p)
        {
            if(p.apps<=0)return s;   // ancienne sauvegarde : chiffres non conservés, rien n'est inventé
            s.Figure("Matchs",p.apps.ToString()).Figure("Buts",p.goals.ToString()).Figure("Passes déc.",p.assists.ToString());
            if(p.rating>0)s.Figure("Note moyenne",p.rating.ToString("0.00").Replace('.',','));
            return s;
        }

        // Cérémonie du Ballon d'Or : compte à rebours du 5e au lauréat, puis trophées du championnat et équipe type.
        public static Showcase Gala(Career c,Database db,SeasonCeremony cer)
        {
            if(cer?.ballon==null||cer.ballonTop.Count==0)return null;
            string season=Season(cer.year);var show=new Showcase{key=GalaKey(cer.year),title="Cérémonie du Ballon d’Or "+season};
            show.slides.Add(new ShowSlide{eyebrow="SAISON "+season,title="La cérémonie du Ballon d’Or.",
                text="Les "+(cer.ballonTop.Count>1?cer.ballonTop.Count+" meilleurs joueurs":"lauréat")+" de la saison, d’après les statistiques des matchs joués, les titres et le niveau."});
            for(int i=cer.ballonTop.Count-1;i>=1;i--){
                var p=cer.ballonTop[i];
                show.slides.Add(PickFigures(new ShowSlide{eyebrow=Ordinal(i+1).ToUpperInvariant()+" PLACE",title=Name(db,p.player),player=p.player,club=p.club,
                    text=Club(db,p.club)+(p.club==c.club?" · joueur de votre club.":"")},p));
            }
            var w=cer.ballon;int wins=c.Story.ceremonies.Count(x=>x.year<=cer.year&&x.ballon?.player==w.player);
            bool again=c.CeremonyOf(cer.year-1)?.ballon?.player==w.player;
            string tail=cer.ballonTop.Count>2?"Devant "+Name(db,cer.ballonTop[1].player)+" et "+Name(db,cer.ballonTop[2].player)+".":cer.ballonTop.Count>1?"Devant "+Name(db,cer.ballonTop[1].player)+".":"";
            string memory=wins>1?" "+(again?"Il conserve son trophée : ":"")+Ordinal(wins)+" Ballon d’Or depuis le début de votre carrière.":"";
            show.slides.Add(PickFigures(new ShowSlide{eyebrow="BALLON D’OR "+season,title=Name(db,w.player),player=w.player,club=w.club,highlight=true,
                text=(Club(db,w.club)+". "+tail+memory).Trim()},w));
            var league=new ShowSlide{eyebrow="TROPHÉES DU CHAMPIONNAT",title=cer.league==null?"Les trophées de la saison.":c.CompetitionName(db,cer.league)+"."};
            if(cer.best!=null)league.lines.Add("Meilleur joueur : "+Name(db,cer.best.player)+" ("+Club(db,cer.best.club)+")");
            if(cer.scorer!=null)league.lines.Add("Meilleur buteur : "+Name(db,cer.scorer.player)+" ("+Club(db,cer.scorer.club)+"), "+cer.scorer.value.ToString("0")+" buts");
            if(cer.young!=null)league.lines.Add("Meilleur jeune : "+Name(db,cer.young.player)+" ("+Club(db,cer.young.club)+")");
            if(league.lines.Count>0)show.slides.Add(league);
            if(cer.xi.Count>0){
                int mine=cer.xi.Count(id=>db.Find(id)?.team==c.club);
                var xi=new ShowSlide{eyebrow="ÉQUIPE TYPE "+season,title="Le onze de la saison.",text=mine==0?"Aucun joueur de votre club cette année.":mine==1?"Un joueur de votre club y figure.":mine+" joueurs de votre club y figurent."};
                xi.lines.AddRange(cer.xi.Select(id=>Name(db,id)+" · "+Club(db,db.Find(id)?.team??"")));show.slides.Add(xi);
            }
            return show;
        }
    }

    public partial class Career
    {
        public const int PendingShowsKept=6;   // mises en scène en attente conservées (les plus récentes)
        public void QueueShow(string key)
        {
            if(world==null||string.IsNullOrEmpty(key))return;var q=Story.pendingShows;q.Remove(key);q.Add(key);
            if(q.Count>PendingShowsKept)q.RemoveRange(0,q.Count-PendingShowsKept);
        }
        // Retire et renvoie la plus ancienne mise en scène en attente ; null s'il n'y en a pas.
        public string TakeShow()
        {
            var q=world?.story?.pendingShows;if(q==null||q.Count==0)return null;string key=q[0];q.RemoveAt(0);return key;
        }
    }
}
