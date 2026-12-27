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
        public const string TitlePrefix="sacre/";
        public const int TitleBigWins=3;                      // plus larges victoires rappelées dans un sacre
        public const string SigningPrefix="recrue/";
        public const int MarqueeSquadRank=5;                  // une recrue au niveau des cinq meilleurs du groupe est présentée
        public const int SigningSeasonsShown=3;               // dernières saisons rappelées
        public static string SigningKey(string player)=>SigningPrefix+player;
        public static string GalaKey(int year)=>GalaPrefix+year;
        public static string TitleKey(string competition,int year)=>TitlePrefix+competition+"/"+year;
        public static string Season(int year)=>year+"/"+(year+1)%100;
        public static string Ordinal(int rank)=>rank==1?"1er":rank+"e";

        // Reconstruit la mise en scène désignée par une clé (file d'attente ou message) ; null si elle n'existe plus.
        public static Showcase Build(Career c,Database db,string key)
        {
            if(c?.world==null||db==null||string.IsNullOrEmpty(key))return null;
            if(key.StartsWith(GalaPrefix,StringComparison.Ordinal)&&int.TryParse(key.Substring(GalaPrefix.Length),out int year))return Gala(c,db,c.CeremonyOf(year));
            if(key.StartsWith(TitlePrefix,StringComparison.Ordinal)){
                int cut=key.LastIndexOf('/');
                if(cut>TitlePrefix.Length&&int.TryParse(key.Substring(cut+1),out int season))return Title(c,db,key.Substring(TitlePrefix.Length,cut-TitlePrefix.Length),season);
            }
            if(key.StartsWith(SigningPrefix,StringComparison.Ordinal))return Signing(c,db,key.Substring(SigningPrefix.Length));
            return null;
        }

        static string Name(Database db,string id)=>db.Find(id)?.name??id;
        static string Club(Database db,string id)=>db.clubs.FirstOrDefault(x=>x.id==id)?.name??id;
        // Club du joueur de l'équipe type au moment du vote ; ancienne sauvegarde : son club actuel.
        static string XiClub(Database db,SeasonCeremony cer,int i)=>cer.xiClubs!=null&&cer.xiClubs.Count==cer.xi.Count?cer.xiClubs[i]:db.Find(cer.xi[i])?.team??"";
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
                int mine=cer.xi.Where((id,i)=>XiClub(db,cer,i)==c.club).Count();
                var xi=new ShowSlide{eyebrow="ÉQUIPE TYPE "+season,title="Le onze de la saison.",text=mine==0?"Aucun joueur de votre club cette année.":mine==1?"Un joueur de votre club y figure.":mine+" joueurs de votre club y figurent."};
                xi.lines.AddRange(cer.xi.Select((id,i)=>Name(db,id)+" · "+Club(db,XiClub(db,cer,i))));show.slides.Add(xi);
            }
            return show;
        }

        static IEnumerable<Fixture> SeasonMatches(Career c,string competition,int year)=>(c.world.history??new List<Fixture>()).Concat(c.world.fixtures??new List<Fixture>())
            .Where(f=>f!=null&&f.played&&f.league==competition&&(f.home==c.club||f.away==c.club)&&BigMatch.SeasonOf(f.day)==year)
            .GroupBy(f=>f.id+"/"+f.day).Select(g=>g.Last()).OrderBy(f=>f.day).ThenBy(f=>f.id,StringComparer.Ordinal);
        static string Result(Career c,Database db,Fixture f)
        {
            bool home=f.home==c.club;int gf=home?f.hg:f.ag,ga=home?f.ag:f.hg;
            return gf+"-"+ga+(home?" contre ":" chez ")+Club(db,home?f.away:f.home)+(f.penHome+f.penAway>0?" (tab "+(home?f.penHome:f.penAway)+"-"+(home?f.penAway:f.penHome)+")":"");
        }

        // Sacre du club dirigé (championnat ou coupe) : le titre, la saison en chiffres ou le parcours, le palmarès.
        // Tout vient de ce que la carrière a enregistré (palmarès, archive de la saison, matchs joués) ; null si le titre n'y est pas.
        public static Showcase Title(Career c,Database db,string competition,int year)
        {
            if(string.IsNullOrEmpty(c.club)||!(c.world.honours??new List<Honour>()).Any(h=>h.year==year&&h.club==c.club&&h.competition==competition))return null;
            string season=Season(year),name=c.CompetitionName(db,competition),club=Club(db,c.club);bool cup=c.world.cups.Any(t=>t.id==competition)||competition.StartsWith("cup-",StringComparison.Ordinal);
            var show=new Showcase{key=TitleKey(competition,year),title=name+" "+season};
            int count=c.world.honours.Count(h=>h.club==c.club&&h.competition==competition&&h.year<=year);
            show.slides.Add(new ShowSlide{eyebrow=(cup?"VAINQUEUR ":"CHAMPION ")+season,title=club+(cup?" soulève le trophée.":" est champion."),club=c.club,highlight=true,
                text=name+"."+(count>1?" "+Ordinal(count)+" sacre dans cette compétition depuis le début de votre carrière.":" Premier sacre dans cette compétition depuis le début de votre carrière.")});
            var matches=SeasonMatches(c,competition,year).ToList();
            if(cup){
                var route=new ShowSlide{eyebrow="LE PARCOURS",title=matches.Count+(matches.Count>1?" matchs jusqu’au trophée.":" match jusqu’au trophée."),club=c.club};
                route.lines.AddRange(matches.Select(f=>(f.neutral?"Finale":"Tour "+(f.round+1)+(f.leg==1?", aller":f.leg==2?", retour":""))+" · "+Result(c,db,f)));
                if(matches.Count>0){route.Figure("Buts marqués",matches.Sum(f=>f.home==c.club?f.hg:f.ag).ToString()).Figure("Buts encaissés",matches.Sum(f=>f.home==c.club?f.ag:f.hg).ToString());show.slides.Add(route);}
            }else{
                var rec=c.RecordBook(c.club).seasons.FirstOrDefault(r=>r.year==year&&r.league==competition);var arc=c.Story.archive.FirstOrDefault(a=>a.year==year&&a.league==competition);
                if(rec!=null){
                    var figures=new ShowSlide{eyebrow="LA SAISON EN CHIFFRES",title=rec.points+" points.",club=c.club,
                        text=arc?.second==null?null:"Devant "+Club(db,arc.second)+(arc.third!=null?" et "+Club(db,arc.third):"")+"."};
                    figures.Figure("Victoires",rec.won.ToString()).Figure("Nuls",rec.draw.ToString()).Figure("Défaites",rec.lost.ToString()).Figure("Buts",rec.gf+" - "+rec.ga);show.slides.Add(figures);
                }
                if(matches.Count>0){
                    var key=new ShowSlide{eyebrow="LES MATCHS QUI ONT COMPTÉ",title="La route du titre.",club=c.club};
                    int run=0,best=0;foreach(var f in matches){bool home=f.home==c.club;if((home?f.hg:f.ag)>=(home?f.ag:f.hg)){run++;best=Math.Max(best,run);}else run=0;}
                    if(best>=5)key.text="Plus longue série sans défaite : "+best+" matchs.";
                    foreach(var f in matches.Where(f=>(f.home==c.club?f.hg-f.ag:f.ag-f.hg)>=2).OrderByDescending(f=>Math.Abs(f.hg-f.ag)).ThenBy(f=>f.day).Take(TitleBigWins))key.lines.Add("Large victoire : "+Result(c,db,f));
                    if(arc?.second!=null&&arc.second!=c.club)foreach(var f in matches.Where(f=>f.home==arc.second||f.away==arc.second))key.lines.Add("Face au dauphin : "+Result(c,db,f));
                    if(key.lines.Count>0||key.text!=null)show.slides.Add(key);
                }
                var cer=c.CeremonyOf(year);var men=new ShowSlide{eyebrow="LES HOMMES DU TITRE",title="Ils ont porté le club.",club=c.club};
                if(arc?.scorer!=null&&arc.scorerClub==c.club)men.lines.Add("Meilleur buteur du championnat : "+Name(db,arc.scorer)+", "+arc.scorerGoals+" buts");
                if(cer?.league==competition){
                    if(cer.best?.club==c.club)men.lines.Add("Meilleur joueur du championnat : "+Name(db,cer.best.player));
                    if(cer.young?.club==c.club)men.lines.Add("Meilleur jeune : "+Name(db,cer.young.player));
                    var xi=cer.xi.Where((id,i)=>XiClub(db,cer,i)==c.club).Select(id=>Name(db,id)).ToList();
                    if(xi.Count>0)men.lines.Add("Dans l’équipe type : "+string.Join(", ",xi));
                }
                if(men.lines.Count>0)show.slides.Add(men);
            }
            var room=c.TrophyRoom(c.club);
            if(room.Count>0){
                var palmares=new ShowSlide{eyebrow="LE PALMARÈS",title=room.Sum(t=>t.years.Count)+(room.Sum(t=>t.years.Count)>1?" trophées depuis votre arrivée.":" trophée depuis votre arrivée."),club=c.club};
                palmares.lines.AddRange(room.Select(t=>c.CompetitionName(db,t.competition)+" · "+string.Join(", ",t.years.OrderBy(y=>y).Select(Season))));show.slides.Add(palmares);
            }
            return show;
        }

        static TransferOffer SignedOffer(Career c,string id)=>c.world.offers?.LastOrDefault(o=>o.player==id&&o.status=="signed"&&!o.renewal&&(o.destination==null||o.destination==c.club));
        static bool RecordFee(Career c,TransferOffer o)=>o.fee>0&&!c.world.offers.Any(x=>x!=o&&x.status=="signed"&&!x.renewal&&(x.destination==null||x.destination==c.club)&&x.fee>=o.fee);
        // Recrue marquante : indemnité record de la carrière, ou joueur au niveau des meilleurs du groupe. Une prolongation n'en est pas une.
        public static bool IsMarqueeSigning(Career c,Database db,string id)
        {
            var p=db?.Find(id);var o=c?.world==null?null:SignedOffer(c,id);if(p==null||o==null)return false;
            if(RecordFee(c,o))return true;
            var others=db.Squad(c.club).Where(x=>x.id!=id).OrderByDescending(x=>x.rating).ToList();
            return others.Count<MarqueeSquadRank||p.rating>=others[MarqueeSquadRank-1].rating;
        }

        // Présentation d'une recrue : l'accord signé (indemnité, durée, statut promis), ses saisons enregistrées, la concurrence à son poste.
        public static Showcase Signing(Career c,Database db,string id)
        {
            var p=db.Find(id);var o=SignedOffer(c,id);if(p==null||o==null||p.team!=c.club)return null;
            var contract=c.Contract(db,id);string club=Club(db,c.club);string position=FootballPositions.Label(p.positions?.FirstOrDefault()??p.position);
            var show=new Showcase{key=SigningKey(id),title="Présentation · "+club};
            string from=string.IsNullOrEmpty(o.seller)||o.seller=="free"?"Libre de tout contrat.":"En provenance de "+Club(db,o.seller)+".";
            var hello=new ShowSlide{eyebrow=o.loan?"PRÊT OFFICIEL":"RECRUE OFFICIELLE",title=p.name,player=id,club=c.club,highlight=true,text=from+(RecordFee(c,o)?" Recrue la plus chère de votre carrière.":"")};
            if(p.age>0)hello.Figure("Âge",p.age+" ans");
            if(!string.IsNullOrEmpty(position))hello.Figure("Poste",position);
            if(!string.IsNullOrEmpty(p.nationality))hello.Figure("Nationalité",Career.NationLabel(p.nationality));
            hello.Figure("Indemnité",o.loan?"Prêt":o.fee>0?NumberFormatFr.Format(o.fee,NumberUnit.Euro):"Aucune");
            if(o.loan&&contract.loanUntil>0)hello.Figure("Fin du prêt",Career.Epoch.AddDays(contract.loanUntil).ToString("dd/MM/yyyy"));
            else if(contract.until>0)hello.Figure("Contrat",Career.Epoch.AddDays(contract.until).Year.ToString());
            show.slides.Add(hello);
            var seasons=c.AnyPlayerStatHistory(id).Where(l=>l.apps>0).GroupBy(l=>l.season).OrderByDescending(g=>g.Key).Take(SigningSeasonsShown).ToList();
            if(seasons.Count>0){
                var path=new ShowSlide{eyebrow="SON PARCOURS",title="Ses dernières saisons.",player=id,text="Statistiques enregistrées depuis le début de votre carrière."};
                foreach(var g in seasons){
                    int apps=g.Sum(l=>l.apps),goals=g.Sum(l=>l.goals),assists=g.Sum(l=>l.assists);float rating=g.Sum(l=>l.ratingSum)/apps;
                    path.lines.Add(Season(g.Key)+" · "+string.Join(", ",g.Select(l=>l.club).Distinct().Select(x=>Club(db,x)))+" · "+apps+" match"+(apps>1?"s":"")+", "+goals+" but"+(goals>1?"s":"")+", "+assists+" passe"+(assists>1?"s":"")+" déc."+(rating>0?", note "+rating.ToString("0.00").Replace('.',','):""));
                }
                show.slides.Add(path);
            }
            string group=PlayerStats.Group(p.position);var rivals=db.Squad(c.club).Where(x=>x.id!=id&&PlayerStats.Group(x.position)==group).OrderByDescending(x=>x.rating).ToList();
            var place=new ShowSlide{eyebrow="SA PLACE DANS LE GROUPE",title=string.IsNullOrEmpty(o.role)?"Un nouveau visage.":"Statut promis : "+PlayingTimeRoles.Label(o.role)+".",club=c.club,
                text=rivals.Count==0?"Aucun autre joueur de sa ligne dans l’effectif.":rivals.Count+(rivals.Count>1?" autres joueurs":" autre joueur")+" de sa ligne dans l’effectif."};
            place.lines.AddRange(rivals.Take(4).Select(x=>x.name+" · "+FootballPositions.Label(x.positions?.FirstOrDefault()??x.position)+(x.age>0?" · "+x.age+" ans":"")));
            show.slides.Add(place);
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
        // Titre de champion : le palmarès n'est écrit qu'après la cérémonie (NewSeason), la mise en scène est donc reconstruite à l'affichage.
        void QueueTitle(string competition,int year)
        {
            string key=Showcases.TitleKey(competition,year);QueueShow(key);
            Mail("Présidence","Le club est champion","Félicitations pour ce titre de champion. Il rejoint le palmarès de votre carrière.",null,"show",key);
        }
        // Retire et renvoie la plus ancienne mise en scène en attente ; null s'il n'y en a pas.
        public string TakeShow()
        {
            var q=world?.story?.pendingShows;if(q==null||q.Count==0)return null;string key=q[0];q.RemoveAt(0);return key;
        }
    }
}
