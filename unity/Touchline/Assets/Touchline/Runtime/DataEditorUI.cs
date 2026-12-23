using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Éditeur de données (Réglages) : joueurs (nom, poste, note, potentiel, club), clubs (nom, couleurs, maillots, stade) et création d'un club.
    // Les modifications forment un fichier de surcharge (OverridesStore) appliqué à la base d'une nouvelle carrière ; une carrière en cours n'est pas modifiée.
    public sealed partial class TouchlineApp
    {
        const int EditorMaxResults=20,EditorMinSearch=2;
        DatabaseOverrides editorData;VisualElement editorOverlay,editorBody;string editorTab="Joueurs";Label editorStatus;

        void ShowDataEditor()
        {
            CloseModal();editorOverlay?.RemoveFromHierarchy();editorData=OverridesStore.Read();editorTab="Joueurs";
            editorOverlay=new VisualElement{name="data-editor"};var o=editorOverlay;o.AddToClassList("cr-editor");o.style.position=UnityEngine.UIElements.Position.Absolute;o.style.left=o.style.right=o.style.top=o.style.bottom=0;o.style.backgroundColor=C32(10,15,28,252);o.style.alignItems=Align.Center;root.Add(o);
            var column=new VisualElement();column.style.width=Length.Percent(100);column.style.maxWidth=760;column.style.flexGrow=1;column.style.paddingLeft=column.style.paddingRight=16;column.style.paddingTop=20;column.style.paddingBottom=12;o.Add(column);
            var eyebrow=new Label("ÉDITEUR");eyebrow.style.color=C32(198,244,50,255);eyebrow.style.fontSize=14;eyebrow.style.unityFontStyleAndWeight=FontStyle.Bold;column.Add(eyebrow);
            var title=new Label("Données du jeu");title.style.color=Color.white;title.style.fontSize=28;title.style.unityFontStyleAndWeight=FontStyle.Bold;column.Add(title);
            var note=new Label(careerSelected&&!launchMenuVisible?"Les modifications s’appliqueront à votre prochaine carrière ; la carrière en cours ne change pas.":"Les modifications s’appliqueront à toute nouvelle carrière.");note.style.color=C32(152,162,184,255);note.style.fontSize=13;note.style.whiteSpace=WhiteSpace.Normal;column.Add(note);
            var tabs=new VisualElement();tabs.style.flexDirection=FlexDirection.Row;tabs.style.marginTop=8;tabs.style.marginBottom=6;column.Add(tabs);
            foreach(var tab in new[]{"Joueurs","Clubs","Créer un club"}){var t=tab;var b=new Button(()=>{editorTab=t;EditorTabs(tabs);EditorBody();});b.text=t;b.name="editor-tab-"+t;b.style.flexGrow=1;b.style.minHeight=48;tabs.Add(b);}
            EditorTabs(tabs);
            var scroll=new ScrollView(ScrollViewMode.Vertical);scroll.style.flexGrow=1;scroll.style.flexShrink=1;column.Add(scroll);editorBody=scroll;
            editorStatus=new Label("");editorStatus.name="editor-status";editorStatus.style.whiteSpace=WhiteSpace.Normal;editorStatus.style.fontSize=14;editorStatus.style.marginTop=6;column.Add(editorStatus);
            var actions=new VisualElement();actions.style.flexDirection=FlexDirection.Row;actions.style.justifyContent=Justify.SpaceBetween;actions.style.marginTop=8;column.Add(actions);
            var reset=new Button(()=>Confirm("Tout réinitialiser ?","Toutes vos modifications de joueurs et de clubs, et les clubs créés, seront supprimés définitivement.",EditorReset)){text="Tout réinitialiser",name="editor-reset"};reset.style.minHeight=48;actions.Add(reset);
            var close=new Button(()=>{editorOverlay.RemoveFromHierarchy();editorOverlay=null;});close.text="Fermer";close.name="editor-close";close.AddToClassList("primary");close.style.minHeight=48;actions.Add(close);
            EditorBody();
        }
        void EditorTabs(VisualElement tabs){foreach(var b in tabs.Children().OfType<Button>()){b.EnableInClassList("primary",b.text==editorTab);}}
        void EditorSay(string text,bool error){if(editorStatus==null)return;editorStatus.text=text;editorStatus.style.color=error?(Color)C32(255,120,90,255):C32(198,244,50,255);}
        void EditorReset(){OverridesStore.Reset();editorData=new DatabaseOverrides();bootCatalogue=null;bootOverrides="";EditorSay("Modifications supprimées. Redémarrez le jeu pour retrouver la base d’origine dans le choix du club.",false);EditorBody();}

        // Valide la surcharge modifiée par `change` sur une copie, l'écrit puis l'applique à la base affichée si aucune carrière n'est ouverte.
        bool EditorCommit(Action<DatabaseOverrides> change,string done)
        {
            var copy=JsonUtility.FromJson<DatabaseOverrides>(JsonUtility.ToJson(editorData));change(copy);
            var errors=copy.Validate(Database);if(errors.Count>0){EditorSay(string.Join("\n",errors.Take(3)),true);return false;}
            OverridesStore.Write(copy);editorData=copy;bootCatalogue=null;
            if(!careerSelected||launchMenuVisible){var kits=copy.Apply(Database);ClubKitCatalogue.Overrides=kits;}
            EditorSay(done,false);return true;
        }
        static TextField EditorField(VisualElement parent,string label,string value){var f=new TextField(label){value=value??""};f.style.marginTop=4;parent.Add(f);return f;}
        static Label EditorHeading(VisualElement parent,string text){var l=new Label(text);l.style.color=Color.white;l.style.fontSize=18;l.style.unityFontStyleAndWeight=FontStyle.Bold;l.style.marginTop=12;l.style.whiteSpace=WhiteSpace.Normal;parent.Add(l);return l;}

        void EditorBody()
        {
            editorBody.Clear();
            var summary=new Label(editorData.players.Count+" joueur(s) · "+editorData.clubs.Count+" club(s) modifié(s) · "+editorData.created.Count+" club(s) créé(s)");summary.style.color=C32(152,162,184,255);summary.style.fontSize=13;editorBody.Add(summary);
            if(editorTab=="Joueurs")EditorPlayers(editorBody);else if(editorTab=="Clubs")EditorClubs(editorBody);else EditorCreate(editorBody);
        }

        void EditorPlayers(VisualElement body)
        {
            var search=EditorField(body,"Rechercher un joueur",editorQuery);search.name="editor-player-search";var results=new VisualElement();body.Add(results);var form=new VisualElement();body.Add(form);
            void Fill()
            {
                results.Clear();var q=(search.value??"").Trim();if(q.Length<EditorMinSearch)return;
                foreach(var p in Database.players.Where(x=>x.name!=null&&x.name.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0).Take(EditorMaxResults)){
                    var player=p;var b=new Button(()=>EditorPlayerForm(form,player));b.text=player.name+" · "+ClubName(player.team)+" · "+Core.FootballPositions.Short(player.positions?.FirstOrDefault()??player.position)+" · "+Mathf.RoundToInt(player.rating);b.style.unityTextAlign=TextAnchor.MiddleLeft;b.style.minHeight=48;results.Add(b);
                }
            }
            search.RegisterValueChangedCallback(e=>{editorQuery=e.newValue;Fill();});Fill();
        }
        string editorQuery="";
        void EditorPlayerForm(VisualElement form,PlayerData p)
        {
            form.Clear();var edit=editorData.players.FirstOrDefault(e=>e.id==p.id);EditorHeading(form,p.name);
            var name=EditorField(form,"Nom",edit?.name??p.name);var roles=DatabaseOverrides.Positions.ToList();string role=edit?.position??p.positions?.FirstOrDefault()??"CM";if(role=="DM")role="CDM";if(role=="AM")role="CAM";if(!roles.Contains(role))role="CM";
            var position=new DropdownField("Poste",roles,roles.IndexOf(role));form.Add(position);
            var rating=new NumberField("Note",NumberSpec.Count(DatabaseOverrides.MinRating,DatabaseOverrides.MaxRating).Recommend(Mathf.RoundToInt(p.rating),"Actuelle")){value=Mathf.RoundToInt(edit!=null&&edit.rating>=0?edit.rating:p.rating),name="editor-player-rating"};form.Add(rating);
            var potential=new NumberField("Potentiel",NumberSpec.Count(DatabaseOverrides.MinRating,DatabaseOverrides.MaxRating).Recommend(Mathf.RoundToInt(p.potential),"Actuel")){value=Mathf.RoundToInt(edit!=null&&edit.potential>=0?edit.potential:p.potential),name="editor-player-potential"};form.Add(potential);
            var club=EditorField(form,"Club (nom exact ou début du nom)",ClubName(edit?.team??p.team));
            var add=new Button(()=>{
                string team=null;var q=(club.value??"").Trim();if(q.Length>0&&q!=ClubName(p.team)){var matches=Database.clubs.Where(c=>string.Equals(c.name,q,StringComparison.OrdinalIgnoreCase)).ToList();if(matches.Count==0)matches=Database.clubs.Where(c=>c.name.StartsWith(q,StringComparison.OrdinalIgnoreCase)).ToList();
                    if(matches.Count!=1){EditorSay(matches.Count==0?"Aucun club ne porte ce nom.":"Plusieurs clubs correspondent : précisez le nom.",true);return;}team=matches[0].id;}
                EditorCommit(c=>{c.players.RemoveAll(e=>e.id==p.id);c.players.Add(new PlayerEdit{id=p.id,name=name.value,position=position.value,rating=rating.intValue,potential=potential.intValue,team=team});},p.name+" : modification enregistrée.");
            });add.text="Enregistrer ce joueur";add.name="editor-player-save";add.AddToClassList("primary");add.style.minHeight=48;add.style.marginTop=10;form.Add(add);
        }

        void EditorClubs(VisualElement body)
        {
            var search=EditorField(body,"Rechercher un club",editorClubQuery);search.name="editor-club-search";var results=new VisualElement();body.Add(results);var form=new VisualElement();body.Add(form);
            void Fill()
            {
                results.Clear();var q=(search.value??"").Trim();if(q.Length<EditorMinSearch)return;
                foreach(var c in Database.clubs.Where(x=>!x.reserve&&x.name!=null&&x.name.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0).Take(EditorMaxResults)){
                    var club=c;var b=new Button(()=>EditorClubForm(form,club));b.text=club.name+" · "+(Database.leagues?.FirstOrDefault(l=>l.id==club.league)?.name??club.league);b.style.unityTextAlign=TextAnchor.MiddleLeft;b.style.minHeight=48;results.Add(b);
                }
            }
            search.RegisterValueChangedCallback(e=>{editorClubQuery=e.newValue;Fill();});Fill();
        }
        string editorClubQuery="";
        // Un bloc de champs de tenue (motif + quatre couleurs) avec aperçu ; renvoie une fonction qui lit le KitSpec saisi.
        Func<KitSpec> EditorKitFields(VisualElement parent,string title,KitSpec kit)
        {
            EditorHeading(parent,title);var preview=new VisualElement();preview.style.flexDirection=FlexDirection.Row;preview.style.height=34;preview.style.marginTop=4;parent.Add(preview);
            var pattern=new DropdownField("Motif",ClubKitCatalogue.Patterns.ToList(),Math.Max(0,Array.IndexOf(ClubKitCatalogue.Patterns,kit.pattern)));parent.Add(pattern);
            var primary=EditorField(parent,"Couleur principale (#RRGGBB)",kit.primary);var secondary=EditorField(parent,"Couleur secondaire",kit.secondary);var shorts=EditorField(parent,"Short",kit.shorts);var socks=EditorField(parent,"Chaussettes",kit.socks);
            var chips=new[]{primary,secondary,shorts,socks}.Select(f=>{var chip=new VisualElement();chip.style.flexGrow=1;chip.style.marginRight=4;chip.style.borderTopLeftRadius=chip.style.borderTopRightRadius=chip.style.borderBottomLeftRadius=chip.style.borderBottomRightRadius=8;preview.Add(chip);return chip;}).ToArray();
            void Paint(){var fields=new[]{primary,secondary,shorts,socks};for(int i=0;i<4;i++)chips[i].style.backgroundColor=ColorUtility.TryParseHtmlString(fields[i].value,out var c)?c:(Color)Color.gray;}
            foreach(var f in new[]{primary,secondary,shorts,socks})f.RegisterValueChangedCallback(_=>Paint());Paint();
            return ()=>{var k=new KitSpec{pattern=pattern.value,primary=primary.value,secondary=secondary.value,accent=secondary.value,shorts=shorts.value,socks=socks.value,numberColor=kit.numberColor,sponsorText=kit.sponsorText,sponsorTextColor=kit.sponsorTextColor,sleeveSponsorText=kit.sleeveSponsorText};return k;};
        }
        void EditorClubForm(VisualElement form,ClubData c)
        {
            form.Clear();var edit=editorData.clubs.FirstOrDefault(e=>e.id==c.id);EditorHeading(form,c.name);
            var name=EditorField(form,"Nom",edit?.name??c.name);var color=EditorField(form,"Couleur du club (#RRGGBB)",edit?.color??c.color);var stadium=EditorField(form,"Stade",edit?.stadium??c.stadium);
            var capacity=new NumberField("Capacité du stade",NumberSpec.Count(1000,120000,"places").Proportional().Recommend(c.stadiumCapacity,"Actuelle")){value=edit!=null&&edit.stadiumCapacity>=0?edit.stadiumCapacity:c.stadiumCapacity,name="editor-club-capacity"};form.Add(capacity);
            var kits=edit?.kits??ClubKitCatalogue.For(c.id,c.color);var home=EditorKitFields(form,"Maillot domicile",kits.home);var away=EditorKitFields(form,"Maillot extérieur",kits.away);var keeper=EditorKitFields(form,"Maillot gardien",kits.goalkeeper);
            var save=new Button(()=>EditorCommit(cfg=>{cfg.clubs.RemoveAll(e=>e.id==c.id);cfg.clubs.Add(new ClubEdit{id=c.id,name=name.value,color=color.value,stadium=stadium.value,stadiumCapacity=capacity.intValue,
                kits=new ClubKits{clubId=c.id,season=kits.season,source="Éditeur",home=home(),away=away(),third=kits.third,goalkeeper=keeper()}});},c.name+" : modification enregistrée."));
            save.text="Enregistrer ce club";save.name="editor-club-save";save.AddToClassList("primary");save.style.minHeight=48;save.style.marginTop=10;form.Add(save);
        }

        void EditorCreate(VisualElement body)
        {
            EditorHeading(body,"Nouveau club");var note=new Label("Le club reçoit 18 joueurs fictifs, à modifier ensuite dans l’onglet Joueurs. Il rejoint le championnat choisi à la prochaine carrière.");note.style.color=C32(152,162,184,255);note.style.fontSize=13;note.style.whiteSpace=WhiteSpace.Normal;body.Add(note);
            var name=EditorField(body,"Nom du club","");name.name="editor-new-name";
            var leagues=(Database.leagues??Array.Empty<LeagueData>()).Where(l=>!l.scoutingOnly).ToList();var league=new DropdownField("Championnat",leagues.Select(l=>l.name).ToList(),0);body.Add(league);
            var color=EditorField(body,"Couleur du club (#RRGGBB)","#1E6FD9");var stadium=EditorField(body,"Stade","");var capacity=new NumberField("Capacité du stade",NumberSpec.Count(1000,120000,"places").Proportional()){value=15000,name="editor-create-capacity"};body.Add(capacity);
            var create=new Button(()=>{
                if(leagues.Count==0){EditorSay("Aucun championnat disponible.",true);return;}
                var id=DatabaseOverrides.NewClubId(Database,editorData.created);var data=new ClubData{id=id,name=(name.value??"").Trim(),league=leagues[Math.Max(0,league.index)].id,color=color.value,stadium=string.IsNullOrWhiteSpace(stadium.value)?"Stade de "+(name.value??"").Trim():stadium.value.Trim(),stadiumCapacity=capacity.intValue,
                    playable=true,annualRevenue=40000000,financeSource="Club créé dans l’éditeur"};
                if(EditorCommit(cfg=>cfg.created.Add(new NewClubEdit{club=data,kits=ClubKitCatalogue.Fallback(id,data.color)}),data.name+" créé."))EditorBody();
            });create.text="Créer le club";create.name="editor-create";create.AddToClassList("primary");create.style.minHeight=48;create.style.marginTop=10;body.Add(create);
            foreach(var n in editorData.created){var l=new Label("• "+n.club.name+" · "+(Database.leagues?.FirstOrDefault(x=>x.id==n.club.league)?.name??""));l.style.color=Color.white;l.style.fontSize=14;body.Add(l);}
        }
    }
}
