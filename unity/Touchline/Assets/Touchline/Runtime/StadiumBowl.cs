using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using Touchline.Core;

namespace Touchline
{
    // Stade remodelé dans Blender (tools/Blender/make_stadium_bowl.py) : tribunes à gradins et sièges,
    // vomitoires, coursives, toit et charpente, tunnel, abris de touche, pylônes/rampes, bandeau LED.
    // Statique : éclairage précalculé par Cycles (une lightmap par ambiance, shader Touchline/StadiumBaked),
    // sondes de lumière pour les joueurs (grille au-dessus de la pelouse) et sonde de reflets rendue une fois.
    // Même profil de gradins que StadiumGeometry : le public imposteur reste en place.
    // Absent (fichiers manquants, préférence à 0) : stade procédural d'avant.
    public static class StadiumBowl
    {
        public const string PreferenceKey="stadium-bowl"; // 0 : stade procédural (comparaison / repli)
        const string Folder="Models/StadiumBowl/",MaterialPath="Rendering/StadiumBaked";
        public const float LightmapRange=3f;   // = LIGHTMAP_RANGE du script Blender (éclairement codé 0..1)
        public const int SlotCount=7,LitSlots=5,LedSlot=5,LampSlot=6; // 0 béton, 1 sièges, 2 acier, 3 toit, 4 sombre, 5 LED, 6 lampes
        const int FormatVersion=1,LedDesignScale=16; // UV2.x des panneaux LED = motif / 16
        static readonly byte[] Magic={(byte)'T',(byte)'L',(byte)'B',(byte)'W'};

        // Exposition des lightmaps par ambiance (réglée sur les films avant/après) : sous le toit, la tribune d'en
        // face ne reçoit que le ciel et le rebond de la pelouse ; l'ancien stade, éclairé partout, paraissait plus clair.
        public const float DayExposure=1.45f,OvercastExposure=1.35f,NightExposure=.55f;
        public static float Exposure(string ambiance)=>ambiance=="night"?NightExposure:ambiance=="overcast"?OvercastExposure:DayExposure;
        public static bool Enabled=>PlayerPrefs.GetInt(PreferenceKey,1)==1&&Resources.Load<Material>(MaterialPath)!=null;
        public static Material Template=>Resources.Load<Material>(MaterialPath);
        public static Texture2D Lightmap(string variant,string ambiance)=>Resources.Load<Texture2D>(Folder+variant+"_"+ambiance);
        public static Texture2D SeatTexture=>Resources.Load<Texture2D>(Folder+"seat_strip");

