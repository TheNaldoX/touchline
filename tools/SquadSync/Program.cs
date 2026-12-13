// Usage : dotnet run -c Release -- <Assets/Touchline> <wikipedia-squads.json> <rapport.md> [date du releve AAAA-MM-JJ]
// A lancer APRES tools/DbImport (run.sh) : met a jour les effectifs depuis Wikipedia (CC BY-SA 4.0), voir docs/open-data.md.
// Deterministe : memes entrees, memes sorties. Ne touche ni aux clubs ni aux championnats.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Touchline.Core;

static class P
{
    const string Attribution="Effectifs actuels : Wikipédia (CC BY-SA 4.0), relevé du ";
    static void Main(string[] a)
    {
        var opt=new JsonSerializerOptions{IncludeFields=true,DefaultIgnoreCondition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull};
        string data=Path.Combine(a[0],"Resources","Data"),dbPath=Path.Combine(data,"database.json"),provPath=Path.Combine(data,"data-provenance.json");
        var text=File.ReadAllText(dbPath);var db=JsonSerializer.Deserialize<Database>(text,opt);
        var file=JsonSerializer.Deserialize<WikiSquadFile>(File.ReadAllText(a[1]),opt);
        string asOf=a.Length>3?a[3]:file.fetchedAt;
        var before=db.players.ToDictionary(p=>p.id,p=>p.team);
        var rep=SquadSync.Apply(db,file,asOf);
        var issues=OpenDataImporter.Validate(db);
        var enc=new JsonSerializerOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping};
        var root=JsonNode.Parse(text);
        root["players"]=JsonNode.Parse(JsonSerializer.Serialize(db.players,opt));
        string prov0=root["provenance"]?.ToString()??"";int cut=prov0.IndexOf(" "+Attribution,StringComparison.Ordinal);if(cut>=0)prov0=prov0.Substring(0,cut);
        if(!prov0.EndsWith("."))prov0+=".";
        root["provenance"]=prov0+" "+Attribution+asOf+" (clubs lus : "+rep.clubs.Count(c=>!c.skipped)+").";
        File.WriteAllText(dbPath,root.ToJsonString(enc));
        // Provenance : date et lien de releve par club et par joueur relu ; entrees des joueurs crees ; retrait des joueurs supprimes.
        var prov=JsonNode.Parse(File.ReadAllText(provPath));var pa=prov["players"].AsArray();var pc=prov["clubs"].AsArray();
        var wikiByClub=SquadSync.MatchClubs(db,file.clubs).ToDictionary(kv=>kv.Value.id,kv=>kv.Key);
        string Url(WikiClub w)=>"https://en.wikipedia.org/w/index.php?title="+Uri.EscapeDataString(w.title.Replace(' ','_'))+"&oldid="+w.revid;
        string Day(WikiClub w)=>!string.IsNullOrEmpty(w.timestamp)&&w.timestamp.Length>=10?w.timestamp.Substring(0,10):asOf;
        var removed=new HashSet<string>(rep.removedIds);
        for(int i=pa.Count-1;i>=0;i--)if(removed.Contains(pa[i]["id"].ToString()))pa.RemoveAt(i);
        var haveP=pa.ToDictionary(n=>n["id"].ToString());
        foreach(var cr in rep.clubs.Where(c=>!c.skipped))
        {
            var w=wikiByClub[cr.clubId];
            var cn=pc.FirstOrDefault(x=>x["id"].ToString()==cr.clubId);if(cn!=null){cn["rosterUrl"]=Url(w);cn["rosterAsOf"]=Day(w);}
            foreach(var p in db.players.Where(p=>p.team==cr.clubId&&p.rosterSource==SquadSync.RosterSourceLabel))
            {
                if(!haveP.TryGetValue(p.id,out var n))
                {
                    n=new JsonObject{["id"]=p.id,["baselineClub"]=p.team,["identityUrl"]=p.source??"",["rosterUrl"]="",["rosterAsOf"]="",["ratingProvider"]="Touchline",["ratingEdition"]="Modèle ouvert v"+OpenDataRatings.ModelVersion,["ratingUrl"]="",["ratingDate"]=asOf,["valueUrl"]="",["valueDate"]="",["referenceValue"]=0,["salaryStatus"]="simulation",["contractStatus"]="simulation"};
                    pa.Add(n);haveP[p.id]=n;
                }
                n["rosterUrl"]=Url(w);n["rosterAsOf"]=Day(w);
            }
        }
        File.WriteAllText(provPath,prov.ToJsonString(enc));
        // Rapport
        var sb=new StringBuilder();
        sb.AppendLine("# Mise à jour des effectifs (Wikipédia)").AppendLine();
        sb.AppendLine($"Source : {file.source} ; relevé du {asOf} ; licence {file.license}. Clubs lus : {rep.clubs.Count(c=>!c.skipped)} ; clubs ignorés : {rep.clubs.Count(c=>c.skipped)}.");
        foreach(var c in rep.clubs.Where(c=>c.skipped))sb.AppendLine($"- ignoré : {c.clubName} ({c.wikiTitle}) : {c.skipReason}");
        sb.AppendLine($"Joueurs : {rep.clubs.Sum(c=>c.added.Count)} ajoutés, {rep.clubs.Sum(c=>c.absent.Count)} absents de la liste (conservés), {rep.clubs.Sum(c=>c.movedIn.Count)} déplacés entre clubs du jeu.").AppendLine();
        var om=rep.clubs.FirstOrDefault(c=>c.clubId=="176");
        if(om!=null)
        {
            sb.AppendLine("## Olympique de Marseille").AppendLine();
            sb.AppendLine($"Effectif : {om.before} -> {om.after}. Source : {om.wikiTitle}.");
            sb.AppendLine("- Arrivées (déplacés depuis un autre club du jeu) : "+(om.movedIn.Count==0?"aucune":string.Join(", ",om.movedIn)));
            sb.AppendLine("- Ajoutés (absents de la base) : "+(om.added.Count==0?"aucun":string.Join(", ",om.added)));
            sb.AppendLine("- Départs vers un club du jeu : "+(om.movedOut.Count==0?"aucun":string.Join(", ",om.movedOut)));
            sb.AppendLine("- Absents de la liste Wikipédia (conservés, à vérifier) : "+(om.absent.Count==0?"aucun":string.Join(", ",om.absent))).AppendLine();
        }
        sb.AppendLine("## Par club").AppendLine().AppendLine("| Club | Avant | Après | Ajoutés | Absents | Arrivées | Départs | Non appariés |").AppendLine("|---|---|---|---|---|---|---|---|");
        foreach(var c in rep.clubs.OrderBy(c=>c.clubName,StringComparer.Ordinal))
            sb.AppendLine(c.skipped?$"| {c.clubName} | {c.before} | {c.after} | ignoré : {c.skipReason} | | | | |":$"| {c.clubName} | {c.before} | {c.after} | {c.added.Count} | {c.absent.Count} | {c.movedIn.Count} | {c.movedOut.Count} | {c.unmatched.Count} |");
        sb.AppendLine().AppendLine("## Détail par club").AppendLine();
        foreach(var c in rep.clubs.Where(c=>!c.skipped).OrderBy(c=>c.clubName,StringComparer.Ordinal))
        {
            sb.AppendLine($"### {c.clubName} ({c.wikiTitle}) {c.before} -> {c.after}");
            if(c.added.Count>0)sb.AppendLine("- ajoutés : "+string.Join(", ",c.added));
            if(c.absent.Count>0)sb.AppendLine("- absents de la liste (conservés) : "+string.Join(", ",c.absent));
            if(c.movedIn.Count>0)sb.AppendLine("- arrivées : "+string.Join(", ",c.movedIn));
            if(c.movedOut.Count>0)sb.AppendLine("- départs : "+string.Join(", ",c.movedOut));
            var un=c.unmatched.Where(u=>!u.EndsWith("(créé)")).ToList();if(un.Count>0)sb.AppendLine("- non ajoutés (prêtés hors du club) : "+string.Join(", ",un));
        }
        sb.AppendLine().AppendLine("## Clubs Wikipédia sans club du jeu").AppendLine();foreach(var x in rep.unmatchedWikiClubs)sb.AppendLine("- "+x);
        sb.AppendLine().AppendLine("## Clubs du jeu sans page Wikipédia lue").AppendLine();foreach(var x in rep.unmatchedGameClubs)sb.AppendLine("- "+x);
        sb.AppendLine().AppendLine("## Problèmes de récupération").AppendLine();foreach(var x in file.problems??new string[0])sb.AppendLine("- "+x);
        sb.AppendLine().AppendLine("## Contrôles de cohérence ("+issues.Count+")").AppendLine();foreach(var x in issues.Take(60))sb.AppendLine("- "+x);
        File.WriteAllText(a[2],sb.ToString());
        Console.WriteLine(sb.ToString().Split('\n').Take(14).Aggregate("",(s,l)=>s+l+"\n"));
    }
}
