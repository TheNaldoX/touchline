using System;
using System.Collections.Generic;
using UnityEngine;
using Touchline.Core;

namespace Touchline
{
    // Modules de stade low-poly (Resources/Models/Stadium, generes par tools/Blender/make_stadium_modules.py),
    // places selon StadiumPlan (capacite et recettes du club). Si les modules manquent, le stade procedural
    // existant (StadiumGeometry) reste seul : rien ne change.
    public static class StadiumModules
    {
        public const string PreferenceKey="stadium-modules"; // 0 : stade procedural seul (comparaison / repli)
        const string Folder="Models/Stadium";
        [Serializable] sealed class Entry{public string name,tall;public float width,depth,height;public int[] slots;}
        [Serializable] sealed class Manifest{public Entry[] modules;}
        static Dictionary<string,Entry> entries;static Dictionary<string,Mesh> meshes;
        // Orientation mesuree une fois par module : angle (rad, plan XZ) de la partie haute par rapport a l'origine, et echelle.
        static readonly Dictionary<string,(float highAngle,float scale,bool oriented)> measured=new Dictionary<string,(float,float,bool)>();
        static void Load()
        {
            if(entries!=null)return;entries=new Dictionary<string,Entry>();meshes=new Dictionary<string,Mesh>();
            var text=Resources.Load<TextAsset>(Folder+"/manifest");if(text==null)return;
            var manifest=JsonUtility.FromJson<Manifest>(text.text);if(manifest?.modules==null)return;
            foreach(var m in Resources.LoadAll<Mesh>(Folder))meshes[m.name]=m;
            foreach(var e in manifest.modules)if(meshes.ContainsKey(e.name))entries[e.name]=e;
        }
        public static bool Has(string module){Load();return entries.ContainsKey(module);}
        public static bool Enabled=>PlayerPrefs.GetInt(PreferenceKey,1)==1;
        // Palier du stade d'un club (0 = stade actuel seul).
        public static int TierOf(ClubData club)=>club==null?0:StadiumPlan.Tier(club.stadiumCapacity,club.annualRevenue);
        public static bool ReplacesMasts(int tier)=>Enabled&&Has("FloodlightMast")&&StadiumPlan.ReplacesFloodlightMasts(tier);

        // Cree les modules du palier sous parent ; retourne leur nombre. light : eclairage des tribunes ; seat : couleur des sieges.
        static readonly Func<Color,Color>[] SlotColors={s=>new Color(.62f,.62f,.60f),s=>Color.Lerp(new Color(.2f,.3f,.45f),s,.6f),s=>new Color(.84f,.86f,.88f),s=>new Color(.34f,.36f,.40f),s=>new Color(.9f,.2f,.18f),s=>Color.white};
        public static int Build(Transform parent,int tier,Color light,Color seat,Material lamp)
        {
            if(!Enabled)return 0;Load();if(entries.Count==0)return 0;
            // Une matiere par emplacement (0 beton, 1 sieges, 2 toit, 3 acier, 4 panneau, 5 lampe), creee a la demande.
            var materials=new Material[6];
            Material Slot(int i)=>materials[i]??=i==5?lamp??PlayerView.Material(new Color(1f,.93f,.65f)):PlayerView.Material(SlotColors[i](seat)*light);
            var root=new GameObject("Stadium modules · tier "+tier);root.transform.SetParent(parent,false);int count=0;
            foreach(var p in StadiumPlan.Placements(tier)){
                if(!entries.TryGetValue(p.module,out var entry))continue;
                var go=new GameObject(p.module);go.transform.SetParent(root.transform,false);
                var m=Measure(entry,meshes[p.module]);
                // Partie haute vers l'exterieur (ou vers le terrain pour les modules « front ») : tourne le module autour de Y.
                float want=Mathf.Atan2(p.outX,p.outZ)+(entry.tall=="front"?Mathf.PI:0);
                float yaw=m.oriented?(want-m.highAngle)*Mathf.Rad2Deg:0;
                go.transform.localPosition=new Vector3(p.x,0,p.z);go.transform.localRotation=Quaternion.Euler(0,yaw,0);go.transform.localScale=Vector3.one*m.scale;
                go.AddComponent<MeshFilter>().sharedMesh=meshes[p.module];var r=go.AddComponent<MeshRenderer>();
                var set=new Material[entry.slots.Length];for(int i=0;i<set.Length;i++)set[i]=Slot(Mathf.Clamp(entry.slots[i],0,5));
                r.sharedMaterials=set;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;count++;
            }
            return count;
        }
        // Mesure, sur le maillage importe, l'echelle (corrige un import en cm) et la direction de la partie haute (corrige les conventions d'axes).
        static (float highAngle,float scale,bool oriented) Measure(Entry entry,Mesh mesh)
        {
            if(measured.TryGetValue(entry.name,out var known))return known;
            float scale=1,expected=Mathf.Max(entry.width,entry.depth,entry.height),actual=Mathf.Max(mesh.bounds.size.x,mesh.bounds.size.y,mesh.bounds.size.z);
            if(actual>0&&Mathf.Abs(actual/expected-1)>.1f){scale=expected/actual;Debug.LogWarning("StadiumModules: "+entry.name+" a une taille de "+actual+" m au lieu de "+expected+" : echelle "+scale);}
            float angle=0;bool oriented=false;
            if(mesh.isReadable){
                var v=mesh.vertices;float top=float.NegativeInfinity;foreach(var p in v)top=Mathf.Max(top,p.y);
                Vector2 sum=Vector2.zero;int n=0;foreach(var p in v)if(p.y>top*.6f){sum+=new Vector2(p.x,p.z);n++;}
                if(n>0){sum/=n;if(sum.sqrMagnitude>.25f*.25f){angle=Mathf.Atan2(sum.x,sum.y);oriented=true;}}
            }
            return measured[entry.name]=(angle,scale,oriented);
        }
    }
}
