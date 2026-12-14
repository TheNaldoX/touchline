using System;
using System.Collections.Generic;

namespace Touchline.Core
{
    // Habillage TV d'une compétition : identité graphique ORIGINALE (couleurs, style de bandeau) et nom du
    // diffuseur en texte seulement. Aucun logo, police ni visuel officiel : le joueur peut fournir ses images
    // via le pack de logos (LogoPack). Logique pure, testable sans Unity.
    public enum BroadcastBandStyle { Slanted, Block, Split, Pill, Underline, Ribbon }

    public sealed class BroadcastIdentity
    {
        public string competitionId, competitionName, shortCode;
        public string broadcaster;        // nom du diffuseur en France (texte), vide si non vérifié
        public string broadcasterSource;  // source datée du choix du diffuseur
        public string primary, secondary, accent, ink; // couleurs "#RRGGBB" : fond, bandeau secondaire, accent, texte
        public BroadcastBandStyle band;
        public bool european, national;
        public bool HasBroadcaster=>!string.IsNullOrEmpty(broadcaster);
        // Ligne courte affichée sous le générique (« Ligue 1 · en direct sur Ligue 1+ »).
        public string Credit=>HasBroadcaster?competitionName+" · en direct sur "+broadcaster:competitionName+" · Touchline TV";
    }

    public static class BroadcastIdentities
    {
        // Sources des diffuseurs 2026-2027 en France (vérifiées le 14/12/2026).
        public const string SourceFrance2026="maxifoot.fr, « Droits TV : où suivre le foot en 2026-2027 ? », 6 août 2026 (https://www.maxifoot.fr/football/article-65585.htm)";
        public const string SourceBleus="ozap.com, « Le groupe TF1 rafle l'intégralité des matchs de l'équipe de France jusqu'en 2028 » (https://www.ozap.com/actu/droits-tv-le-groupe-tf1-rafle-l-integralite-des-matchs-de-l-equipe-de-france-jusqu-en-2028/619348)";
        public const string NationalId="national";
        public const string FranceCountry="France";

        sealed class Entry
        {
            public string code,broadcaster,source,primary,secondary,accent,ink;public BroadcastBandStyle band;public bool european;
        }
        static Entry E(string code,string broadcaster,string primary,string secondary,string accent,BroadcastBandStyle band,string ink="#FFFFFF",bool european=false,string source=SourceFrance2026)
            =>new Entry{code=code,broadcaster=broadcaster,source=string.IsNullOrEmpty(broadcaster)?null:source,primary=primary,secondary=secondary,accent=accent,ink=ink,band=band,european=european};

