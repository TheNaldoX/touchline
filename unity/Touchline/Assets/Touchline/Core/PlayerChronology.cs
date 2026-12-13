using System;
using System.Globalization;

namespace Touchline.Core
{
    public static class PlayerChronology
    {
        public static bool TryAge(PlayerData player,DateTime at,out int age)
        {
            age=0;if(player==null)return false;
            if(!TryBirthDate(player,at,out var birth))return false;
            age=at.Year-birth.Year;
            // Game convention: a 29 February birthday occurs on 28 February
            // in a non-leap year, consistently with DateTime.AddYears.
            if(at.Date<birth.AddYears(age))age--;
            return age>=0;
        }
        public static bool TryBirthDate(PlayerData player,DateTime at,out DateTime birth)
        {
            birth=default;if(player==null)return false;
            var raw=player.birthDate;
            if(raw!=null){
                // Parsed value remembered on the player while the stored string object is unchanged.
                if(!ReferenceEquals(player.birthParsedFrom,raw)){player.birthParsed=Parse(raw);player.birthParsedFrom=raw;}
                birth=player.birthParsed;if(Accept(birth,at))return true;birth=default;
            }
            return TryBirth(player.evidence?.birthDate,at,out birth);
        }
        // Ages are re-synchronised for every player every day: cache the
        // parsed dates (a pure function of the stored text).
        static readonly System.Collections.Concurrent.ConcurrentDictionary<string,DateTime> parsedBirths=new System.Collections.Concurrent.ConcurrentDictionary<string,DateTime>(StringComparer.Ordinal);
        static bool TryBirth(string raw,DateTime at,out DateTime birth)
        {
            birth=default;if(raw==null)return false;
            birth=Parse(raw);
            return Accept(birth,at);
        }
        static DateTime Parse(string raw)
        {
            if(!parsedBirths.TryGetValue(raw,out var birth)){
                if(!DateTime.TryParseExact(raw,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out birth))birth=DateTime.MinValue;
                parsedBirths[raw]=birth;
            }
            return birth;
        }
        static bool Accept(DateTime birth,DateTime at)=>birth!=DateTime.MinValue&&birth.Year>=1850&&birth.Date<=at.Date;
    }
    public partial class Career
    {
        public void SynchronizePlayerAges(Database db)
        {
            foreach(var player in db.players??Array.Empty<PlayerData>())
                if(PlayerChronology.TryAge(player,Date,out int age))player.age=age;
        }
    }
}
