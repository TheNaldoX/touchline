// Usage : dotnet run -c Release -- <open-data dir (open-players.json, thumbs/, efem/efem-players.json)> <Assets/Touchline dir>
// Fusionne les donnees ouvertes dans database.json, ecrit portraits.json et StreamingAssets/Portraits.
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Touchline.Core;
static class P
{
 static void Main(string[] a)
 {
  var opt=new JsonSerializerOptions{IncludeFields=true,DefaultIgnoreCondition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull};
  string data=Path.Combine(a[1],"Resources","Data"),dbPath=Path.Combine(data,"database.json");
  var text=File.ReadAllText(dbPath);var db=JsonSerializer.Deserialize<Database>(text,opt);
  var open=JsonSerializer.Deserialize<OpenDataFile>(File.ReadAllText(Path.Combine(a[0],"open-players.json")),opt);
  int before=db.players.Length;var rep=OpenDataImporter.Merge(db,open);
  var applied=new System.Collections.Generic.Dictionary<string,string>();
  string ef=Path.Combine(a[0],"efem","efem-players.json");
  if(File.Exists(ef))
  {
   var node=JsonNode.Parse(File.ReadAllText(ef))["players"].AsObject();var list=new System.Collections.Generic.List<(PlayerData p,EfemPlayer e,string efemId)>();
   foreach(var kv in node)
   {
    var p=db.Find(kv.Key);var v=kv.Value;var sc=v["scalars"];if(p==null||sc==null)continue;
    float F(JsonNode n,string k)=>n[k]!=null?(float)n[k].GetValue<double>():0f;
    var at=new System.Collections.Generic.List<AttributeValue>();
    foreach(var g in v["groups"].AsObject())foreach(var x in g.Value.AsObject())at.Add(new AttributeValue{key=x.Key,value=(float)x.Value.GetValue<double>()});
    list.Add((p,new EfemPlayer{id=p.id,ca=F(sc,"currentAbility"),pa=(F(sc,"maxPotentialAbility")+F(sc,"predictedPotentialAbility"))/2f,left=F(sc,"leftFoot"),right=F(sc,"rightFoot"),attrs=at.ToArray()},v["efemId"]?.ToString()));
   }
   double Sd(System.Collections.Generic.IEnumerable<double> x){var l=x.ToList();double m=l.Average();return Math.Sqrt(l.Average(t=>(t-m)*(t-m)));}
   var cas=list.Select(t=>(double)t.e.ca).ToList();var rs=list.Select(t=>(double)t.p.rating).ToList();
   Console.WriteLine($"EFEM fit (a reporter dans EfemRatings) : CaMean={cas.Average():F1} CaSd={Sd(cas):F1} RatingMean={rs.Average():F1} RatingSd={Sd(rs):F1} n={list.Count}");
   var before=list.ToDictionary(t=>t.p.id,t=>t.p.rating);
   foreach(var t in list)if(EfemRatings.Apply(t.p,t.e))applied[t.p.id]=t.efemId;
   Console.WriteLine($"EFEM appliques {applied.Count} / {list.Count}; ecart moyen de note {list.Where(t=>applied.ContainsKey(t.p.id)).Average(t=>t.p.rating-before[t.p.id]):F2}");
   File.WriteAllLines(Path.Combine(a[0],"efem-before-after.tsv"),list.Where(t=>applied.ContainsKey(t.p.id)).Select(t=>$"{t.p.id}\t{t.p.name}\t{t.p.team}\t{t.p.age}\t{before[t.p.id]}\t{t.p.rating}"));
  }
  var issues=OpenDataImporter.Validate(db);
  Console.WriteLine($"joueurs {before} -> {db.players.Length}, clubs {db.clubs.Length}, apparies {rep.matched}, ajoutes {rep.added}, photos {rep.photos}");
  foreach(var kv in rep.LeagueAverage.OrderByDescending(k=>k.Value))Console.WriteLine($"  {kv.Key} {kv.Value:F1}");
  Console.WriteLine($"controles : {issues.Count} problemes");foreach(var i in issues.Take(30))Console.WriteLine("  "+i);
  var root=JsonNode.Parse(text);
  root["players"]=JsonNode.Parse(JsonSerializer.Serialize(db.players,opt));
  root["provenance"]="Touchline : effectifs ESPN (identites), donnees ouvertes Wikidata (CC0) et Wikimedia Commons (licences libres) ; notes, potentiel, valeur et attributs produits par le modele ouvert Touchline v"+OpenDataRatings.ModelVersion+" (sans donnees EA, SoFIFA, Transfermarkt ni Football Manager).";
  File.WriteAllText(dbPath,root.ToJsonString(new JsonSerializerOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping}));
  var provPath=Path.Combine(data,"data-provenance.json");var prov=JsonNode.Parse(File.ReadAllText(provPath));var pa=prov["players"].AsArray();
  var have=pa.Select(n=>n["id"].ToString()).ToHashSet();
  foreach(var p in db.players.Where(p=>!have.Contains(p.id)))pa.Add(JsonNode.Parse(JsonSerializer.Serialize(new{id=p.id,baselineClub=p.team,identityUrl=p.source,rosterUrl="",rosterAsOf="",ratingProvider="Touchline",ratingEdition="modele ouvert v1",ratingUrl="https://github.com/TheNaldoX/touchline/blob/main/docs/open-data.md",ratingDate="2026-12-10",valueUrl="",valueDate="",referenceValue=0,salaryStatus="simulation",contractStatus="simulation"})));
  foreach(var n in pa)if(applied.TryGetValue(n["id"].ToString(),out var eid)){n["ratingProvider"]="EFEM.club";n["ratingEdition"]="FM27 (avec autorisation de l'auteur)";n["ratingUrl"]="https://efem.club/players/"+eid;n["ratingDate"]="2026-12-10";}
  File.WriteAllText(provPath,prov.ToJsonString(new JsonSerializerOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping}));
  string pdir=Path.Combine(a[1],"StreamingAssets","Portraits");if(Directory.Exists(pdir))Directory.Delete(pdir,true);Directory.CreateDirectory(pdir);
  var entries=OpenDataImporter.Photos.OrderBy(k=>k.Key,StringComparer.Ordinal).Select(k=>new{player=k.Key,file=k.Value.file,author=k.Value.author,license=k.Value.license}).ToList();
  foreach(var e in entries)File.Copy(Path.Combine(a[0],"thumbs",e.file),Path.Combine(pdir,e.file),true);
  File.WriteAllText(Path.Combine(data,"portraits.json"),JsonSerializer.Serialize(new{entries},new JsonSerializerOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping}));
 }
}
