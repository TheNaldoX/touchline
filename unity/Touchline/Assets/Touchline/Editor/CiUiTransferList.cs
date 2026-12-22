using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Editor
{
    public static partial class CiUiScreens
    {
        // Listes des transferts et des prêts (film/ui-transferlist-*) : marché filtré, fiches, boîte de réception.
        static List<Action> BuildTransferListSteps()
        {
            var list=new List<Action>();string listed=null,own=null;
            list.Add(()=>{
                var c=App.Career;c.EnsureWorld(App.Database);
                c.ListingStageForTests(App.Database,c.Date.Year+"-E/open");
                listed=App.Database.players.Where(p=>p.team!=c.club&&c.IsTransferListed(p.id)).OrderByDescending(p=>p.value).FirstOrDefault()?.id;
                own=App.Database.Squad(c.club).OrderBy(p=>p.rating+p.development).Skip(2).First().id;
                audit.AppendLine("Listés : "+App.Database.players.Count(p=>c.IsTransferListed(p.id))+" transferts, "+App.Database.players.Count(p=>c.IsLoanListed(p.id))+" prêts.");
                if(listed==null)throw new Exception("Aucun joueur sur la liste des transferts");
            });
            foreach(var s in new[]{("plie",1080,2520),("deplie",2212,1670)}){var (tag,width,height)=s;
                list.Add(()=>{Resize(width,height);SetField("recruitSearch","");SetField("marketFilter","Liste des transferts");SetField("recruitmentTab","Marché");Call("Navigate","Recrutement");});
                list.Add(()=>{Capture(tag+"-marche-transferts");SetField("marketFilter","Disponibles au prêt");Call("Navigate","Recrutement");});
                list.Add(()=>{Capture(tag+"-marche-prets");SetField("marketFilter","Tous");Call("PlayerProfile",listed);});
                list.Add(()=>{Capture(tag+"-fiche-liste");Call("CloseModal");Call("PlayerProfile",own);});
                list.Add(()=>{Capture(tag+"-fiche-mon-joueur");TryClick("profile-list");});
                list.Add(()=>{Capture(tag+"-choix-liste");TryClick("profile-list-sale");});
                list.Add(()=>{Capture(tag+"-fiche-mon-joueur-liste");TryClick("profile-unlist");});
                list.Add(()=>{Call("CloseModal");Call("Navigate","Messages");});
                list.Add(()=>Capture(tag+"-messages"));
            }
            return list;
        }
    }
}
