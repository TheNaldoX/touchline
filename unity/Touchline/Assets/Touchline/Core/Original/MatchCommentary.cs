using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Une ligne du commentaire de match.
    public sealed class CommentaryLine
    {
        public int minute,side,weight;   // weight : 0 détail, 1 normal, 2 temps fort
        public string kind,text;
    }

    // Commentaire en français tiré des événements du moteur : variantes déterministes (graine, temps, type),
    // contexte du score, de la minute, de la zone et de la qualité de l'occasion. Aucun tirage dans le moteur.
    public static class MatchCommentary
    {
        static readonly HashSet<string> Silent=new HashSet<string>{"setup","opponent-adjustment","opponent-plan","substitution-cancelled","header","miscontrol","clearance","block"};

        static uint Hash(MatchState m,MatchEvent e,int salt)
        {
            unchecked{uint h=2166136261u^m.seed;h=(h^(uint)(e.time*10))*16777619u;foreach(char c in e.kind)h=(h^c)*16777619u;h=(h^(uint)salt)*16777619u;return h;}
        }
        static string Pick(MatchState m,MatchEvent e,int salt,params string[] options)=>options[(int)(Hash(m,e,salt)%(uint)options.Length)];

        // Profondeur normalisée vers le but adverse (-1 son but, +1 le but adverse) et largeur (-1..1).
        public static (float depth,float width) Local(MatchState m,MatchEvent e)
        {
            int dir=(e.side==0?1:-1)*(e.time>=m.HalfDuration?-1:1);
            return (Math.Max(-1,Math.Min(1,e.position.x*dir/52f)),Math.Max(-1,Math.Min(1,e.position.z/34f)));
        }
        static string Zone(float depth,float width)
        {
            if(depth>.7f&&Math.Abs(width)<.6f)return "dans la surface";
            if(depth>.45f)return Math.Abs(width)>.55f?"sur l'aile, dans le dernier tiers":"aux abords de la surface";
            if(depth>-.15f)return "dans l'entrejeu";
            return "dans son camp";
        }

        public static string Line(MatchState m,MatchEvent e,Func<string,string> name,string club,string other,int goalsFor,int goalsAgainst)
        {
            string who=string.IsNullOrEmpty(e.player)?club:name(e.player);
            var (depth,width)=Local(m,e);int minute=m.MinuteAt(e.time);bool late=minute>=80,early=minute<=5;
            switch(e.kind)
            {
                case "kickoff": return Pick(m,e,1,"C'est parti ! "+club+" et "+other+" se lancent dans la rencontre.","Le coup d'envoi est donné, le public est déjà bruyant.","Coup d'envoi. Les deux équipes entrent dans le vif du sujet.");
                case "interval": return goalsFor==goalsAgainst?Pick(m,e,2,"Mi-temps. Rien ne sépare les deux équipes ("+goalsFor+"-"+goalsAgainst+").","Pause. Tout reste à jouer à "+goalsFor+" partout."):
                    goalsFor>goalsAgainst?"Mi-temps. "+club+" rentre au vestiaire en tête ("+goalsFor+"-"+goalsAgainst+").":"Mi-temps. "+club+" est mené ("+goalsFor+"-"+goalsAgainst+") et devra réagir.";
                case "fulltime": return goalsFor==goalsAgainst?Pick(m,e,3,"Coup de sifflet final. Le partage des points est logique ("+goalsFor+"-"+goalsAgainst+").","C'est terminé sur un nul "+goalsFor+"-"+goalsAgainst+"."):
                    goalsFor>goalsAgainst?Pick(m,e,3,"Fin du match. "+club+" s'impose "+goalsFor+"-"+goalsAgainst+".","Victoire de "+club+" ("+goalsFor+"-"+goalsAgainst+") au coup de sifflet final."):
                    Pick(m,e,3,"Fin du match. "+club+" s'incline "+goalsFor+"-"+goalsAgainst+".","Défaite "+goalsFor+"-"+goalsAgainst+" pour "+club+", il faudra rebondir.");
                case "goal":
                {
                    int diff=goalsFor-goalsAgainst;bool own=e.text!=null&&e.text.Contains("propre but");
                    if(own)return Pick(m,e,4,"Contre son camp ! "+who+" trompe son propre gardien.","Quelle malchance pour "+who+", le ballon finit dans ses propres filets.");
                    string tail=diff==0?" Les deux équipes sont à égalité ("+goalsFor+"-"+goalsAgainst+").":diff==1&&goalsAgainst==0?" "+club+" ouvre le score.":diff>1?" L'écart se creuse ("+goalsFor+"-"+goalsAgainst+").":diff<0?" "+club+" revient ("+goalsFor+"-"+goalsAgainst+").":" "+club+" repasse devant ("+goalsFor+"-"+goalsAgainst+").";
                    string first=late&&diff==0?Pick(m,e,5,"ÉGALISATION dans le money time ! ","Le stade explose, c'est l'égalisation ! "):late&&diff==1?"Le but de la victoire, ou presque ! ":early?"Déjà un but ! ":Pick(m,e,5,"BUUUT ! ","But ! ","Il fait mouche ! ");
                    string how=depth>.7f?Pick(m,e,6,who+" conclut dans la surface.",who+" ne tremble pas devant le but."):Pick(m,e,6,who+" arme de loin et trouve la lucarne.",who+" frappe, le gardien est battu.");
                    return first+how+tail;
                }
                case "shot":
                    string quality=e.xg>=.3f?Pick(m,e,7,"Énorme occasion !","Grosse opportunité !"):e.xg>=.12f?Pick(m,e,7,"Belle tentative.","Ça passe près."):Pick(m,e,7,"Tentative lointaine.","Une frappe sans grand danger.");
                    return quality+" "+who+" tente sa chance "+Zone(depth,width)+".";
                case "save": return Pick(m,e,8,who+" s'impose dans les airs et capte le ballon.",who+" fait le job, rien à signaler.",who+" sécurise le ballon.");
                case "claim": return Pick(m,e,8,who+" sort bien et récupère le ballon.",who+" cueille le centre avec autorité.");
                case "woodwork": return Pick(m,e,9,"Le poteau ! "+who+" a tremblé sur son montant.","Ça claque sur la barre ! Pas de chance pour "+who+".");
                case "foul": return Pick(m,e,10,"Faute de "+who+", l'arbitre siffle.",who+" est pris en faute "+Zone(depth,width)+".","Coup franc après un contact de "+who+".");
                case "yellow": return Pick(m,e,11,"Carton jaune pour "+who+".",who+" prend un avertissement.");
                case "red": return Pick(m,e,12,"Carton rouge ! "+who+" est expulsé, "+club+" va devoir jouer à dix.","Exclusion de "+who+" ! Le match bascule.");
                case "injury": return Pick(m,e,13,who+" reste au sol, le staff médical intervient.","Inquiétude pour "+who+", touché et soigné sur la pelouse.");
                case "substitution": return string.IsNullOrEmpty(e.text)?"Changement dans l'équipe.":e.text;
                case "offside": return Pick(m,e,14,"Hors-jeu signalé, l'action de "+who+" est annulée.","Le drapeau se lève : "+who+" était devant la ligne.");
                case "tackle": return Pick(m,e,15,who+" arrive à temps et gagne son duel.",who+" glisse et récupère le ballon proprement.");
                case "interception": return Pick(m,e,16,who+" lit parfaitement la passe et l'intercepte.",who+" coupe la trajectoire et relance.");
                case "shout": return string.IsNullOrEmpty(e.text)?"Consignes depuis la ligne de touche.":e.text;
                case "assistant": return string.IsNullOrEmpty(e.text)?"L'adjoint souffle une idée au banc.":e.text;
                default: return e.text??"";
            }
        }

        static int Weight(string kind)=>kind switch{"goal"=>2,"red"=>2,"woodwork"=>2,"fulltime"=>2,"interval"=>1,"kickoff"=>1,"shot"=>1,"save"=>1,"yellow"=>1,"injury"=>1,"substitution"=>1,_=>0};

        // Ambiance du public à certains jalons, selon le score et la domination apparente jusque-là.
        static string Mood(MatchState m,int minute,int[] score,int[] shots,string club,string other)
        {
            int venue=m.venueSide==1?1:0;int leader=score[0]==score[1]?-1:score[0]>score[1]?0:1;
            bool tight=Math.Abs(score[0]-score[1])<=1;
            if(minute>=75&&tight&&leader!=-1)return leader==venue?"Le public pousse, il reste un quart d'heure à tenir.":"Le public se fait entendre, il reste un quart d'heure pour renverser la situation.";
            if(leader==1-venue&&minute>=30)return "Quelques sifflets descendent des tribunes, l'équipe reçue mène au score.";
            if(leader==venue&&minute>=30)return "L'ambiance est chaude dans le stade, l'équipe locale mène.";
            if(Math.Abs(shots[0]-shots[1])>=5)return (shots[0]>shots[1]?club:other)+" domine nettement, "+shots[0]+" tirs à "+shots[1]+".";
            return minute<=30?"Match équilibré, les deux équipes se testent.":"La rencontre reste équilibrée, "+shots[0]+" tirs à "+shots[1]+".";
        }

        // Fil complet du match, du plus ancien au plus récent. side 0 = club dirigé.
        public static List<CommentaryLine> Feed(MatchState m,Func<string,string> name,string club,string other,bool includeMinor=false)
        {
            var feed=new List<CommentaryLine>();var score=new int[2];var shots=new int[2];int nextMood=15;
            foreach(var e in m.events)
            {
                int minute=m.MinuteAt(e.time);
                while(minute>=nextMood&&nextMood<=75){feed.Add(new CommentaryLine{minute=nextMood,kind="mood",side=-1,weight=0,text=Mood(m,nextMood,score,shots,club,other)});nextMood+=15;}
                if(e.kind=="goal"){score[e.side]++;}
                if(e.kind=="shot"&&e.side>=0&&e.side<2)shots[e.side]++;
                if(Silent.Contains(e.kind)||e.kind=="kickoff"&&minute>0)continue;   // les engagements après un but ne se commentent pas
                int w=Weight(e.kind);if(w==0&&!includeMinor)continue;
                // Score vu du côté de l'équipe dont on parle.
                int side=Math.Max(0,Math.Min(1,e.side));
                feed.Add(new CommentaryLine{minute=minute,kind=e.kind,side=e.side,weight=w,text=Line(m,e,name,side==0?club:other,side==0?other:club,score[side],score[1-side])});
            }
            return feed;
        }
    }
}