        // Maillages LOD0 et LOD1 d'une variante (null si absente). UV des panneaux LED remappés sur l'atlas des panneaux.
        public static Mesh[] Load(string variant)
        {
            var asset=Resources.Load<TextAsset>(Folder+variant);if(asset==null)return null;
            try{using var gz=new GZipStream(new MemoryStream(asset.bytes),CompressionMode.Decompress);using var r=new BinaryReader(gz);
                var magic=r.ReadBytes(4);for(int i=0;i<4;i++)if(magic[i]!=Magic[i])return null;
                if(r.ReadUInt16()!=FormatVersion)return null;int lods=r.ReadByte();var meshes=new Mesh[lods];
                for(int lod=0;lod<lods;lod++)meshes[lod]=ReadMesh(r,variant+" LOD"+lod);
                return meshes;}
            catch(Exception e){Debug.LogWarning("Stade Blender illisible ("+variant+") : "+e.Message);return null;}
        }
        static Mesh ReadMesh(BinaryReader r,string name)
        {
            int n=(int)r.ReadUInt32(),subs=r.ReadByte();
            var positions=new Vector3[n];var normals=new Vector3[n];var uv0=new Vector2[n];var uv1=new Vector2[n];
            for(int i=0;i<n;i++)positions[i]=new Vector3(r.ReadInt16(),r.ReadInt16(),r.ReadInt16())*.01f; // cm -> m
            for(int i=0;i<n;i++)normals[i]=new Vector3(r.ReadSByte(),r.ReadSByte(),r.ReadSByte()).normalized;
            for(int i=0;i<n;i++)uv0[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
            for(int i=0;i<n;i++)uv1[i]=new Vector2(r.ReadUInt16()/65535f,r.ReadUInt16()/65535f);
            var indices=new int[subs][];
            for(int s=0;s<subs;s++){int count=(int)r.ReadUInt32();indices[s]=new int[count];for(int k=0;k<count;k++)indices[s][k]=(int)r.ReadUInt32();}
            // Panneaux LED : UV du panneau (0..1) -> rectangle du motif dans l'atlas (StadiumAtmosphere.BoardUv).
            if(subs>LedSlot)foreach(int v in indices[LedSlot]){var rect=StadiumAtmosphere.BoardUv(Mathf.RoundToInt(uv1[v].x*LedDesignScale));uv0[v]=new Vector2(Mathf.Lerp(rect.x,rect.z,Mathf.Clamp01(uv0[v].x)),Mathf.Lerp(rect.y,rect.w,Mathf.Clamp01(uv0[v].y)));}
            var mesh=new Mesh{name="Stadium bowl "+name,indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.vertices=positions;mesh.normals=normals;mesh.uv=uv0;mesh.uv2=uv1;mesh.subMeshCount=subs;
            for(int s=0;s<subs;s++)mesh.SetTriangles(indices[s],s,false);
            mesh.RecalculateBounds();mesh.UploadMeshData(true);
            return mesh;
        }

        // Sondes de lumière : ouverture du ciel et direction libre, sur une grille au-dessus de la pelouse.
        [Serializable] sealed class ProbeFile{public float[] xs,zs;public float reference;public ProbeRow[] rows;}
        [Serializable] sealed class ProbeRow{public float[] v;}
        public sealed class ProbeGrid
        {
            public float[] xs,zs;public float reference;public Vector4[] probes; // (ouverture, direction libre x, y, z)
            // Interpolation bilinéaire (bord : sonde la plus proche).
            public Vector4 Sample(Vector3 p)
            {
                float fx=Index(xs,p.x),fz=Index(zs,p.z);int x0=(int)fx,z0=(int)fz,x1=Mathf.Min(x0+1,xs.Length-1),z1=Mathf.Min(z0+1,zs.Length-1);float tx=fx-x0,tz=fz-z0;
                Vector4 At(int x,int z)=>probes[z*xs.Length+x];
                return Vector4.Lerp(Vector4.Lerp(At(x0,z0),At(x1,z0),tx),Vector4.Lerp(At(x0,z1),At(x1,z1),tx),tz);
            }
            static float Index(float[] axis,float v){if(v<=axis[0])return 0;for(int i=0;i<axis.Length-1;i++)if(v<=axis[i+1])return i+(v-axis[i])/(axis[i+1]-axis[i]);return axis.Length-1;}
        }
        public static ProbeGrid Probes(string variant)
        {
            var asset=Resources.Load<TextAsset>(Folder+variant+"_probes");if(asset==null)return null;
            var file=JsonUtility.FromJson<ProbeFile>(asset.text);if(file?.rows==null||file.xs==null||file.zs==null||file.rows.Length!=file.xs.Length*file.zs.Length)return null;
            var grid=new ProbeGrid{xs=file.xs,zs=file.zs,reference=Mathf.Max(.01f,file.reference),probes=new Vector4[file.rows.Length]};
            for(int i=0;i<file.rows.Length;i++){var v=file.rows[i].v;grid.probes[i]=new Vector4(v[0],v[1],v[2],v[3]);}
            return grid;
        }
        public const float ProbeDirectionalShare=.35f; // part de l'ambiance renvoyée comme lumière directionnelle venant du côté ouvert
        // Harmoniques sphériques d'un joueur : ambiance de la scène atténuée par l'ouverture du ciel, plus un
        // apport directionnel du côté dégagé (les tribunes masquent le ciel bas).
        public static SphericalHarmonicsL2 ProbeLight(SphericalHarmonicsL2 ambient,Vector4 probe,float reference)
        {
            var sh=ambient*Mathf.Clamp(probe.x/reference,.4f,1.1f);
            var open=new Vector3(probe.y,probe.z,probe.w);float strength=new Vector2(open.x,open.z).magnitude;
            if(strength>1e-3f){var dc=new Color(ambient[0,0],ambient[1,0],ambient[2,0]);sh.AddDirectionalLight(open.normalized,dc*(ProbeDirectionalShare*strength),1);}
            return sh;
        }
    }
}
