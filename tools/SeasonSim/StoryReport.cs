using System;
using System.Linq;
using Touchline.Core;

// --story : l'historique du club (cérémonies, Ballon d'Or, archive, salle des trophées, légendes, promotions) se remplit-il sur plusieurs saisons ?
static class StoryReport
{
    public static void Print(Database db,Career c)
    {
        var s=c.Story;string N(string id)=>db.Find(id)?.name??id;Console.WriteLine("\n## Histoire du club\n");
        Console.WriteLine($"Cérémonies : {s.ceremonies.Count}, archives : {s.archive.Count}, titres de l'entraîneur : {s.managerHonours.Count}, promotions : {s.intakes.Count}, bilan de mi-saison : saison {s.midSeasonYear}.");
        foreach(var x in s.ceremonies.OrderBy(x=>x.year))Console.WriteLine($"- {x.year} : Ballon d'Or {(x.ballon==null?"-":N(x.ballon.player)+" ("+x.ballon.value.ToString("0.00")+")")}, équipe type {x.xi.Count} joueurs, meilleur buteur {(x.scorer==null?"-":N(x.scorer.player)+" "+x.scorer.value.ToString("0"))}.");
        var book=c.RecordBook(c.club);Console.WriteLine($"Saisons du club : {book.seasons.Count}. Trophées : {c.TrophyRoom(c.club).Sum(t=>t.years.Count)}. Légendes : {c.ClubLegends(c.club,99).Count}. Plus d'apparitions : {c.MostAppearances(c.club)?.name} ({c.MostAppearances(c.club)?.apps}).");
        var winners=s.ceremonies.Where(x=>x.ballon!=null).Select(x=>x.ballon.player).Distinct().Count();Console.WriteLine($"Ballons d'Or distincts : {winners} / {s.ceremonies.Count(x=>x.ballon!=null)}.");
    }
}
