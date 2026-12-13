using System;
using System.Linq;

namespace Touchline.Core
{
    // Styles prédéfinis : règlent les curseurs collectifs et les consignes de phase, jamais le système ni les rôles.
    public sealed class TacticPreset
    {
        public string code,label,summary;
        public float width,line,tempo,pressing,directness,defensiveWidth,mentality,pressHeight;
        public bool counterPress,counterAttack,workIntoBox,offsideTrap;
        public string attackFocus="balanced",crossing="mixed",keeperDistribution="mixed";

        public void ApplyTo(Tactic t)
        {
            t.width=width;t.line=line;t.tempo=tempo;t.pressing=pressing;t.directness=directness;t.defensiveWidth=defensiveWidth;t.mentality=mentality;t.pressHeight=pressHeight;
            t.counterPress=counterPress;t.counterAttack=counterAttack;t.workIntoBox=workIntoBox;t.offsideTrap=offsideTrap;
            t.attackFocus=attackFocus;t.crossing=crossing;t.keeperDistribution=keeperDistribution;
        }
        // Vrai si la tactique porte exactement ce style (pour afficher le style actif).
        public bool Matches(Tactic t)=>Near(t.width,width)&&Near(t.line,line)&&Near(t.tempo,tempo)&&Near(t.pressing,pressing)&&Near(t.directness,directness)&&Near(t.defensiveWidth,defensiveWidth)&&Near(t.mentality,mentality)&&Near(t.pressHeight,pressHeight)
            &&t.counterPress==counterPress&&t.counterAttack==counterAttack&&t.workIntoBox==workIntoBox&&t.offsideTrap==offsideTrap&&t.attackFocus==attackFocus&&t.crossing==crossing&&t.keeperDistribution==keeperDistribution;
        static bool Near(float a,float b)=>Math.Abs(a-b)<.005f;

        public static readonly TacticPreset[] All=
        {
            new TacticPreset{code="counter",label="Contre-attaque",summary="Bloc bas, récupération puis ballons rapides vers l’avant.",width=.55f,line=.3f,tempo=.7f,pressing=.4f,directness=.75f,defensiveWidth=.4f,mentality=.4f,pressHeight=.35f,counterAttack=true,crossing="low",keeperDistribution="long"},
            new TacticPreset{code="possession",label="Possession",summary="Circulation patiente, ligne haute, récupération immédiate.",width=.7f,line=.6f,tempo=.4f,pressing=.55f,directness=.2f,defensiveWidth=.5f,mentality=.6f,pressHeight=.6f,counterPress=true,workIntoBox=true,crossing="low",keeperDistribution="short"},
            new TacticPreset{code="highPress",label="Pressing haut",summary="Bloc très haut, pressing intense, piège du hors-jeu.",width=.6f,line=.75f,tempo=.7f,pressing=.85f,directness=.5f,defensiveWidth=.45f,mentality=.65f,pressHeight=.85f,counterPress=true,offsideTrap=true},
            new TacticPreset{code="lowBlock",label="Bloc bas",summary="Deux lignes compactes près du but, sorties rapides.",width=.5f,line=.2f,tempo=.5f,pressing=.25f,directness=.6f,defensiveWidth=.3f,mentality=.3f,pressHeight=.2f,counterAttack=true,keeperDistribution="long"},
            new TacticPreset{code="direct",label="Jeu direct",summary="Passes longues vers les attaquants, centres aériens.",width=.55f,line=.5f,tempo=.7f,pressing=.5f,directness=.85f,defensiveWidth=.45f,mentality=.55f,pressHeight=.5f,crossing="floated",keeperDistribution="long"},
            new TacticPreset{code="wings",label="Jeu sur les ailes",summary="Largeur maximale, déséquilibres et centres depuis les couloirs.",width=.9f,line=.5f,tempo=.55f,pressing=.5f,directness=.45f,defensiveWidth=.55f,mentality=.55f,pressHeight=.5f,workIntoBox=true,crossing="floated"},
        };
        public static TacticPreset Find(string code)=>All.FirstOrDefault(p=>p.code==code);
    }

    public partial class Career
    {
        public void ApplyTacticPreset(string code)
        {
            RequireEmployment();var preset=TacticPreset.Find(code)??throw new ArgumentException("Style inconnu.");
            if(match?.finished==true)throw new InvalidOperationException("Le match est terminé.");
            preset.ApplyTo(tactic);BindMatchTactic();
        }
        public TacticPreset ActivePreset()=>TacticPreset.All.FirstOrDefault(p=>p.Matches(tactic));
    }
}
