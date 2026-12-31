using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Vitrine des trophées : lecture du palmarès réel et réunion avec les titres gagnés en carrière.
    public class ClubHonoursTests
    {
        const string File="176\tQ132885\tQ13394\tLigue 1\tLigue 1\t2009-10,1970-71,1971-72\n176\tQ132885\tQ18756\tLigue des champions de l'UEFA\tUEFA Champions League\t1992-93\n176\tQ132885\tQ223366\tCoupe de France de football\tCoupe de France\t1989,1976\n"
            +"ligne incomplète\n160\tQ483020\tQ13394\tLigue 1\tLigue 1\t2021-22,xx\n";
        static string Name(string id)=>id=="fra.1"?"Ligue 1":id=="ucl"?"Ligue des champions":id=="cup-fra"?"Coupe de France":id;

        [Test] public void FileIsReadByClubAndBrokenLinesAreSkipped()
        {
            var all=ClubHonours.Parse(File);Assert.AreEqual(2,all.Count);Assert.AreEqual(3,all["176"].Count);
            CollectionAssert.AreEqual(new[]{"2009-10","1971-72","1970-71"},all["176"][0].seasons);
            CollectionAssert.AreEqual(new[]{"2021-22"},all["160"][0].seasons);Assert.AreEqual(0,ClubHonours.Parse(null).Count);
        }
        [Test] public void CareerTitlesJoinTheRealLineOfTheSameCompetition()
        {
            var real=ClubHonours.Parse(File)["176"];
            var career=new List<TrophyLine>{new TrophyLine{competition="fra.1",years={2027,2026}},new TrophyLine{competition="ucl",years={2028}},new TrophyLine{competition="cup-fra",years={2026}},new TrophyLine{competition="cup-ligue",years={2029}}};
            var cabinet=ClubHonours.Cabinet(real,career,Name,2026);
            var league=cabinet.Single(t=>t.name=="Ligue 1");Assert.AreEqual(5,league.Count);CollectionAssert.AreEqual(new[]{2027,2026},league.career);Assert.AreEqual(TrophyKind.League,league.kind);
            var europe=cabinet.Single(t=>t.kind==TrophyKind.Continental);Assert.AreEqual(2,europe.Count);Assert.AreEqual("Ligue des champions de l'UEFA",europe.name);
            Assert.AreEqual("Championnat de France de deuxième division",ClubHonours.Display("championnat de France de football de deuxième division"));Assert.AreEqual("Coupe d'Angleterre",ClubHonours.Display("Coupe d'Angleterre de football"));
            var cup=cabinet.Single(t=>t.name=="Coupe de France");Assert.AreEqual(3,cup.Count);
            Assert.AreEqual(1,cabinet.Count(t=>t.name=="cup-ligue"),"un titre sans ligne réelle ouvre la sienne");
            Assert.AreEqual(4,cabinet.Count);Assert.AreEqual("2027-28 · 2026-27 · 2009-10 · +2",ClubHonours.SeasonsText(league,3));
        }
        [Test] public void ALowerDivisionTitleJoinsItsRealLineOnTheLastShelf()
        {
            var real=new[]{new RealHonour{club="1",competition="Q2",name="championnat de France de football de deuxième division",english="Ligue 2",seasons=new[]{"1994-95"}},
                new RealHonour{club="1",competition="Q1",name="championnat de France de football",english="Ligue 1",seasons=new[]{"2009-10"}}};
            var cabinet=ClubHonours.Cabinet(real,new List<TrophyLine>{new TrophyLine{competition="fra.2",years={2027}}},id=>id=="fra.2"?"Ligue 2":id,2026,id=>TrophyKind.LowerLeague);
            Assert.AreEqual(2,cabinet.Count);Assert.AreEqual(TrophyKind.League,cabinet[0].kind);Assert.AreEqual(TrophyKind.LowerLeague,cabinet[1].kind);Assert.AreEqual(2,cabinet[1].Count);
        }
        [Test] public void WithoutRealDataTheCabinetStillShowsCareerTitles()
        {
            var cabinet=ClubHonours.Cabinet(null,new List<TrophyLine>{new TrophyLine{competition="cup-fra",years={2030}}},Name,2026);
            Assert.AreEqual(1,cabinet.Count);Assert.AreEqual(TrophyKind.Cup,cabinet[0].kind);Assert.AreEqual(0,cabinet[0].real.Count);
            Assert.AreEqual(0,ClubHonours.Cabinet(null,null,Name,2026).Count);
        }
        [Test] public void RealSeasonsPlayedDuringTheCareerAreNotCountedTwice()
        {
            var real=new[]{new RealHonour{club="1",competition="Q1",name="Ligue 1",english="Ligue 1",seasons=new[]{"2026-27","2025-26"}}};
            var cabinet=ClubHonours.Cabinet(real,new List<TrophyLine>{new TrophyLine{competition="fra.1",years={2026}}},Name,2026);
            Assert.AreEqual(2,cabinet.Single().Count);CollectionAssert.AreEqual(new[]{"2025-26"},cabinet.Single().real);
        }
        [Test] public void TrophyFamilyComesFromTheName()
        {
            Assert.AreEqual(TrophyKind.League,ClubHonours.KindOf("Championnat d'Espagne de football","La Liga"));
            Assert.AreEqual(TrophyKind.League,ClubHonours.KindOf("Super League","Swiss Super League"));
            Assert.AreEqual(TrophyKind.Cup,ClubHonours.KindOf("Coupe d'Angleterre de football","FA Cup"));
            Assert.AreEqual(TrophyKind.SuperCup,ClubHonours.KindOf("Trophée des champions","Trophée des Champions"));
            Assert.AreEqual(TrophyKind.SuperCup,ClubHonours.KindOf("Supercoupe d'Espagne de football","Supercopa de España"));
            Assert.AreEqual(TrophyKind.Continental,ClubHonours.KindOf("Ligue Europa","UEFA Europa League"));
            Assert.AreEqual(TrophyKind.Continental,ClubHonours.KindOf("Coupe des clubs champions européens","European Cup"));
            Assert.AreEqual(TrophyKind.World,ClubHonours.KindOf("Coupe intercontinentale","Intercontinental Cup"));
            Assert.AreEqual(TrophyKind.LowerLeague,ClubHonours.KindOf("championnat de France de football de deuxième division","Ligue 2"));Assert.AreEqual(TrophyKind.LowerLeague,ClubHonours.KindOf("Football League Second Division","Football League Second Division"));
            Assert.AreEqual(TrophyKind.League,ClubHonours.KindOf("Football League First Division","Football League First Division"));Assert.AreEqual(TrophyKind.Cup,ClubHonours.KindOf("Coupe de la Major League Soccer","MLS Cup"));
            Assert.AreEqual(TrophyKind.Continental,ClubHonours.KindOfCompetitionId("uel"));Assert.AreEqual(TrophyKind.Cup,ClubHonours.KindOfCompetitionId("cup-eng"));Assert.AreEqual(TrophyKind.League,ClubHonours.KindOfCompetitionId("eng.1"));
            Assert.AreEqual(ClubHonours.Key("Ligue des champions"),ClubHonours.Key("UEFA Champions League"));Assert.AreEqual(ClubHonours.Key("LaLiga"),ClubHonours.Key("La Liga"));
        }
    }
}
