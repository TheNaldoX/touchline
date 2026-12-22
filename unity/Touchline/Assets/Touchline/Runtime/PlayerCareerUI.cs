using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Onglet « Carrière » de la fiche joueur : lieu de naissance, club de formation, puis historique saison par saison par club (plié/déplié), totaux par club et carrière totale.
    public sealed partial class TouchlineApp
    {
        static readonly string[] CareerColumns={"M","Min","B","PD","J","R","Note"};
        readonly HashSet<string> careerFoldsOpen=new HashSet<string>();

        RealCareer RealCareerOf(PlayerData p)
        {
            if(realCareer==null){var asset=Resources.Load<TextAsset>("Data/career-history");realCareer=asset==null?new RealCareerHistory(""):RealCareerHistory.FromGzip(asset.bytes);}
            return realCareer.Find(RealCareerHistory.KeyOf(p));
        }
        static string[] CareerCells(CareerRow r)=>new[]{r.apps.ToString(),r.minutes>0?r.minutes.ToString():"-",r.goals.ToString(),r.assists.ToString(),r.yellows.ToString(),r.reds.ToString(),r.Rating>0?r.Rating.ToString("0.0",French):"-"};

        // En-tête : naissance et formation, seulement ce que la source documente (jamais de valeur par défaut).
        void ProfileOrigin(VisualElement identity,PlayerData p)
        {
            var career=RealCareerOf(p);if(career==null)return;
            string birth=PlayerCareerTable.BirthLine(career);
            string line=(birth.Length>0?"Né à "+birth:"")+(birth.Length>0&&!string.IsNullOrEmpty(career.formationClub)?" · ":"")+(string.IsNullOrEmpty(career.formationClub)?"":"Formé à "+career.formationClub);
            if(line.Length>0)Text(identity,line,"muted").name="profile-birthplace"; // une seule ligne : l'en-tête de la fiche reste bas
        }

        void ProfileCareer(VisualElement body,PlayerData p)
        {
            var real=RealCareerOf(p);
            var blocks=PlayerCareerTable.Build(RealCareerHistory.SeasonRows(real,Core.Career.ImportedRosterYear),Career.PlayerStatHistory(p.id),ClubName,out var total);
            var origin=Card(body);origin.name="career-origin";Text(origin,"Origines","section-title");
            string birth=PlayerCareerTable.BirthLine(real);
            Text(origin,"Lieu de naissance : "+(birth.Length>0?birth:"non documenté"),"stat-row");
            Text(origin,"Club de formation : "+(!string.IsNullOrEmpty(real?.formationClub)?real.formationClub:"non documenté"),"stat-row");
            if(blocks.Count==0){Text(body,"Aucun historique de saisons disponible pour ce joueur.","empty-state").name="career-empty";return;}
            var summary=Card(body);summary.name="career-total";summary.AddToClassList("career-table");Text(summary,"Carrière totale","section-title");
            StatRow(summary,"Total",CareerColumns,true);StatRow(summary,blocks.Count+" club"+(blocks.Count>1?"s":""),CareerCells(total));
            for(int i=blocks.Count-1;i>=0;i--){
                var b=blocks[i];string key="career-"+p.id+"-"+b.club;
                var fold=new Foldout{text=b.club+" · "+b.firstYear+(b.lastYear!=b.firstYear?"–"+(b.lastYear+1):"–"+(b.lastYear+1))+" · "+b.total.apps+" M · "+b.total.goals+" B · "+b.total.assists+" PD",value=careerFoldsOpen.Contains(key)||i==blocks.Count-1&&careerFoldsOpen.Count==0,name="career-club-"+i};
                fold.AddToClassList("tl-card");fold.AddToClassList("recruit-fold");fold.AddToClassList("career-table");body.Add(fold);
                fold.RegisterValueChangedCallback(e=>{if(e.target!=fold)return;if(e.newValue)careerFoldsOpen.Add(key);else careerFoldsOpen.Remove(key);});
                StatRow(fold,"Saison",CareerColumns,true);
                foreach(var r in b.rows)StatRow(fold,r.season+(r.real?" (réel)":r.estimated?" (est.)":""),CareerCells(r));
                StatRow(fold,"Total club",CareerCells(b.total));
            }
            Text(body,"Saisons réelles : Transfermarkt (jeu de données salimt/football-datasets, septembre 2025), toutes compétitions cumulées. Saisons du jeu : moteur de Touchline ; (est.) = estimées à partir des scores. M matchs, Min minutes, B buts, PD passes décisives, J jaunes, R rouges (doubles jaunes inclus), Note moyenne Touchline (saisons du jeu seulement). Un champ « non documenté » reste vide plutôt que deviné.","footnote");
        }
    }
}
