// Usage : dotnet run -c Release -- <open-data dir (open-players.json, thumbs/)> <Assets/Touchline dir>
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
  var issues=OpenDataImporter.Validate(db);
  Console.WriteLine($"joueurs {before} -> {db.players.Length}, clubs {db.clubs.Length}, apparies {rep.matched}, ajoutes {rep.added}, photos {rep.photos}");
  foreach(var kv in rep.LeagueAverage.OrderByDescending(k=>k.Value))Console.WriteLine($"  {kv.Key} {kv.Value:F1}");
  Console.WriteLine($"controles : {issues.Count} problemes");foreach(var i in issues.Take(30))Console.WriteLine("  "+i);
  var root=JsonNode.Parse(text);
  root["players"]=JsonNode.Parse(JsonSerializer.Serialize(db.players,opt));
  root["provenance"]="Touchline : effectifs ESPN (identites), donnees ouvertes Wikidata (CC0) et Wikimedia Commons (licences libres) ; notes, potentiel, valeur et attributs produits par le modele ouvert Touchline v"+OpenDataRatings.ModelVersion+" (sans donnees EA, SoFIFA, Transfermarkt ni Football Manager).";
  File.WriteAllText(dbPath,root.ToJsonString(new JsonSerializerOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping}));
  string pdir=Path.Combine(a[1],"StreamingAssets","Portraits");if(Directory.Exists(pdir))Directory.Delete(pdir,true);Directory.CreateDirectory(pdir);
  var entries=OpenDataImporter.Photos.OrderBy(k=>k.Key,StringComparer.Ordinal).Select(k=>new{player=k.Key,file=k.Value.file,author=k.Value.author,license=k.Value.license}).ToList();
  foreach(var e in entries)File.Copy(Path.Combine(a[0],"thumbs",e.file),Path.Combine(pdir,e.file),true);
  File.WriteAllText(Path.Combine(data,"portraits.json"),JsonSerializer.Serialize(new{entries},new JsonSerializerOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping}));
 }
}
