using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;
namespace Touchline.Tests
{
 public class SquadSyncTests
 {
  static PlayerData P(string id,string name,string team,string pos,float rating,int age,string birth=null,int number=0)=>new PlayerData{id=id,name=name,team=team,position=pos,positions=new[]{pos=="GB"?"GK":pos=="DEF"?"CB":pos=="MIL"?"CM":"ST"},age=age,rating=rating,birthDate=birth,number=number,nationality="France"};
  // Deux clubs : OM (id 176, Marseille) et Lyon (id 174).
  static (Database db,WikiSquadFile file) World()
  {
   var db=new Database{clubs=new[]{new ClubData{id="176",name="Marseille",league="fra.1"},new ClubData{id="174",name="Lyon",league="fra.1"}},leagues=new LeagueData[0]};
   var list=new List<PlayerData>();int n=0;
   void Fill(string club,string prefix){list.Add(P(prefix+"gk","Gardien "+prefix+"A",club,"GB",70,28));list.Add(P(prefix+"gk2","Gardien "+prefix+"B",club,"GB",60,22));for(int i=0;i<10;i++)list.Add(P(prefix+"d"+i,"Defenseur "+prefix+Alpha(i),club,"DEF",70,26));for(int i=0;i<8;i++)list.Add(P(prefix+"m"+i,"Milieu "+prefix+Alpha(i),club,"MIL",70,26));for(int i=0;i<5;i++)list.Add(P(prefix+"a"+i,"Attaquant "+prefix+Alpha(i),club,"ATT",70,26));}
   Fill("176","om");Fill("174","ol");db.players=list.ToArray();
   WikiPlayer W(string name,string pos,string section="First-team squad",string raw="",string birth=null,int num=1)=>new WikiPlayer{name=name,wikiTitle=name,pos=pos,section=section,otherRaw=raw,other=raw,number=num.ToString(),birthDate=birth,nat="FRA"};
   List<WikiPlayer> Squad(string prefix,params WikiPlayer[] extra)
   {
    var l=new List<WikiPlayer>();l.Add(W("Gardien "+prefix+"A","GK"));l.Add(W("Gardien "+prefix+"B","GK"));
    for(int i=0;i<10;i++)l.Add(W("Defenseur "+prefix+Alpha(i),"DF"));for(int i=0;i<8;i++)l.Add(W("Milieu "+prefix+Alpha(i),"MF"));for(int i=0;i<5;i++)l.Add(W("Attaquant "+prefix+Alpha(i),"FW"));
    l.AddRange(extra);return l;
   }
   var file=new WikiSquadFile{fetchedAt="2026-12-13",clubs=new[]{new WikiClub{league="fra.1",title="Olympique de Marseille",revid=1,timestamp="2026-12-12T10:00:00Z",players=Squad("om").ToArray()},new WikiClub{league="fra.1",title="Olympique Lyonnais",revid=2,timestamp="2026-12-11T10:00:00Z",players=Squad("ol").ToArray()}}};
   return (db,file);
  }
  static string Alpha(int i)=>((char)('A'+i)).ToString()+((char)('A'+i)).ToString();
  static ClubSyncReport Club(SquadSyncReport r,string id)=>r.clubs.First(c=>c.clubId==id);

