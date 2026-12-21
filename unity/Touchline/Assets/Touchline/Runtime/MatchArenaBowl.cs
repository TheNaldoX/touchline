using UnityEngine;
using UnityEngine.Rendering;
using Touchline.Core;

namespace Touchline
{
    // Stade Blender précalculé (StadiumBowl) dans l'arène : maillage, matières à lightmap, sondes de lumière
    // des joueurs et sonde de reflets. Économie : maillage simplifié (LOD1), ni sondes ni reflets rendus.
    public sealed partial class MatchArena
    {
        static readonly Color RoofSheet=new Color(.62f,.64f,.66f),DarkInterior=new Color(.05f,.05f,.06f);
        static readonly Color SeatNeutral=new Color(.2f,.3f,.45f);const float SeatClubShare=.6f; // sièges aux couleurs du club (comme les cartes de public)
        const float BowlProbeRefresh=.2f;                       // s entre deux mises à jour des sondes des joueurs
        const float ReflectionProbeHeight=4f;                    // m : centre de la sonde de reflets au-dessus du rond central
        static readonly Vector3 ReflectionProbeSize=new Vector3(240,80,180); // m : volume couvert (stade entier)
        const int ReflectionProbeResolution=128;                 // px par face (rendue une fois à la construction)
        StadiumBowl.ProbeGrid bowlProbes;Renderer[][] bowlPlayerRenderers;MaterialPropertyBlock bowlBlock;float bowlProbeClock;ReflectionProbe bowlReflections;
        static readonly SphericalHarmonicsL2[] OneProbe=new SphericalHarmonicsL2[1];
        public string BowlVariant{get;private set;} // variante construite (null : stade procédural)

