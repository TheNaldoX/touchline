using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Coupes avec petits poucets amateurs, tirages europeens a deux chapeaux, surcharge de l'editeur.
    public class CupsEditorTests
    {
        static Database WorldDb(int tiers=2,int perTier=18)
        {
            var clubs=new List<ClubData>();var players=new List<PlayerData>();
            for(int t=1;t<=tiers;t++)for(int i=0;i<perTier;i++){
                string id="f"+t+"-"+i;clubs.Add(new ClubData{id=id,name="Club "+id,league="fra."+t,country="France",playable=true,annualRevenue=50000000,color="#336699"});
                for(int k=0;k<20;k++)players.Add(new PlayerData{id=id+"p"+k,name="J "+k,team=id,age=25,rating=60,potential=62,fitness=100,morale=75,wage=1000,
                    position=k<2?"GB":k<8?"DEF":k<14?"MIL":"ATT",positions=new[]{k<2?"GK":k<8?"CB":k<14?"CM":"ST"}});
            }
            return new Database{leagues=Enumerable.Range(1,tiers).Select(t=>new LeagueData{id="fra."+t,name="Division "+t,country="fra"}).ToArray(),clubs=clubs.ToArray(),players=players.ToArray()};
        }
        static Career Start(Database db){var c=new Career{club="f1-0"};c.lineup=Career.Select(db,c.club,c.tactic);c.EnsureWorld(db);return c;}

        [Test] public void FrenchCupGetsGeneratedAmateursAndProsEnterTheSecondRound()
        {
            var db=WorldDb();var c=Start(db);var cup=c.world.cups.First(x=>x.id=="cup-fra");
            int amateurs=cup.entrants.Count(AmateurClubs.IsAmateurId);Assert.AreEqual(56,amateurs);Assert.AreEqual(92,cup.entrants.Count);
            var first=c.world.fixtures.Where(f=>f.league=="cup-fra"&&f.round==0).ToList();Assert.AreEqual(28,first.Count);
            Assert.IsTrue(first.All(f=>AmateurClubs.IsAmateurId(f.home)&&AmateurClubs.IsAmateurId(f.away)));   // aucun pro avant le tour suivant
            Assert.AreEqual(36,cup.seeds.Count);Assert.IsTrue(cup.seeds.All(id=>!AmateurClubs.IsAmateurId(id)));
            foreach(var id in cup.entrants.Where(AmateurClubs.IsAmateurId)){Assert.GreaterOrEqual(db.Squad(id).Count,11);Assert.IsTrue(db.clubs.Single(x=>x.id==id).reserve);}
            Assert.AreEqual(5,c.ClubTier(cup.entrants.First(AmateurClubs.IsAmateurId)));
        }
        [Test] public void AmateurGenerationIsStableAndRestoredAfterReload()
        {
            var a=AmateurClubs.Squad("am-fra-07");var b=AmateurClubs.Squad("am-fra-07");
            CollectionAssert.AreEqual(a.Select(p=>p.name),b.Select(p=>p.name));Assert.AreEqual(AmateurClubs.SquadSize,a.Count);Assert.AreEqual(2,a.Count(p=>p.position=="GB"));
            Assert.AreEqual(AmateurClubs.Name("fra",7),AmateurClubs.Club("am-fra-07").name);
            var db=WorldDb();Assert.AreEqual(1,AmateurClubs.Materialize(db,new[]{"am-fra-07","am-fra-07","xx-1"}));Assert.AreEqual(0,AmateurClubs.Materialize(db,new[]{"am-fra-07"}));
            CollectionAssert.AreEqual(AmateurClubs.Pick("fra",2026,10),AmateurClubs.Pick("fra",2026,10));
            int pros=36;Assert.AreEqual(56,AmateurClubs.TargetAmateurs(pros,0,out var bracket));Assert.AreEqual(64,bracket);
            Assert.AreEqual(168,AmateurClubs.TargetAmateurs(44,48,out bracket));Assert.AreEqual(128,bracket);
        }
        // Apres une saison, les amateurs sont dans rosterChanges alors que leur club n'est plus forcement cite par une coupe.
        [Test] public void ReloadKeepsTheClubOfAChangedAmateurNoLongerInAnyCup()
        {
            var db=WorldDb();var c=Start(db);var drawn=new HashSet<string>(c.world.cups.SelectMany(x=>x.entrants));
            string id=Enumerable.Range(0,AmateurClubs.PoolPerCountry).Select(k=>AmateurClubs.Id("fra",k)).First(x=>!drawn.Contains(x));
            var changed=AmateurClubs.Squad(id)[0];changed.age++;c.world.rosterChanges.Add(changed);
            Assert.IsTrue(CareerSaveRestore.TryRestore(WorldDb(),c,out var restored));
            Assert.AreEqual(1,restored.clubs.Count(x=>x.id==id));Assert.AreEqual(AmateurClubs.SquadSize,restored.Squad(id).Count);
            Assert.AreEqual(changed.age,restored.Find(changed.id).age);
        }
        [Test] public void EuropeanPotPairingAvoidsSameCountry()
        {
            var db=WorldDb(1,16);var c=Start(db);
            // 8 clubs par pays fictif : pays tire du nom de division ; ici deux divisions pour deux pays
            c.world.divisions.Clear();c.world.divisions.Add(new Division{id="aaa.1",clubs=Enumerable.Range(0,8).Select(i=>"f1-"+i).ToList()});c.world.divisions.Add(new Division{id="bbb.1",clubs=Enumerable.Range(8,8).Select(i=>"f1-"+i).ToList()});
            var ids=Enumerable.Range(0,16).Select(i=>"f1-"+(i<8?i:i)).ToList();   // moitie 1 = pays aaa, moitie 2 = pays bbb : tous les appariements possibles
            var shuffled=ids.Take(4).Concat(ids.Skip(8).Take(4)).Concat(ids.Skip(4).Take(4)).Concat(ids.Skip(12)).ToList(); // premiere moitie mixte, seconde moitie mixte
            var order=c.PotPairingForTests(shuffled,"t");Assert.AreEqual(16,order.Count);CollectionAssert.AreEquivalent(shuffled,order);
            for(int i=0;i<8;i++)Assert.AreNotEqual(c.world.divisions.First(d=>d.clubs.Contains(order[i])).id,c.world.divisions.First(d=>d.clubs.Contains(order[15-i])).id);
            CollectionAssert.AreEqual(order,c.PotPairingForTests(shuffled,"t"));
        }
        [Test] public void DrawShowListsTiesAndExemptClubs()
        {
            var db=WorldDb();var c=Start(db);var show=c.BuildDrawShow(db,"cup-fra",0);
            Assert.AreEqual(28,show.ties.Count);Assert.AreEqual(36,show.exempt.Count);Assert.AreEqual("Tour 1",show.round);Assert.IsFalse(show.pots);
            Assert.IsTrue(show.ties.All(t=>t.homeCountry=="fra"||t.homeCountry=="France"||t.homeCountry!=null));
        }
        [Test] public void OverridesValidateApplyAndStayIdempotent()
        {
            var db=WorldDb(1,4);string player=db.players[0].id,club=db.clubs[0].id;
            var o=new DatabaseOverrides();o.players.Add(new PlayerEdit{id=player,name="Nouveau Nom",position="ST",rating=80,potential=85,team=db.clubs[1].id});
            o.clubs.Add(new ClubEdit{id=club,name="Renommé FC",color="#FF0000",stadiumCapacity=30000,kits=new ClubKits{home=new KitSpec{primary="#FF0000",secondary="#FFFFFF",accent="#FFFFFF",shorts="#FFFFFF",socks="#FF0000",numberColor="#FFFFFF"}}});
            var id=DatabaseOverrides.NewClubId(db,o.created);o.created.Add(new NewClubEdit{club=new ClubData{id=id,name="Olympique Neuf",league="fra.1",color="#00AA55",stadiumCapacity=12000,stadium="Stade Neuf"}});
            Assert.AreEqual(0,o.Validate(db).Count,string.Join(";",o.Validate(db)));
            var kits=o.Apply(db);o.Apply(db);
            Assert.AreEqual("Nouveau Nom",db.Find(player).name);Assert.AreEqual("ATT",db.Find(player).position);Assert.AreEqual(80f,db.Find(player).rating);Assert.AreEqual(db.clubs[1].id,db.Find(player).team);
            Assert.AreEqual("Renommé FC",db.clubs.Single(x=>x.id==club).name);Assert.AreEqual(1,db.clubs.Count(x=>x.id==id));Assert.AreEqual(DatabaseOverrides.CreatedSquadSize,db.Squad(id).Count);
            Assert.IsTrue(kits.ContainsKey(club));
            Assert.AreEqual(db.players.Length,db.players.Select(p=>p.id).Distinct().Count());
        }
        [Test] public void OverridesRejectBadData()
        {
            var db=WorldDb(1,4);var o=new DatabaseOverrides();
            o.players.Add(new PlayerEdit{id="inconnu",name="X"});o.players.Add(new PlayerEdit{id=db.players[0].id,name="  ",position="ZZ",rating=120});
            o.clubs.Add(new ClubEdit{id=db.clubs[0].id,color="rouge",stadiumCapacity=3});
            o.created.Add(new NewClubEdit{club=new ClubData{id="ed-001",name="Club f1-0",league="nulle part",color="#12",stadiumCapacity=100}});
            var errors=o.Validate(db);Assert.GreaterOrEqual(errors.Count,8);
        }
    }
}
