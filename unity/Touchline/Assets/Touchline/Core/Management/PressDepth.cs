using System;
using System.Linq;

namespace Touchline.Core
{
    // Effets des réponses de conférence de presse : équipe, conseil, supporteurs. Deux réponses s'ajoutent aux trois
    // tons historiques : féliciter l'adversaire ("praise") et critiquer l'arbitrage ("blame").
    public struct PressEffect { public float team,board,supporters; }
    public static class PressDepth
    {
        public const string Praise="praise",Blame="blame";
        public static readonly string[] AllTones={"calm","ambition","protect",Praise,Blame};
        public static bool IsExtra(string tone)=>tone==Praise||tone==Blame;
        public static string Label(string tone)=>tone switch{"calm"=>"Rester mesuré","ambition"=>"Afficher de l'ambition","protect"=>"Protéger le groupe",Praise=>"Féliciter l'adversaire",Blame=>"Critiquer l'arbitrage",_=>tone};
        // result : -1 défaite, 0 nul, +1 victoire (0 avant le match).
        public static PressEffect Effect(string tone,string phase,int result)
        {
            bool loss=phase=="after"&&result<0,win=phase=="after"&&result>0;
            switch(tone){
                case "calm":return new PressEffect{team=loss?0:.25f,board=.3f,supporters=0};
                case "ambition":return new PressEffect{team=0,board=loss?-.5f:win?.5f:.2f,supporters=loss?-1:1};
                case "protect":return new PressEffect{team=loss?2:1,board=loss?-.3f:0,supporters=loss?.3f:0};
                case Praise:return new PressEffect{team=loss?-.5f:0,board=.4f,supporters=loss?-.5f:.3f};
                default:return new PressEffect{team=loss?1.5f:.5f,board=loss?-1.2f:-.8f,supporters=loss?.8f:-.3f};
            }
        }
        public static string Reply(string tone,string phase,int index)
        {
            string[] before=tone==Praise?new[]{"Cet adversaire est dangereux et bien entraîné. Nous le respectons.","Nous avons beaucoup de respect pour leur jeu, mais nous viendrons gagner.","Ils ont de la qualité ; mes joueurs sont préparés à ce défi."}
                :new[]{"Nous espérons une arbitrage équitable, ce n'est pas toujours le cas.","Nous jouerons sans nous plaindre, mais l'arbitrage doit être à la hauteur.","Je demande de la protection pour mes joueurs de la part des arbitres."};
            string[] after=tone==Praise?new[]{"Il faut féliciter l'adversaire, il a mérité son résultat.","Ils ont été meilleurs dans certains secteurs, nous devons le reconnaître.","Je salue leur prestation, et je demande une réaction à mes joueurs."}
                :new[]{"Certaines décisions arbitrales ont pesé sur le match, c'est un fait.","Nous avons été pénalisés ; je ne chercherai pas d'excuses mais je note ces décisions.","Mon équipe méritait mieux que ces décisions arbitrales."};
            return (phase=="before"?before:after)[Math.Max(0,Math.Min(2,index))];
        }
    }

    public partial class Career
    {
        // Conseil et supporteurs : appliqués une seule fois par rencontre et par phase (pas de gain en répétant la conférence).
        void ApplyPressBoardEffects(PressContext context,string[] answers)
        {
            bool already=world.press.Any(p=>p.fixture==context.fixture.id&&p.phase==context.phase);if(already)return;
            RecordQuote(context,answers);MediaReact(context,answers);
            float board=0,supporters=0;foreach(var a in answers){var e=PressDepth.Effect(a,context.phase,context.result);board+=e.board;supporters+=e.supporters;}
            life.boardTrust=Mathx.Clamp(life.boardTrust+board/answers.Length*PressBoardScale,0,100);
            if(PressDepth.IsExtra(answers[0])||answers.Any(PressDepth.IsExtra))world.supporterTrust=Mathx.Clamp(world.supporterTrust+supporters/answers.Length,0,100);
        }
        public const float PressBoardScale=1.5f;
    }
}