        bool BuildBowl(int tier,bool floodlit,float overcast,Color home,Material boards)
        {
            BowlVariant=null;bowlProbes=null;bowlPlayerRenderers=null;bowlReflections=null;
            if(!StadiumBowl.Enabled)return false;
            string variant=StadiumPlan.BowlVariant(tier),ambiance=PhotoEnvironment.Slot(PhotoEnvironment.Choose(floodlit,overcast));var lightmap=StadiumBowl.Lightmap(variant,ambiance);
            var meshes=lightmap!=null?StadiumBowl.Load(variant):null;if(meshes==null||meshes.Length==0)return false;
            bool economy=!BroadcastGrade.Enabled(PlayerPrefs.GetInt("render-quality",1));
            var mesh=meshes[economy?meshes.Length-1:0];foreach(var m in meshes)if(m!=mesh)DisposeArenaObject(m);stadiumMeshes.Add(mesh);
            var go=new GameObject(mesh.name);go.transform.SetParent(world,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterials=BowlMaterials(lightmap,StadiumBowl.Exposure(ambiance),home,boards,floodlit,mesh.subMeshCount);
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false; // ombres cuites dans la lightmap
            // Ombre portée temps réel : seulement le toit d'en face, comme l'ancien stade (l'ombre simulée de la pelouse
            // suit ce toit). Le stade entier projetait aussi les toits des virages : rectangles noirs sur la pelouse.
            if(!floodlit){ // le soir, les projecteurs entourent le stade : pas d'ombre de toit tranchée sur la pelouse
            var shellMesh=StadiumGeometry.StadiumShell();stadiumMeshes.Add(shellMesh);var shell=new GameObject("Stadium bowl roof shadow");shell.transform.SetParent(world,false);
            shell.AddComponent<MeshFilter>().sharedMesh=shellMesh;var shadow=shell.AddComponent<MeshRenderer>();shadow.sharedMaterial=new Material(StadiumBowl.Template);shadow.shadowCastingMode=ShadowCastingMode.ShadowsOnly;}
            renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            if(!economy){
                bowlProbes=StadiumBowl.Probes(variant);bowlBlock=new MaterialPropertyBlock();
                var probe=new GameObject("Stadium reflection probe");probe.transform.SetParent(world,false);probe.transform.localPosition=Vector3.up*ReflectionProbeHeight;
                bowlReflections=probe.AddComponent<ReflectionProbe>();bowlReflections.mode=ReflectionProbeMode.Realtime;bowlReflections.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
                bowlReflections.timeSlicingMode=ReflectionProbeTimeSlicingMode.NoTimeSlicing;bowlReflections.resolution=ReflectionProbeResolution;bowlReflections.size=ReflectionProbeSize;bowlReflections.hdr=true;
                bowlReflections.clearFlags=ReflectionProbeClearFlags.SolidColor;bowlReflections.backgroundColor=floodlit?StadiumLighting.NightSky:StadiumLighting.DaySky;}
            BowlVariant=variant;bowlProbeClock=BowlProbeRefresh;return true; // sondes appliquées dès la première image
        }
        Material[] BowlMaterials(Texture lightmap,float exposure,Color home,Material boards,bool floodlit,int count)
        {
            var template=StadiumBowl.Template;var concrete=PhotoEnvironment.Load<Texture2D>("concrete_albedo");var metal=PhotoEnvironment.Load<Texture2D>("metal_albedo");
            Material Baked(Texture texture,Color color){var m=new Material(template);m.SetTexture("_BaseMap",texture!=null?texture:Texture2D.whiteTexture);m.SetColor("_BaseColor",color);m.SetTexture("_LightMap",lightmap);m.SetFloat("_LightRange",StadiumBowl.LightmapRange);m.SetFloat("_Exposure",exposure);return m;}
            Color Photo(Texture texture,Color baseColor,Color mean)=>texture!=null?PhotoEnvironment.Compensate(baseColor,mean,PhotoEnvironment.ProceduralConcreteMean):baseColor;
            var all=new[]{Baked(concrete,Photo(concrete,ConcreteGrey,PhotoEnvironment.ConcreteMean)),Baked(StadiumBowl.SeatTexture,Color.Lerp(SeatNeutral,home,SeatClubShare)),
                Baked(metal,Photo(metal,MastSteel,PhotoEnvironment.MetalMean)),Baked(metal,Photo(metal,RoofSheet,PhotoEnvironment.MetalMean)),Baked(null,DarkInterior),
                boards,StadiumLighting.LampMaterial(floodlit)};
            var used=new Material[count];for(int i=0;i<all.Length;i++){if(i<count)used[i]=all[i];else if(all[i]!=boards)DisposeArenaObject(all[i]);}
            return used;
        }
        // Reflets du stade réel (une fois, quand tout est construit) pour les joueurs, le ballon et les montants.
        void RenderBowlReflections(){if(bowlReflections!=null)bowlReflections.RenderProbe();}
        // Sondes de lumière : ambiance de chaque joueur selon sa place (ciel masqué près des tribunes).
        void UpdateBowlProbes(float delta)
        {
            if(bowlProbes==null||players==null)return;bowlProbeClock+=delta;if(bowlProbeClock<BowlProbeRefresh)return;bowlProbeClock=0;
            var ambient=RenderSettings.ambientProbe;
            if(bowlPlayerRenderers==null){bowlPlayerRenderers=new Renderer[players.Length][];for(int i=0;i<players.Length;i++){bowlPlayerRenderers[i]=players[i]!=null?players[i].GetComponentsInChildren<Renderer>(true):new Renderer[0];foreach(var r in bowlPlayerRenderers[i])r.lightProbeUsage=LightProbeUsage.CustomProvided;}}
            for(int i=0;i<players.Length;i++){
                if(players[i]==null||!players[i].gameObject.activeInHierarchy)continue;
                OneProbe[0]=StadiumBowl.ProbeLight(ambient,bowlProbes.Sample(players[i].transform.position),bowlProbes.reference);
                foreach(var r in bowlPlayerRenderers[i]){if(r==null){bowlPlayerRenderers=null;return;}r.GetPropertyBlock(bowlBlock);bowlBlock.CopySHCoefficientArraysFrom(OneProbe);r.SetPropertyBlock(bowlBlock);}
            }
        }
    }
}
