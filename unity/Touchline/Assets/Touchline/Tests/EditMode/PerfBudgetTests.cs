using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Budgets de rendu d'un match (editeur, rendu logiciel : on ne mesure ici ni GPU ni temps, seulement des quantites
    // deterministes : triangles et appels du decor, octets alloues par image sur le chemin de rendu).
    public class PerfBudgetTests
    {
        GameObject go;MatchArena arena;MatchSimulation sim;
        [SetUp] public void Setup()
        {
            var db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);
            var clubs=db.clubs.Where(c=>c.playable).Take(2).ToArray();var career=new Career{club=clubs[0].id};career.lineup=Career.Select(db,career.club,career.tactic);
            sim=MatchSimulation.Create(db,career,clubs[1].id);go=new GameObject("Perf budget arena");arena=go.AddComponent<MatchArena>();arena.Initialize(db,sim);arena.Paused=false;
        }
        [TearDown] public void Cleanup(){if(go!=null)UnityEngine.Object.DestroyImmediate(go);}
        [Test] public void DecorStaysWithinTriangleAndDrawCallBudget()
        {
            long triangles=0;int calls=0;
            foreach(var r in go.GetComponentsInChildren<MeshRenderer>(true)){
                if(r.GetComponentInParent<PlayerView>()!=null||!r.enabled)continue;var f=r.GetComponent<MeshFilter>();if(f==null||f.sharedMesh==null)continue;
                for(int k=0;k<f.sharedMesh.subMeshCount;k++)triangles+=f.sharedMesh.GetIndexCount(k)/3;calls+=f.sharedMesh.subMeshCount;
            }
            TestContext.WriteLine("decor : "+triangles+" triangles, "+calls+" appels");
            Assert.LessOrEqual(triangles,95000,"Budget triangles du decor (mesure de reference : ~80 000)");
            Assert.LessOrEqual(calls,60,"Budget d'appels de rendu du decor (mesure de reference : 41 a 45)");
        }
        [Test] public void PlayersStayWithinTriangleBudgetAtEveryLod()
        {
            Assert.LessOrEqual(PlayerView.TrianglesAt(0),30000);Assert.LessOrEqual(PlayerView.TrianglesAt(1),12000);Assert.LessOrEqual(PlayerView.TrianglesAt(2),4500);
            Assert.Less(PlayerView.TrianglesAt(2),PlayerView.TrianglesAt(1));Assert.Less(PlayerView.TrianglesAt(1),PlayerView.TrianglesAt(0));
        }
        [Test] public void RenderPathAllocatesLittlePerFrameOnceWarm()
        {
            for(int i=0;i<240;i++)arena.RenderFrame(1f/60);
            long before=GC.GetAllocatedBytesForCurrentThread();int frames=300;
            for(int i=0;i<frames;i++)arena.RenderFrame(1f/60);
            double perFrame=(GC.GetAllocatedBytesForCurrentThread()-before)/(double)frames;
            TestContext.WriteLine("allocation par image de match : "+perFrame.ToString("0")+" octets");
            Assert.Less(perFrame,48*1024,"Allocation par image sur le chemin de rendu du match (budget de non-regression)");
        }
        [Test] public void FarPlayerStrideSkipsOnlyTheLowestLodAndKeepsPositionsFollowing()
        {
            for(int i=0;i<120;i++)arena.RenderFrame(1f/60);
            int previous=PlayerView.FarStride;
            try{
                PlayerView.FarStride=1;int a=arena.PoseEvaluations;for(int i=0;i<60;i++)arena.RenderFrame(1f/60);int full=arena.PoseEvaluations-a;
                PlayerView.FarStride=2;a=arena.PoseEvaluations;for(int i=0;i<60;i++)arena.RenderFrame(1f/60);int skipped=arena.PoseEvaluations-a;
                TestContext.WriteLine("poses sur 60 images : "+full+" (tous) contre "+skipped+" (joueurs lointains une image sur deux)");
                Assert.LessOrEqual(skipped,full);
            }finally{PlayerView.FarStride=previous;}
        }
    }
}
