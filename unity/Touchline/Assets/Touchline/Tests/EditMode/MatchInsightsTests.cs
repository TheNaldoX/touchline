using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Centre des données, lot « match » : positions moyennes, réseau de passes, pression minute par minute, chaleur par joueur, rapport adverse chiffré.
    public class MatchInsightsTests
    {
        Database db;Career c;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);}
        static Fixture F(string id,string home,string away,int hg,int ag,int day)=>new Fixture{id=id,league="l",home=home,away=away,hg=hg,ag=ag,day=day,played=true};

        [Test] public void SpotsRoundTripAndIgnoreBadTokens()
        {
            var heat=new List<PlayerHeat>{new PlayerHeat{id="a",side=0,sx=-100,sz=40,n=10},new PlayerHeat{id="b",side=1,sx=30,sz=-6,n=3},new PlayerHeat{id="none",side=0,n=0}};
            string text=MatchInsights.EncodeSpots(heat);var rows=MatchInsights.ParseSpots(text+";x>y;0>z>1>2>0");
            Assert.AreEqual(2,rows.Count);Assert.AreEqual(-10f,rows[0].x,1e-4f);Assert.AreEqual(4f,rows[0].z,1e-4f);Assert.AreEqual(10,rows[0].n);Assert.AreEqual(1,rows[1].side);
            Assert.AreEqual(.5f-10f/105f,rows[0].U,1e-4f);Assert.AreEqual(.5f+4f/68f,rows[0].V,1e-4f);
            Assert.AreEqual(0,MatchInsights.ParseSpots("").Count);Assert.AreEqual(0,MatchInsights.ParseSpots(null).Count);Assert.AreEqual("",MatchInsights.EncodeSpots(null));
        }
        [Test] public void NetworkKeepsMostPresentPlayersAndMergesBothDirections()
        {
            var spots=new List<SpotRow>{new SpotRow{id="a",n=90},new SpotRow{id="b",n=80},new SpotRow{id="c",n=5},new SpotRow{id="d",n=70,side=1}};
            var links=new List<(string,string,int)>{("a","b",4),("b","a",3),("a","c",9),("a","d",9),("a","a",2)};
            var net=MatchInsights.Network(spots,links,0,2);
            Assert.AreEqual(2,net.nodes.Count);Assert.AreEqual("a",net.nodes[0].id);Assert.AreEqual(1,net.edges.Count);Assert.AreEqual(7,net.edges[0].count);Assert.AreEqual(7,net.MaxEdge);Assert.AreEqual(7,net.nodes[1].passes);
            StringAssert.Contains("7 passes",MatchInsights.NetworkReading(net,id=>id.ToUpperInvariant()));
            var empty=MatchInsights.Network(null,null);Assert.AreEqual(0,empty.nodes.Count);Assert.AreEqual(0,empty.MaxEdge);StringAssert.Contains("Aucune",MatchInsights.NetworkReading(empty,id=>id));
        }
        [Test] public void SeasonNetworkUsesSeasonAverages()
        {
            var players=new List<DataPlayerSeason>{new DataPlayerSeason{id="a",season=2026,sx=200,sz=0,n=20},new DataPlayerSeason{id="a",season=2025,sx=0,sz=0,n=50},new DataPlayerSeason{id="b",season=2026,n=0}};
            var spots=MatchInsights.SeasonSpots(players,2026);Assert.AreEqual(1,spots.Count);Assert.AreEqual(10f,spots[0].x,1e-4f);
            var links=MatchInsights.SeasonLinks(new[]{new DataMatchRecord{links="a>b>2"},new DataMatchRecord{links="a>b>3;b>a>1"},new DataMatchRecord()});
            Assert.AreEqual(5,links.First(l=>l.from=="a").count);Assert.AreEqual(2,links.Count);
        }
        [Test] public void MomentumRoundTripsIsBoundedAndSmoothed()
        {
            int minutes=MatchDataCapture.MomentumMinutes;var p=new int[2*minutes];
            p[0]=300;p[1]=600;p[2]=9000;p[minutes+50]=150;   // 30 s, 60 s, borne à 60 s ; adversaire 15 s à la 50e
            string text=MatchInsights.EncodeMomentum(p,60f);Assert.AreEqual(2*minutes,text.Length);
            var s=MatchInsights.ParseMomentum(text);Assert.IsNotNull(s);
            Assert.AreEqual(30f,s.us[0]);Assert.AreEqual(60f,s.us[1]);Assert.AreEqual(60f,s.us[2]);Assert.AreEqual(15f,s.them[50]);
            Assert.AreEqual(150f,s.quarterUs[0]);Assert.AreEqual(15f,s.quarterThem[3]);
            Assert.AreEqual(50f,s.balance[0],1e-4f);        // fenêtre bornée au début : minutes 0 à 2
            Assert.AreEqual(-3f,s.balance[50],1e-4f);       // -15 s répartis sur 5 minutes
            Assert.AreEqual(50f,s.Peak,1e-4f);
            // Match court (8 s de jeu par minute) : même échelle de 0 à 60.
            var q=new int[2*minutes];q[10]=40;Assert.AreEqual(30f,MatchInsights.ParseMomentum(MatchInsights.EncodeMomentum(q,8f)).us[10]);
            Assert.AreEqual("",MatchInsights.EncodeMomentum(new int[2*minutes],60f));Assert.AreEqual("",MatchInsights.EncodeMomentum(null,60f));Assert.AreEqual("",MatchInsights.EncodeMomentum(new int[3],60f));
            Assert.IsNull(MatchInsights.ParseMomentum(""));Assert.IsNull(MatchInsights.ParseMomentum("abc"));Assert.IsNull(MatchInsights.ParseMomentum(new string('!',2*minutes)));
            StringAssert.Contains("vous sur 1 quart",MatchInsights.MomentumReading(s));StringAssert.Contains("0e-15e",MatchInsights.MomentumReading(s));StringAssert.Contains("non relevée",MatchInsights.MomentumReading(null));
        }
        [Test] public void MatchHeatRoundTripsRelativeToThePeak()
        {
            var h=new PlayerHeat{id="a",side=0,n=30};h.cells[0]=10;h.cells[7]=20;
            var other=new PlayerHeat{id="b",side=1,n=30};other.cells[3]=5;
            var rows=MatchInsights.ParseHeat(MatchInsights.EncodeHeat(new[]{h,other,new PlayerHeat{id="z",side=0}},0)+";bad>x>1");
            Assert.AreEqual(1,rows.Count);Assert.AreEqual(MatchInsights.HeatLevels,rows[0].cells[7]);Assert.AreEqual(18,rows[0].cells[0]);Assert.AreEqual(30,rows[0].n);
            Assert.AreEqual(35f/53f,MatchInsights.OpponentHalfShare(rows[0].cells),1e-4f);
            Assert.AreEqual(-1f,MatchInsights.OpponentHalfShare(new int[MatchDataCapture.Cells]));Assert.AreEqual(-1f,MatchInsights.OpponentHalfShare(null));
            Assert.AreEqual(0,MatchInsights.ParseHeat("").Count);
        }
        [Test] public void ShotSummaryGivesXgPerShotAndBestChance()
        {
            var shots=DataCenter.ParseShots("12|88|47|100|G|0|p5|c|p7;40|70|20|300|O|0|p5|p|;3|1|1|500|S|1|p9|n|");
            var s=MatchInsights.Summary(shots,0);Assert.AreEqual(2,s.shots);Assert.AreEqual(1,s.goals);Assert.AreEqual(.4f,s.xg,1e-4f);Assert.AreEqual(40,s.best.minute);Assert.AreEqual(.2f,s.XgPerShot,1e-4f);
            StringAssert.Contains("2 tirs pour 0,40 xG",MatchInsights.ShotReading(s));StringAssert.Contains("Aucun tir",MatchInsights.ShotReading(MatchInsights.Summary(null,0)));
            Assert.AreEqual("penalty",MatchInsights.OriginLabel('n'));Assert.AreEqual("sur corner",MatchInsights.OriginLabel('c'));Assert.AreEqual("dans le jeu",MatchInsights.OriginLabel('p'));
            Assert.AreEqual("but",MatchInsights.OutcomeLabel('G'));Assert.AreEqual("non cadré",MatchInsights.OutcomeLabel('O'));
        }
        [Test] public void FullMatchRecordsPressureSpotsAndHeatWithinALightBudget()
        {
            var opp=db.clubs.First(x=>x.id!=c.club).id;
            var a=MatchSimulation.Create(db,new Career{club=c.club,lineup=(string[])c.lineup.Clone(),tactic=c.tactic.Copy()},opp,731,360);a.PlayToEnd();
            var d=a.State.data;int minutes=MatchDataCapture.MomentumMinutes;
            Assert.AreEqual(2*minutes,d.pressure.Length);Assert.Greater(d.pressure.Sum(),0);
            // La pression d'une minute ne dépasse jamais la durée de la minute (8 s de jeu, 80 pas).
            for(int m=0;m<minutes;m++)Assert.LessOrEqual(d.pressure[m]+d.pressure[minutes+m],Mathf.CeilToInt(a.State.SecondsPerMinute*10)+1);
            var rec=DataCenter.Build(a.State,2026,5,"fra.1",opp,true);
            var spots=MatchInsights.ParseSpots(rec.spots);Assert.GreaterOrEqual(spots.Count(s=>s.side==0),11);Assert.GreaterOrEqual(spots.Count(s=>s.side==1),11);
            foreach(var s in spots){Assert.LessOrEqual(Mathf.Abs(s.x),MatchDataCapture.PitchLength/2f+3f);Assert.LessOrEqual(Mathf.Abs(s.z),MatchDataCapture.PitchWidth/2f+3f);}
            // Le gardien se tient plus près de son but que la moyenne de ses coéquipiers.
            var keeper=a.State.actors.First(x=>x.side==0&&x.slot==0);var mine=spots.Where(s=>s.side==0).ToList();
            Assert.Less(mine.First(s=>s.id==keeper.id).x,mine.Average(s=>s.x));
            var series=MatchInsights.ParseMomentum(rec.momentum);Assert.IsNotNull(series);Assert.Greater(series.us.Sum()+series.them.Sum(),0f);
            var heat=MatchInsights.ParseHeat(rec.heat);Assert.GreaterOrEqual(heat.Count,11);Assert.IsTrue(heat.All(h=>h.cells.Max()==MatchInsights.HeatLevels));
            var net=MatchInsights.Network(spots,DataCenter.ParseLinks(rec.links));Assert.AreEqual(MatchInsights.NetworkPlayers,net.nodes.Count);Assert.Greater(net.edges.Count,3);
            // Sauvegarde légère : moins de 2 000 caractères ajoutés par match, dont la chaleur gardée pour dix matchs seulement.
            Assert.Less(rec.spots.Length+rec.momentum.Length,1100);Assert.Less(rec.heat.Length,1200);
        }
        [Test] public void ReloadedMatchKeepsTheDribbleDuelInProgress()
        {
            // Le porteur et les adversaires qu'il affronte font partie de l'état sauvegardé.
            var d=new MatchDataCapture{carrier="a"};d.faced.Add("b");
            var back=JsonUtility.FromJson<MatchDataCapture>(JsonUtility.ToJson(d));
            Assert.AreEqual("a",back.carrier);CollectionAssert.AreEqual(new[]{"b"},back.faced);
            // Match sauvegardé puis rechargé à différents instants : même relevé que le match joué d'une traite.
            var opp=db.clubs.First(x=>x.id!=c.club).id;int duels=0;
            // 36 instants (avant : 12). Depuis le cadrage du porteur (MatchJockey) un adversaire est moins souvent au contact du porteur :
            // les 12 premiers instants ne tombaient plus sur un duel et le cas n'etait plus couvert.
            for(int i=0;i<36;i++){
                var sim=MatchSimulation.Create(db,new Career{club=c.club,lineup=(string[])c.lineup.Clone(),tactic=c.tactic.Copy()},opp,(uint)(179+i),360);
                sim.Advance(40+23.7*(i%12)+7.9*(i/12));if(sim.State.data.faced.Count>0)duels++;
                var restored=new MatchSimulation(db,JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(sim.State)));
                sim.Advance(120);restored.Advance(120);
                Assert.AreEqual(JsonUtility.ToJson(sim.State.data),JsonUtility.ToJson(restored.State.data),"sauvegarde "+i);
            }
            Assert.Greater(duels,0,"aucune sauvegarde prise pendant un duel : le test ne couvre pas le cas");
        }
        [Test] public void PruneKeepsMatchHeatForTheLastTenMatchesOnly()
        {
            var st=new DataCenterState();
            for(int i=0;i<DataCenter.HeatDetailMatches+2;i++)st.matches.Add(new DataMatchRecord{season=2026,day=i,heat="h",spots="s",momentum="m"});
            st.matches.Insert(0,new DataMatchRecord{season=2024,heat="h",spots="s",momentum="m",shots="x"});
            DataCenter.Prune(st,2026);
            Assert.AreEqual("",st.matches[0].spots);Assert.AreEqual("",st.matches[0].momentum);Assert.AreEqual("",st.matches[0].heat);
            Assert.AreEqual("",st.matches[2].heat);Assert.AreEqual("s",st.matches[2].spots);Assert.AreEqual("h",st.matches[3].heat);Assert.AreEqual(DataCenter.HeatDetailMatches,st.matches.Count(m=>m.heat=="h"));
        }
        [Test] public void OldRecordsWithoutTheNewFieldsLoadEmpty()
        {
            var json=JsonUtility.ToJson(new DataMatchRecord{season=2026,shots="1|2|3|4|G|0|p|p"}).Replace("\"spots\"","\"u1\"").Replace("\"momentum\"","\"u2\"").Replace("\"heat\"","\"u3\"");
            var back=JsonUtility.FromJson<DataMatchRecord>(json);
            Assert.AreEqual(0,MatchInsights.ParseSpots(back.spots).Count);Assert.IsNull(MatchInsights.ParseMomentum(back.momentum));Assert.AreEqual(0,MatchInsights.ParseHeat(back.heat).Count);
            Assert.AreEqual(1,DataCenter.ParseShots(back.shots).Count);
            // Match en cours repris d'une sauvegarde sans le relevé de pression : le premier pas le recrée.
            var opp=db.clubs.First(x=>x.id!=c.club).id;var sim=MatchSimulation.Create(db,new Career{club=c.club,lineup=(string[])c.lineup.Clone(),tactic=c.tactic.Copy()},opp,731,360);
            sim.Advance(30);sim.State.data.pressure=null;Assert.DoesNotThrow(()=>sim.PlayToEnd());
        }
        [Test] public void OpponentInsightsReadSeasonResults()
        {
            var league=new List<Fixture>();
            // L'adversaire « o » : 6 matchs, 14 buts marqués, 10 encaissés ; le reste du championnat à 1 but par équipe et par match.
            league.Add(F("1","o","x",3,2,1));league.Add(F("2","y","o",3,2,2));league.Add(F("3","o","z",2,1,3));league.Add(F("4","x","o",2,2,4));league.Add(F("5","o","y",3,1,5));league.Add(F("6","z","o",1,2,6));
            for(int i=0;i<12;i++)league.Add(F("r"+i,"x","y",1,1,10+i));
            var lines=new[]{new PlayerStatLine{id="s",name="Buteur",club="o",goals=5,apps=6},new PlayerStatLine{id="t",name="Autre",club="o",goals=5,apps=6},new PlayerStatLine{id="u",name="Tiers",club="o",goals=4,apps=6}};
            var o=OpponentAnalysis.Build("o",true,league,lines,null);
            Assert.IsTrue(o.HasSeason);Assert.AreEqual(6,o.played);Assert.AreEqual(14f/6f,o.goalsFor,1e-4f);Assert.AreEqual(10f/6f,o.goalsAgainst,1e-4f);
            Assert.IsTrue(o.strengths.Any(l=>l.text=="Attaque au-dessus de la moyenne"&&l.basis.StartsWith("2,3 buts marqués par match")));
            Assert.IsTrue(o.weaknesses.Any(l=>l.text=="Défense perméable"&&l.basis.StartsWith("1,7 but encaissé par match")));   // pluriel à partir de 2
            Assert.IsTrue(o.strengths.Any(l=>l.text=="Fort à domicile"&&l.basis.StartsWith("3,00 points par match")));
            Assert.IsTrue(o.strengths.Any(l=>l.text.StartsWith("Buteur à surveiller : Buteur")));
            Assert.IsTrue(o.strengths.Any(l=>l.text=="En forme"&&l.basis.StartsWith("10 points")));
            Assert.AreEqual(MatchInstruction.Tempo,o.plan[0].advice.instruction);Assert.AreEqual(2,o.plan[0].advice.level);
            Assert.AreEqual(1,o.plan.Count(p=>p.advice!=null&&p.advice.instruction==MatchInstruction.Line));
            Assert.IsTrue(o.strengths.Concat(o.weaknesses).Concat(o.plan).All(l=>!string.IsNullOrEmpty(l.basis)&&!l.measured));
            // À l'extérieur : une défaite, un nul, une victoire, ni fort ni faible.
            var away=OpponentAnalysis.Build("o",false,league,lines,null);Assert.IsFalse(away.strengths.Concat(away.weaknesses).Any(l=>l.text.Contains("extérieur")));
            // Terrain neutre : aucune lecture du lieu.
            Assert.IsFalse(OpponentAnalysis.Build("o",null,league,lines,null).strengths.Any(l=>l.text.StartsWith("Fort ")));
        }
        [Test] public void OpponentInsightsStaySilentWithoutEnoughData()
        {
            var few=new List<Fixture>{F("1","o","x",5,0,1),F("2","o","y",4,0,2)};
            var o=OpponentAnalysis.Build("o",true,few,null,null);
            Assert.IsFalse(o.HasSeason);Assert.AreEqual(0,o.strengths.Count+o.weaknesses.Count+o.plan.Count);Assert.AreEqual(0,o.meetings);
            var none=OpponentAnalysis.Build("o",null,null,null,null);Assert.AreEqual(0,none.played);Assert.AreEqual(0,none.strengths.Count);
        }
        [Test] public void OpponentInsightsUseMeasuredMeetingsAndScorerDependence()
        {
            int minutes=MatchDataCapture.MomentumMinutes;var p=new int[2*minutes];for(int m=60;m<75;m++)p[minutes+m]=300;   // eux : 30 s par minute de la 60e à la 75e
            var meeting=new DataMatchRecord{opponent="o",xgF=.6f,xgA=1.6f,spXgA=.8f,spXgF=0,momentum=MatchInsights.EncodeMomentum(p,60f)};
            var lines=new[]{new PlayerStatLine{id="s",name="Buteur",club="o",goals=6,apps=9},new PlayerStatLine{id="t",name="Autre",club="o",goals=3,apps=9}};
            var o=OpponentAnalysis.Build("o",true,null,lines,new[]{meeting,null});
            Assert.AreEqual(1,o.meetings);
            Assert.IsTrue(o.strengths.Any(l=>l.measured&&l.text.StartsWith("Vous créent plus de danger")&&l.basis.Contains("1 confrontation analysée")));
            Assert.IsTrue(o.strengths.Any(l=>l.measured&&l.text=="Dangereux contre vous sur phases arrêtées"&&l.basis.Contains("0,80")));
            Assert.IsTrue(o.strengths.Any(l=>l.measured&&l.text=="Temps fort contre vous : 60e-75e"&&l.basis.Contains("450 s")));
            Assert.IsTrue(o.weaknesses.Any(l=>!l.measured&&l.text=="Dépend d’un seul buteur"&&l.basis.Contains("6 des 9")));
            Assert.IsTrue(o.plan.Any(l=>l.text.Contains("Buteur")));Assert.IsTrue(o.plan.Any(l=>l.text.Contains("60e et la 75e")));Assert.IsTrue(o.plan.All(l=>l.advice==null));
            // Confrontation équilibrée, sans relevé de pression : aucune ligne mesurée.
            var even=OpponentAnalysis.Build("o",true,null,null,new[]{new DataMatchRecord{opponent="o",xgF=1f,xgA=1.1f}});
            Assert.AreEqual(0,even.strengths.Count+even.weaknesses.Count);
        }
        [Test] public void CareerBuildsInsightsForTheNextFixture()
        {
            var o=c.BuildOpponentInsights(db);
            if(c.NextFixture()==null){Assert.IsNull(o);return;}
            Assert.IsNotNull(o);Assert.AreEqual(0,o.meetings);Assert.IsFalse(o.HasSeason);Assert.AreEqual(0,o.strengths.Count);
        }
    }
}
