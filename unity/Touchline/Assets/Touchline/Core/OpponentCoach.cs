using System;
using System.Linq;

namespace Touchline.Core
{
    public sealed partial class MatchSimulation
    {
        // Ligne défensive moyenne du club dirigé (m depuis le centre, son propre camp négatif)
        // au-delà de laquelle l'adversaire cherche la profondeur : ligne haute ≈ −19,5 m,
        // ligne médiane ≈ −27 m. Hystérésis de 2 m pour ne pas osciller.
        public const float ExploitLineMetres=-23f,ExploitLineHysteresis=2f;
        // Jeu plus direct (0–1) adopté pour attaquer l'espace dans le dos.
        public const float ExploitDirectness=.75f;
        void ExploitHighLine(MatchState m,Tactic tactic)
        {
            var ours=m.metrics[0];if(ours.defensiveSamples<=0||m.clock<10*m.SecondsPerMinute)return;
            float line=ours.AverageLine;
            if(!m.awayExploitingLine&&line>ExploitLineMetres){
                m.awayExploitingLine=true;m.awayBaseDirectness=tactic.directness;m.awayBaseCounter=tactic.counterAttack;
                tactic.directness=Math.Max(tactic.directness,ExploitDirectness);tactic.counterAttack=true;
                Emit("opponent-adjustment",1,null,"L’adversaire allonge le jeu pour attaquer l’espace dans le dos de votre ligne haute.");
            }else if(m.awayExploitingLine&&line<ExploitLineMetres-ExploitLineHysteresis){
                m.awayExploitingLine=false;if(m.awayBaseDirectness>=0)tactic.directness=m.awayBaseDirectness;tactic.counterAttack=m.awayBaseCounter;
                Emit("opponent-adjustment",1,null,"Votre ligne a reculé : l’adversaire revient à son jeu habituel.");
            }
        }
        // Tactical reviews are persisted; substitutions wait for a stoppage and
        // share one window when several players enter together.
        void ReviewOpponent()
        {
            var m=State;bool tacticalDue=m.clock>=m.awayTacticalReviewAt;
            bool replacementDue=m.clock>=m.awayReviewAt||m.actors.Any(a=>a.side==1&&a.injured&&!a.sentOff);
            if(!tacticalDue&&!replacementDue)return;
            int margin=m.score[1]-m.score[0];string plan=margin<0?"chase":margin>0?"protect":"balanced";
            var tactic=m.awayTactic;float urgency=Mathx.Clamp((m.clock/m.SecondsPerMinute-52.5f)/37.5f,0,1);
            if(tacticalDue){
            int crosses=m.metrics[0].crosses-m.awayObservedCrosses,through=m.metrics[0].throughBalls-m.awayObservedThrough;
            // React to observed patterns over a review window, not to the
            // opponent's next random decision or a hidden future ball path.
            tactic.defensiveWidth=Mathx.Clamp(m.awayBaseDefensiveWidth+(crosses>=4?.10f:0),.2f,.8f);
            int men=m.actors.Count(a=>a.side==1&&!a.sentOff)-m.actors.Count(a=>a.side==0&&!a.sentOff);
            tactic.line=Mathx.Clamp(m.awayBaseLine+(margin<0?.12f:margin>0?-.08f:0)*urgency-(through>=3?.06f:0)+Math.Min(0,men)*AiManDownLineDrop,.15f,.85f);
            tactic.tempo=Mathx.Clamp(m.awayBaseTempo+(margin<0?.22f:margin>0?-.10f:0)*urgency,.15f,.9f);
            tactic.mentality=Mathx.Clamp(m.awayBaseRisk+(margin<0?.25f:margin>0?-.17f:0)*urgency+Mathx.Clamp(men,-2,2)*AiManAdvantageMentality,.15f,.9f);
            float fitness=0;int countFit=0;foreach(var a in m.actors)if(a.side==1&&!a.sentOff&&a.slot>0){fitness+=a.fitness;countFit++;}
            tactic.pressing=Mathx.Clamp(m.awayBasePress-(countFit>0&&fitness/countFit<65?.12f:0)+(margin<0?.1f*urgency:0),.2f,.85f);
            if(crosses>=4)Emit("opponent-adjustment",1,null,"L’adversaire élargit sa couverture pour limiter les centres.");
            else if(through>=3)Emit("opponent-adjustment",1,null,"L’adversaire protège davantage la profondeur.");
            ExploitHighLine(m,tactic);
            m.awayObservedCrosses=m.metrics[0].crosses;m.awayObservedThrough=m.metrics[0].throughBalls;
            m.awayTacticalReviewAt=m.clock+10*m.SecondsPerMinute;
            if(plan!=m.awayPlan){m.awayPlan=plan;Emit("opponent-plan",1,null,plan=="chase"?"L’adversaire remonte son bloc et accélère pour revenir au score.":plan=="protect"?"L’adversaire abaisse son bloc et temporise pour protéger son avance.":"L’adversaire retrouve une approche équilibrée.");}
            }
            if(!replacementDue)return;
            if(m.restart<=0)return;
            m.awayReviewAt=m.clock+10*m.SecondsPerMinute;
            if(m.substitutions[1]>=5||m.awayWindows.Count>=3)return;
            int count=0;
            // Ordre FM : blessé d'abord (gardien compris, par un gardien), puis joueur averti exposé, puis fatigue.
            foreach(var actor in m.actors.Where(a=>!a.sentOff&&a.side==1).OrderByDescending(a=>a.injured).ThenByDescending(a=>BookedRisk(m,a)).ThenBy(a=>a.fitness).ThenBy(a=>a.slot).ToArray()){
                if(count>=2||m.substitutions[1]>=5)break;
                bool keeper=actor.slot==0,booked=BookedRisk(m,actor);
                if(keeper&&!actor.injured)continue;
                bool tired=actor.fitness<=90&&Data(actor).fitness-actor.fitness>=6;
                if(!actor.injured&&!booked&&!tired)continue;
                var slot=tactic.withoutBall[actor.slot];var role=slot.role;
                var replacement=roster.Values.Where(p=>p.unavailableDays<=0&&m.BelongsTo(p,1)&&!m.used.Contains(p.id)&&p.Goalkeeper==keeper&&p.Fit(role)>=.65f&&(actor.injured||booked||p.fitness>actor.fitness+5))
                    .OrderByDescending(p=>AiReplacementValue(p,role,slot.y,plan)).ThenBy(p=>p.id,StringComparer.Ordinal).FirstOrDefault();
                if(replacement==null)continue;
                float current=AiReplacementValue(Data(actor),role,slot.y,plan,actor.fitness);
                if(!actor.injured&&AiReplacementValue(replacement,role,slot.y,plan)<current*(booked?AiBookedSwapTolerance:.94f))continue;
                Substitute(1,actor.slot,replacement.id);count++;
            }
        }
        // Supériorité / infériorité numérique (cartons rouges) : par joueur d'écart, mentalité ±AiManAdvantageMentality,
        // et ligne abaissée de AiManDownLineDrop par joueur en moins (0–1).
        public const float AiManAdvantageMentality=.06f,AiManDownLineDrop=.05f;
        // Joueur averti exposé à un second jaune : défenseur ou milieu défensif (profondeur de poste < AiBookedRoleDepth) après la minute AiBookedFromMinute.
        public const int AiBookedFromMinute=55;
        public const float AiBookedRoleDepth=50f;      // profondeur du poste (0 = sa ligne de but, 100 = but adverse)
        public const float AiBookedSwapTolerance=.88f; // le remplaçant peut valoir 12 % de moins qu'un joueur averti
        // Remplacement selon le score : l'équipe menée fait entrer de l'impact offensif sur les postes avancés,
        // celle qui mène du sens défensif. Poids de 0 à AiPlanAttributeWeight sur la note (±4 % pour 20 points d'écart d'attribut).
        public const float AiPlanAttributeWeight=.002f,AiPlanAttackRoleDepth=45f;
        bool BookedRisk(MatchState m,Actor a)=>a.side==1&&a.slot>0&&a.yellows>0&&!a.sentOff&&m.Minute>=AiBookedFromMinute&&m.awayTactic.withoutBall[a.slot].y<AiBookedRoleDepth;
        static float AiReplacementValue(PlayerData p,string role,float depth,string plan,float fitness=-1)
        {
            float f=fitness<0?p.fitness:fitness;float value=p.rating*p.Fit(role)*(.55f+f*.0045f);
            if(plan=="chase"&&depth>=AiPlanAttackRoleDepth)value*=1+(p.Attribute("finishing")*.5f+p.Attribute("dribbling")*.5f-p.rating)*AiPlanAttributeWeight;
            else if(plan=="protect")value*=1+(p.Attribute("defensiveAwareness")*.5f+p.Attribute("standingTackle")*.5f-p.rating)*AiPlanAttributeWeight*(depth<AiPlanAttackRoleDepth?1:.5f);
            return value;
        }
    }
}
