using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Effectifs de la base : cohérence générale et corrections issues de l'audit Wikidata (tools/SquadSync/Reports/squad-audit-applied.json).
    public sealed class SquadAuditTests
    {
        [Serializable] sealed class Applied { public string id,team; }
        [Serializable] sealed class AppliedFile { public string asOf;public Applied[] applied; }
        static Database Load()=>JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);
        [Test] public void NoDuplicatePlayersAndEveryPlayerBelongsToAKnownTeam()
        {
            var db=Load();var ids=db.players.Select(p=>p.id).ToList();Assert.AreEqual(ids.Count,ids.Distinct().Count(),"identifiants dupliques");
            var clubs=new System.Collections.Generic.HashSet<string>(db.clubs.Select(c=>c.id));
            var orphans=db.players.Where(p=>!clubs.Contains(p.team)&&p.team!="free"&&p.team!="retired"&&!(p.team??"").StartsWith("academy-")).Select(p=>p.name+" ("+p.team+")").Take(10).ToList();
            Assert.IsEmpty(orphans,string.Join(", ",orphans));
        }
        [Test] public void SquadSizesStayPlausible()
        {
            var db=Load();foreach(var club in db.clubs.Where(c=>!c.reserve)){int n=db.players.Count(p=>p.team==club.id);Assert.LessOrEqual(n,60,club.name+" : effectif trop grand ("+n+")");}
        }
        [Test] public void AuditCorrectionsAreStillApplied()
        {
            string path=Path.GetFullPath(Path.Combine(Application.dataPath,"..","..","..","tools","SquadSync","Reports","squad-audit-applied.json"));
            if(!File.Exists(path))Assert.Pass("Aucun audit appliqué dans cette base.");
            var file=JsonUtility.FromJson<AppliedFile>(File.ReadAllText(path));var db=Load();var byId=db.players.ToDictionary(p=>p.id);
            var regressions=file.applied.Where(a=>byId.TryGetValue(a.id,out var p)&&p.team!=a.team).Select(a=>byId[a.id].name+" : "+byId[a.id].team+" au lieu de "+a.team).Take(10).ToList();
            Assert.IsEmpty(regressions,string.Join("; ",regressions));
        }
    }
}
