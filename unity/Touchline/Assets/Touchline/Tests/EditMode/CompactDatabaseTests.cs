using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // La base compacte (database-compact.bytes) doit rester strictement identique a database.json (source de verite).
    // Regeneration : dotnet run -c Release --project tools/DbCompact (docs/DATABASE-FORMAT.md).
    public class CompactDatabaseTests
    {
        static string DataDir=>Path.Combine(Application.dataPath,"Touchline","Resources","Data");
        static string Json=>Path.Combine(DataDir,"database.json");
        static string Bin=>Path.Combine(DataDir,"database-compact.bytes");

        // Vrai sous le vrai JsonUtility d'Unity (sous-objet absent instancie), faux avec le JsonUtility simule de tools/CoreTests.
        static bool UnityConventions=>JsonUtility.FromJson<PlayerData>("{}").evidence!=null;

        [Test] public void CompactFileIsUpToDateWithTheJsonSource()
        {
            Assert.IsTrue(File.Exists(Bin),"database-compact.bytes absent : dotnet run -c Release --project tools/DbCompact");
            byte[] hash;using(var sha=SHA256.Create())using(var f=File.OpenRead(Json))hash=sha.ComputeHash(f);
            var decoded=CompactDatabase.Decode(File.ReadAllBytes(Bin),false);
            CollectionAssert.AreEqual(hash,decoded.sourceHash,"database-compact.bytes perime : dotnet run -c Release --project tools/DbCompact");
        }

        [Test] public void DecodedDatabaseIsIdenticalToTheJson()
        {
            var sw=Stopwatch.StartNew();var viaJson=JsonUtility.FromJson<Database>(File.ReadAllText(Json));double jsonMs=sw.Elapsed.TotalMilliseconds;
            var bytes=File.ReadAllBytes(Bin);sw.Restart();
            var d=CompactDatabase.Decode(bytes,UnityConventions);var viaBin=JsonUtility.FromJson<Database>(d.restJson);viaBin.players=d.players;double binMs=sw.Elapsed.TotalMilliseconds;
            TestContext.WriteLine("chargement base : json "+jsonMs.ToString("F0")+" ms, compact "+binMs.ToString("F0")+" ms ; "+viaBin.players.Length+" joueurs");
            Assert.Greater(viaJson.players.Length,28000);
            var diff=Compare(viaJson,viaBin,"db",0);
            Assert.IsNull(diff,"base compacte differente du JSON : "+diff);
        }

        [Test] public void UnityDefaultsModeMatchesUnityJsonUtilityConventions()
        {
            // JsonUtility d'Unity donne "" aux chaines absentes, un tableau vide aux tableaux absents et instancie les sous-objets.
            var raw=JsonUtility.FromJson<Database>(File.ReadAllText(Json));
            var d=CompactDatabase.Decode(File.ReadAllBytes(Bin),true);
            Assert.AreEqual(raw.players.Length,d.players.Length);
            for(int i=0;i<raw.players.Length;i++)
            {
                var a=raw.players[i];Normalize(a);var diff=Compare(a,d.players[i],"players["+i+"]",0);
                if(diff!=null)Assert.Fail(diff);
            }
        }

        [Test] public void EncodeDecodeRoundTripKeepsEdgeValues()
        {
            var p=new PlayerData{id="x",name="Zoë 日本",team=null,position="GK",positions=new string[0],age=-3,value=long.MaxValue,wage=-5,rating=-0f,potential=float.NaN,fitness=1.0000001f,
                attributes=new[]{new AttributeValue{key="a",value=254},new AttributeValue{key="b",value=255},new AttributeValue{key="c",value=-0f},new AttributeValue{key="a",value=70.5f}},evidence=new PlayerIdentityEvidence{birthDate="2000-01-01"}};
            var q=new PlayerData{id="y"};
            var d=CompactDatabase.Decode(CompactDatabase.Encode(new[]{p,q},"{\"schema\":1}",new byte[CompactDatabase.HashLength]),false);
            Assert.AreEqual("{\"schema\":1}",d.restJson);
            Assert.IsNull(Compare(p,d.players[0],"p",0));Assert.IsNull(Compare(q,d.players[1],"q",0));
        }

        [Test] public void PlayerDataSerializedFieldsAreAllCoveredByTheCodec()
        {
            // Un champ ajoute a PlayerData doit etre ajoute a CompactDatabase (puis le fichier regenere).
            var expected="id,name,team,position,nationality,preferredFoot,photo,source,assessment,salarySource,valueSource,rosterSource,rosterAsOf,surname,givenNames,birthDate,evidence,positions,positionLevels,age,number,unavailableDays,heightCm,weightKg,physiqueSource,tmId,contractUntil,caps,capGoals,injuryProneness,development,performanceModifier,rating,potential,fitness,morale,value,wage,attributes".Split(',').OrderBy(x=>x);
            var actual=typeof(PlayerData).GetFields(BindingFlags.Public|BindingFlags.Instance).Where(f=>!f.IsNotSerialized).Select(f=>f.Name).OrderBy(x=>x);
            CollectionAssert.AreEqual(expected,actual);
        }

        static void Normalize(PlayerData p)
        {
            foreach(var f in typeof(PlayerData).GetFields(BindingFlags.Public|BindingFlags.Instance))if(f.FieldType==typeof(string)&&f.GetValue(p)==null)f.SetValue(p,"");
            p.evidence=p.evidence??new PlayerIdentityEvidence();p.evidence.birthDate=p.evidence.birthDate??"";
            p.positions=p.positions??new string[0];p.attributes=p.attributes??new AttributeValue[0];
            foreach(var a in p.attributes)a.key=a.key??"";
        }

        // Comparaison profonde des champs serialises ; renvoie la premiere difference ou null. Flottants compares bit a bit.
        static string Compare(object a,object b,string path,int depth)
        {
            if(a==null||b==null)return a==null&&b==null?null:path+" : "+(a==null?"null":"valeur")+" != "+(b==null?"null":"valeur");
            var t=a.GetType();if(t!=b.GetType())return path+" : types differents";
            if(t==typeof(string))return (string)a==(string)b?null:path+" : '"+a+"' != '"+b+"'";
            if(t==typeof(float))return BitConverter.SingleToInt32Bits((float)a)==BitConverter.SingleToInt32Bits((float)b)?null:path+" : "+a+" != "+b;
            if(t.IsPrimitive||t.IsEnum)return a.Equals(b)?null:path+" : "+a+" != "+b;
            if(a is IList la)
            {
                var lb=(IList)b;if(la.Count!=lb.Count)return path+" : taille "+la.Count+" != "+lb.Count;
                for(int i=0;i<la.Count;i++){var d=Compare(la[i],lb[i],path+"["+i+"]",depth+1);if(d!=null)return d;}
                return null;
            }
            if(depth>8)return null;
            foreach(var f in t.GetFields(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance))
            {
                if(f.IsNotSerialized||(!f.IsPublic&&!f.IsDefined(typeof(SerializeField),false)))continue;
                var d=Compare(f.GetValue(a),f.GetValue(b),path+"."+f.Name,depth+1);if(d!=null)return d;
            }
            return null;
        }
    }
}
