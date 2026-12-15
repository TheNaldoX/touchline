using System.Collections.Generic;
using UnityEngine;

namespace Touchline
{
    // Tenue civile (personnages hors match : entraîneur, journaliste) sans toucher au maillage partagé des joueurs :
    // copie propre à l'avatar, où la peau des bras devient des manches longues et celle des jambes un pantalon
    // (triangles de peau dont la majorité des sommets suit un os de bras ou de jambe). Le haut reste le maillot
    // (veste ou haut de survêtement, couleurs de la MatchKit), le short et les chaussettes prennent la couleur du pantalon.
    public sealed partial class PlayerView
    {
        const int SkinPart=0; // partie du modèle MakeHuman portant la peau (materials[0] = peau)
        static readonly string[] SleeveBones={"upperarm","lowerarm","shoulder01"},TrouserBones={"upperleg","lowerleg"};
        const float CivilianFabricSmoothness=.12f;

        // Retourne les objets créés (maillage et matériaux) : à détruire par l'appelant.
        public List<Object> DressCivilian(Color sleeves,Color trousers)
        {
            var created=new List<Object>();if(bodyRenderer==null||bodyRenderer.sharedMesh==null)return created;
            var mesh=Instantiate(bodyRenderer.sharedMesh);mesh.name="Civilian outfit";created.Add(mesh);
            var weights=mesh.boneWeights;int[] region=new int[skeleton.Length]; // 0 = peau, 1 = manche, 2 = pantalon
            for(int b=0;b<skeleton.Length;b++){var n=skeleton[b].name;foreach(var s in SleeveBones)if(n.StartsWith(s))region[b]=1;foreach(var s in TrouserBones)if(n.StartsWith(s))region[b]=2;}
            var skin=new List<int>();var lists=new[]{skin,new List<int>(),new List<int>()};var tris=mesh.GetTriangles(SkinPart);
            for(int i=0;i<tris.Length;i+=3){
                int sleeve=0,leg=0;for(int k=0;k<3;k++){int r=weights.Length>0?region[weights[tris[i+k]].boneIndex0]:0;if(r==1)sleeve++;else if(r==2)leg++;}
                var list=sleeve>=2?lists[1]:leg>=2?lists[2]:skin;list.Add(tris[i]);list.Add(tris[i+1]);list.Add(tris[i+2]);
            }
            int count=mesh.subMeshCount;mesh.subMeshCount=count+2;
            mesh.SetTriangles(skin,SkinPart);mesh.SetTriangles(lists[1],count);mesh.SetTriangles(lists[2],count+1);
            var sleeveMat=ClothMaterial(sleeves);var trouserMat=ClothMaterial(trousers);
            foreach(var m in new[]{sleeveMat,trouserMat}){m.SetFloat("_Smoothness",CivilianFabricSmoothness);created.Add(m);}
            var mats=new List<Material>(bodyRenderer.sharedMaterials);while(mats.Count<count)mats.Add(mats[mats.Count-1]);mats.Add(sleeveMat);mats.Add(trouserMat);
            bodyRenderer.sharedMesh=mesh;bodyRenderer.sharedMaterials=mats.ToArray();ApplyShapeWeights(); // le maillage partagé des joueurs (geometry, statique) reste intact
            return created;
        }
    }
}
