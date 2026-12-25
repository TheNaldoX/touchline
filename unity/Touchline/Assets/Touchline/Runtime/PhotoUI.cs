using System;
using System.Collections.Generic;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Fiche du club : bandeau de la ville et photo du stade (Wikimedia Commons, crédit discret) ; Paramètres : crédits de toutes les photos.
    // Sans photo, rien n'est affiché (aucun cadre vide, aucune erreur). Les textures sont libérées à la fermeture de la fiche.
    public sealed partial class TouchlineApp
    {
        const int PhotoCreditPage=40;
        void ClubPhotoBanner(VisualElement parent,ClubData club)
        {
            portraits??=gameObject.AddComponent<PortraitStore>();
            var city=portraits.PhotoOf("c:"+club.id);var stadium=portraits.PhotoOf("s:"+club.id);
            if(city==null&&stadium==null)return;
            var box=new VisualElement{name="club-photos"};box.AddToClassList("club-photos");parent.Add(box);
            if(city!=null)VenuePhoto(box,"c:"+club.id,"club-city-photo",city.label,city);
            if(stadium!=null)VenuePhoto(box,"s:"+club.id,"club-stadium-photo",string.IsNullOrEmpty(club.stadium)?stadium.label:club.stadium,stadium);
        }
        void VenuePhoto(VisualElement box,string key,string name,string caption,PhotoEntry entry)
        {
            var frame=new VisualElement{name=name+"-frame"};frame.AddToClassList("club-photo-frame");frame.AddToClassList(name+"-frame");frame.style.display=DisplayStyle.None;box.Add(frame);
            var image=new Image{scaleMode=ScaleMode.ScaleAndCrop,name=name};image.AddToClassList("club-photo-image");frame.Add(image);
            if(!string.IsNullOrEmpty(caption))Text(frame,caption,"club-photo-caption").name=name+"-caption";
            Text(frame,entry.CreditLine,"club-photo-credit").name=name+"-credit";
            frame.RegisterCallback<DetachFromPanelEvent>(_=>{image.image=null;portraits?.Release(key);});
            portraits.Load(key,texture=>{if(texture==null||frame.panel==null)return;image.image=texture;frame.style.display=DisplayStyle.Flex;});
        }

        // Paramètres > Crédits des photos : auteur et licence de chaque photo (obligation CC BY et CC BY-SA), par pages et avec recherche.
        void PhotoCreditsScreen()
        {
            var index=PhotoArchive.Index;var panel=Modal("Crédits des photos");panel.name="photo-credits";var s=Scroll(panel);
            Text(s,"Photos de joueurs, de stades et de villes : Wikimedia Commons, licences libres (CC0, domaine public, CC BY, CC BY-SA). Données dans le domaine public (CC0). Les images sont redimensionnées et recadrées.","muted");
            Text(s,index.Count==0?"Aucune photo dans cette version.":index.CountOf(PhotoEntry.PlayerKind)+" joueurs, "+index.CountOf(PhotoEntry.StadiumKind)+" stades, "+index.CountOf(PhotoEntry.CityKind)+" villes.","section-title").name="photo-credits-count";
            if(index.Count==0)return;
            var search=new TextField("Rechercher un auteur, un lieu ou une licence"){name="photo-credits-search"};s.Add(search);
            var list=new VisualElement{name="photo-credits-list"};s.Add(list);var pager=Row(s,"photo-credits-pager");
            int page=0;List<PhotoEntry> items=null;
            void Fill()
            {
                list.Clear();pager.Clear();items??=index.Credits(search.value);
                int pages=Math.Max(1,(items.Count+PhotoCreditPage-1)/PhotoCreditPage);page=Math.Max(0,Math.Min(page,pages-1));
                foreach(var e in items.Skip(page*PhotoCreditPage).Take(PhotoCreditPage))
                {
                    var row=new VisualElement();row.AddToClassList("photo-credit-row");list.Add(row);
                    // Attribution : sujet, auteur et licence ; le nom du fichier source et les adresses restent dans docs/PHOTO_CREDITS.md.
                    Text(row,!string.IsNullOrEmpty(e.label)?e.label:e.kind==PhotoEntry.PlayerKind?Database.Find(e.key)?.name??"Joueur":"Photo","body-text");Text(row,"Auteur : "+System.Text.RegularExpressions.Regex.Replace(e.author??"",@"\s*\(?https?://\S+","").Trim()+" · Licence "+e.license,"muted");
                }
                if(items.Count==0)Text(list,"Aucune photo ne correspond.","muted");
                Button(pager,"Précédent",()=>{page--;Fill();}).SetEnabled(page>0);Text(pager,(page+1)+" / "+pages,"body-text");Button(pager,"Suivant",()=>{page++;Fill();}).SetEnabled(page<pages-1);
            }
            search.RegisterValueChangedCallback(_=>{items=null;page=0;Fill();});Fill();
        }
    }
}
