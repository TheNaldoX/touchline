using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Combinaisons sur coups de pied arrêtés. Valeurs par défaut ("mixed",
    // "auto", 0, tireurs vides) = comportement historique du moteur.
    [Serializable] public class SetPieceRoutine
    {
        public string corner="mixed";   // mixed | near | far | short
        public string freeKick="auto";  // auto | shoot | cross | short
        public string cornerTaker="",freeKickTaker="",penaltyTaker="";
        public string cornerDefence="auto"; // auto | man | mixed | zonal : défense de corner (auto = man = marquage individuel historique)
        public int stayBack;            // joueurs de champ qui restent derrière sur corner (0 = auto, 2–4)
        public SetPieceRoutine Copy()=>(SetPieceRoutine)MemberwiseClone();
        public static readonly string[] CornerCodes={"mixed","near","far","short"};
        public static readonly string[] CornerLabels={"Variés","Premier poteau","Second poteau","Corner court"};
        public static readonly string[] CornerTradeOffs={"Centre vers le point de penalty, le meilleur jeu de tête est visé.","Ballon tendu au premier poteau : déviation rapide, le gardien a moins de temps, mais le défenseur du premier poteau intervient souvent.","Ballon long au second poteau : plus de duels gagnés loin du gardien, ballon plus lent.","Passe courte puis jeu placé : moins de duels aériens, garde le ballon."};
        public static readonly string[] CornerDefenceCodes={"auto","man","mixed","zonal"};
        public static readonly string[] CornerDefenceLabels={"Au choix","Individuelle","Mixte","Zone"};
        public static readonly string[] CornerDefenceTradeOffs={"Marquage individuel : chaque défenseur suit un attaquant (comportement habituel).","Marquage individuel strict : chaque défenseur suit un attaquant.","Mixte : trois gardiens de zone devant le but, les autres marquent un homme.","Zone : sept défenseurs tiennent des zones fixes (poteaux, six mètres, point de penalty) pendant le centre, au prix de joueurs lâchés."};
        public static readonly string[] FreeKickCodes={"auto","shoot","cross","short"};
        public static readonly string[] FreeKickLabels={"Au choix du tireur","Frapper au but","Centrer dans la surface","Jouer court"};
        public static readonly string[] FreeKickTradeOffs={"Frappe directe à moins de 27 m dans l'axe, sauf combinaison nettement meilleure.","Frappe toujours, jusqu'à 30 m et un peu plus excentré : plus de tirs, moins précis de loin.","Centre aérien vers les meilleurs joueurs de tête au lieu de frapper.","Passe courte : on garde le ballon mais on renonce à la frappe directe."};
    }

    public sealed partial class MatchSimulation
    {
        // Distances de frappe directe sur coup franc (m) : historique / "frapper".
        public const float FreeKickShotRange=27f,FreeKickShotWidth=18f,FreeKickExtendedRange=30f,FreeKickExtendedWidth=20f;
        // Points visés sur corner, en m depuis la ligne de but (profondeur) et l'axe (largeur).
        public const float NearPostDepth=5f,NearPostWidth=3f,FarPostDepth=9.5f,FarPostWidth=3f;
        // Profondeur de départ (m) : appel au premier / second poteau, et autres joueurs (= placement historique à 41 m).
        public const float NearPostRunDepth=6f,FarPostRunDepth=10.5f,CornerRunDepth=11.5f;
        // Corner court : distance (m) maximale du partenaire servi au tireur.
        public const float ShortCornerReach=14f;
        // Corner varié : en consigne « mixed », le plan est tiré une fois par corner (centre 80 %, premier poteau 8 %, second poteau 8 %, court 4 %) ;
        // les bons centreurs visent plus souvent le second poteau, les mauvais jouent plus court. Les autres consignes sont inchangées.
        public const float CornerPlanCentral=.90f,CornerPlanNear=.04f,CornerPlanFar=.04f; // parts du tirage (le reste = court)
        public const float CornerPlanCrossingSkew=.002f; // part déplacée du centre vers le second poteau par point de centre au-dessus de 50
        public static string ChooseCornerPlan(float roll,float crossing)
        {
            float skew=Mathx.Clamp((crossing-50)*CornerPlanCrossingSkew,-.1f,.1f);
            float central=CornerPlanCentral-skew,near=CornerPlanNear,far=CornerPlanFar+skew;
            if(roll<central)return "central";if(roll<central+near)return "near";if(roll<central+near+far)return "far";return "short";
        }
        string CornerPlan(int side)
        {
            var routine=Routine(side);if(routine.corner!="mixed")return routine.corner;
            var m=State;if(string.IsNullOrEmpty(m.cornerPlan)||m.cornerPlanSide!=side){var taker=Find(m.restartTaker);m.cornerPlanSide=side;m.cornerPlan=ChooseCornerPlan(Random(),taker!=null?Skill(taker,"crossing"):50);}
            return m.cornerPlan;
        }
        // Frappe directe « au choix du tireur » : portée (m) selon sa précision sur coup franc (0-100), 27 m à 50 ; un spécialiste tente de plus loin, un tireur moyen préfère centrer ou jouer court.
        public const float FreeKickRangePerSkill=.06f,FreeKickRangeReferenceSkill=50f;
        public static float FreeKickAutoRange(float skill)=>FreeKickShotRange+(skill-FreeKickRangeReferenceSkill)*FreeKickRangePerSkill;
        SetPieceRoutine Routine(int side)=>Tactic(side)?.setPieces??new SetPieceRoutine();

        // Tireur désigné, s'il est sur le terrain et disponible.
        Actor DesignatedTaker(Actor fallback)
        {
            var routine=Routine(State.restartSide);
            string id=State.phase=="corner"?routine.cornerTaker:State.phase=="penalty"?routine.penaltyTaker:State.phase=="free-kick"?routine.freeKickTaker:null;
            if(string.IsNullOrEmpty(id))return fallback;var chosen=Find(id);
            return chosen!=null&&!chosen.sentOff&&!chosen.injured&&!GroundedAction(chosen)&&chosen.side==State.restartSide&&chosen.slot>0?chosen:fallback;
        }
        // Placement des attaquants sur corner selon la combinaison. Retourne
        // false pour garder le placement historique ; ceux qui restent derrière
        // gardent leur position tactique q.
        bool CornerPosition(Actor p,Actor taker,ref Point q)
        {
            var m=State;if(m.phase!="corner"||p.side!=m.restartSide||p==taker||p.slot==0)return false;
            var routine=Routine(p.side);string plan=CornerPlan(p.side);if((plan=="central"||plan=="mixed")&&routine.stayBack==0)return false;
            int attack=Direction(p.side);float near=Math.Sign(m.ball.position.z+.01f);
            var outfield=m.actors.Where(a=>a.side==p.side&&!a.sentOff&&a.slot>0&&a!=taker).ToList();
            int stay=routine.stayBack>0?Math.Min(routine.stayBack,outfield.Count-1):outfield.Count(a=>a.slot<=4);
            var back=outfield.OrderBy(a=>Tactic(p.side).withoutBall[a.slot].y).Take(stay).ToList();
            if(back.Contains(p))return true;
            var up=outfield.Where(a=>!back.Contains(a)).OrderByDescending(a=>Skill(a,"headingAccuracy")+Skill(a,"jumping")).ThenBy(a=>a.slot).ToList();
            int rank=up.IndexOf(p);
            var spots=new List<Point>();
            // Un seul appel vers la zone visée ; les autres partent de la même profondeur que le
            // placement historique (CornerRunDepth), derrière la ligne des défenseurs : la combinaison
            // change la cible, pas l'avantage de position (sinon +0,3 but par match après corner).
            if(plan=="near")spots.Add(new Point(52.5f-NearPostRunDepth,near*NearPostWidth));
            else if(plan=="far")spots.Add(new Point(52.5f-FarPostRunDepth,-near*FarPostWidth));
            else if(plan=="short")spots.Add(new Point(52.5f-3,near*26));
            spots.AddRange(new[]{new Point(52.5f-CornerRunDepth,0),new Point(52.5f-CornerRunDepth,near*4),new Point(52.5f-CornerRunDepth,-near*4),new Point(52.5f-CornerRunDepth,near*8),new Point(52.5f-CornerRunDepth,-near*8),new Point(52.5f-14,0),new Point(52.5f-17,near*8)});
            // Corner court : le moins fort de la tête vient jouer court.
            if(plan=="short"){var shortMan=up.LastOrDefault();if(p==shortMan){q=new Point(attack*spots[0].x,spots[0].z);return true;}spots.RemoveAt(0);up.Remove(shortMan);rank=up.IndexOf(p);}
            var spot=spots[Math.Min(Math.Max(0,rank),spots.Count-1)];if(rank>=spots.Count)spot=new Point(spot.x-(rank-spots.Count+1)*2,spot.z);
            q=new Point(attack*spot.x,spot.z);return true;
        }
        // Point visé par le centre de corner.
        Point CornerAim(Actor taker)
        {
            int attack=Direction(taker.side);float near=Math.Sign(State.ball.position.z+.01f);string plan=CornerPlan(taker.side);
            if(plan=="near")return new Point(attack*(52.5f-NearPostDepth),near*NearPostWidth);
            if(plan=="far")return new Point(attack*(52.5f-FarPostDepth),-near*FarPostWidth);
            return new Point(attack*43,0);
        }
        // Défense de corner en zone : au coup de pied, les défenseurs désignés (les plus bas par poste) se placent sur des zones fixes devant le but
        // et les gardent ZoneSeconds secondes (« zonal » : ZoneGuards joueurs, « mixed » : MixedZoneGuards, les autres marquent un homme).
        public const int ZonalGuards=7,MixedZoneGuards=3;
        public const float ZoneSeconds=5f;
        // Zones (m depuis la ligne de but, m depuis l'axe côté corner) : poteau proche, poteau éloigné, 6 m axe / côté proche / côté éloigné, point de penalty, limite.
        static readonly float[][] ZoneSpots={new[]{1.4f,3f},new[]{1.4f,-3f},new[]{5.5f,0f},new[]{5.5f,6f},new[]{5.5f,-6f},new[]{10.5f,0f},new[]{16f,0f}};
        public static int ZoneGuardCount(string defence)=>defence=="zonal"?ZonalGuards:defence=="mixed"?MixedZoneGuards:0;
        void SetCornerZones(int side,Point ball)
        {
            ClearCornerZones();int count=ZoneGuardCount(Routine(side).cornerDefence);if(count<=0)return;
            var t=Tactic(side);int goalDir=-Direction(1-side);float near=Math.Sign(ball.z+.01f);
            var guards=new System.Collections.Generic.List<int>();
            for(int i=1;i<11;i++){var a=State.actors[side*11+i];if(!a.sentOff&&a.slot>0)guards.Add(side*11+i);}
            guards.Sort((x,y)=>t.withoutBall[State.actors[x].slot].y.CompareTo(t.withoutBall[State.actors[y].slot].y));
            if(guards.Count>count)guards.RemoveRange(count,guards.Count-count);
            var spots=new Point[Math.Min(count,ZoneSpots.Length)];for(int k=0;k<spots.Length;k++)spots[k]=new Point(goalDir*(52.5f-ZoneSpots[k][0]),near*ZoneSpots[k][1]);
            var pair=PairMarkers(guards.ConvertAll(i=>State.actors[i].position).ToArray(),spots,200f);
            // PairMarkers donne un point par défenseur : les zones restantes restent libres.
            for(int k=0;k<guards.Count;k++)if(pair[k]>=0){State.cornerZoneGuards.Add(guards[k]);State.cornerZoneSpots.Add(spots[pair[k]]);}
            State.cornerZoneUntil=State.clock+ZoneSeconds;
        }
        bool ZoneTarget(int index,Actor owner,out Point target)
        {
            target=default;var m=State;if(m.cornerZoneGuards==null||m.cornerZoneSpots==null||m.clock>=m.cornerZoneUntil||(owner!=null&&owner.side==m.actors[index].side))return false;
            int k=m.cornerZoneGuards.IndexOf(index);if(k<0||k>=m.cornerZoneSpots.Count)return false;target=m.cornerZoneSpots[k];return true;
        }
        void ClearCornerZones()
        {
            var m=State;if(m.cornerZoneGuards==null)m.cornerZoneGuards=new System.Collections.Generic.List<int>();else m.cornerZoneGuards.Clear();
            if(m.cornerZoneSpots==null)m.cornerZoneSpots=new System.Collections.Generic.List<Point>();else m.cornerZoneSpots.Clear();
        }
        // Coup de pied arrêté joué court : passe au partenaire le plus proche.
        bool PlayShort(Actor taker,string phase)
        {
            var routine=Routine(taker.side);bool wanted=phase=="corner"?CornerPlan(taker.side)=="short":phase=="free-kick"&&routine.freeKick=="short";if(!wanted)return false;
            Actor best=null;float closest=ShortCornerReach;
            foreach(var a in State.actors){if(a.sentOff||a==taker||a.side!=taker.side||a.slot==0||GroundedAction(a))continue;float d=Point.Distance(a.position,taker.position);if(d<2||d>=closest)continue;if(phase=="free-kick"&&a.position.x*Direction(taker.side)>OffsideLine(taker.side)+.1f)continue;closest=d;best=a;}
            if(best==null)return false;Pass(taker,best,"pass");return true;
        }
        // Frappe directe selon la combinaison choisie.
        bool DirectFreeKick(Actor taker)
        {
            var routine=Routine(taker.side);float d=Point.Distance(taker.position,new Point(Direction(taker.side)*52.5f,0));float z=Math.Abs(taker.position.z);
            if(routine.freeKick=="cross"||routine.freeKick=="short")return false;
            if(routine.freeKick=="shoot")return d<FreeKickExtendedRange&&z<FreeKickExtendedWidth;
            float skill=FreeKickSkill(taker);
            return d<FreeKickAutoRange(skill)&&z<FreeKickShotWidth;
        }
        // Coup franc centré : vise les meilleurs joueurs de tête comme un corner.
        bool CrossFreeKick(Actor taker)
        {
            if(Routine(taker.side).freeKick!="cross"||State.ball.position.x*Direction(taker.side)<20)return false;
            Actor target=null;float best=float.MinValue;var aim=new Point(Direction(taker.side)*43,0);
            foreach(var a in State.actors){if(a.sentOff||GroundedAction(a)||a.side!=taker.side||a==taker||a.slot==0)continue;if(a.position.x*Direction(taker.side)>OffsideLine(taker.side)+.1f)continue;float score=Skill(a,"headingAccuracy")-Point.Distance(a.position,aim);if(score>best){best=score;target=a;}}
            if(target==null)return false;Pass(taker,target,"cross");return true;
        }
    }
}
