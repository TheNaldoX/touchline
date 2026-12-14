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

        // Couleurs de marque des diffuseurs (ambiance seulement : ni logo ni police). Sources : charte Ligue 1+
        // (ligueun.brandcenter.lfp.fr, miniguide 2025 : charbon #262626, bleu électrique #085FFF, rose lumineux #FF7FDE) ;
        // DAZN (colorpickercode.com : jaune #FFC72C, noir) ; Canal+ noir et blanc ; beIN Sports violet, TF1 bleu et rouge :
        // teintes approchées. La forme du bandeau et le code court distinguent les compétitions d'un même diffuseur.
        const string L1Charcoal="#262626",L1Blue="#085FFF",L1Pink="#FF7FDE";
        const string BeinDark="#24103D",BeinPurple="#5C2D91",White="#FFFFFF";
        const string CanalBlack="#000000",CanalGrey="#1C1C1C";
        const string DaznBlack="#0C0C0C",DaznGrey="#232323",DaznYellow="#FFC72C";
        const string Tf1Blue="#0A2A8A",Tf1Deep="#06184F",Tf1Red="#E3001B";
        static readonly Dictionary<string,Entry> Known=new Dictionary<string,Entry>(StringComparer.Ordinal){
            {"fra.1",E("L1","Ligue 1+",L1Charcoal,L1Blue,L1Pink,BroadcastBandStyle.Slanted)},
            {"fra.2",E("L2","beIN Sports",BeinDark,BeinPurple,White,BroadcastBandStyle.Block)},
            {"eng.1",E("PL","Canal+",CanalBlack,CanalGrey,White,BroadcastBandStyle.Split)},
            {"esp.1",E("LL","DAZN / Disney+",DaznBlack,DaznGrey,DaznYellow,BroadcastBandStyle.Pill)},
            {"ita.1",E("SA","DAZN",DaznBlack,DaznGrey,DaznYellow,BroadcastBandStyle.Underline)},
            {"ger.1",E("BL","beIN Sports",BeinDark,BeinPurple,White,BroadcastBandStyle.Ribbon)},
            {"ucl",E("LDC","Canal+",CanalBlack,CanalGrey,White,BroadcastBandStyle.Underline,european:true)},
            {"uel",E("LE","Canal+",CanalBlack,CanalGrey,White,BroadcastBandStyle.Slanted,european:true)},
            {"uecl",E("LC","Canal+",CanalBlack,CanalGrey,White,BroadcastBandStyle.Pill,european:true)},
            {"cup-fra",E("CdF","beIN Sports",BeinDark,BeinPurple,White,BroadcastBandStyle.Split)},
            {"cup-eng",E("FAC","beIN Sports",BeinDark,BeinPurple,White,BroadcastBandStyle.Block)},
            {"cup-ger",E("DFB","beIN Sports",BeinDark,BeinPurple,White,BroadcastBandStyle.Ribbon)},
            {"cup-esp",E("CdR","DAZN",DaznBlack,DaznGrey,DaznYellow,BroadcastBandStyle.Pill)},
            {"cup-ita",E("CI","DAZN",DaznBlack,DaznGrey,DaznYellow,BroadcastBandStyle.Underline)},
        };
        // Palettes de repli : une compétition sans entrée reçoit toujours la même (hachage stable de son id).
        static readonly string[][] FallbackPalettes={
            new[]{"#10253A","#1E4A6E","#7DE4C5"},new[]{"#2A1630","#55305F","#F2B5D4"},new[]{"#1E2A12","#3F5A24","#D9F27A"},
            new[]{"#301A0A","#6A3A14","#FFC56B"},new[]{"#0C2A2E","#155C63","#9EF0F7"},new[]{"#22223A","#43437A","#B9B9FF"},
        };
        static readonly BroadcastBandStyle[] FallbackBands={BroadcastBandStyle.Block,BroadcastBandStyle.Slanted,BroadcastBandStyle.Underline,BroadcastBandStyle.Pill};
        static readonly Entry National=E("INT",null,"#0B1630","#1D2F5E","#F2D16B",BroadcastBandStyle.Ribbon);
        static readonly Entry Bleus=E("INT","TF1",Tf1Deep,Tf1Blue,Tf1Red,BroadcastBandStyle.Ribbon,source:SourceBleus);
        public const string Friendly="friendly";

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
        // Compétition réelle d'un match : celle du calendrier, sinon la ligue commune des deux clubs, sinon un amical.
        // Jamais d'identité imposée : un Marseille-Strasbourg sans calendrier reste un match de Ligue 1.
        public static string CompetitionOf(string fixtureLeague,string homeLeague,string awayLeague)
        {
            if(!string.IsNullOrEmpty(fixtureLeague))return fixtureLeague;
            return !string.IsNullOrEmpty(homeLeague)&&homeLeague==awayLeague?homeLeague:Friendly;
        }
        public static BroadcastIdentity ForMatch(string fixtureLeague,string homeLeague,string awayLeague,Func<string,string> nameOf)
        {
            string id=CompetitionOf(fixtureLeague,homeLeague,awayLeague);return For(id,nameOf?.Invoke(id)??id);
        }
        // Match de sélections : identité propre ; TF1 seulement si la France joue (droits des Bleus).
        public static BroadcastIdentity ForNational(string homeName,string awayName,string competitionName=null)
        {
            bool bleus=homeName==FranceCountry||awayName==FranceCountry;
            return Build(NationalId,string.IsNullOrWhiteSpace(competitionName)?"Match international":competitionName,bleus?Bleus:National,true);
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
