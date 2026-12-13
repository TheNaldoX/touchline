using System;
using System.Collections.Generic;

namespace Touchline.Core
{
    public sealed partial class MatchSimulation
    {
        // Per-tick derived caches (results identical to the direct reads, no RNG involved).
        // Attribute reads: per actor, keyed by the key string reference (call sites pass
        // interned literals), valid while the player, attribute array and development are unchanged. Tactical fit: one value per actor and role. Kept always on: they only avoid repeating pure lookups inside a step.
        public bool CacheAttributeReads=true;
        int attributeEpoch=1;
        const int AttributeRowCapacity=48;
        readonly string[][] attributeKeys=CreateKeyRows();
        readonly AttributeValue[][] attributeRefs=CreateRefRows();
        readonly PlayerData[] attributePlayers=new PlayerData[22];
        readonly AttributeValue[][] attributeArrays=new AttributeValue[22][];
        readonly int[] attributeRowCount=new int[22];
        static string[][] CreateKeyRows(){var r=new string[22][];for(int i=0;i<22;i++)r[i]=new string[AttributeRowCapacity];return r;}
        static AttributeValue[][] CreateRefRows(){var r=new AttributeValue[22][];for(int i=0;i<22;i++)r[i]=new AttributeValue[AttributeRowCapacity];return r;}
        float MatchAttribute(Actor actor,PlayerData player,string key)
        {
            int row=actor.side*11+actor.slot;if((uint)row>=22u)return player.Attribute(key);
            // The row remembers which AttributeValue answers each key (null = absent, fall back to rating). Values are
            // re-read on every call, so in-place edits of a value or of development are seen at once.
            // A row stays valid while the same player keeps the same attribute array.
            if(!ReferenceEquals(attributePlayers[row],player)||!ReferenceEquals(attributeArrays[row],player.attributes)){attributePlayers[row]=player;attributeArrays[row]=player.attributes;attributeRowCount[row]=0;}
            var keys=attributeKeys[row];int n=attributeRowCount[row];
            for(int i=0;i<n;i++)if((object)keys[i]==(object)key){var a=attributeRefs[row][i];return a!=null?Math.Min(99,a.value+player.development):Math.Min(99,player.rating+player.development);}
            AttributeValue found=null;var all=player.attributes;
            if(all!=null)foreach(var a in all)if(a.key==key){found=a;break;}
            if(n<AttributeRowCapacity){keys[n]=key;attributeRefs[row][n]=found;attributeRowCount[row]=n+1;}
            return found!=null?Math.Min(99,found.value+player.development):Math.Min(99,player.rating+player.development);
        }
        // Tactical fit of the actor's player for a role: valid while the player, role string and the position fields it reads are the same objects.
        float RoleFit(Actor actor,PlayerData player,string role)
        {
            if(ReferenceEquals(actor.fitData,player)&&ReferenceEquals(actor.fitRole,role)&&ReferenceEquals(actor.fitPositions,player.positions)&&ReferenceEquals(actor.fitLevels,player.positionLevels)&&ReferenceEquals(actor.fitPosition,player.position))return actor.fitValue;
            float fit=player.Fit(role);actor.fitData=player;actor.fitRole=role;actor.fitPositions=player.positions;actor.fitLevels=player.positionLevels;actor.fitPosition=player.position;actor.fitValue=fit;return fit;
        }
        void Tick()
        {
            attributeEpoch++;
            TickCore();
        }
    }
}
