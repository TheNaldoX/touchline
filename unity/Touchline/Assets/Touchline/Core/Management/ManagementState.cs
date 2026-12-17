using System;
using System.Collections.Generic;

namespace Touchline.Core
{
    // État de la gestion approfondie (entraînement planifié, progression, humeur, promesses, presse, contrats).
    // Persisté dans Career.management ; une ancienne sauvegarde n'a pas ce champ, EnsureManagement le crée.
    [Serializable] public class TrainingSlot { public string session="balanced"; public int intensity=1; }
    [Serializable] public class ProgressPoint { public int day; public float rating,physical,technical,mental,defending,goalkeeping; }
    [Serializable] public class PlayerProgress
    {
        public string player;
        public float physical,technical,mental,defending,setpieces,goalkeeping;   // points d'attributs gagnés dans l'année, appliqués à la fin de saison
        public List<ProgressPoint> points=new List<ProgressPoint>();
    }
    [Serializable] public class ManagementState
    {
        public bool scheduleOn;
        public List<TrainingSlot> week=new List<TrainingSlot>();
        public List<PlayerProgress> progress=new List<PlayerProgress>();
        public int lastSnapshotDay=-1000;
        public int staffBudgetPercent,lastStaffBudgetRequest=-1000;   // relèvement de l'enveloppe du staff accordé par le conseil
        public List<PromiseRecord> promises=new List<PromiseRecord>();
        public List<ClauseRecord> clauses=new List<ClauseRecord>();
        public StoriesState stories;   // histoires de carrière (null dans une ancienne sauvegarde, EnsureStories le crée)
        public uint seed;
    }
}
