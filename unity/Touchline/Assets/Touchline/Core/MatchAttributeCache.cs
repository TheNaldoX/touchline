using System.Collections.Generic;

namespace Touchline.Core
{
    public sealed partial class MatchSimulation
    {
        // Per-tick derived caches (results identical to the direct reads, no RNG involved).
        // Attribute reads: per actor, keyed by the key string reference (call sites pass
        // interned literals), valid while the player, attribute array and development are unchanged. Tactical fit: one value per actor and
        // step. Kept always on: they only avoid repeating pure lookups inside a step.
        public bool CacheAttributeReads=true;
        int attributeEpoch=1;
        const int AttributeRowCapacity=48;
        readonly string[][] attributeKeys=CreateKeyRows();
        readonly float[][] attributeValues=CreateValueRows();
        readonly PlayerData[] attributePlayers=new PlayerData[22];
        readonly AttributeValue[][] attributeArrays=new AttributeValue[22][];
        readonly float[] attributeDevelopment=new float[22];
        readonly int[] attributeRowCount=new int[22];
        static string[][] CreateKeyRows(){var r=new string[22][];for(int i=0;i<22;i++)r[i]=new string[AttributeRowCapacity];return r;}
        static float[][] CreateValueRows(){var r=new float[22][];for(int i=0;i<22;i++)r[i]=new float[AttributeRowCapacity];return r;}
        float MatchAttribute(Actor actor,PlayerData player,string key)
        {
            int row=actor.side*11+actor.slot;if((uint)row>=22u)return player.Attribute(key);
            // A row stays valid while the same player keeps the same attribute array and development
            // (neither changes during a match; a substitution or a replaced array refills the row).
            if(!ReferenceEquals(attributePlayers[row],player)||!ReferenceEquals(attributeArrays[row],player.attributes)||attributeDevelopment[row]!=player.development){attributePlayers[row]=player;attributeArrays[row]=player.attributes;attributeDevelopment[row]=player.development;attributeRowCount[row]=0;}
            var keys=attributeKeys[row];int n=attributeRowCount[row];
            for(int i=0;i<n;i++)if((object)keys[i]==(object)key)return attributeValues[row][i];
            float value=player.Attribute(key);
            if(n<AttributeRowCapacity){keys[n]=key;attributeValues[row][n]=value;attributeRowCount[row]=n+1;}
            return value;
        }
        float RoleFit(Actor actor,PlayerData player,string role)
        {
            if(actor.fitEpoch==attributeEpoch&&ReferenceEquals(actor.fitData,player)&&ReferenceEquals(actor.fitRole,role))return actor.fitValue;
            float fit=player.Fit(role);actor.fitEpoch=attributeEpoch;actor.fitData=player;actor.fitRole=role;actor.fitValue=fit;return fit;
        }
        void Tick()
        {
            attributeEpoch++;
            TickCore();
        }
    }
}
