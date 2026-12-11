using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Familiarite d'un joueur avec un poste (echelle FM : vert / jaune / orange). Stockee dans PlayerData.positionLevels,
    // un caractere par entree de PlayerData.positions (N naturel, A accompli, C competent). Absente (anciennes
    // sauvegardes et joueurs generes) : la premiere entree est naturelle, les suivantes accomplies, comme avant.
    public static class PositionFamiliarity
    {
        public const char Natural='N',Accomplished='A',Competent='C';
        // Multiplicateurs de Fit (0-1) : le moteur applique .86+Fit*.14 aux attributs en match, la selection note*Fit.
        public const float FitNatural=1f,FitAccomplished=.95f,FitCompetent=.9f;
        // Plafond du nombre de postes d'un joueur (principal + alternatifs + voisins).
        public const int MaxPositions=7;
        public static float FitOf(char level)=>level==Natural?FitNatural:level==Accomplished?FitAccomplished:level==Competent?FitCompetent:0f;
        public static string Label(char level)=>level==Natural?"Naturel":level==Accomplished?"Accompli":level==Competent?"Compétent":"Inhabituel";
        // Voisins directs (reciproques) : un joueur du poste principal est competent a leur place.
        static readonly string[][] Neighbours={
            new[]{"RB","RWB"},new[]{"LB","LWB"},new[]{"RWB","RM"},new[]{"LWB","LM"},new[]{"CDM","CM"},new[]{"CM","CAM"},
            new[]{"CAM","CF"},new[]{"CF","ST"},new[]{"RM","RW"},new[]{"LM","LW"},new[]{"CAM","RM"},new[]{"CAM","LM"}};
        public static IEnumerable<string> NeighboursOf(string main,string foot)
        {
            main=Norm(main);
            foreach(var pair in Neighbours){if(pair[0]==main)yield return pair[1];else if(pair[1]==main)yield return pair[0];}
            // Un defenseur central peut dépanner sur le côté de son bon pied.
            if(main=="CB"&&foot=="Left")yield return "LB";
            if(main=="CB"&&foot=="Right")yield return "RB";
        }
        // Code de poste Transfermarkt detaille ("Attack - Right Winger") -> code EA ; "" si seul le groupe est connu.
        public static string FromTransfermarkt(string detailed)
        {
            if(string.IsNullOrWhiteSpace(detailed))return "";
            int i=detailed.IndexOf(" - ",StringComparison.Ordinal);if(i<0)return detailed.Trim()=="Goalkeeper"?"GK":"";
            switch(detailed.Substring(i+3).Trim())
            {
                case "Goalkeeper":return "GK";
                case "Centre-Back":case "Sweeper":return "CB";case "Left-Back":return "LB";case "Right-Back":return "RB";
                case "Defensive Midfield":return "CDM";case "Central Midfield":return "CM";case "Attacking Midfield":return "CAM";
                case "Left Midfield":return "LM";case "Right Midfield":return "RM";
                case "Left Winger":return "LW";case "Right Winger":return "RW";
                case "Centre-Forward":return "ST";case "Second Striker":return "CF";
                default:return "";
            }
        }
        static string Norm(string r)=>r=="DM"?"CDM":r=="AM"?"CAM":r=="GB"?"GK":r;
        // Postes ordonnes + niveaux. Principal : poste Transfermarkt detaille si connu (plus fiable pour ailiers et lateraux), sinon EA.
        // Alternatifs : poste principal EA s'il differe, alternatifs EA (accomplis), puis voisins du poste principal (competents).
        // `forcedMain` (non vide) impose le poste principal.
        public static void Assign(string eaMain,IEnumerable<string> eaAlternates,string tmDetailed,string foot,string forcedMain,out string[] positions,out string levels)
        {
            string tm=FromTransfermarkt(tmDetailed),main=Norm(!string.IsNullOrEmpty(forcedMain)?forcedMain:!string.IsNullOrEmpty(tm)?tm:eaMain);
            var list=new List<string>{main};var lv=new List<char>{Natural};
            void Add(string r,char l){r=Norm(r);if(!string.IsNullOrEmpty(r)&&!list.Contains(r)&&list.Count<MaxPositions){list.Add(r);lv.Add(l);}}
            Add(eaMain,Accomplished);foreach(var a in eaAlternates??Array.Empty<string>())Add(a,Accomplished);
            if(!string.IsNullOrEmpty(tm))Add(tm,Accomplished);
            if(main!="GK")foreach(var n in NeighboursOf(main,foot))Add(n,Competent);
            positions=list.ToArray();levels=new string(lv.ToArray());
        }
    }
}
