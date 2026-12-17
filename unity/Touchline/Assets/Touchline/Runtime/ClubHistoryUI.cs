using System.Linq;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Histoire du club (page Carriere) : records, buteurs de tous les temps, classements saison par saison. Texte seul, une colonne (telephone plie ou deplie).
    public sealed partial class TouchlineApp
    {
        void ShowClubHistory(VisualElement s)
        {
            var book=Career.RecordBook(Career.club);Heading(s,"Histoire du club");Button(s,"Partager le bilan de saison (image)",ShareSeasonSummary).name="share-season";
            string Match(ClubMatchRecord r)=>r==null?"Aucun":r.gf+"-"+r.ga+(r.home?" contre ":" chez ")+ClubName(r.opponent)+" · "+Career.CompetitionName(Database,r.competition)+" "+r.year;
            Text(s,"Plus large victoire : "+Match(book.biggestWin));Text(s,"Pire défaite : "+Match(book.biggestDefeat));
            Text(s,"Affluence record : "+(book.attendance>0?book.attendance.ToString("N0",French)+" contre "+ClubName(book.attendanceOpponent)+" ("+book.attendanceYear+")":"Aucune"));
            var scorers=Career.AllTimeScorers(Career.club,5);Text(s,"Meilleurs buteurs depuis votre arrivée","section-title");
            foreach(var x in scorers)Text(s,x.name+" · "+x.goals+" buts en "+x.apps+" matchs");if(scorers.Count==0)Text(s,"Aucun but enregistré.","muted");
            Text(s,"Classements","section-title");
            foreach(var r in book.seasons.OrderByDescending(r=>r.year))Text(s,r.year+" / "+(r.year+1)+" · "+r.rank+"e sur "+r.teams+" · "+r.points+" pts ("+r.won+"V "+r.draw+"N "+r.lost+"D, "+r.gf+"-"+r.ga+")"+(r.cup!=null?" · "+r.cup:""));
            if(book.seasons.Count==0)Text(s,"Premier classement à la fin de la saison.","muted");
        }
    }
}
