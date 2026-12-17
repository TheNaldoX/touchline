using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Surcharge locale de la base (editeur) : modifications de joueurs et de clubs, clubs crees. Pur Core ; le Runtime la lit et l'ecrit en JSON
    // (persistentDataPath/overrides.json) et l'applique au chargement d'une nouvelle carriere. Appliquer deux fois donne le meme resultat.
    [Serializable] public class PlayerEdit
    {
        public string id,name,position,team;public float rating=-1,potential=-1;   // -1 = inchange
    }
    [Serializable] public class ClubEdit
    {
        public string id,name,color,stadium;public int stadiumCapacity=-1;public ClubKits kits;   // vide / -1 / null = inchange
    }
    [Serializable] public class NewClubEdit
    {
        public ClubData club;public ClubKits kits;
    }
    [Serializable] public class DatabaseOverrides
    {
        public int version=1;
        public List<PlayerEdit> players=new List<PlayerEdit>();public List<ClubEdit> clubs=new List<ClubEdit>();public List<NewClubEdit> created=new List<NewClubEdit>();

        public const int MaxNameLength=40,MinRating=1,MaxRating=99,MinCapacity=500,MaxCapacity=120000,CreatedSquadSize=18;
        public static readonly string[] Positions={"GK","CB","LB","RB","CDM","CM","CAM","LM","RM","LW","RW","ST"};
        public const string CreatedPrefix="ed-";
        static readonly System.Text.RegularExpressions.Regex Hex=new System.Text.RegularExpressions.Regex("^#[0-9A-Fa-f]{6}$");

        public static bool ValidHex(string c)=>c!=null&&Hex.IsMatch(c);
        public static string GroupOf(string role)=>role=="GK"?"GB":role=="CB"||role=="LB"||role=="RB"?"DEF":role=="ST"||role=="LW"||role=="RW"?"ATT":"MIL";

        // Liste des erreurs de donnees (vide = valide). `db` sert a verifier que joueurs, clubs et championnats existent.
        public List<string> Validate(Database db)
        {
            var errors=new List<string>();var clubIds=new HashSet<string>(db.clubs.Select(c=>c.id));var names=new HashSet<string>(db.clubs.Select(c=>c.name),StringComparer.OrdinalIgnoreCase);
            foreach(var n in created)if(n?.club!=null)clubIds.Add(n.club.id);
            void Kit(string who,KitSpec k){if(k==null)return;foreach(var c in new[]{k.primary,k.secondary,k.accent,k.shorts,k.socks,k.numberColor})if(!ValidHex(c))errors.Add(who+" : couleur de tenue invalide ("+c+")");if(Array.IndexOf(ClubKitCatalogue.Patterns,k.pattern)<0)errors.Add(who+" : motif inconnu ("+k.pattern+")");}
            foreach(var e in players){
                if(e==null||string.IsNullOrEmpty(e.id)||db.Find(e.id)==null){errors.Add("Joueur inconnu : "+e?.id);continue;}
                if(e.name!=null&&(e.name.Trim().Length==0||e.name.Length>MaxNameLength))errors.Add("Joueur "+e.id+" : nom vide ou trop long");
                if(e.position!=null&&Array.IndexOf(Positions,e.position)<0)errors.Add("Joueur "+e.id+" : poste inconnu ("+e.position+")");
                if(e.rating>=0&&(e.rating<MinRating||e.rating>MaxRating))errors.Add("Joueur "+e.id+" : note hors de "+MinRating+"–"+MaxRating);
                if(e.potential>=0&&(e.potential<MinRating||e.potential>MaxRating))errors.Add("Joueur "+e.id+" : potentiel hors de "+MinRating+"–"+MaxRating);
                if(e.rating>=0&&e.potential>=0&&e.potential<e.rating)errors.Add("Joueur "+e.id+" : potentiel inférieur à la note");
                if(e.team!=null&&e.team!="free"&&!clubIds.Contains(e.team))errors.Add("Joueur "+e.id+" : club inconnu ("+e.team+")");
            }
            foreach(var e in clubs){
                if(e==null||string.IsNullOrEmpty(e.id)||!clubIds.Contains(e.id)){errors.Add("Club inconnu : "+e?.id);continue;}
                if(e.name!=null&&(e.name.Trim().Length==0||e.name.Length>MaxNameLength))errors.Add("Club "+e.id+" : nom vide ou trop long");
                if(e.color!=null&&!ValidHex(e.color))errors.Add("Club "+e.id+" : couleur invalide ("+e.color+")");
                if(e.stadiumCapacity>=0&&(e.stadiumCapacity<MinCapacity||e.stadiumCapacity>MaxCapacity))errors.Add("Club "+e.id+" : capacité hors de "+MinCapacity+"–"+MaxCapacity);
                Kit("Club "+e.id,e.kits?.home);Kit("Club "+e.id,e.kits?.away);Kit("Club "+e.id,e.kits?.goalkeeper);
            }
            var seen=new HashSet<string>();
            foreach(var n in created){
                var c=n?.club;if(c==null||string.IsNullOrEmpty(c.id)||!c.id.StartsWith(CreatedPrefix)){errors.Add("Club créé : identifiant invalide");continue;}
                if(!seen.Add(c.id))errors.Add("Club "+c.id+" : identifiant en double");
                if(string.IsNullOrWhiteSpace(c.name)||c.name.Length>MaxNameLength)errors.Add("Club "+c.id+" : nom vide ou trop long");
                else if(names.Contains(c.name)&&!db.clubs.Any(x=>x.id==c.id))errors.Add("Club "+c.id+" : un club porte déjà le nom « "+c.name+" »");
                if(!ValidHex(c.color))errors.Add("Club "+c.id+" : couleur invalide");
                if(db.leagues==null||!db.leagues.Any(l=>l.id==c.league&&!l.scoutingOnly))errors.Add("Club "+c.id+" : championnat inconnu ("+c.league+")");
                if(c.stadiumCapacity<MinCapacity||c.stadiumCapacity>MaxCapacity)errors.Add("Club "+c.id+" : capacité hors de "+MinCapacity+"–"+MaxCapacity);
                Kit("Club "+c.id,n.kits?.home);Kit("Club "+c.id,n.kits?.away);Kit("Club "+c.id,n.kits?.goalkeeper);
            }
            return errors;
        }

        // Applique la surcharge a la base (en place, idempotent). Renvoie les tenues modifiees par identifiant de club, pour ClubKitCatalogue.
        // JsonUtility ecrit un maillot third absent comme un maillot par defaut : on le remet a null.
        static void CleanThird(ClubKits k){if(k?.third!=null){var d=new KitSpec();var t=k.third;if(t.pattern==d.pattern&&t.primary==d.primary&&t.secondary==d.secondary&&t.shorts==d.shorts&&t.socks==d.socks&&string.IsNullOrEmpty(t.sponsorText))k.third=null;}}
        public Dictionary<string,ClubKits> Apply(Database db)
        {
            var kits=new Dictionary<string,ClubKits>();foreach(var n in created)CleanThird(n?.kits);foreach(var e in clubs)CleanThird(e?.kits);
            var newClubs=new List<ClubData>();var newPlayers=new List<PlayerData>();var have=new HashSet<string>(db.clubs.Select(c=>c.id));
            foreach(var n in created.Where(n=>n?.club!=null&&!string.IsNullOrEmpty(n.club.id))){
                if(!have.Contains(n.club.id)){var c=n.club.Copy();c.playable=true;c.reserve=false;c.country=string.IsNullOrEmpty(c.country)?db.clubs.FirstOrDefault(x=>x.league==c.league)?.country:c.country;newClubs.Add(c);newPlayers.AddRange(CreatedSquad(c));have.Add(c.id);}
                if(n.kits!=null)kits[n.club.id]=n.kits;
            }
            if(newClubs.Count>0){db.clubs=db.clubs.Concat(newClubs).ToArray();db.players=db.players.Concat(newPlayers).ToArray();}
            foreach(var e in clubs){
                var c=db.clubs.FirstOrDefault(x=>x.id==e.id);if(c==null)continue;
                if(!string.IsNullOrWhiteSpace(e.name))c.name=e.name.Trim();if(ValidHex(e.color))c.color=e.color;if(!string.IsNullOrWhiteSpace(e.stadium))c.stadium=e.stadium.Trim();if(e.stadiumCapacity>=0)c.stadiumCapacity=e.stadiumCapacity;
                if(e.kits!=null){e.kits.clubId=e.id;kits[e.id]=e.kits;}
            }
            foreach(var e in players){
                var p=db.Find(e.id);if(p==null)continue;
                if(!string.IsNullOrWhiteSpace(e.name)){p.name=e.name.Trim();var parts=p.name.Split(new[]{' '},2);p.givenNames=parts.Length>1?parts[0]:"";p.surname=parts.Length>1?parts[1]:p.name;}
                if(e.position!=null&&Array.IndexOf(Positions,e.position)>=0){p.positions=new[]{e.position};p.position=GroupOf(e.position);p.positionLevels="";}
                if(e.rating>=0){float delta=e.rating-p.rating;p.rating=e.rating;if(delta!=0&&p.attributes!=null)foreach(var a in p.attributes)if(a!=null)a.value=Mathx.Clamp(a.value+delta,1,99);}
                if(e.potential>=0)p.potential=Math.Max(e.potential,p.rating);
                if(!string.IsNullOrEmpty(e.team))p.team=e.team;
            }
            return kits;
        }

        // Effectif d'un club cree : 18 joueurs fictifs de niveau moyen (graine = identifiant du club), joueurs a modifier ensuite dans l'editeur.
        public static List<PlayerData> CreatedSquad(ClubData club)
        {
            var list=new List<PlayerData>();var donor="fra";uint h0=ClubKitCatalogue.Hash(club.id);
            var src=AmateurClubs.Squad(AmateurClubs.Id(donor,(int)(h0%AmateurClubs.PoolPerCountry)));var extra=AmateurClubs.Squad(AmateurClubs.Id(donor,(int)((h0>>8)%AmateurClubs.PoolPerCountry)));
            var pool=src.Concat(extra.Where(p=>p.position!="GB")).Take(CreatedSquadSize).ToList();
            for(int i=0;i<pool.Count;i++){var p=pool[i].Copy();p.id="edp-"+club.id.Substring(CreatedPrefix.Length)+"-"+i.ToString("00");p.team=club.id;p.number=i+1;p.rating=Math.Min(99,p.rating+22);p.potential=Math.Min(99,p.potential+22);p.value=p.value*8;p.wage=p.wage*6;p.source="Joueur généré pour un club créé";list.Add(p);}
            return list;
        }
        public static string NewClubId(Database db,IEnumerable<NewClubEdit> existing)
        {
            int k=1;var used=new HashSet<string>(db.clubs.Select(c=>c.id).Concat(existing.Where(e=>e?.club!=null).Select(e=>e.club.id)));
            while(used.Contains(CreatedPrefix+k.ToString("000")))k++;return CreatedPrefix+k.ToString("000");
        }
    }
}
