using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    public sealed partial class TouchlineApp
    {
        string squadGroup="Tous",squadPosition="Tous postes",squadSort="Sélection";bool squadDescending;
        bool SquadAvailable(PlayerData p){var actor=Career.match?.actors.FirstOrDefault(a=>a.id==p.id);return Career.Available(p.id)&&actor?.sentOff!=true&&actor?.injured!=true;}
        string SquadStatus(PlayerData p)
        {
            var m=Career.match;var actor=m?.actors.FirstOrDefault(a=>a.id==p.id);
            if(actor?.sentOff==true)return "Exclu";
            if(actor?.injured==true||Career.Injury(p.id)!=null)return "Blessé";
            if(!Career.Available(p.id))return "Indisponible";
            if(m?.pendingSubstitutions?.Any(s=>s.incoming==p.id)==true)return "Entrée préparée";
            if(m?.pendingSubstitutions?.Any(s=>s.outgoing==p.id)==true)return "Sortie préparée";
            if(actor!=null)return "Sur le terrain";
            if(m?.used.Contains(p.id)==true)return "Sorti";
            return Lineup.Contains(p.id)?"Titulaire":"Banc";
        }
        // Hauteur unique des lignes : doit valoir la hauteur USS de .squad-player-row (3 lignes de texte + marges).
        const int SquadRowHeight=88;
        static readonly string[] SquadSortLabels={"Sélection","Condition","Nom","Âge","Niveau","Valeur","Poste"};
        static readonly string[] SquadGroupLabels={"Tous","Disponibles","À ménager","Indisponibles","Favoris"};
        string squadSelected;bool squadTwoPane;Action<string> squadSelect;
        // Vrai sur l'écran déplié : liste et fiche résumée côte à côte (pas de modale pour parcourir l'effectif).
        bool SquadSplit=>!root.ClassListContains("narrow")&&!root.ClassListContains("short-wide");
        // Bandeau de l'effectif (refonte) : disponibilité, blessés, condition moyenne, âge moyen, masse salariale.
        void SquadOverviewStrip(System.Collections.Generic.IEnumerable<PlayerData> players)
        {
            var list=players.ToList();if(list.Count==0)return;
            int available=list.Count(p=>Career.Available(p.id)),injured=list.Count(p=>Career.Injury(p.id)!=null);float fitness=list.Average(p=>PlayerFitness(p));
            StatStrip(content,"squad-overview",("disponibles",available+"/"+list.Count,null),("blessés",injured.ToString(),injured>0?ToneRed:null),("condition",fitness.ToString("0")+" %",fitness<TiredFitness?ToneOrange:ToneLime),
                ("âge moyen",list.Average(p=>p.age).ToString("0.0",French),null),("salaires / mois",Money(Core.Career.MonthlySalary(list.Sum(p=>p.wage))),null));
        }
        void Squad()
        {
            var title=Row(content,"squad-title");Heading(title,"Votre effectif");var actions=Row(title,"squad-title-actions");Button(actions,"Comparer",()=>ComparePlayer(squadSelected??Lineup[0])).name="squad-compare";Button(actions,"Préparer le onze",()=>Navigate("Tactique")).AddToClassList("primary");
            var squad=Database.Squad(Career.club);var summary=Text(title,"","muted");summary.name="squad-summary";summary.PlaceBehind(actions);SquadOverviewStrip(squad);
            var searchField=new TextField("Rechercher"){value=search,name="squad-search"};searchField.AddToClassList("squad-search");content.Add(searchField);
            var filters=Row(content,"squad-filters");
            var position=new DropdownField(new List<string>{"Tous postes","GB","DEF","MIL","ATT"},squadPosition){name="squad-position",tooltip="Filtrer les postes",formatListItemCallback=FrenchFootballPositions.Label,formatSelectedValueCallback=FrenchFootballPositions.Label};filters.Add(position);
            var group=new DropdownField(new List<string>(SquadGroupLabels),squadGroup){name="squad-group",tooltip="Filtrer la disponibilité ou les favoris"};filters.Add(group);
            var sort=new DropdownField(new List<string>(SquadSortLabels),squadSort){name="squad-sort",tooltip="Ordre de l’effectif"};filters.Add(sort);
            var desc=Button(filters,squadDescending?"↓":"↑",null);desc.name="squad-sort-direction";desc.AddToClassList("squad-reset");desc.AddToClassList("squad-sort-dir");desc.tooltip="Inverser l’ordre";
            var empty=new VisualElement();empty.AddToClassList("empty-card");empty.name="squad-empty";var emptyText=Text(empty,"","empty-state");content.Add(empty);
            squadTwoPane=SquadSplit;var split=Row(content,"squad-split");split.EnableInClassList("squad-split-on",squadTwoPane);split.style.flexGrow=1;
            var list=new ListView{name="squad-list",fixedItemHeight=SquadRowHeight,selectionType=SelectionType.None,virtualizationMethod=CollectionVirtualizationMethod.FixedHeight};list.AddToClassList("squad-list");split.Add(list);
            VisualElement detail=null;if(squadTwoPane){detail=new VisualElement{name="squad-detail"};detail.AddToClassList("squad-detail");split.Add(detail);}
            portraits??=gameObject.AddComponent<PortraitStore>();var visible=new List<PlayerData>();
            list.makeItem=()=>new SquadPlayerRow(this);
            list.bindItem=(element,index)=>BindSquadRow((SquadPlayerRow)element,visible[index],index);
            list.unbindItem=(element,index)=>((SquadPlayerRow)element).Release();
            squadSelect=id=>{squadSelected=id;if(detail!=null)SquadDetail(detail,id);list.RefreshItems();};
            void Populate(){
                var eleven=Lineup;var query=new PlayerListQuery{text=search,position=squadPosition,group=(PlayerGroup)Math.Max(0,Array.IndexOf(SquadGroupLabels,squadGroup)),sort=(PlayerSort)Math.Max(0,Array.IndexOf(SquadSortLabels,squadSort)),descending=squadDescending};
                visible=PlayerListView.Apply(squad,query,SquadAvailable,PlayerFitness,p=>{int i=Array.IndexOf(eleven,p.id);return i<0?99:i;},Career.favouritePlayers);
                summary.text=visible.Count+" / "+squad.Count+" joueurs · "+squad.Count(SquadAvailable)+" disponibles · "+squad.Count(p=>SquadAvailable(p)&&PlayerFitness(p)<PlayerListView.RestBelowFitness)+" à ménager"+(Career.favouritePlayers?.Count>0?" · "+squad.Count(p=>Career.IsFavourite(p.id))+" favori(s)":"");
                emptyText.text=squadGroup=="Favoris"&&PlayerListView.ActiveFilters(query)==1?"Aucun favori. Touchez l’étoile d’un joueur pour l’épingler en haut de vos listes.":"Aucun joueur ne correspond à ces filtres. Touchez « Effacer » pour tout afficher.";
                empty.style.display=visible.Count==0?DisplayStyle.Flex:DisplayStyle.None;split.style.display=visible.Count==0?DisplayStyle.None:DisplayStyle.Flex;
                if(squadTwoPane&&visible.Count>0&&(squadSelected==null||!visible.Any(p=>p.id==squadSelected)))squadSelected=visible[0].id;
                list.itemsSource=visible;list.Rebuild();if(detail!=null&&visible.Count>0)SquadDetail(detail,squadSelected);
            }
            void Requery(){ListToTop(list);Populate();}
            var reset=Button(filters,"Effacer",()=>{search="";squadPosition="Tous postes";squadGroup="Tous";squadSort="Sélection";squadDescending=false;desc.text="↑";searchField.SetValueWithoutNotify(search);position.SetValueWithoutNotify(squadPosition);group.SetValueWithoutNotify(squadGroup);sort.SetValueWithoutNotify(squadSort);Requery();});reset.name="squad-reset";reset.AddToClassList("squad-reset");
            desc.clicked+=()=>{squadDescending=!squadDescending;desc.text=squadDescending?"↓":"↑";Requery();};
            searchField.RegisterValueChangedCallback(e=>{search=e.newValue;Requery();});position.RegisterValueChangedCallback(e=>{squadPosition=e.newValue;Requery();});group.RegisterValueChangedCallback(e=>{squadGroup=e.newValue;Requery();});sort.RegisterValueChangedCallback(e=>{squadSort=e.newValue;Requery();});Populate();
        }
        // Fiche résumée du panneau de droite (écran déplié) : l'essentiel et les actions fréquentes en une touche.
        void SquadDetail(VisualElement pane,string id)
        {
            pane.Clear();var p=Database.Find(id);if(p==null)return;
            Text(pane,p.name,"section-title");Text(pane,"N° "+p.number+" · "+p.age+" ans","muted");var roles=Text(pane,"Postes : "+FrenchFootballPositions.CompactList(p.positions??new[]{p.position}),"muted");roles.name="squad-detail-positions";roles.style.whiteSpace=WhiteSpace.Normal;
            Text(pane,SquadStatus(p)+" · condition "+PlayerFitness(p).ToString("0")+" % · moral "+p.morale.ToString("0")+" %",SquadAvailable(p)?"squad-detail-status":"status-warning");
            // Actions juste sous le nom : visibles sans défiler, quelle que soit la hauteur du volet.
            var buttons=Row(pane,"squad-detail-actions");
            Button(buttons,"Fiche complète",()=>PlayerProfile(id)).AddToClassList("primary");
            Button(buttons,"Comparer",()=>ComparePlayer(id));
            var star=Button(buttons,Career.IsFavourite(id)?"★ Favori":"☆ Épingler",null);star.clicked+=()=>{ToggleFavouriteUI(id);star.text=Career.IsFavourite(id)?"★ Favori":"☆ Épingler";};star.name="squad-detail-favourite";
            var facts=Row(pane,"squad-detail-facts");
            void Fact(string label,string value){var c=new VisualElement();c.AddToClassList("squad-detail-fact");Text(c,label,"eyebrow");Text(c,value,"squad-detail-value");facts.Add(c);}
            Fact("VALEUR",Money(p.value));Fact("SALAIRE / MOIS",Money(Core.Career.MonthlySalary(p.wage)));if(!string.IsNullOrEmpty(p.contractUntil))Fact("CONTRAT",DateTime.TryParse(p.contractUntil,CultureInfo.InvariantCulture,DateTimeStyles.None,out var until)?until.ToString("d MMM yyyy",French):p.contractUntil);
            var line=Career.PlayerStatHistory(id).LastOrDefault();var noted=SquadNote(id);
            Text(pane,line==null?"Aucun match officiel enregistré.":"Saison "+line.season+" : "+line.apps+" match(s) · "+line.goals+" but(s) · "+line.assists+" passe(s) décisive(s) · note "+line.Rating.ToString("0.0",French)+(noted==null?"":" · dernière note "+noted.Value.last.ToString("0.0",French)),"muted");
        }
        // Épingle ou retire un joueur, enregistre et confirme par un toast ; ne reconstruit pas l'écran.
        void ToggleFavouriteUI(string id)
        {
            bool now=Career.ToggleFavourite(id);SaveSoon();string who=Database.Find(id)?.name??"Joueur";if(now)Toast(who+" ajouté aux favoris");else ToastUndo(who+" retiré des favoris",()=>ToggleFavouriteUI(id));
            squadSelect?.Invoke(squadSelected);
        }
        sealed class SquadPlayerRow:VisualElement
        {
            public string player;public int version;public readonly Image photo;public readonly Label initials,identity,detail,status,condition;public readonly ProgressBar fitness;public readonly Button open,star;
            public SquadPlayerRow(TouchlineApp app)
            {
                AddToClassList("squad-player-row");AddToClassList("no-name-link");var portrait=new VisualElement();portrait.AddToClassList("squad-row-portrait");Add(portrait);initials=Text(portrait,"","squad-row-initials");photo=new Image{scaleMode=ScaleMode.ScaleToFit};photo.AddToClassList("squad-row-photo");portrait.Add(photo);
                var copy=new VisualElement();copy.AddToClassList("squad-row-copy");Add(copy);identity=Text(copy,"","squad-row-name");detail=Text(copy,"","squad-row-detail");status=Text(copy,"","squad-row-status");
                Vector2 down=Vector2.zero;bool pressed=false;// Toute la ligne (portrait, jauge, marges) est tactile, sauf les boutons étoile et fiche. En deux volets : un premier toucher sélectionne, un second sur la ligne déjà choisie ouvre la fiche.
                bool OnButton(VisualElement t){for(var v=t;v!=null&&v!=this;v=v.parent)if(v is Button)return true;return false;}
                RegisterCallback<PointerDownEvent>(e=>{if(OnButton(e.target as VisualElement))return;down=e.position;pressed=true;});RegisterCallback<PointerCancelEvent>(_=>pressed=false);RegisterCallback<PointerUpEvent>(e=>{if(pressed&&Vector2.Distance(down,e.position)<8&&player!=null){if(app.squadTwoPane&&app.squadSelect!=null&&app.squadSelected!=player)app.squadSelect(player);else app.PlayerProfile(player);}pressed=false;});
                var state=new VisualElement();state.AddToClassList("squad-row-fitness");Add(state);condition=Text(state,"","squad-row-condition");fitness=new ProgressBar{lowValue=0,highValue=100};state.Add(fitness);
                star=Button(this,"☆",()=>{if(player!=null)app.ToggleFavouriteUI(player);});star.AddToClassList("squad-fav");open=Button(this,"Fiche",()=>{if(player!=null)app.PlayerProfile(player);});open.AddToClassList("squad-open");RegisterCallback<DetachFromPanelEvent>(_=>Release());
            }
            public void Release(){version++;player=null;photo.image=null;photo.style.display=DisplayStyle.None;initials.style.display=DisplayStyle.Flex;}
        }
        void BindSquadRow(SquadPlayerRow row,PlayerData p,int index)
        {
            row.Release();row.player=p.id;row.name="squad-row-"+p.id;row.open.name="squad-open-"+p.id;row.EnableInClassList("squad-even",index%2==0);row.EnableInClassList("squad-selected",squadTwoPane&&p.id==squadSelected);row.open.style.display=squadTwoPane?DisplayStyle.None:DisplayStyle.Flex;bool fav=Career.IsFavourite(p.id);row.star.text=fav?"★":"☆";row.star.EnableInClassList("squad-fav-on",fav);row.star.name="squad-fav-"+p.id;row.star.tooltip=fav?"Retirer des favoris":"Épingler ce joueur";row.initials.text=string.Concat(p.name.Split(' ').Where(s=>s.Length>0).Take(2).Select(s=>s.Substring(0,1)));
            row.identity.text=p.name;row.identity.tooltip=p.name;row.detail.text=p.number+" · "+Core.FootballPositions.RowList(p)+" · "+p.age+" ans"+SquadNoteText(p.id);row.detail.tooltip=FrenchFootballPositions.PlayerList(p);row.status.text=SquadStatus(p);float condition=PlayerFitness(p);row.condition.text=condition.ToString("0")+" %";row.fitness.value=condition;row.EnableInClassList("squad-warning",condition<85||!SquadAvailable(p));
            int version=row.version;portraits.Load(p.id,texture=>{if(row.player!=p.id||row.version!=version||texture==null)return;row.photo.image=texture;row.photo.style.display=DisplayStyle.Flex;row.initials.style.display=DisplayStyle.None;});
        }
    }
}
