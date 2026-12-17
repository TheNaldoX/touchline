using System;
using System.Linq;

namespace Touchline.Core
{
    public sealed class ChatOutcome { public float morale,trust;public string response;public bool deserved; }

    // Entretiens privés : féliciter, critiquer, parler du temps de jeu. Le résultat dépend de la personnalité
    // (Ambitieux, Collectif, Réservé, Exigeant) et de ce qui est mérité (note moyenne, écart de temps de jeu).
    public static class PrivateChats
    {
        public const string Praise="praise",Criticize="criticize",PlayingTime="playingtime",Reassure="reassure";
        public static readonly string[] All={Praise,Criticize,PlayingTime,Reassure};
        public static string Label(string kind)=>kind==Praise?"Féliciter":kind==Criticize?"Critiquer":kind==Reassure?"Rassurer":"Parler du temps de jeu";
        public const float LowMorale=65;   // sous ce moral, rassurer a un vrai effet
        public const float GoodRating=6.8f,PoorRating=6.2f;
        public const int MinAppsForJudgement=3,CooldownDays=7;

        // deserved : félicitation méritée / critique justifiée ; gap : appearanceShare - attendu (négatif = sous-utilisé).
        public static ChatOutcome Resolve(string personality,string kind,bool deserved,float gap)
        {
            var o=new ChatOutcome{deserved=deserved};
            switch(kind){
                case Praise:
                    o.morale=deserved?(personality=="Réservé"?1.5f:personality=="Exigeant"?1f:3f):(personality=="Exigeant"?-1f:.5f);
                    o.trust=deserved?1f:(personality=="Exigeant"||personality=="Ambitieux"?-1f:0);
                    o.response=deserved?personality=="Collectif"?"Merci, mais c'est le travail de tout le groupe.":personality=="Exigeant"?"Merci. Je sais que je peux encore monter d'un cran.":"Merci coach, ça fait plaisir.":"Je ne suis pas sûr d'avoir fait de quoi être félicité.";break;
                case Criticize:
                    if(deserved){o.morale=personality=="Exigeant"?-1f:personality=="Réservé"?-3f:-2f;o.trust=personality=="Exigeant"?2f:personality=="Ambitieux"?-.5f:1f;
                        o.response=personality=="Exigeant"?"Vous avez raison. Je dois faire mieux et je le sais.":personality=="Réservé"?"Je… je vais travailler pour corriger ça.":"Je comprends, je ferai le nécessaire.";}
                    else{o.morale=personality=="Réservé"?-5f:personality=="Ambitieux"?-4f:-3.5f;o.trust=-5f;o.response="Je trouve cette critique injuste. Je donne tout à l'entraînement.";}
                    break;
                case Reassure:
                    o.morale=deserved?(personality=="Réservé"?3.5f:personality=="Collectif"?2.5f:personality=="Exigeant"?1.5f:.5f):.5f;o.trust=deserved?(personality=="Ambitieux"?.5f:2f):0;
                    o.response=!deserved?"Merci, mais je vais bien, coach.":personality=="Réservé"?"Ça me fait du bien de l'entendre. Merci de ne pas m'avoir oublié.":personality=="Ambitieux"?"Des mots, c'est bien. J'attends surtout des minutes.":personality=="Exigeant"?"Je n'ai pas besoin d'être rassuré, mais merci.":"Merci coach, je sais que le groupe compte sur moi.";break;
                default:
                    if(gap>=-.05f){o.morale=1.5f;o.trust=1f;o.response="Vous me rassurez sur mon rôle. Merci de me le confirmer.";o.deserved=true;}
                    else if(personality=="Ambitieux"||personality=="Exigeant"){o.morale=-1f;o.trust=gap<-.2f?-1f:0;o.response="Je veux jouer davantage. Si ça ne change pas, il faudra en reparler sérieusement.";o.deserved=false;}
                    else if(personality=="Réservé"){o.morale=1f;o.trust=1f;o.response="Je comprends, je ne voulais pas faire d'histoires. Je patienterai.";o.deserved=false;}
                    else{o.morale=.5f;o.trust=.5f;o.response="Si c'est pour le bien du groupe, je peux attendre mon tour.";o.deserved=false;}
                    break;
            }
            return o;
        }
    }

    public partial class Career
    {
        // Note moyenne de la saison (null si trop peu de matchs).
        public float? SeasonAverageRating(string player)
        {
            var line=playerStats?.Where(l=>l.id==player&&l.club==club).OrderByDescending(l=>l.season).FirstOrDefault();
            return line!=null&&line.apps>=PrivateChats.MinAppsForJudgement?line.ratingSum/line.apps:(float?)null;
        }
        public ChatOutcome PrivateChat(Database db,string id,string kind)
        {
            OffPitch();var d=db.Find(id);if(d==null||d.team!=club||!life.players.Any(l=>l.id==id))throw new InvalidOperationException("Ce joueur n'appartient plus à votre effectif.");
            if(Array.IndexOf(PrivateChats.All,kind)<0)throw new ArgumentException("Entretien inconnu.");
            var p=Person(id);if(life.day-p.lastTalk<PrivateChats.CooldownDays)throw new InvalidOperationException("Laissez sept jours à votre dernier échange pour produire ses effets.");
            float? rating=SeasonAverageRating(id);string pers=CareerPersonality(id);
            bool deserved=kind==PrivateChats.Praise?rating>=PrivateChats.GoodRating:kind==PrivateChats.Reassure?p.morale<PrivateChats.LowMorale:kind==PrivateChats.Criticize&&rating<=PrivateChats.PoorRating;
            var contract=world?.contracts.FirstOrDefault(c=>c.player==id&&c.club==club);float gap=p.appearances/(float)Math.Max(1,life.matches)-MoodModel.ExpectedShare(contract?.role);
            var o=PrivateChats.Resolve(pers,kind,deserved,gap);
            p.morale=Mathx.Clamp(p.morale+o.morale,10,100);p.trust=Mathx.Clamp(p.trust+o.trust,0,100);p.lastTalk=life.day;
            DressingRoomReaction(db,id,kind,o);
            Mail("Vous",PrivateChats.Label(kind),"Entretien privé avec "+d.name+".",id,"talk");Mail(d.name,"Réponse",o.response,id,"talk");
            return o;
        }
    }
}
