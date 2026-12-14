using System;
using System.Collections.Generic;
using System.Globalization;

namespace Touchline.Core
{
    // Partenaires réels d'un club pour la saison du fichier (noms en texte simple, aucune image ni logo).
    [Serializable] public class ClubCommercialFacts
    {
        public string clubId,manufacturer,shirtSponsor,sleeveSponsor,namingSponsor,source,asOf;
    }
    // Contenu de Resources/Data/kits-2026-27.json (généré par tools/Kits/build_kits.py).
    [Serializable] public class KitCatalogFile
    {
        public string season,retrieved,note;
        public ClubKits[] kits;public ClubCommercialFacts[] facts;
    }

    // Tenues par club, avec repli sur la couleur du club (ClubData.color) quand le fichier ne le couvre pas.
    // Chargé par le Runtime (Resources) puis partagé en lecture via Shared ; le Core ne lit aucun fichier.
    public sealed class KitCatalog
    {
        public const string EstimatedSource="estimé : couleur du club (ClubData.color), aucune source 2026-27";
        public static KitCatalog Shared;
        readonly Dictionary<string,ClubKits> kits=new Dictionary<string,ClubKits>();
        readonly Dictionary<string,ClubCommercialFacts> facts=new Dictionary<string,ClubCommercialFacts>();
        readonly Dictionary<string,ClubData> clubs=new Dictionary<string,ClubData>();
        public string Season{get;}

        public KitCatalog(KitCatalogFile file,IEnumerable<ClubData> clubData=null)
        {
            Season=file?.season??"2026-27";
            if(file?.kits!=null)foreach(var k in file.kits)if(!string.IsNullOrEmpty(k?.clubId)){if(IsBlank(k.third))k.third=null;kits[k.clubId]=k;}
            if(file?.facts!=null)foreach(var f in file.facts)if(!string.IsNullOrEmpty(f?.clubId))facts[f.clubId]=f;
            if(clubData!=null)foreach(var c in clubData)if(c?.id!=null)clubs[c.id]=c;
        }

        public int SourcedCount=>kits.Count;
        public bool IsSourced(string clubId)=>clubId!=null&&kits.ContainsKey(clubId);
        public ClubCommercialFacts Facts(string clubId)=>clubId!=null&&facts.TryGetValue(clubId,out var f)?f:null;

        public ClubKits Get(string clubId)
        {
            if(clubId!=null&&kits.TryGetValue(clubId,out var k))return k;
            clubs.TryGetValue(clubId??"",out var club);
            return Estimated(clubId,club?.color);
        }

        // Tenue estimée : maillot uni à la couleur du club, extérieur clair ou sombre selon le contraste, gardien vert ou orange.
        public static ClubKits Estimated(string clubId,string color)
        {
            string primary=NormalizeHex(color)??"#FFFFFF";bool light=Luminance(primary)>LightThreshold;
            string away=light?"#0B1F4B":"#FFFFFF",keeper=Luminance(primary)<.35f&&primary!="#1B7A3E"?"#1B7A3E":"#F47A20";
            return new ClubKits{clubId=clubId,season="2026-27",source=EstimatedSource,
                home=Spec(primary,light?"#111111":"#FFFFFF",primary),away=Spec(away,primary,away),goalkeeper=Spec(keeper,"#111111",keeper)};
        }

        // Copie de la tenue avec le texte des sponsors actuels (contrats négociés en carrière).
        public static KitSpec WithSponsors(KitSpec kit,string shirt,string sleeve)
        {
            if(kit==null)return null;
            var k=(KitSpec)Copy(kit);k.sponsorText=shirt??"";k.sleeveSponsorText=sleeve??"";return k;
        }
        public static ClubKits WithSponsors(ClubKits kits,string shirt,string sleeve)
        {
            if(kits==null)return null;
            return new ClubKits{clubId=kits.clubId,season=kits.season,source=kits.source,home=WithSponsors(kits.home,shirt,sleeve),away=WithSponsors(kits.away,shirt,sleeve),
                third=kits.third==null?null:WithSponsors(kits.third,shirt,sleeve),goalkeeper=WithSponsors(kits.goalkeeper,shirt,sleeve)};
        }

        const float LightThreshold=.6f; // luminance 0–1 au-delà de laquelle une couleur est « claire »
        static KitSpec Spec(string primary,string secondary,string shorts)=>new KitSpec{pattern="uni",primary=primary,secondary=secondary,accent=secondary,shorts=shorts,socks=primary,
            numberColor=Luminance(primary)>.55f?"#111111":"#FFFFFF",sponsorTextColor=Luminance(primary)>.55f?"#111111":"#FFFFFF"};
        static object Copy(KitSpec k)=>new KitSpec{pattern=k.pattern,primary=k.primary,secondary=k.secondary,accent=k.accent,shorts=k.shorts,socks=k.socks,numberColor=k.numberColor,
            sponsorText=k.sponsorText,sponsorTextColor=k.sponsorTextColor,sleeveSponsorText=k.sleeveSponsorText};
        // Unity recrée un objet par défaut pour un champ absent du JSON : un « third » identique au défaut est en fait absent.
        static bool IsBlank(KitSpec k){if(k==null)return true;var d=new KitSpec();return k.pattern==d.pattern&&k.primary==d.primary&&k.secondary==d.secondary&&k.shorts==d.shorts&&k.socks==d.socks&&string.IsNullOrEmpty(k.sponsorText);}

        public static string NormalizeHex(string color)
        {
            if(string.IsNullOrEmpty(color))return null;var c=color.Trim();if(!c.StartsWith("#"))c="#"+c;
            if(c.Length!=7)return null;
            for(int i=1;i<7;i++)if(!Uri.IsHexDigit(c[i]))return null;
            return c.ToUpperInvariant();
        }
        public static float Luminance(string hex)
        {
            var c=NormalizeHex(hex);if(c==null)return 1;
            int r=int.Parse(c.Substring(1,2),NumberStyles.HexNumber),g=int.Parse(c.Substring(3,2),NumberStyles.HexNumber),b=int.Parse(c.Substring(5,2),NumberStyles.HexNumber);
            return (.299f*r+.587f*g+.114f*b)/255f;
        }
    }
}
