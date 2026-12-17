using System;
using System.Collections.Generic;

namespace Touchline.Core
{
    // Point d'entrée unique des tenues de club pour le rendu 3D. Le catalogue des vraies
    // tenues (branche maillots-sponsors) se branche sur Source ; sans lui, ou pour un club
    // absent du catalogue, une tenue générique est construite depuis ClubData.color.
    public static class ClubKitCatalogue
    {
        public static Func<string,ClubKits> Source; // identifiant de club -> tenues réelles, ou null
        public static Dictionary<string,ClubKits> Overrides; // tenues de l'éditeur (DatabaseOverrides), prioritaires sur le catalogue

        public static readonly string[] Patterns={"uni","rayures","cerceaux","moitie","bandes-epaules","diagonale","manches"};
        public const float ClashDistance=.45f;   // distance RVB (0–1,73) sous laquelle deux maillots se confondent
        public const float MinimumAccentContrast=1.8f; // rapport de luminance (WCAG) principale / secondaire
        const string LightAway="#EBF0F7",DarkAway="#091321";
        // Couleurs secondaires génériques ; blanc, marine et noir comptent double.
        static readonly string[] Accents={"#F0F2F5","#F0F2F5","#0D1738","#0D1738","#0F0F12","#CC1419","#F2BF26","#73B3EB","#0D7340","#73142E"};
        // Couleurs de gardien : jaune, vert vif, orange, rose, cyan, violet, noir, gris.
        public static readonly string[] KeeperColours={"#F2CC1F","#8CD926","#F27314","#EB599E","#26BFD9","#7340B3","#141417","#8C9199"};

        public static ClubKits For(string clubId,string colorHex)
        {
            var kits=Source?.Invoke(clubId);
            if(kits==null&&clubId!=null&&Overrides!=null)Overrides.TryGetValue(clubId,out kits);
            // Catalogue des tenues réelles 2026-27 (Commercial/KitCatalog), s'il est chargé et connaît le club.
            if(kits==null&&KitCatalog.Shared!=null&&KitCatalog.Shared.IsSourced(clubId))kits=KitCatalog.Shared.Get(clubId);
            return kits??Fallback(clubId,colorHex);
        }

        // Tenue générique : couleur du club, motif et couleur secondaire tirés de l'identifiant
        // (stable d'un match à l'autre ; pas un maillot officiel).
        public static ClubKits Fallback(string clubId,string colorHex)
        {
            uint hash=Hash(clubId);string primary=Normal(colorHex)??"#336B91";
            var home=new KitSpec{primary=primary,pattern=Patterns[hash%(uint)Patterns.Length]};
            home.secondary=home.accent=Accent(primary,hash>>4);
            home.shorts=(hash>>9)%3==1?home.secondary:primary;home.socks=(hash>>12)%2==0?home.shorts:primary;
            home.numberColor=NumberColour(home);
            bool lightHome=Luminance(Rgb(primary))>.45f;
            var away=new KitSpec{primary=lightHome?DarkAway:LightAway,pattern=hash%2==0?"uni":"manches",secondary=primary};
            if(Contrast(Rgb(away.primary),Rgb(away.secondary))<1.4f)away.secondary=lightHome?LightAway:DarkAway;
            away.accent=away.secondary;away.shorts=away.primary;away.socks=away.primary;away.numberColor=NumberColour(away);
            var keeper=new KitSpec{primary=KeeperColours[hash%(uint)KeeperColours.Length],pattern="uni"};
            keeper.secondary=keeper.accent=Luminance(Rgb(keeper.primary))>.18f?"#141417":"#F0F2F5";keeper.shorts=keeper.socks=keeper.primary;keeper.numberColor=keeper.secondary;
            return new ClubKits{clubId=clubId,season="",source="Tenue générique (couleur du club)",home=home,away=away,goalkeeper=keeper};
        }

