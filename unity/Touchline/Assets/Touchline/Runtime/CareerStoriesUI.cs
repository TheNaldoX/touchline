using System;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Histoires de carrière : choix dans la boîte de réception, onglet « Groupe » du Vestiaire (cohésion, leaders,
    // clans, rivalités) et démission dans Carrière. Logique dans Core/Management/CareerStories.cs.
    public sealed partial class TouchlineApp
    {
        // Boutons de décision d'un message d'histoire (une rangée qui passe à la ligne, lisible plié et déplié).
        void StoryActions(VisualElement panel,ClubMessage m)
        {
            var story=Career.StoryFor(m);if(story==null)return;
            Text(panel,"Votre décision","eyebrow");var row=Row(panel,"inbox-thread-actions");row.style.flexWrap=Wrap.Wrap;
            foreach(var option in StoryRules.Options(story.kind))
            {
                var key=option.key;var b=Button(row,option.label,()=>RunDecision(()=>{if(Career.StoryFor(m)==null)throw new InvalidOperationException("Ce dossier n’est plus ouvert.");Career.ResolveStory(Database,story.id,key);}));
                b.name="story-"+story.kind+"-"+key;if(key==story.options[0])b.AddToClassList("primary");
            }
        }

        void LockerGroup(VisualElement s)
        {
            Career.EnsureStories();var cohesion=Career.DressingCohesion;
            StatStrip(s,"group-stats",
                ("cohésion · "+Core.Career.CohesionLabel(cohesion),Mathf.RoundToInt(cohesion)+" / 100",null),
                ("effet sur la forme",(Career.DressingRoomModifier()*100).ToString("+0.0;-0.0;0.0")+" %",null),
                ("réputation · "+Core.Career.ReputationTier(Career.life.reputation),Mathf.RoundToInt(Career.life.reputation).ToString(),null));
            Text(s,"Cohésion au-dessus de 50 : bonus sur la forme, en dessous : malus.","muted");
            Heading(s,"Leaders");
            foreach(var id in Career.DressingLeaders(Database)){var d=Database.Find(id);var card=Card(s);Text(card,d.name+" · "+Career.PlayerArchetype(Database,id),"section-title");Text(card,"Moral "+Mathf.RoundToInt(Career.Person(id).morale)+" · confiance "+Mathf.RoundToInt(Career.Person(id).trust),"footnote");}
            Heading(s,"Clans");
            var groups=Career.DressingGroups(Database);if(groups.Count==0)Text(s,"Aucun groupe de trois joueurs ou plus de même nationalité.","empty-state");
            foreach(var g in groups.Take(4)){var card=Card(s);Text(card,g.Key+" · "+g.Value.Count+" joueurs","section-title");Text(card,"Moral moyen "+Mathf.RoundToInt(g.Value.Average(id=>Career.Person(id).morale)),"footnote");}
            Heading(s,"Rivalités");
            var rivals=Career.Rivalries().ToList();if(rivals.Count==0)Text(s,"Aucune rivalité pour l’instant. Un derby, une lourde défaite ou un transfert chez un concurrent en feront naître.","empty-state");
            foreach(var r in rivals){var card=Card(s);Text(card,ClubName(r.rival)+" · intensité "+Mathf.RoundToInt(r.heat)+" / 100","section-title");Text(card,(r.origin=="derby"?"Derby":r.origin=="revanche"?"Revanche à prendre":"Transfert")+" · bilan "+r.wins+" V / "+r.losses+" D","footnote");}
        }

        void ResignControl(VisualElement s)
        {
            if(!Career.CanResign)return;
            var b=Button(s,"Démissionner",()=>Confirm("Quitter votre poste ?","Vous libérez le poste et perdez un peu de réputation (moins qu’un licenciement). Vous pourrez postuler ailleurs sept jours plus tard.",()=>RunDecision(()=>Career.ResignManager(Database))));b.name="career-resign";
        }
    }
}
