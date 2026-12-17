using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Une affiche tiree au sort : domicile (ou premier match aller), exterieur, pays pour l'affichage des restrictions.
    [Serializable] public class DrawTie { public string home,away,homeCountry,awayCountry;public bool mine; }
    // Donnees d'un tirage au sort pour l'ecran anime : reconstruites a partir des matchs enregistres (rien de plus a sauvegarder).
    [Serializable] public class DrawShow
    {
        public string cup,title,round;public int stage;
        public bool pots;                       // deux chapeaux (tetes de serie / non tetes de serie) avec pays differents
        public string potA="",potB="";
        public List<DrawTie> ties=new List<DrawTie>();public List<string> exempt=new List<string>();
        public bool CountryRespected=>ties.All(t=>t.homeCountry!=t.awayCountry);
    }
    public partial class Career
    {
        public const int EuropeanPotField=16;   // barrages et huitiemes : 8 + 8 clubs, deux chapeaux

        string CountryOfClub(string id)
        {
            var d=world?.divisions?.FirstOrDefault(x=>x.clubs.Contains(id));
            if(d!=null)return d.id.Split('.')[0];
            return AmateurClubs.CountryOf(id)??cupDb?.clubs.FirstOrDefault(c=>c.id==id)?.country??"?";
        }
        // Appariement europeen a deux chapeaux : la premiere moitie est tiree contre la seconde, jamais deux clubs du meme pays si une solution existe
        // (recherche avec retour arriere). Resultat range pour l'appariement i / n-1-i de ScheduleCup.
        List<string> PotPairing(List<string> ids,string key)
        {
            int half=ids.Count/2;var first=ids.Take(half).ToList();var pool=ids.Skip(half).OrderBy(id=>ClubKitCatalogue.Hash(key+"/"+id)).ThenBy(id=>id,StringComparer.Ordinal).ToList();
            var partner=new string[half];var used=new bool[half];
            bool Fill(int i)
            {
                if(i==half)return true;
                for(int j=0;j<half;j++){if(used[j]||CountryOfClub(pool[j])==CountryOfClub(first[i]))continue;used[j]=true;partner[i]=pool[j];if(Fill(i+1))return true;used[j]=false;}
                return false;
            }
            if(!Fill(0))for(int i=0;i<half;i++)partner[i]=pool[i];   // aucune solution : tirage libre
            var result=new string[ids.Count];for(int i=0;i<half;i++){result[i]=first[i];result[ids.Count-1-i]=partner[i];}
            return result.ToList();
        }
        public List<string> PotPairingForTests(List<string> ids,string key)=>PotPairing(ids,key);

        static int TieIndex(string tie){int dash=tie==null?-1:tie.LastIndexOf('-');return dash>=0&&int.TryParse(tie.Substring(dash+1),out var i)?i:0;}
        static string RoundLabel(bool european,int stage,int field)
        {
            if(european&&stage==0)return "Barrages";
            switch(field){case 2:return "Finale";case 4:return "Demi-finales";case 8:return "Quarts de finale";case 16:return "Huitièmes de finale";case 32:return "Seizièmes de finale";case 64:return "32es de finale";}
            return "Tour "+(stage+1);
        }
        public bool HasDrawShow(string cupId,int round)=>world.fixtures.Any(f=>f.league==cupId&&f.round==round&&!f.replay&&f.leg!=2);
        public DrawShow BuildDrawShow(Database db,string cupId,int round)
        {
            cupDb=db;var cup=world.cups.FirstOrDefault(c=>c.id==cupId);
            var fixtures=world.fixtures.Where(f=>f.league==cupId&&f.round==round&&!f.replay&&f.leg!=2).OrderBy(f=>TieIndex(f.tie)).ThenBy(f=>f.id,StringComparer.Ordinal).ToList();
            var show=new DrawShow{cup=cupId,stage=round,title=CompetitionName(db,cupId)};
            foreach(var f in fixtures)show.ties.Add(new DrawTie{home=f.home,away=f.away,homeCountry=CountryOfClub(f.home),awayCountry=CountryOfClub(f.away),mine=f.home==club||f.away==club});
            if(cup!=null&&cup.stage==round&&!cup.european)show.exempt=cup.seeds.ToList();
            bool european=cup!=null&&cup.european;int field=show.ties.Count*2+show.exempt.Count;
            show.round=RoundLabel(european,round,field);
            show.pots=european&&show.ties.Count*2==EuropeanPotField;
            if(show.pots){show.potA=round==0?"Têtes de série (9e à 16e)":"Têtes de série (8 premiers)";show.potB=round==0?"Non têtes de série (17e à 24e)":"Vainqueurs des barrages";}
            return show;
        }
    }
}