        // Tenues portées : l'équipe à domicile garde sa tenue ; l'équipe visiteuse prend sa tenue
        // domicile, sinon extérieur, sinon third, la première qui ne se confond pas (sinon la plus éloignée).
        public static (KitSpec home,KitSpec away) Choose(ClubKits home,ClubKits away)
        {
            var h=home.home;KitSpec best=away.home;float bestDistance=-1;
            foreach(var candidate in new[]{away.home,away.away,away.third}){
                if(candidate==null)continue;float d=Separation(h,candidate);
                if(d>=ClashDistance)return (h,candidate);
                if(d>bestDistance){bestDistance=d;best=candidate;}
            }
            return (h,best);
        }

        // Distance minimale entre les couleurs dominantes de deux maillots (le secondaire compte
        // quand il couvre une grande part du maillot : rayures, cerceaux, moitiés).
        public static float Separation(KitSpec a,KitSpec b)
        {
            float best=float.MaxValue;
            foreach(var x in Dominant(a))foreach(var y in Dominant(b))best=Math.Min(best,Distance(x,y));
            return best;
        }
        static float[][] Dominant(KitSpec k)
        {
            bool shared=k.pattern=="rayures"||k.pattern=="cerceaux"||k.pattern=="moitie";
            return shared?new[]{Rgb(k.primary),Rgb(k.secondary)}:new[]{Rgb(k.primary)};
        }

        static string Accent(string primary,uint hash)
        {
            var p=Rgb(primary);int count=0;foreach(var c in Accents)if(Usable(p,Rgb(c)))count++;
            if(count==0)return Contrast(p,Rgb("#FFFFFF"))>Contrast(p,Rgb("#000000"))?Accents[0]:Accents[4];
            int pick=(int)(hash%(uint)count);
            foreach(var c in Accents)if(Usable(p,Rgb(c))&&pick--==0)return c;
            return Accents[0];
        }
        static bool Usable(float[] primary,float[] accent)=>Contrast(primary,accent)>=MinimumAccentContrast&&Distance(primary,accent)>ClashDistance;
        static string NumberColour(KitSpec k)
        {
            var p=Rgb(k.primary);if(k.pattern!="rayures"&&k.pattern!="cerceaux"&&k.pattern!="moitie"&&Contrast(p,Rgb(k.secondary))>=3)return k.secondary;
            return Contrast(p,Rgb("#F7F7F7"))>=Contrast(p,Rgb("#0D0F14"))?"#F7F7F7":"#0D0F14";
        }

        public static uint Hash(string text){uint hash=2166136261;foreach(char c in text??"club")hash=unchecked((hash^c)*16777619);return hash;}
        // "#RRGGBB" ou "RRGGBB" -> "#RRGGBB" en majuscules ; null si illisible.
        public static string Normal(string hex)
        {
            if(string.IsNullOrWhiteSpace(hex))return null;var s=hex.Trim().TrimStart('#');
            if(s.Length!=6)return null;foreach(char c in s)if(!Uri.IsHexDigit(c))return null;
            return "#"+s.ToUpperInvariant();
        }
        public static float[] Rgb(string hex)
        {
            var s=Normal(hex)??"#808080";
            return new[]{Convert.ToInt32(s.Substring(1,2),16)/255f,Convert.ToInt32(s.Substring(3,2),16)/255f,Convert.ToInt32(s.Substring(5,2),16)/255f};
        }
        public static float Distance(float[] a,float[] b){float r=a[0]-b[0],g=a[1]-b[1],bl=a[2]-b[2];return (float)Math.Sqrt(r*r+g*g+bl*bl);}
        static float Linear(float c)=>c<=.04045f?c/12.92f:(float)Math.Pow((c+.055f)/1.055f,2.4f);
        public static float Luminance(float[] c)=>.2126f*Linear(c[0])+.7152f*Linear(c[1])+.0722f*Linear(c[2]);
        public static float Contrast(float[] a,float[] b){float x=Luminance(a),y=Luminance(b);return (Math.Max(x,y)+.05f)/(Math.Min(x,y)+.05f);}
    }
}
