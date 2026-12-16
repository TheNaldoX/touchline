using System;
using System.Collections.Generic;

namespace Touchline.Core
{
    // Choix des modules de stade (Resources/Models/Stadium, voir tools/Blender) selon la taille et la reputation du club.
    // Repere du jeu : x = longueur du terrain, z = largeur (+z = cote camera), metres, origine au rond central.
    public struct ModulePlacement
    {
        public string module;      // nom du module (manifest.json)
        public float x, z;         // position de l'origine du module (centre du bord cote terrain, au sol)
        public float outX, outZ;   // direction « vers l'exterieur » (loin du terrain), unitaire
        public ModulePlacement(string module,float x,float z,float outX,float outZ){this.module=module;this.x=x;this.z=z;this.outX=outX;this.outZ=outZ;}
    }
    public static class StadiumPlan
    {
        // Paliers de capacite (places) : sous ces seuils, palier 0, 1, 2 ; au-dela palier 3. Reperes : 25e / 50e / 80e centiles du catalogue (15 000 / 25 000 / 50 000).
        public static readonly long[] CapacityStep={15000,30000,50000};
        // Paliers de recettes annuelles (EUR) : 50e centile du catalogue ~12 M, 75e ~30 M, 90e ~100 M.
        public static readonly long[] RevenueStep={8000000,25000000,100000000};
        public const int TierCount=4;
        // Palier 0..3. La capacite decide ; la reputation (recettes) releve d'un palier au plus ; sans capacite documentee (plus de la moitie des clubs) les recettes decident seules.
        public static int Tier(int capacity,long annualRevenue)
        {
            int byRevenue=Level(annualRevenue,RevenueStep);
            if(capacity<=0)return byRevenue;
            int byCapacity=Level(capacity,CapacityStep);
            return Math.Max(byCapacity,Math.Min(byCapacity+1,byRevenue));
        }
        // Stade Blender (Runtime/StadiumBowl) : petit aux paliers 0-1, moyen au palier 2, grand au palier 3.
        public static readonly string[] BowlVariants={"petit","moyen","grand"};
        public static string BowlVariant(int tier)=>BowlVariants[Math.Max(0,Math.Min(BowlVariants.Length-1,tier-1))];
        static int Level(long value,long[] steps){int level=0;foreach(var s in steps)if(value>=s)level++;return level;}
        const float MastX=76f,MastZ=44f;            // = StadiumGeometry.MastX/MastZ (tetes d'eclairage existantes)
        const float CornerX=60f,CornerZ=44.5f;      // coin interieur des virages d'angle, hors tribunes existantes
        const float EndRoofFront=59f,BehindEndWall=72.5f,TunnelFront=-37f;
        const float ModuleWidth=22f;
        const float DugoutX=15f,DugoutFront=-37f; // abris de touche : cote oppose a la camera TV (z<0), de part et d'autre du tunnel, derriere la ligne de touche : ils ne masquent jamais la touche cote camera. Les bancs bas du cote camera restent procéduraux. AdBoard non place : StadiumGeometry.PerimeterBoards couvre deja le pourtour.
        // Emplacements des modules pour un palier. Palier 0 : tribunes actuelles seules + tunnel ; 1 : angles + pylones ; 2 : toits ouverts sur les virages ; 3 : toits en porte-a-faux et second anneau derriere les virages.
        public static List<ModulePlacement> Placements(int tier)
        {
            var list=new List<ModulePlacement>();
            list.Add(new ModulePlacement("Tunnel",0,TunnelFront,0,-1));
            if(tier<1)return list;
            for(int side=-1;side<=1;side+=2)list.Add(new ModulePlacement("Dugout",side*DugoutX,DugoutFront,0,-1));
            for(int sx=-1;sx<=1;sx+=2)for(int sz=-1;sz<=1;sz+=2){
                float inv=.70710678f;
                list.Add(new ModulePlacement("StandCorner",sx*CornerX,sz*CornerZ,sx*inv,sz*inv));
                list.Add(new ModulePlacement("FloodlightMast",sx*MastX,sz*MastZ,sx,0));
            }
            if(tier<2)return list;
            string roof=tier>=3?"RoofCantilever":"RoofOpen";
            for(int end=-1;end<=1;end+=2)for(int i=0;i<4;i++)list.Add(new ModulePlacement(roof,end*EndRoofFront,(i-1.5f)*ModuleWidth,end,0));
            if(tier<3)return list;
            for(int end=-1;end<=1;end+=2)for(int i=-1;i<=1;i++)list.Add(new ModulePlacement("StandDouble",end*BehindEndWall,i*ModuleWidth,end,0));
            return list;
        }
        // Modules qui remplacent des elements procéduraux existants quand ils sont presents.
        public static bool ReplacesFloodlightMasts(int tier)=>tier>=1;
    }
}
