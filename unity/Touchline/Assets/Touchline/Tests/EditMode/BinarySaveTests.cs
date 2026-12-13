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
        void AssertSame(Career expected,Career actual){expected.FlushAiStats();string a=JsonUtility.ToJson(expected),b=JsonUtility.ToJson(actual);if(a!=b){int i=0;while(i<a.Length&&i<b.Length&&a[i]==b[i])i++;Assert.Fail("differs at "+i+": "+a.Substring(Math.Max(0,i-150),Math.Min(300,a.Length-Math.Max(0,i-150)))+"  VS  "+b.Substring(Math.Max(0,i-150),Math.Min(300,b.Length-Math.Max(0,i-150))));}}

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
            c.FlushAiStats();string before=JsonUtility.ToJson(c);var snap=c.CaptureSaveSnapshot();
            // Everything the game does after the capture, while a thread would still be writing.
            p.rating+=5;p.attributes[0].value=1;p.positions[0]="XX";p.name="changed";c.world.rosterChanges.Clear();c.world.contracts.Clear();c.world.contracts.Add(new Employment{player="zz"});
            foreach(var f in c.world.fixtures){f.hg+=3;f.played=!f.played;}c.world.fixtures.RemoveRange(0,5);c.life.day+=40;c.life.messages.Clear();c.world.divisions[0].clubs.Add("new");c.AiAddLinesForTests(db,new[]{new PlayerMatchLine{id="p1",minutes=90,goals=9}},"c1",true);c.FlushAiStats();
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
        // ---- the hand-written copies must cover every field, including fields added later ----
        static readonly System.Reflection.BindingFlags Fl=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
        int seed;
        object Populate(Type t,int depth)
        {
            if(t==typeof(string))return "s"+(seed++);
            if(t==typeof(bool))return true;
            if(t.IsEnum)return Enum.GetValues(t).GetValue(Enum.GetValues(t).Length-1);
            if(t==typeof(float))return 1.5f+seed++;if(t==typeof(double))return 2.5+seed++;if(t==typeof(long))return 3000000000L+seed++;if(t==typeof(int))return 7+seed++;
            if(t.IsArray){var e=t.GetElementType();var a=Array.CreateInstance(e,2);for(int i=0;i<2;i++)a.SetValue(Populate(e,depth+1),i);return a;}
            if(t.IsGenericType&&t.GetGenericTypeDefinition()==typeof(List<>)){var l=(System.Collections.IList)Activator.CreateInstance(t);for(int i=0;i<2;i++)l.Add(Populate(t.GetGenericArguments()[0],depth+1));return l;}
            if(t.IsPrimitive)return Activator.CreateInstance(t);
            object o;try{o=Activator.CreateInstance(t,true);}catch(MissingMethodException){o=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(t);}if(depth>4)return o;
            foreach(var f in t.GetFields(Fl))if(!f.IsInitOnly&&!f.IsNotSerialized&&(f.IsPublic))f.SetValue(o,Populate(f.FieldType,depth+1));
            return o;
        }
        // True when the two graphs share a mutable object (a list, an array or a class instance).
        static bool Shares(object a,object b,int depth=0)
        {
            if(a==null||b==null||a is string||a.GetType().IsPrimitive||a.GetType().IsEnum||depth>6)return false;
            if(!a.GetType().IsValueType&&ReferenceEquals(a,b))return true;
            if(a is System.Collections.IList la&&b is System.Collections.IList lb){for(int i=0;i<la.Count&&i<lb.Count;i++)if(Shares(la[i],lb[i],depth+1))return true;return false;}
            foreach(var f in a.GetType().GetFields(Fl))if(!f.IsNotSerialized&&Shares(f.GetValue(a),f.GetValue(b),depth+1))return true;
            return false;
        }
        [TestCase(typeof(Employment))][TestCase(typeof(Fixture))][TestCase(typeof(PlayerStatLine))][TestCase(typeof(LoanContractConditions))][TestCase(typeof(MarketTerms))]
        public void HandWrittenSaveCopiesCoverEveryField(Type type)
        {
            var original=Populate(type,0);var copy=((ISaveCopy)original).SaveCopy();
            Assert.AreEqual(JsonUtility.ToJson(original),JsonUtility.ToJson(copy),type.Name+" copy lost a field");
            Assert.IsFalse(Shares(original,copy),type.Name+" copy shares a nested object with the live one: copy it in SaveCopy()");
        }
        [Test] public void PlayerCopyWithoutAttributesCoversEveryOtherField()
        {
            var p=(PlayerData)Populate(typeof(PlayerData),0);var copy=p.CopyWithoutAttributes();
            Assert.IsNull(copy.attributes);copy.attributes=p.attributes;
            Assert.AreEqual(JsonUtility.ToJson(p),JsonUtility.ToJson(copy));
            copy.attributes=null;Assert.IsFalse(Shares(p,copy));
        }
        [Test] public void EveryDataTypeOfTheCareerIsSavedOrDeliberatelySkipped()
        {
            // Walks the whole Career type graph: every public field Unity would serialize must be written by the binary format.
            var seen=new HashSet<Type>();var missing=new List<string>();
            void Walk(Type t){
                if(!seen.Add(t))return;
                var saved=new HashSet<string>(SaveFile.SavedFields(t));
                foreach(var f in t.GetFields(Fl)){
                    if(f.IsStatic||f.IsInitOnly||f.IsNotSerialized||!(f.IsPublic||f.GetCustomAttributes(false).Any(a=>a.GetType().Name=="SerializeField")))continue;
                    var ft=f.FieldType;var el=ft.IsArray?ft.GetElementType():ft.IsGenericType&&ft.GetGenericTypeDefinition()==typeof(List<>)?ft.GetGenericArguments()[0]:ft;
                    bool unitySerializes=ft.IsPrimitive||ft==typeof(string)||ft.IsEnum||ft.IsArray||ft.IsGenericType&&ft.GetGenericTypeDefinition()==typeof(List<>)||ft.IsValueType||ft.IsClass&&ft.IsSerializable;
                    if(unitySerializes&&!saved.Contains(f.Name)&&!SaveFile.IsWrittenApart(f))missing.Add(t.Name+"."+f.Name+" ("+ft.Name+")");
                    if(!el.IsPrimitive&&el!=typeof(string)&&!el.IsEnum&&el.IsClass&&el.IsSerializable&&!el.IsGenericType&&!el.IsAbstract)Walk(el);
                }
            }
            Walk(typeof(Career));
            Assert.AreEqual(0,missing.Count,"Not saved: "+string.Join(", ",missing));
        }
        // Every field of the career graph holds a non-default value: national team, reserves and U19 (club depth), match life, challenge,
        // save-slot related state... A field the format forgets would come back empty and differ here.
        [Test] public void CareerWithEveryFieldFilledRoundTrips()
        {
            var full=(Career)Populate(typeof(Career),0);
            var blank=new CareerWorld();foreach(var f in typeof(CareerWorld).GetFields().Where(f=>f.Name.StartsWith("compact")))f.SetValue(full.world,f.GetValue(blank)); // only the former JSON format used them
            full.world.rosterChanges.Add((PlayerData)Populate(typeof(PlayerData),0));
            var back=Read(Write(full.CaptureSaveSnapshot()),out _);
            AssertSame(full,back);
            Assert.IsNotNull(back.world.national);Assert.IsNotNull(back.world.matchLife);Assert.IsNotNull(back.challenge);
        }
        [Test] public void PlayedCareerWithDepthChallengeAndNationalStateRoundTrips()
        {
            Play(40);
            var depth=c.Depth();depth.year=2026;depth.results.Add((DepthResult)Populate(typeof(DepthResult),0));depth.stats.Add((DepthStat)Populate(typeof(DepthStat),0));depth.approaches.Add((ContractApproach)Populate(typeof(ContractApproach),0));
            c.challenge=(ChallengeState)Populate(typeof(ChallengeState),0);c.challenge.status="active";
            c.world.national=(NationalState)Populate(typeof(NationalState),0);c.world.matchLife=(MatchLifeState)Populate(typeof(MatchLifeState),0);
            AssertSame(c,RoundTrip(out _));
        }
        [Test] public void OptimizedPlayerWriterCoversEveryPlayerField()=>Assert.IsTrue(SaveFile.FastPlayerPath,"PlayerData changed: update PlayerFieldOrder and SaveWriter.Player in BinarySave.cs");
        [Test] public void BinarySaveIsMuchSmallerThanJson()
        {
            Play(10);var file=RoundTripFile();Assert.Less(file.Length,JsonUtility.ToJson(c).Length/4);
        }
    }
}