        // Palettes originales (inspirées des codes TV, distinctes des chartes officielles).
        static readonly Dictionary<string,Entry> Known=new Dictionary<string,Entry>(StringComparer.Ordinal){
            {"fra.1",E("L1","Ligue 1+","#0E1A3A","#1F3B8C","#D7F25C",BroadcastBandStyle.Slanted)},
            {"fra.2",E("L2","beIN Sports","#1B1036","#4A2A86","#F2A93B",BroadcastBandStyle.Block)},
            {"eng.1",E("PL","Canal+","#2A0838","#4B1264","#3CE6B0",BroadcastBandStyle.Split)},
            {"esp.1",E("LL","DAZN / Disney+","#141414","#2C2C2C","#F2E03C",BroadcastBandStyle.Pill)},
            {"ita.1",E("SA","DAZN","#08243F","#0F4C81","#7BE0F2",BroadcastBandStyle.Underline)},
            {"ger.1",E("BL","beIN Sports","#3A0A0E","#7A1620","#F4F4F4",BroadcastBandStyle.Ribbon)},
            {"ucl",E("LDC","Canal+","#06123A","#13307A","#C9D6FF",BroadcastBandStyle.Underline,european:true)},
            {"uel",E("LE","Canal+","#2B1300","#5E2C00","#FF8A1E",BroadcastBandStyle.Slanted,european:true)},
            {"uecl",E("LC","Canal+","#062B1C","#0D5C3B","#5CF29B",BroadcastBandStyle.Pill,european:true)},
            {"cup-fra",E("CdF","beIN Sports","#0A1F4D","#A3172A","#FFFFFF",BroadcastBandStyle.Split)},
            {"cup-eng",E("FAC","beIN Sports","#3B0B12","#1B2A4F","#E8C66A",BroadcastBandStyle.Block)},
            {"cup-ger",E("DFB","beIN Sports","#1C1C1C","#3D3D3D","#E8433A",BroadcastBandStyle.Ribbon)},
            {"cup-esp",E("CdR","DAZN","#3A0A14","#6B1426","#F2C14E",BroadcastBandStyle.Pill)},
            {"cup-ita",E("CI","DAZN","#062A36","#0C5266","#EAF27A",BroadcastBandStyle.Underline)},
        };
        // Palettes de repli : une compétition sans entrée reçoit toujours la même (hachage stable de son id).
        static readonly string[][] FallbackPalettes={
            new[]{"#10253A","#1E4A6E","#7DE4C5"},new[]{"#2A1630","#55305F","#F2B5D4"},new[]{"#1E2A12","#3F5A24","#D9F27A"},
            new[]{"#301A0A","#6A3A14","#FFC56B"},new[]{"#0C2A2E","#155C63","#9EF0F7"},new[]{"#22223A","#43437A","#B9B9FF"},
        };
        static readonly BroadcastBandStyle[] FallbackBands={BroadcastBandStyle.Block,BroadcastBandStyle.Slanted,BroadcastBandStyle.Underline,BroadcastBandStyle.Pill};
        static readonly Entry National=E("INT",null,"#0B1630","#1D2F5E","#F2D16B",BroadcastBandStyle.Ribbon);

        // Hachage FNV-1a : stable d'une exécution à l'autre (string.GetHashCode ne l'est pas).
        public static uint StableHash(string s){uint h=2166136261;foreach(char c in s??"")unchecked{h=(h^c)*16777619;}return h;}

        public static BroadcastIdentity For(string competitionId,string competitionName)
        {
            string id=competitionId??"";
            if(!Known.TryGetValue(id,out var e)){
                uint h=StableHash(id);var p=FallbackPalettes[h%(uint)FallbackPalettes.Length];
                e=new Entry{code=ShortCode(competitionName??id),primary=p[0],secondary=p[1],accent=p[2],ink="#FFFFFF",band=FallbackBands[(h/7)%(uint)FallbackBands.Length]};
            }
            return Build(id,string.IsNullOrWhiteSpace(competitionName)?id:competitionName,e,false);
        }
        // Match de sélections : identité propre ; TF1 seulement si la France joue (droits des Bleus).
        public static BroadcastIdentity ForNational(string homeName,string awayName,string competitionName=null)
        {
            var id=Build(NationalId,string.IsNullOrWhiteSpace(competitionName)?"Match international":competitionName,National,true);
            if(homeName==FranceCountry||awayName==FranceCountry){id.broadcaster="TF1";id.broadcasterSource=SourceBleus;}
            return id;
        }
        static BroadcastIdentity Build(string id,string name,Entry e,bool national)=>new BroadcastIdentity{
            competitionId=id,competitionName=name,shortCode=e.code,broadcaster=e.broadcaster,broadcasterSource=e.source,
            primary=e.primary,secondary=e.secondary,accent=e.accent,ink=e.ink,band=e.band,european=e.european,national=national};

        // Initiales de 2 à 3 lettres (« Liga Portugal » -> « LP »).
        public static string ShortCode(string name)
        {
            var letters=new System.Text.StringBuilder();
            foreach(var word in (name??"").Split(new[]{' ','-','.','·'},StringSplitOptions.RemoveEmptyEntries)){
                char c=word[0];if(char.IsLetterOrDigit(c))letters.Append(char.ToUpperInvariant(c));if(letters.Length==3)break;
            }
            return letters.Length==0?"TV":letters.ToString();
        }
    }
}
