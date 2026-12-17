using UnityEngine;
using System;
using System.Linq;
using Touchline.Core;

namespace Touchline
{
    // New careers use imported players only. The discontinued fictional extension
    // remains available solely to decode careers already saved with it.
    public static class TouchlineCatalogue
    {
        public static Database Load()
        {
            Database db;string raw;using(QaProbe.Stage("catalogue.text"))raw=Resources.Load<TextAsset>("Data/database").text;using(QaProbe.Stage("catalogue.parse"))db=JsonUtility.FromJson<Database>(raw);
            var academy=Resources.Load<TextAsset>("Data/real-academy");
            if(academy!=null)RealAcademyCatalogue.Append(db,JsonUtility.FromJson<Database>(academy.text));
            // Tenues et partenaires réels 2026-27 (texte et couleurs seulement), repli sur ClubData.color.
            var kits=Resources.Load<TextAsset>("Data/kits-2026-27");
            if(kits!=null)KitCatalog.Shared=new KitCatalog(JsonUtility.FromJson<KitCatalogFile>(kits.text),db.clubs);
            return db;
        }

        public static Database ForSavedCareer(Database original,Career state)
        {
            // Carrière créée avec des modifications de l'éditeur : même surcharge sur la base d'origine (idempotent), sinon la sauvegarde compacte ne se relirait pas.
            if(!string.IsNullOrEmpty(state?.dbOverrides))OverridesStore.Apply(original,state.dbOverrides);else ClubKitCatalogue.Overrides=null;
            var world=state?.world;
            bool legacy=world!=null&&((world.rosterChanges?.Any(p=>GeneratedWorld.IsGenerated(p?.id))??false)
                ||(world.contracts?.Any(c=>GeneratedWorld.IsGenerated(c?.player)||GeneratedWorld.IsGenerated(c?.club))??false)
                ||(world.aiAccounts?.Any(a=>GeneratedWorld.IsGenerated(a?.club))??false)
                ||(world.compactFullPlayers?.Any(p=>GeneratedWorld.IsGenerated(p?.id))??false)
                ||(world.compactRoster?.Any(r=>r!=null&&r.StartsWith("="+GeneratedWorld.IdPrefix,StringComparison.Ordinal))??false)
                ||(world.compactStrings?.Any(GeneratedWorld.IsGenerated)??false));
            if(!legacy||original.leagues.Any(GeneratedWorld.IsGeneratedLeague))return original;
            // AppendFrozen replaces arrays: keep the launch catalogue untouched.
            var compatible=new Database{schema=original.schema,importedAt=original.importedAt,provenance=original.provenance,
                players=original.players,clubs=original.clubs,leagues=original.leagues,fixtures=original.fixtures,
                pyramidRules=original.pyramidRules,freeAgents=original.freeAgents,freeAgentCatalogVersion=original.freeAgentCatalogVersion};
            GeneratedWorld.AppendFrozen(compatible,JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/generated-world-v1").text));
            return compatible;
        }
    }
}
