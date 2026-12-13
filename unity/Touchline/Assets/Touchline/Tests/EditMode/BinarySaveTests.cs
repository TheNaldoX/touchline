using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    public class BinarySaveTests
    {
        [Serializable] public class ShapeV1 { public int a=1;public string b;public float c;public List<string> items=new List<string>();public long big;public bool flag; }
        [Serializable] public class ShapeV2 { public string b;public int a=1;public int added=7;public List<string> items=new List<string>();public long big;public double c; }

        string catalogue;Database db;Career c;
        static Database Catalogue()=>new Database{leagues=new[]{new LeagueData{id="fra.1",name="L1"}},clubs=Enumerable.Range(0,4).Select(i=>new ClubData{id="c"+i,name="Club "+i,league="fra.1",playable=true,annualRevenue=20000000}).ToArray(),
            players=Enumerable.Range(0,4*24).Select(i=>new PlayerData{id="p"+i,name="Alex "+i,team="c"+(i/24),age=24+i%9,birthDate=i%3==0?"1999-0"+(1+i%9)+"-1"+(i%9):null,position=i%24==0||i%24==12?"GB":i%24<8?"DEF":i%24<16?"MIL":"ATT",positions=new[]{i%24==0||i%24==12?"GK":i%24<8?"CB":i%24<16?"CM":"ST"},rating=60+i%15,potential=80,value=100000,wage=500,fitness=100,morale=75,source="https://example.test/player/"+i,
                attributes=new[]{new AttributeValue{key="shortPassing",value=60+i%11},new AttributeValue{key="sprintSpeed",value=65},new AttributeValue{key="finishing",value=50+i%7}}}).ToArray()};
        [SetUp] public void Setup()
        {
            catalogue=JsonUtility.ToJson(Catalogue());db=JsonUtility.FromJson<Database>(catalogue);
            c=new Career{club="c0"};c.lineup=Career.Select(db,c.club,c.tactic);c.EnsureWorld(db);
        }
        void Play(int days){for(int i=0;i<days;i++){var f=c.NextFixture();if(f!=null&&f.day<=c.life.day){c.PrepareLineup(db);var sim=MatchSimulation.Create(db,c,f.home==c.club?f.away:f.home);c.match=sim.State;c.world.activeFixture=f.id;c.ApplyMatchContext(sim);}c.AdvanceDay(db);}}
        static byte[] Write(CareerSaveSnapshot s,string meta="{}"){var ms=new MemoryStream();SaveFile.Write(ms,meta,s);return ms.ToArray();}
        static Career Read(byte[] file,out string meta)=>SaveFile.Read(new MemoryStream(file),out meta);
        Career RoundTrip(out byte[] file){file=Write(c.CaptureSaveSnapshot(),"{\"club\":\"c0\"}");return Read(file,out _);}
        void AssertSame(Career expected,Career actual)=>Assert.AreEqual(JsonUtility.ToJson(expected),JsonUtility.ToJson(actual));

        [Test] public void FreshCareerRoundTrips(){var back=RoundTrip(out _);AssertSame(c,back);}
        [Test] public void PlayedCareerWithChangedPlayersContractsAndMatchRoundTrips()
        {
            Play(25);
            var p=db.Find("p30");p.team="c0";p.rating+=1.37f;p.attributes[1].value=71.25f;p.salarySource="Contrat | test\tavec séparateurs \\ \"guillemets\" é€😀";p.positions=new[]{"CM","DM"};p.evidence=null;
            var q=db.Find("p5");q.attributes=null;q.name="Nom @changé";q.birthDate=null;
            var lonely=new PlayerData{id="gen-x",name=new string('é',100000),team="academy-c0",age=16,rating=48.5f,attributes=new[]{new AttributeValue{key="vision",value=51.3f},new AttributeValue{key=null,value=float.NaN}}};
            c.world.rosterChanges.Add(p);c.world.rosterChanges.Add(q);c.world.rosterChanges.Add(lonely);
            c.Contract(db,"p30").terms=new MarketTerms{loanWagePercent=40,goalBonus=5000};
            var back=RoundTrip(out _);AssertSame(c,back);
            Assert.AreEqual(c.world.rosterChanges.Count,back.world.rosterChanges.Count);
            Assert.AreEqual(100000,back.world.rosterChanges.Last().name.Length);
        }
        [Test] public void SnapshotIsolatedFromLaterChanges()
        {
            Play(10);
            var p=db.Find("p30");p.team="c0";c.world.rosterChanges.Add(p);
            string before=JsonUtility.ToJson(c);var snap=c.CaptureSaveSnapshot();
            // Everything the game does after the capture, while a thread would still be writing.
            p.rating+=5;p.attributes[0].value=1;p.positions[0]="XX";p.name="changed";c.world.rosterChanges.Clear();c.world.contracts.Clear();c.world.contracts.Add(new Employment{player="zz"});
            foreach(var f in c.world.fixtures){f.hg+=3;f.played=!f.played;}c.world.fixtures.RemoveRange(0,5);c.life.day+=40;c.life.messages.Clear();c.world.divisions[0].clubs.Add("new");
            var back=Read(Write(snap),out _);
            Assert.AreEqual(before,JsonUtility.ToJson(back),"The file holds the state at the capture");
        }
        [Test] public void SnapshotCanBeWrittenFromAnotherThread()
        {
            Play(5);var snap=c.CaptureSaveSnapshot();byte[] file=null;
            System.Threading.Tasks.Task.Run(()=>{file=Write(snap);}).Wait();
            AssertSame(c,Read(file,out _));
        }
        [Test] public void MetaHeaderIsReadableWithoutTheRest()
        {
            var file=Write(c.CaptureSaveSnapshot(),"{\"club\":\"c0\"}");
            Assert.AreEqual("{\"club\":\"c0\"}",SaveFile.ReadMeta(new MemoryStream(file)));
        }
        [Test] public void TruncatedOrCorruptedFilesAreRejected()
        {
            Play(5);var file=RoundTripFile();
            foreach(int cut in new[]{3,9,20,file.Length/2,file.Length-1}){var part=file.Take(cut).ToArray();Rejected(()=>Read(part,out _),"cut at "+cut);}
            var bad=(byte[])file.Clone();for(int i=bad.Length/2;i<bad.Length/2+16;i++)bad[i]^=0x5A;
            Rejected(()=>Read(bad,out _),"corrupted");
        }
        static void Rejected(Action read,string what){bool threw=false;try{read();}catch(Exception){threw=true;}Assert.IsTrue(threw,what);}
        byte[] RoundTripFile()=>Write(c.CaptureSaveSnapshot());
        [Test] public void FormerJsonSavesMigrateToBinary()
        {
            Play(15);var p=db.Find("p30");p.team="c0";p.rating+=2.5f;c.world.rosterChanges.Add(p);
            // Former complete format and former compact format, as the previous builds wrote them.
            string full=JsonUtility.ToJson(c);
            c.saveBaseline=SaveBaseline.From(JsonUtility.FromJson<Database>(catalogue));Assert.IsTrue(c.PrepareCompactSave());string compact;try{compact=JsonUtility.ToJson(c);}finally{c.RestoreAfterSave();}
            foreach(var json in new[]{full,compact}){
                var old=JsonUtility.FromJson<Career>(json);Assert.IsTrue(CareerSaveRestore.TryRestore(JsonUtility.FromJson<Database>(catalogue),old,out var restored));
                var migrated=Read(Write(old.CaptureSaveSnapshot()),out _);
                AssertSame(old,migrated);
                Assert.AreEqual(0,migrated.world.compactFormat);
            }
        }
        [Test] public void FieldsAddedRemovedOrReorderedStillLoad()
        {
            var v1=new ShapeV1{a=5,b="héllo",c=2.5f,items=new List<string>{"x","y","x"},big=1L<<40,flag=true};
            var v2=SaveFile.Decode<ShapeV2>(SaveFile.Encode(v1));
            Assert.AreEqual(5,v2.a);Assert.AreEqual("héllo",v2.b);Assert.AreEqual(7,v2.added,"New field keeps its default");Assert.AreEqual(new[]{"x","y","x"},v2.items.ToArray());Assert.AreEqual(1L<<40,v2.big);
            Assert.AreEqual(0d,v2.c,"A field whose kind changed is skipped");
        }
        [Test] public void OptimizedPlayerWriterCoversEveryPlayerField()=>Assert.IsTrue(SaveFile.FastPlayerPath,"PlayerData changed: update PlayerFieldOrder and SaveWriter.Player in BinarySave.cs");
        [Test] public void BinarySaveIsMuchSmallerThanJson()
        {
            Play(10);var file=RoundTripFile();Assert.Less(file.Length,JsonUtility.ToJson(c).Length/4);
        }
    }
}
