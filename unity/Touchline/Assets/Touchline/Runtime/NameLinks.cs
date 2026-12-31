using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Tout nom de joueur ou de club affiché seul dans une étiquette ouvre sa fiche, dans tous les écrans (effectif, classements,
    // résultats, feuille de match, transferts, messagerie, statistiques, notes, formation, recrutement, histoire du club).
    // Un seul gestionnaire de toucher à la racine : il fonctionne aussi pour les listes virtualisées, sans câblage écran par écran.
    // Les boutons, champs de saisie et gestes déjà traités (la navigation a changé pendant le toucher) sont laissés tranquilles.
    // Une ligne de liste sans action (ListItem sans geste : résultat, palmarès, archive) n'est pas un bouton pour cette règle : ses noms ouvrent leur fiche.
    public sealed partial class TouchlineApp
    {
        public const string NameLinkClass="name-link",StaticRowClass="tl-item-static";
        int navigationSerial,serialAtClick;
        PlayerData[] linkedPlayers;Dictionary<string,string> playerByName;
        ClubData[] linkedClubs;Dictionary<string,string> clubByName;
        IVisualElementScheduledItem nameLinkCue;

        void InstallNameLinks()
        {
            root.RegisterCallback<PointerDownEvent>(_=>serialAtClick=navigationSerial,TrickleDown.TrickleDown);
            root.RegisterCallback<ClickEvent>(OnNameClick);
            nameLinkCue=root.schedule.Execute(MarkNameLinks).Every(700);
        }
        static bool InsideControl(VisualElement element,VisualElement stop)
        {
            for(var v=element;v!=null&&v!=stop;v=v.parent)
                if(v is Button&&!v.ClassListContains(StaticRowClass)||v is TextField||v is DropdownField||v is Toggle||v is Slider||v is NumberField||v is Foldout||v.ClassListContains("no-name-link"))return true;
            return false;
        }
        void IndexNames()
        {
            if(Database?.players!=null&&!ReferenceEquals(linkedPlayers,Database.players)){
                linkedPlayers=Database.players;playerByName=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
                foreach(var p in linkedPlayers){if(p?.name==null)continue;
                    if(!playerByName.TryGetValue(p.name,out var known))playerByName[p.name]=p.id;
                    else if(known!=null&&known!=p.id)playerByName[p.name]=Career!=null&&p.team==Career.club?p.id:(Database.Find(known)?.team==Career?.club?known:null);} // homonymes : le joueur du club géré, sinon aucun lien
            }
            if(Database?.clubs!=null&&!ReferenceEquals(linkedClubs,Database.clubs)){
                linkedClubs=Database.clubs;clubByName=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
                foreach(var c in linkedClubs)if(c?.name!=null&&!clubByName.ContainsKey(c.name))clubByName[c.name]=c.id;
            }
        }
        // Textes candidats d'une étiquette : entière, avant « · », sans numéro de maillot en tête.
        static IEnumerable<string> NameCandidates(string text)
        {
            if(string.IsNullOrWhiteSpace(text)||text.Length>60)yield break;
            text=text.Trim();yield return text;
            int dot=text.IndexOf(" · ",StringComparison.Ordinal);if(dot>0){text=text.Substring(0,dot).Trim();yield return text;}
            int k=0;while(k<text.Length&&char.IsDigit(text[k]))k++;
            if(k>0&&k<text.Length-1&&(text[k]=='.'||text[k]==' ')){var rest=text.Substring(k+1).Trim();if(rest.Length>0)yield return rest;}
        }
        // (kind, id) du nom que porte cette étiquette, ou null.
        (bool player,string id)? ResolveName(string text)
        {
            if(Database==null||launchMenuVisible)return null;IndexNames();
            foreach(var candidate in NameCandidates(text)){
                if(playerByName!=null&&playerByName.TryGetValue(candidate,out var pid)&&pid!=null)return (true,pid);
                if(clubByName!=null&&clubByName.TryGetValue(candidate,out var cid))return (false,cid);
            }
            return null;
        }
        void OnNameClick(ClickEvent e)
        {
            if(navigationSerial!=serialAtClick||launchMenuVisible||Career==null)return;
            var label=e.target as Label;if(label==null||InsideControl(label,root))return;
            var hit=ResolveName(label.text);
            if(hit==null){
                // Nom intégré dans une phrase (actualité, message, résultat) : une seule fiche → ouverture directe, sinon choix.
                var inside=NamesInside(label.text);if(inside.Length==0)return;e.StopPropagation();
                if(inside.Length==1){OpenNamed(inside[0]);return;}
                var panel=Modal("Ouvrir une fiche");var list=Scroll(panel);
                foreach(var n in inside){var target=n;Button(list,target.label,()=>OpenNamed(target)).name="name-choice";}
                return;
            }
            e.StopPropagation();
            if(hit.Value.player)PlayerProfile(hit.Value.id);else ClubProfile(hit.Value.id);
        }
        const int SentenceMaxLength=140,SentenceMaxNames=4,SentenceMinNameLength=6; // phrases courtes seulement ; fiches proposées ; évite les noms trop courts (faux positifs)
        readonly Dictionary<string,(bool player,string id,string label)[]> sentenceNames=new Dictionary<string,(bool,string,string)[]>();
        (bool player,string id,string label)[] NamesInside(string text)
        {
            if(Database==null||launchMenuVisible||string.IsNullOrEmpty(text)||text.Length>SentenceMaxLength)return Array.Empty<(bool,string,string)>();
            IndexNames();if(sentenceNames.TryGetValue(text,out var known))return known;
            if(sentenceNames.Count>400)sentenceNames.Clear();
            var found=new List<(bool,string,string)>();
            if(clubByName!=null)foreach(var kv in clubByName)if(kv.Key.Length>=SentenceMinNameLength&&text.IndexOf(kv.Key,StringComparison.OrdinalIgnoreCase)>=0){found.Add((false,kv.Value,kv.Key));if(found.Count>=SentenceMaxNames)break;}
            if(playerByName!=null&&found.Count<SentenceMaxNames)foreach(var kv in playerByName)if(kv.Value!=null&&kv.Key.Length>=SentenceMinNameLength&&kv.Key.IndexOf(' ')>0&&text.IndexOf(kv.Key,StringComparison.OrdinalIgnoreCase)>=0){found.Add((true,kv.Value,kv.Key));if(found.Count>=SentenceMaxNames)break;}
            var result=found.ToArray();sentenceNames[text]=result;return result;
        }
        void OpenNamed((bool player,string id,string label) n){if(n.player)PlayerProfile(n.id);else if(Career.world!=null)ClubProfile(n.id);}
        // Repère discret des noms touchables (couleur d'accent) sur l'écran affiché ; recalculé aussi après le défilement d'une liste.
        void MarkNameLinks()
        {
            if(launchMenuVisible||Career==null||Database==null)return;
            var scope=modal??content;if(scope==null)return;
            foreach(var label in scope.Query<Label>().ToList()){
                bool link=!InsideControl(label,scope)&&label.resolvedStyle.display!=DisplayStyle.None&&ResolveName(label.text)!=null;
                if(label.ClassListContains(NameLinkClass)!=link)label.EnableInClassList(NameLinkClass,link);
            }
        }
    }
}
