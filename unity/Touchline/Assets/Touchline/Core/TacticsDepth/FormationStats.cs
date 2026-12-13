using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Bilan d'un système pour le club du joueur (sauvegardé ; absent d'une ancienne sauvegarde = liste vide).
    // La familiarité elle-même reste gérée par TacticalPreparation (FormationFamiliarityValue).
    [Serializable] public class FormationRecord
    {
        public string formation="";
        public int matches,wins,draws,losses,goalsFor,goalsAgainst;
        public float xg;                                // xG estimés cumulés pour l'équipe
        public int lastUsedDay;
        public int Points=>wins*3+draws;
    }

    public partial class Career
    {
        public List<FormationRecord> formationRecords=new List<FormationRecord>();

        public FormationRecord RecordOfFormation(string formation,bool create=false)
        {
            formationRecords??=new List<FormationRecord>();
            var r=formationRecords.FirstOrDefault(x=>x.formation==formation);
            if(r==null&&create){r=new FormationRecord{formation=formation};formationRecords.Add(r);}
            return r;
        }

        // Après un match de carrière : bilan du système utilisé.
        public void RecordFormationMatch(string formation,int goalsFor,int goalsAgainst,float xg)
        {
            if(!Formations.IsKnown(formation))return;var r=RecordOfFormation(formation,true);
            r.matches++;r.goalsFor+=goalsFor;r.goalsAgainst+=goalsAgainst;r.xg+=xg;
            if(goalsFor>goalsAgainst)r.wins++;else if(goalsFor<goalsAgainst)r.losses++;else r.draws++;
            r.lastUsedDay=life?.day??0;
        }

        public void SetDefensiveFormation(string shape)
        {
            RequireEmployment();tactic.SetDefensiveFormation(shape);BindMatchTactic();
        }
    }
}