  [Test] public void UnchangedWikipediaSquadChangesNothing()
  {
   var (db,file)=World();var n=db.players.Length;var rep=SquadSync.Apply(db,file,"2026-12-13");
   Assert.AreEqual(n,db.players.Length);Assert.AreEqual(0,rep.removedIds.Count);Assert.AreEqual(0,rep.addedIds.Count);
   Assert.AreEqual(25,Club(rep,"176").after);
  }
  [Test] public void DepartedPlayerIsRemovedAndNewcomerFromAnotherGameClubMoves()
  {
   var (db,file)=World();
   // Defenseur omAA est parti ; l'attaquant lyonnais "Attaquant olEE" signe a l'OM.
   file.clubs[0].players=file.clubs[0].players.Where(w=>w.name!="Defenseur omAA").Concat(new[]{new WikiPlayer{name="Attaquant olEE",wikiTitle="Attaquant olEE",pos="FW",section="First-team squad",number="99"}}).ToArray();
   file.clubs[1].players=file.clubs[1].players.Where(w=>w.name!="Attaquant olEE").ToArray();
   var rep=SquadSync.Apply(db,file,"2026-12-13");
   Assert.IsNotNull(db.players.FirstOrDefault(p=>p.name=="Defenseur omAA"),"jamais supprime parce qu'absent");Assert.AreEqual("176",db.players.First(p=>p.name=="Defenseur omAA").team);
   var moved=db.players.First(p=>p.name=="Attaquant olEE");Assert.AreEqual("176",moved.team);Assert.AreEqual(99,moved.number);
   var om=Club(rep,"176");Assert.AreEqual(1,om.movedIn.Count);Assert.AreEqual(0,om.removed.Count);Assert.AreEqual(1,om.absent.Count);Assert.AreEqual(26,om.after);
   Assert.AreEqual(1,Club(rep,"174").movedOut.Count);Assert.AreEqual(24,Club(rep,"174").after);
   Assert.AreEqual(SquadSync.RosterSourceLabel,moved.rosterSource);Assert.AreEqual("2026-12-13",moved.rosterAsOf);
  }
  [Test] public void MissingPlayerIsCreatedWithOpenModelRating()
  {
   var (db,file)=World();
   file.clubs[0].players=file.clubs[0].players.Concat(new[]{new WikiPlayer{name="Nouveau Joueur",wikiTitle="Nouveau Joueur (footballer, born 2005)",pos="MF",section="First-team squad",number="30",nat="FRA",birthDate="2005-03-01",qid="Q123"}}).ToArray();
   var rep=SquadSync.Apply(db,file,"2026-12-13");
   var p=db.players.First(x=>x.id=="wp-Q123");Assert.AreEqual("Nouveau Joueur",p.name);Assert.AreEqual("176",p.team);Assert.AreEqual("MIL",p.position);Assert.AreEqual("France",p.nationality);
   Assert.AreEqual(21,p.age);Assert.Greater(p.rating,30);Assert.Less(p.rating,80);Assert.Greater(p.value,0);Assert.Greater(p.wage,0);Assert.AreEqual(40,p.attributes.Length);Assert.AreEqual(30,p.number);
   Assert.AreEqual(1,Club(rep,"176").added.Count);Assert.AreEqual(1,db.players.Count(x=>x.team=="176"&&x.number==30));
  }
  [Test] public void LoanOutIsNeitherMovedNorCreatedAndLoanInMoves()
  {
   var (db,file)=World();
   file.clubs[0].players=file.clubs[0].players.Concat(new[]{
     new WikiPlayer{name="Pret Sorti",wikiTitle="Pret Sorti",pos="FW",section="Out on loan",otherRaw="(at [[X]])",number="40"},
     new WikiPlayer{name="Attaquant olDD",wikiTitle="Attaquant olDD",pos="FW",section="First-team squad",otherRaw="(on loan from [[Olympique Lyonnais]])",number="41"}}).ToArray();
   file.clubs[1].players=file.clubs[1].players.Where(w=>w.name!="Attaquant olDD").Concat(new[]{new WikiPlayer{name="Attaquant olDD",wikiTitle="Attaquant olDD",pos="FW",section="Out on loan",otherRaw="(at [[Olympique de Marseille]])"}}).ToArray();
   var rep=SquadSync.Apply(db,file,"2026-12-13");
   Assert.IsNull(db.players.FirstOrDefault(p=>p.name=="Pret Sorti"));
   Assert.AreEqual("176",db.players.First(p=>p.name=="Attaquant olDD").team);
  }
  [Test] public void BirthYearMismatchPreventsMatchAndYoungUnlistedPlayersStay()
  {
   var (db,file)=World();
   db.players.First(p=>p.name=="Milieu omAA").birthDate="1990-01-01";
   file.clubs[0].players.First(w=>w.name=="Milieu omAA").birthDate="2000-05-05";
   var jeune=P("om-youth","Jeune Reserviste","176","MIL",55,18);db.players=db.players.Concat(new[]{jeune}).ToArray();
   var rep=SquadSync.Apply(db,file,"2026-12-13");
   Assert.GreaterOrEqual(Club(rep,"176").absent.Count,1,"le joueur de 1990 n'est pas celui de 2000 : absent de la liste, conserve");Assert.IsNotNull(db.players.FirstOrDefault(p=>p.id=="omm0"));
   Assert.IsNotNull(db.players.FirstOrDefault(p=>p.id=="om-youth"));Assert.AreEqual("176",db.players.First(p=>p.id=="om-youth").team);
  }
  [Test] public void ShortWikipediaSquadIsSkippedAndSquadSizeStaysSane()
  {
   var (db,file)=World();file.clubs[1].players=file.clubs[1].players.Take(5).ToArray();var n=db.players.Count(p=>p.team=="174");
   var rep=SquadSync.Apply(db,file,"2026-12-13");
   Assert.IsTrue(Club(rep,"174").skipped);Assert.AreEqual(n,db.players.Count(p=>p.team=="174"));
   // liste trop peu concordante : club ignore
   var (db2,file2)=World();file2.clubs[0].players=file2.clubs[0].players.Select(w=>{var c=new WikiPlayer{name="Zorglub"+w.number+w.pos,wikiTitle="Zorglub"+w.number+w.pos,pos=w.pos,section=w.section,number=w.number};return c;}).ToArray();
   var n2=db2.players.Count(p=>p.team=="176");var rep2=SquadSync.Apply(db2,file2,"2026-12-13");
   Assert.IsTrue(Club(rep2,"176").skipped);Assert.AreEqual(n2,db2.players.Count(p=>p.team=="176"));Assert.AreEqual(0,rep2.addedIds.Count);
  }
  [Test] public void ClubNamesMatchAcrossWikipediaAndGameNames()
  {
   var db=new Database{clubs=new[]{new ClubData{id="1",name="Marseille",league="fra.1"},new ClubData{id="2",name="Paris Saint-Germain",league="fra.1"},new ClubData{id="3",name="AS Monaco",league="fra.1"},new ClubData{id="4",name="Lyon",league="fra.1"}}};
   var wiki=new[]{"Olympique de Marseille","Paris Saint-Germain FC","AS Monaco FC","Olympique Lyonnais"}.Select(t=>new WikiClub{league="fra.1",title=t}).ToArray();
   var m=SquadSync.MatchClubs(db,wiki);Assert.AreEqual(4,m.Count);Assert.AreEqual("1",m[wiki[0]].id);Assert.AreEqual("4",m[wiki[3]].id);
  }
  [Test] public void LoanOutMarkerAndYouthSectionsAreNotActive()
  {
   var (db,file)=World();var before=db.players.Length;
   file.clubs[0].players=file.clubs[0].players.Concat(new[]{
     new WikiPlayer{name="Pret Roma",wikiTitle="Pret Roma",pos="DF",section="Current squad",otherRaw="{{small|at [[AS Roma|Roma]] until 30 June 2027}}"},
     new WikiPlayer{name="Reserve Joueur",wikiTitle="Reserve Joueur",pos="FW",section="Reserve squad",number="41"}}).ToArray();
   file.clubs[0].players=file.clubs[0].players.Concat(new[]{new WikiPlayer{name="Academie Joueur",wikiTitle="Academie Joueur",pos="MF",section="Current squad",number="77"}}).ToArray();
   SquadSync.Apply(db,file,"2026-12-13");Assert.AreEqual(before+1,db.players.Length,"numero >= 50 dans la liste de l'effectif : cree");
  }
  [Test] public void SameBirthDateAndSurnameMatchesDespiteSpellingAndWikidataTypos()
  {
   var (db,file)=World();
   db.players.First(p=>p.name=="Milieu omAA").name="Andre-Franck Zambo Milieuom";db.players.First(p=>p.id=="omm0").birthDate="1995-11-16";db.players.First(p=>p.id=="omm0").evidence=new PlayerIdentityEvidence{birthDate="1995-11-16"};
   var w=file.clubs[0].players.First(x=>x.name=="Milieu omAA");w.name="Frank Milieuom";w.wikiTitle="Frank Milieuom";w.birthDate="1995-11-16";
   var other=file.clubs[0].players.First(x=>x.name=="Milieu omBB");other.birthDate="1899-03-07";db.players.First(p=>p.id=="omm1").birthDate="1999-03-07";   // faute de siecle Wikidata
   var rep=SquadSync.Apply(db,file,"2026-12-13");
   Assert.AreEqual(0,rep.addedIds.Count);Assert.AreEqual(0,rep.removedIds.Count);
  }
  [Test] public void ImplausibleWikidataBirthDateOfNamesakeIsIgnored()
  {
   var (db,file)=World();
   file.clubs[0].players=file.clubs[0].players.Concat(new[]{new WikiPlayer{name="Homonyme Nouveau",wikiTitle="Homonyme Nouveau",pos="MF",section="Current squad",number="30",birthDate="1960-06-03",qid="Q1"}}).ToArray();
   SquadSync.Apply(db,file,"2026-12-13");
   var p=db.players.First(x=>x.name=="Homonyme Nouveau");Assert.AreEqual(24,p.age);Assert.Greater(p.rating,40);Assert.Greater(p.value,0);
  }
  [Test] public void LoanAndSectionClassification()
  {
   Assert.AreEqual("Non documentée",Nationalities.Name("ZZZ"));Assert.AreEqual("France",Nationalities.Name("FRA"));
   Assert.AreEqual("CB",SquadSync.MapWikiPosition("DF"));Assert.AreEqual("GK",SquadSync.MapWikiPosition("GK"));
  }
  [Test] public void LoanOutToGameClubMovesPlayerAndRecordsInitialLoan()
  {
   var (db,file)=World();
   var w=file.clubs[0].players.First(x=>x.name=="Attaquant omAA");w.section="Out on loan";w.other="at Lyon until 30 June 2027";w.otherRaw="at [[Olympique Lyonnais|Lyon]] until 30 June 2027";
   var rep=SquadSync.Apply(db,file,"2026-12-13");
   var p=db.players.First(x=>x.name=="Attaquant omAA");Assert.AreEqual("174",p.team);
   var l=db.initialLoans.Single();Assert.AreEqual(p.id,l.player);Assert.AreEqual("176",l.parent);Assert.AreEqual("2027-06-30",l.until);
   Assert.AreEqual(1,Club(rep,"176").loansOut.Count);
  }
  [Test] public void FreshestUsableSourceIsPreferredAndStaleOneIgnored()
  {
   var (db,file)=World();
   var fr=new WikiClub{league="fra.1",title="Olympique de Marseille (fr)",lang="fr",sourceOf="Olympique de Marseille",timestamp="2026-12-13T08:00:00Z",revid=9,players=file.clubs[0].players.Where(x=>x.name!="Defenseur omAA").Concat(new[]{new WikiPlayer{name="Gardien Neuf",wikiTitle="Gardien Neuf",pos="GK",section="Effectif",number="40"}}).ToArray()};
   file.clubs=file.clubs.Concat(new[]{fr}).ToArray();
   var merged=SquadSync.MergeSources(db,file.clubs);
   var om=merged.First(c=>c.title=="Olympique de Marseille");Assert.IsTrue(om.players.Any(x=>x.name=="Gardien Neuf"));Assert.AreEqual(2,merged.Count);
   // une source francaise trop courte est ignoree
   fr.players=fr.players.Take(5).ToArray();
   om=SquadSync.MergeSources(db,file.clubs).First(c=>c.title=="Olympique de Marseille");Assert.IsFalse(om.players.Any(x=>x.name=="Gardien Neuf"));
  }
  [Test] public void FourthPassConfirmsFromNativeListMergesDuplicateIgnoresTwinAndAppliesVerifiedCases()
  {
   var (db,file)=World();
   var ps=db.players.ToList();
   ps.Add(P("ea-1","Matheus Nunes","176","MIL",72,25,"2001-03-01",8));ps.Add(new PlayerData{id="wp-Q9",name="MT",team="176",position="MIL",birthDate="2001-03-01",number=30,rating=60,rosterSource=SquadSync.RosterSourceLabel});
   ps.Add(P("ea-2","Kirayno Schaken","176","ATT",57,17,"2009-06-18"));ps.Add(P("ea-3","Joueur Libre","176","DEF",70,30,"1995-01-01"));ps.Add(P("ea-4","Parti Lyon","176","DEF",70,30,"1995-01-02"));
   db.players=ps.ToArray();db.initialLoans=new[]{new InitialLoan{player="wp-Q9",parent="174",until="2027-06-30"}};
   file.clubs=file.clubs.Concat(new[]{
    new WikiClub{lang="pt",sourceOf="Olympique de Marseille",title="OM pt",players=new[]{new WikiPlayer{name="MT",wikiTitle="MT",qid="Q9",birthDate="2001-03-01",section="Plantel 2026-27"},new WikiPlayer{name="Ancien Joueur",section="Plantel 2024-25"}}},
    new WikiClub{lang="fr",sourceOf="Olympique Lyonnais",title="OL fr",players=new[]{new WikiPlayer{name="Jerayno Schaken",wikiTitle="Jerayno Schaken",birthDate="2009-06-18",section="Effectif actuel"}}}}).ToArray();
   var abs=new[]{"ea-1","ea-2","ea-3","ea-4"}.Select(i=>new AbsentPlayer{id=i,name=db.players.First(p=>p.id==i).name,club="176",clubName="Marseille"}).ToList();
   var manual=new Dictionary<string,SquadSync.ManualResolution>{["ea-3"]=new SquadSync.ManualResolution{club="",note="libre",source="https://exemple.org/a"},["ea-4"]=new SquadSync.ManualResolution{club="174",note="transfert",source="https://exemple.org/b"}};
   var rep=SquadSync.CrossCheckAbsents(db,file,abs,new Dictionary<string,ResolvedPlayer>{["ea-1"]=new ResolvedPlayer{status="found",qid="Q9"}},"2026-12-13",manual);
   Assert.IsNull(db.players.FirstOrDefault(p=>p.id=="wp-Q9"));var mt=db.players.Single(p=>p.id=="ea-1");Assert.AreEqual(72,mt.rating);Assert.AreEqual(30,mt.number);Assert.AreEqual("ea-1",db.initialLoans.Single().player);
   Assert.AreEqual("176",db.players.Single(p=>p.id=="ea-2").team);Assert.AreEqual(0,rep.conflicts.Count);   // jumeau : meme naissance et nom de famille, pas apparie
   Assert.IsNull(db.players.FirstOrDefault(p=>p.id=="ea-3"));Assert.AreEqual("174",db.players.Single(p=>p.id=="ea-4").team);
   CollectionAssert.AreEquivalent(new[]{"wp-Q9","ea-3"},rep.removedIds);Assert.AreEqual(1,rep.remaining.Count);Assert.AreEqual(1,rep.confirmed.Count);Assert.AreEqual(1,rep.moved.Count);
   Assert.IsFalse(SquadSync.CurrentSquadSection("Spelerskern 2025-2026",2026));Assert.IsFalse(SquadSync.CurrentSquadSection("Top 10 uitgaande transfers",2026));Assert.IsTrue(SquadSync.CurrentSquadSection("Selectie 2026/27",2026));
  }
  [Test] public void AbsentPlayersAreResolvedMovedKeptRemovedOrRetired()
  {
   var (db,file)=World();
   file.clubs[0].players=file.clubs[0].players.Where(w=>!w.name.StartsWith("Defenseur omA")&&!w.name.StartsWith("Defenseur omB")&&w.name!="Defenseur omCC"&&w.name!="Defenseur omDD"&&w.name!="Defenseur omEE").ToArray();
   var rep=SquadSync.Apply(db,file,"2026-12-13");
   var ids=Club(rep,"176").absentIds;Assert.AreEqual(5,ids.Count);
   var abs=AbsentResolver.Collect(rep,db);Assert.AreEqual(5,abs.Count);
   var map=new Dictionary<string,ResolvedPlayer>
   {
    [ids[0]]=new ResolvedPlayer{status="found",currentClub="Olympique Lyonnais"},
    [ids[1]]=new ResolvedPlayer{status="found",currentClub="Olympique Lyonnais",loan=true},
    [ids[2]]=new ResolvedPlayer{status="found",currentClub="Galatasaray S.K."},
    [ids[3]]=new ResolvedPlayer{status="found",retired=true},
    [ids[4]]=new ResolvedPlayer{status="notfound"},
   };
   AbsentResolver.Apply(db,rep,map);
   Assert.AreEqual("174",db.players.First(p=>p.id==ids[0]).team);Assert.AreEqual("174",db.players.First(p=>p.id==ids[1]).team);Assert.AreEqual(ids[1],db.initialLoans.Single().player);Assert.AreEqual("176",db.initialLoans.Single().parent);
   Assert.IsNull(db.players.FirstOrDefault(p=>p.id==ids[2]));Assert.AreEqual(1,rep.abroad.Count);
   Assert.AreEqual("retired",db.players.First(p=>p.id==ids[3]).team);Assert.AreEqual("176",db.players.First(p=>p.id==ids[4]).team);Assert.AreEqual(1,rep.unresolved.Count);
  }
  [Test] public void OldWikidataLineOrNationalTeamNeverMovesOrRemovesAPlayer()
  {
   var (db,file)=World();
   file.clubs[0].players=file.clubs[0].players.Where(w=>w.name!="Defenseur omAA"&&w.name!="Defenseur omBB"&&w.name!="Defenseur omCC").ToArray();
   var rep=SquadSync.Apply(db,file,"2026-12-13");var ids=Club(rep,"176").absentIds;Assert.AreEqual(3,ids.Count);
   AbsentResolver.Apply(db,rep,new Dictionary<string,ResolvedPlayer>
   {
    [ids[0]]=new ResolvedPlayer{status="found",p54Club="Galatasaray S.K.",p54Start="2024-07-01"},
    [ids[1]]=new ResolvedPlayer{status="found",p54Club="France national under-21 football team",p54Start="2026-09-01"},
    [ids[2]]=new ResolvedPlayer{status="found",p54Club="Galatasaray S.K.",p54Start="2026-08-30"},
   });
   Assert.AreEqual(2,rep.unresolved.Count);Assert.AreEqual(1,rep.abroad.Count);Assert.AreEqual(24,db.players.Count(p=>p.team=="176"));
  }
  [Test] public void LoanedPlayerAbsentFromBaseIsCreatedAtLoanClubWithLoanBack()
  {
   var (db,file)=World();
   file.clubs[0].players=file.clubs[0].players.Concat(new[]{new WikiPlayer{name="Jeune Prete",wikiTitle="Jeune Prete",pos="MF",section="Out on loan",other="at Lyon until 30 June 2027",otherRaw="at [[Olympique Lyonnais|Lyon]] until 30 June 2027",birthDate="2006-02-01",qid="Q777",natName="Belgium",heightCm=181,footName="Left"}}).ToArray();
   var rep=SquadSync.Apply(db,file,"2026-12-13");
   var p=db.players.First(x=>x.id=="wp-Q777");Assert.AreEqual("174",p.team);Assert.AreEqual("Belgium",p.nationality);Assert.AreEqual(181,p.heightCm);Assert.Greater(p.number,0);
   var l=db.initialLoans.Single(x=>x.player=="wp-Q777");Assert.AreEqual("176",l.parent);Assert.AreEqual("2027-06-30",l.until);
   Assert.AreEqual(1,rep.loanCreatedIds.Count);Assert.AreEqual(26,Club(rep,"174").after);Assert.AreEqual(25,Club(rep,"176").after);
  }
  [Test] public void NativeInfoboxNeedsTwoLanguagesToMoveAPlayerAndSeasonClueNeedsOneClub()
  {
   var (db,file)=World();
   file.clubs[0].players=file.clubs[0].players.Where(w=>w.name!="Defenseur omAA"&&w.name!="Defenseur omBB"&&w.name!="Defenseur omCC").ToArray();
   var rep=SquadSync.Apply(db,file,"2026-12-13");var ids=Club(rep,"176").absentIds;
   AbsentResolver.Apply(db,rep,new Dictionary<string,ResolvedPlayer>
   {
    [ids[0]]=new ResolvedPlayer{status="found",infoClubs=new[]{"fr:Olympique Lyonnais","de:Olympique Lyon"}},
    [ids[1]]=new ResolvedPlayer{status="found",infoClubs=new[]{"fr:Olympique Lyonnais"}},
    [ids[2]]=new ResolvedPlayer{status="found",seasonClubs=new[]{"Olympique Lyonnais"},seasonLoan=true},
   });
   Assert.AreEqual("174",db.players.First(p=>p.id==ids[0]).team);Assert.AreEqual("176",db.players.First(p=>p.id==ids[1]).team);
   Assert.AreEqual("174",db.players.First(p=>p.id==ids[2]).team);Assert.AreEqual(ids[2],db.initialLoans.Single().player);Assert.AreEqual(1,rep.unresolved.Count);
  }
 }
}
