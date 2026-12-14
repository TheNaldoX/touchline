// Usage : dotnet run -c Release -- <Assets/Touchline> <wikipedia-squads.json> <rapport.md> [date du releve AAAA-MM-JJ] [resolved.json] [resolved2.json]
// 4e passe : dotnet run -c Release -- <Assets/Touchline> <wikipedia-squads.json> <rapport-passe4.md> --cross-check <date> <unresolved-players.json> [resolved.json] [resolved2.json]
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
        if(a.Length>5&&a[3]=="--cross-check"){CrossCheck(a,opt);return;}
        string data=Path.Combine(a[0],"Resources","Data"),dbPath=Path.Combine(data,"database.json"),provPath=Path.Combine(data,"data-provenance.json");
        var text=File.ReadAllText(dbPath);var db=JsonSerializer.Deserialize<Database>(text,opt);
        var file=JsonSerializer.Deserialize<WikiSquadFile>(File.ReadAllText(a[1]),opt);
        string asOf=a.Length>3?a[3]:file.fetchedAt;
        var before=db.players.ToDictionary(p=>p.id,p=>p.team);
        var rep=SquadSync.Apply(db,file,asOf);
        var absents=AbsentResolver.Collect(rep,db);
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(a[2])),"absent-players.json"),JsonSerializer.Serialize(absents,new JsonSerializerOptions{WriteIndented=false,IncludeFields=true,Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping}));
        var jopt=new JsonSerializerOptions{WriteIndented=false,IncludeFields=true,Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping};
        string reports=Path.GetDirectoryName(Path.GetFullPath(a[2]));
        if(a.Length>4&&File.Exists(a[4]))
        {
            var res=JsonSerializer.Deserialize<Dictionary<string,ResolvedPlayer>>(File.ReadAllText(a[4]),opt);
            if(a.Length>5&&File.Exists(a[5]))foreach(var kv in JsonSerializer.Deserialize<Dictionary<string,ResolvedPlayer>>(File.ReadAllText(a[5]),opt))if(kv.Value.status=="found")res[kv.Key]=kv.Value;
            AbsentResolver.Apply(db,rep,res);
            File.WriteAllText(Path.Combine(reports,"unresolved-players.json"),JsonSerializer.Serialize(rep.unresolvedPlayers,jopt));
        }
        // Identifiants d'avant l'import EA rendus a des joueurs crees (Reports/restore-ids.json : {"wp-...":{"id":"...","source":"..."}}).
        var restoreIds=new Dictionary<string,(string id,string source)>();
        string restorePath=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(a[2])),"restore-ids.json");
        if(File.Exists(restorePath))foreach(var kv in JsonSerializer.Deserialize<Dictionary<string,Dictionary<string,string>>>(File.ReadAllText(restorePath)))
        {
            var pl=db.players.FirstOrDefault(x=>x.id==kv.Key);if(pl==null||db.players.Any(x=>x.id==kv.Value["id"]))continue;
            restoreIds[kv.Key]=(kv.Value["id"],kv.Value["source"]);pl.id=kv.Value["id"];pl.source=kv.Value["source"];
            foreach(var l in db.initialLoans??new InitialLoan[0])if(l.player==kv.Key)l.player=kv.Value["id"];
        }
        if(restoreIds.Count>0)db.players=db.players.OrderBy(x=>x.id,StringComparer.Ordinal).ToArray();
        var issues=OpenDataImporter.Validate(db);
        var enc=new JsonSerializerOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping};
        var root=JsonNode.Parse(text);
        root["players"]=JsonNode.Parse(JsonSerializer.Serialize(db.players,opt));
        root["initialLoans"]=JsonNode.Parse(JsonSerializer.Serialize(db.initialLoans??new InitialLoan[0],opt));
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
        foreach(var n in pa)if(restoreIds.TryGetValue(n["id"].ToString(),out var ri)){n["id"]=ri.id;n["identityUrl"]=ri.source;}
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
        // Joueurs crees hors des clubs relus (pretes vers un club non lu) : entree minimale pour que chaque joueur embarque ait sa provenance.
        foreach(var p in db.players.Where(p=>!haveP.ContainsKey(p.id)))
        {
            var n=new JsonObject{["id"]=p.id,["baselineClub"]=p.team,["identityUrl"]=p.source??"",["rosterUrl"]="",["rosterAsOf"]=asOf,["ratingProvider"]="Touchline",["ratingEdition"]="Modèle ouvert v"+OpenDataRatings.ModelVersion,["ratingUrl"]="",["ratingDate"]=asOf,["valueUrl"]="",["valueDate"]="",["referenceValue"]=0,["salaryStatus"]="simulation",["contractStatus"]="simulation"};
            pa.Add(n);haveP[p.id]=n;
        }
        File.WriteAllText(provPath,prov.ToJsonString(enc));
        // Rapport
        var sb=new StringBuilder();
        sb.AppendLine("# Mise à jour des effectifs (Wikipédia)").AppendLine();
        sb.AppendLine($"Source : {file.source} ; relevé du {asOf} ; licence {file.license}. Clubs lus : {rep.clubs.Count(c=>!c.skipped)} ; clubs ignorés : {rep.clubs.Count(c=>c.skipped)}.");
        foreach(var c in rep.clubs.Where(c=>c.skipped))sb.AppendLine($"- ignoré : {c.clubName} ({c.wikiTitle}) : {c.skipReason}");
        sb.AppendLine($"Prêts initiaux : {db.initialLoans?.Length??0}. Joueurs résolus via Wikidata/Wikipédia : {rep.resolvedMoved.Count} déplacés, {rep.resolvedKept.Count} confirmés, {rep.abroad.Count} à l'étranger (retirés), {rep.retired.Count} retraités, {rep.unresolved.Count} non résolus.");
        sb.AppendLine($"Prêtés absents de la base, créés au club d'accueil : {rep.loanCreatedIds.Count}. Absents résolus : {rep.resolvedMoved.Count+rep.resolvedKept.Count+rep.abroad.Count+rep.retired.Count} sur {rep.resolvedMoved.Count+rep.resolvedKept.Count+rep.abroad.Count+rep.retired.Count+rep.unresolved.Count}.");
        sb.AppendLine($"Joueurs : {rep.clubs.Sum(c=>c.added.Count)} ajoutés, {rep.clubs.Sum(c=>c.absent.Count)} absents de la liste (conservés), {rep.clubs.Sum(c=>c.movedIn.Count)} déplacés entre clubs du jeu.").AppendLine();
        var om=rep.clubs.FirstOrDefault(c=>c.clubId=="176");
        if(om!=null)
        {
            sb.AppendLine("## Olympique de Marseille").AppendLine();
            sb.AppendLine($"Effectif : {om.before} -> {om.after}. Source : {om.wikiTitle}.");
            sb.AppendLine("- Arrivées (déplacés depuis un autre club du jeu) : "+(om.movedIn.Count==0?"aucune":string.Join(", ",om.movedIn)));
            sb.AppendLine("- Ajoutés (absents de la base) : "+(om.added.Count==0?"aucun":string.Join(", ",om.added)));
            sb.AppendLine("- Départs vers un club du jeu : "+(om.movedOut.Count==0?"aucun":string.Join(", ",om.movedOut)));
            sb.AppendLine("- Absents de la liste Wikipédia (conservés, à vérifier) : "+(om.absent.Count==0?"aucun":string.Join(", ",om.absent)));
            sb.AppendLine("- Effectif complet : "+string.Join(", ",db.players.Where(p=>p.team=="176").OrderBy(p=>p.position).ThenBy(p=>p.number).Select(p=>p.name+" ("+p.number+")"))).AppendLine();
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
        sb.AppendLine().AppendLine("## Prêts").AppendLine();
        foreach(var c in rep.clubs.Where(c=>c.loansOut.Count+c.loansIn.Count>0).OrderBy(c=>c.clubName,StringComparer.Ordinal))sb.AppendLine("- "+c.clubName+" : prêtés "+string.Join(", ",c.loansOut)+(c.loansIn.Count>0?" ; reçus "+string.Join(", ",c.loansIn):""));
        sb.AppendLine().AppendLine("## Joueurs à l'étranger (retirés du jeu)").AppendLine();foreach(var x in rep.abroad)sb.AppendLine("- "+x);
        sb.AppendLine().AppendLine("## Retraités").AppendLine();foreach(var x in rep.retired)sb.AppendLine("- "+x);
        sb.AppendLine().AppendLine("## Non résolus (conservés dans leur club)").AppendLine();foreach(var g in rep.unresolved.GroupBy(x=>x.Split(" : ")[0]).OrderBy(g=>g.Key,StringComparer.Ordinal))sb.AppendLine("- "+g.Key+" : "+string.Join(", ",g.Select(x=>x.Substring(g.Key.Length+3))));
        sb.AppendLine().AppendLine("## Clubs Wikipédia sans club du jeu").AppendLine();foreach(var x in rep.unmatchedWikiClubs)sb.AppendLine("- "+x);
        sb.AppendLine().AppendLine("## Clubs du jeu sans page Wikipédia lue").AppendLine();foreach(var x in rep.unmatchedGameClubs)sb.AppendLine("- "+x);
        sb.AppendLine().AppendLine("## Problèmes de récupération").AppendLine();foreach(var x in file.problems??new string[0])sb.AppendLine("- "+x);
        sb.AppendLine().AppendLine("## Contrôles de cohérence ("+issues.Count+")").AppendLine();foreach(var x in issues.Take(60))sb.AppendLine("- "+x);
        File.WriteAllText(a[2],sb.ToString());
        Console.WriteLine(sb.ToString().Split('\n').Take(14).Aggregate("",(s,l)=>s+l+"\n"));
    }

    // 4e passe : absents non resolus cherches dans toutes les listes lues (toutes langues) ; base et provenance mises a jour, rapport et restants ecrits.
    static void CrossCheck(string[] a,JsonSerializerOptions opt)
    {
        string data=Path.Combine(a[0],"Resources","Data"),dbPath=Path.Combine(data,"database.json"),provPath=Path.Combine(data,"data-provenance.json"),asOf=a[4];
        var text=File.ReadAllText(dbPath);var db=JsonSerializer.Deserialize<Database>(text,opt);
        var file=JsonSerializer.Deserialize<WikiSquadFile>(File.ReadAllText(a[1]),opt);
        var abs=JsonSerializer.Deserialize<List<AbsentPlayer>>(File.ReadAllText(a[5]),opt);
        var res=new Dictionary<string,ResolvedPlayer>();
        for(int i=6;i<a.Length;i++)if(File.Exists(a[i]))foreach(var kv in JsonSerializer.Deserialize<Dictionary<string,ResolvedPlayer>>(File.ReadAllText(a[i]),opt))if(kv.Value.status=="found"||!res.ContainsKey(kv.Key))res[kv.Key]=kv.Value;
        var before=db.players.ToDictionary(p=>p.id,p=>p.team);
        string manPath=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(a[2])),"manual-resolved.json");
        var manual=File.Exists(manPath)?JsonSerializer.Deserialize<Dictionary<string,SquadSync.ManualResolution>>(File.ReadAllText(manPath),opt):null;
        var rep=SquadSync.CrossCheckAbsents(db,file,abs,res,asOf,manual);
        var enc=new JsonSerializerOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping};
        var jopt=new JsonSerializerOptions{WriteIndented=false,IncludeFields=true,Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping};
        var root=JsonNode.Parse(text);
        root["players"]=JsonNode.Parse(JsonSerializer.Serialize(db.players,opt));
        root["initialLoans"]=JsonNode.Parse(JsonSerializer.Serialize(db.initialLoans??new InitialLoan[0],opt));
        File.WriteAllText(dbPath,root.ToJsonString(enc));
        // Provenance : doublons fusionnes retires ; joueurs deplaces : club de reference et date du releve.
        var prov=JsonNode.Parse(File.ReadAllText(provPath));var pa=prov["players"].AsArray();var removed=new HashSet<string>(rep.removedIds);
        for(int i=pa.Count-1;i>=0;i--)if(removed.Contains(pa[i]["id"].ToString()))pa.RemoveAt(i);
        var teams=db.players.ToDictionary(p=>p.id,p=>p.team);
        foreach(var n in pa){var id=n["id"].ToString();if(teams.TryGetValue(id,out var t)&&before.TryGetValue(id,out var b)&&t!=b){n["baselineClub"]=t;n["rosterAsOf"]=asOf;}}
        File.WriteAllText(provPath,prov.ToJsonString(enc));
        File.WriteAllText(a[5],JsonSerializer.Serialize(rep.remaining,jopt));
        var sb=new StringBuilder();
        sb.AppendLine("# Effectifs, 4e passe : absents recherchés dans toutes les listes lues").AppendLine();
        sb.AppendLine($"Relevé du {asOf}. Entrée : {abs.Count} absents non résolus. Confirmés : {rep.confirmed.Count} (dont {rep.merged.Count} doublons fusionnés) ; déplacés : {rep.moved.Count} ; retirés : {rep.removed.Count} ; restants : {rep.remaining.Count} ; conflits signalés : {rep.conflicts.Count}.").AppendLine();
        void Sec(string t,IEnumerable<string> l){sb.AppendLine("## "+t).AppendLine();foreach(var x in l)sb.AppendLine("- "+x);sb.AppendLine();}
        Sec("Confirmés (présents dans une autre liste du même club)",rep.confirmed);Sec("Doublons fusionnés (joueur existant conservé)",rep.merged);Sec("Déplacés",rep.moved);Sec("Retirés (hors des clubs du jeu, vérifiés)",rep.removed);Sec("Conflits",rep.conflicts);
        Sec("Restants (conservés dans leur club)",rep.remaining.Select(x=>x.clubName+" : "+x.name+" ("+x.birthDate+", "+x.reason+")"));
        var issues=OpenDataImporter.Validate(db);Sec("Contrôles de cohérence ("+issues.Count+")",issues.Take(40));
        File.WriteAllText(a[2],sb.ToString());
        Console.WriteLine(sb.ToString().Split('\n').Take(4).Aggregate("",(s,l)=>s+l+"\n"));
    }
}
