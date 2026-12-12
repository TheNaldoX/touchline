using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Finitions de la base (feat/db-polish) : stades Wikidata, notes tirees de la valeur, potentiel selon la trajectoire de valeur,
    // saisons reelles du profil, ajout des nouveaux championnats aux anciennes sauvegardes (docs/open-data.md).
    public class DbPolishTests
    {
        static IEnumerable<(long value,int age,int group,float rating)> Synthetic(double[] c,int n)
        {
            var rng=new Random(7);
            for(int i=0;i<n;i++)
            {
                long v=(long)Math.Exp(10+rng.NextDouble()*8);int age=17+rng.Next(20);int g=rng.Next(3);
                var x=ValueRatingModel.Features(v,age,g);double r=0;for(int k=0;k<6;k++)r+=c[k]*x[k];
                yield return (v,age,g,(float)r);
            }
        }
        [Test] public void ValueRatingFitRecoversItsCoefficients()
        {
            var truth=new[]{29.0,3.1,.7,-.5,-2.0,-1.5};var m=ValueRatingModel.Fit(Synthetic(truth,500));
            for(int i=0;i<6;i++)Assert.AreEqual(truth[i],m.coef[i],1e-3,"coefficient "+i);
            Assert.Less(m.ResidualSd(Synthetic(truth,200)),1e-3);
        }
        [Test] public void ValueRatingFitFallsBackOnTooFewRows()=>Assert.AreSame(ValueRatingModel.Default,ValueRatingModel.Fit(Synthetic(new[]{29.0,3,0,0,0,0},10)));
        [Test] public void ValueRatingRisesWithValueAndFallsWithLeagueLevel()
        {
            var m=ValueRatingModel.Default;
            Assert.Less(m.Rate(200_000,25,"bra.1",1),m.Rate(2_000_000,25,"bra.1",1));
            Assert.Less(m.Rate(2_000_000,25,"bra.1",1),m.Rate(20_000_000,25,"bra.1",1));
            Assert.Greater(m.Rate(5_000_000,25,"eng.1",1),m.Rate(5_000_000,25,"jpn.1",1),"Meme valeur : un joueur des cinq grands championnats est mieux note");
            Assert.AreEqual(0,ValueRatingModel.LeagueGroup("fra.1",1));Assert.AreEqual(1,ValueRatingModel.LeagueGroup("bra.1",1));Assert.AreEqual(2,ValueRatingModel.LeagueGroup("bra.2",2));
        }
        [Test] public void ValueRatingStaysWithinBounds()
        {
            var m=ValueRatingModel.Default;
            Assert.AreEqual(ValueRatingModel.MinRating,new ValueRatingModel(new double[6]).Rate(1000,25,"bra.2",2));Assert.AreEqual(ValueRatingModel.MaxRating,m.Rate(900_000_000,25,"eng.1",1));
        }
        // Calibrage par defaut : une cotation de 1 M, 27 ans, premiere division sud-americaine donne une note de milieu de tableau (65 a 72).
        [Test] public void ValueRatingDefaultIsPlausible(){var r=ValueRatingModel.Default.Rate(1_000_000,27,"bra.1",1);Assert.That(r,Is.InRange(65f,72f));}

        static List<(string,long)> Traj(params (string,long)[] p)=>p.ToList();
        [Test] public void GrowthNeedsAnUsableReference()
        {
            Assert.IsNaN(PotentialTrend.Growth(Traj(("2025-06-01",1_000_000))),"Un seul point");
            Assert.IsNaN(PotentialTrend.Growth(Traj(("2025-01-01",1_000_000),("2025-03-01",2_000_000))),"Moins de 6 mois");
            Assert.IsNaN(PotentialTrend.Growth(Traj(("2020-01-01",1_000_000),("2025-03-01",2_000_000))),"Reference trop ancienne");
        }
        [Test] public void GrowthIsAnnualisedAndOrderIndependent()
        {
            var a=PotentialTrend.Growth(Traj(("2025-06-01",8_000_000),("2023-12-01",1_000_000),("2024-06-01",2_000_000)));
            var b=PotentialTrend.Growth(Traj(("2023-12-01",1_000_000),("2024-06-01",2_000_000),("2025-06-01",8_000_000)));
            Assert.AreEqual(a,b,1e-12);Assert.AreEqual(Math.Log(8.0)/1.5,a,.02);
        }
        [Test] public void RisingYoungPlayerGainsPotentialAndFallingOneLosesIt()
        {
            double rising=Math.Log(8.0)/1.5,falling=Math.Log(.6)/1.5;
            Assert.Greater(PotentialTrend.Delta(19,rising),1f);Assert.Less(PotentialTrend.Delta(19,falling),-1f);
            Assert.AreEqual(0f,PotentialTrend.Delta(19,PotentialTrend.ExpectedGrowth(19)),1e-6,"Croissance typique : aucun effet");
        }
        [Test] public void StrongRiserIsNeverPenalisedForBeingBelowItsPeers()
        {
            Assert.AreEqual(0f,PotentialTrend.Delta(19,.8,a=>1.3),"Valeur x2,2 par an : pas de malus meme sous les pairs");
            Assert.Less(PotentialTrend.Delta(19,.2,a=>1.3),0f,"Valeur quasi stable : malus");
        }
        [Test] public void TrendIsBoundedAndFadesWithAge()
        {
            Assert.LessOrEqual(PotentialTrend.Delta(18,5.0),PotentialTrend.MaxRise);Assert.GreaterOrEqual(PotentialTrend.Delta(18,-5.0),-PotentialTrend.MaxDrop);
            Assert.Greater(PotentialTrend.Delta(20,1.5),PotentialTrend.Delta(24,1.5));Assert.AreEqual(0f,PotentialTrend.Delta(26,1.5));Assert.AreEqual(0f,PotentialTrend.Delta(19,double.NaN));
        }
        [Test] public void AppliedPotentialNeverFallsBelowRatingNorAboveCaps()
        {
            Assert.AreEqual(80f,PotentialTrend.Apply(80,81,19,-4f),"Plancher : la note");
            Assert.AreEqual(94f,PotentialTrend.Apply(90,93,19,5f),"Plafond 94");
            Assert.AreEqual(85f,PotentialTrend.Apply(85,85,31,5f),"30 ans et plus : inchange");
            Assert.AreEqual(87f,PotentialTrend.Apply(80,85,19,2f));
        }
        [Test] public void AgeAtObservationUsesTheLastQuotationDate()=>Assert.AreEqual(19,PotentialTrend.AgeAt("2006-03-01","2025-06-01"));

        static VenueCandidate V(string label,string venue,int cap,string aliases="")=>new VenueCandidate{club="Q"+label,label=label,venue="Q"+venue,venueLabel=venue,cap=cap,aliases=aliases};
        [Test] public void StadiumMatchPicksTheBestNameAndRespectsReserves()
        {
            var c=new[]{V("Brøndby IF","Brøndby Stadion",28000),V("Brøndby Boys","Petit stade",900),V("FC Bayern München II","Grünwalder",15000),V("FC Bayern München","Allianz Arena",75000,"Bayern Munich|FCB")};
            Assert.AreEqual("Brøndby Stadion",StadiumMatch.Pick("Brøndby IF",false,c).venueLabel);
            Assert.AreEqual("Allianz Arena",StadiumMatch.Pick("Bayern Munich",false,c).venueLabel,"Alias");
            Assert.IsNull(StadiumMatch.Pick("Real Madrid",false,c),"Aucun club proche");
            Assert.AreEqual("Grünwalder",StadiumMatch.Pick("FC Bayern München II",true,c).venueLabel);
            Assert.IsNull(StadiumMatch.Pick("Bayern Reserves X",true,c),"Une reserve n'herite pas du stade d'un autre club");
        }
        [Test] public void StadiumMatchPrefersARealStadiumToATrainingGround()
        {
            var c=new[]{V("Legia Warszawa","Legia Training Center",850),V("Legia Warszawa","Stadion Wojska Polskiego",0)};
            Assert.AreEqual("Stadion Wojska Polskiego",StadiumMatch.Pick("Legia Warszawa",false,c).venueLabel,"Meme sans capacite renseignee");
            Assert.IsNull(StadiumMatch.Pick("Legia Warszawa",false,new[]{c[0]}),"Un terrain d'entrainement seul n'est pas un stade");
        }
        [Test] public void StadiumMatchKeepsTheLargestCurrentVenueAndFiltersCapacity()
        {
            var c=new[]{V("Odds BK","Stade A",5000),V("Odds BK","Stade B",12000)};
            Assert.AreEqual("Stade B",StadiumMatch.Pick("Odds BK",false,c).venueLabel);
            Assert.AreEqual(0,StadiumMatch.ReliableCapacity(12));Assert.AreEqual(0,StadiumMatch.ReliableCapacity(900000));Assert.AreEqual(12000,StadiumMatch.ReliableCapacity(12000));
        }

        [Test] public void RealSeasonRowsAreChronologicalBeforeTheGameAndMergedPerClub()
        {
            var c=new RealCareer();
            c.seasons.Add(new RealSeason{season="24/25",club="FC Barcelona",apps=55,goals=18,assists=25,minutes=3000});
            c.seasons.Add(new RealSeason{season="22/23",club="FC Barcelona B",apps=10,goals=1,assists=0,minutes=700});
            c.seasons.Add(new RealSeason{season="22/23",club="FC Barcelona B",apps=5,goals=1,assists=1,minutes=300});
            c.seasons.Add(new RealSeason{season="26/27",club="Futur",apps=3});
            c.seasons.Add(new RealSeason{season="23/24",club="Vide"});
            var rows=RealCareerHistory.SeasonRows(c,2026);
            Assert.AreEqual(new[]{"22/23","24/25"},rows.Select(r=>r.season).ToArray());
            Assert.AreEqual(15,rows[0].apps);Assert.AreEqual(1000,rows[0].minutes);Assert.AreEqual(2,rows[0].goals);
            Assert.AreEqual(0,RealCareerHistory.SeasonRows(null,2026).Count);Assert.AreEqual(2022,RealCareerHistory.StartYear("22/23"));Assert.AreEqual(1999,RealCareerHistory.StartYear("99/00"));
        }

        // Ancienne sauvegarde : le catalogue gagne un championnat apres la creation de la carriere. Il est ajoute au debut de la saison suivante, jamais en cours de saison.
        static Database Catalogue(bool withNewLeague)
        {
            var leagues=new List<LeagueData>{new LeagueData{id="fra.1",name="L1"},new LeagueData{id="fra.2",name="L2",tier=2}};var clubs=new List<ClubData>();var players=new List<PlayerData>();
            void Club(string id,string lg,bool playable){clubs.Add(new ClubData{id=id,name="Club "+id,league=lg,playable=playable,annualRevenue=20000000});
                for(int i=0;i<22;i++)players.Add(new PlayerData{id=id+"p"+i,name="Alex "+id+i,team=id,age=24,position=i==0||i==12?"GB":i<8?"DEF":i<16?"MIL":"ATT",positions=new[]{i==0||i==12?"GK":i<8?"CB":i<16?"CM":"ST"},rating=65,potential=80,value=100000,wage=500,fitness=100,morale=75,attributes=new[]{new AttributeValue{key="shortPassing",value=65},new AttributeValue{key="sprintSpeed",value=65}}});}
            for(int i=0;i<8;i++)Club("c"+i,i<4?"fra.1":"fra.2",true);
            if(withNewLeague){leagues.Add(new LeagueData{id="swe.1",name="Allsvenskan",format="double"});for(int i=0;i<4;i++)Club("s"+i,"swe.1",true);leagues.Add(new LeagueData{id="bol.1",name="Primera",scoutingOnly=true});Club("b0","bol.1",false);Club("b1","bol.1",false);}
            return new Database{leagues=leagues.ToArray(),clubs=clubs.ToArray(),players=players.ToArray()};
        }
        [Test] public void NewCatalogueLeaguesJoinAnOldSaveOnlyAtTheNextSeason()
        {
            var db=Catalogue(true);var c=new Career{club="c0"};c.lineup=Career.Select(db,c.club,c.tactic);
            // Le monde est cree sans les nouveaux clubs (sauvegarde ancienne) : on le fabrique avec un catalogue reduit puis on remet le catalogue complet.
            var old=Catalogue(false);var oldCareer=new Career{club="c0"};oldCareer.lineup=Career.Select(old,"c0",oldCareer.tactic);oldCareer.EnsureWorld(old);
            Assert.IsFalse(oldCareer.world.divisions.Any(d=>d.id=="swe.1"));int fixtures=oldCareer.world.fixtures.Count;
            oldCareer.EnsureWorld(db);                                   // chargement dans le nouveau catalogue : EnsureWorld ne touche pas la saison en cours
            Assert.IsFalse(oldCareer.world.divisions.Any(d=>d.id=="swe.1"),"Pas d'ajout en cours de saison");Assert.AreEqual(fixtures,oldCareer.world.fixtures.Count);
            int added=oldCareer.AddCatalogueDivisions(db);               // debut de saison suivante (NewSeason)
            Assert.AreEqual(1,added);var sw=oldCareer.world.divisions.Single(d=>d.id=="swe.1");CollectionAssert.AreEquivalent(new[]{"s0","s1","s2","s3"},sw.clubs);
            Assert.IsFalse(oldCareer.world.divisions.Any(d=>d.id=="bol.1"),"Un championnat de recrutement n'est pas joue");
            Assert.IsTrue(oldCareer.world.aiAccounts.Any(a=>a.club=="s0"));Assert.IsTrue(oldCareer.world.contracts.Any(x=>x.club=="s0"));
            Assert.AreEqual(0,oldCareer.AddCatalogueDivisions(db),"Idempotent");
            Assert.AreEqual(fixtures,oldCareer.world.fixtures.Count,"Le calendrier en cours n'est pas modifie");
        }
        [Test] public void NewSeasonSchedulesTheAddedLeagueAndKeepsTheOldOnes()
        {
            var old=Catalogue(false);var c=new Career{club="c0"};c.lineup=Career.Select(old,"c0",c.tactic);c.EnsureWorld(old);var db=Catalogue(true);
            foreach(var f in c.world.fixtures.Where(f=>!f.played).ToList())c.SimulateFixture(db,f);
            foreach(var t in c.world.cups)t.finished=true;
            int year=c.world.year;typeof(Career).GetMethod("NewSeason",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(c,new object[]{db});
            Assert.AreEqual(year+1,c.world.year);Assert.IsTrue(c.world.divisions.Any(d=>d.id=="swe.1"));
            Assert.AreEqual(12,c.world.fixtures.Count(f=>f.league=="swe.1"),"4 clubs : aller-retour, 12 matchs");
            Assert.IsTrue(c.world.cups.Any(t=>t.id=="cup-swe"));Assert.AreEqual(2,c.world.divisions.Count(d=>d.id.StartsWith("fra.")));
        }
    }
}
