using System;
using System.Collections.Generic;
using System.Text;

namespace Touchline.Core
{
    // Format binaire compact des joueurs de la base importee (Resources/Data/database-compact.bytes), genere par
    // tools/DbCompact a partir de database.json qui reste l'unique source de verite (voir docs/DATABASE-FORMAT.md).
    // Les 28 000+ joueurs pesent 95 % du JSON : ils sont ici encodes avec une table de chaines internees (les textes de
    // source et d'evaluation se repetent des milliers de fois), des entiers a longueur variable et des attributs en octets.
    // Le reste de la base (clubs, championnats, calendrier...) reste du JSON de quelques Mo, relu par l'appelant.
    // Pur C# sans Unity : meme code dans Unity, CoreTests et les outils.
    public static class CompactDatabase
    {
        public const string ResourceName = "Data/database-compact";
        const int Version = 1;
        static readonly byte[] Magic = { (byte)'T', (byte)'L', (byte)'D', (byte)'B' };
        public const int HashLength = 32;

        public sealed class Decoded
        {
            public PlayerData[] players;
            public string restJson;   // base sans les joueurs (JSON), a lire avec JsonUtility
            public byte[] sourceHash; // SHA-256 de database.json au moment de la generation
        }

        // ---- Ecriture ----
        public static byte[] Encode(PlayerData[] players, string restJson, byte[] sourceHash)
        {
            if (sourceHash == null || sourceHash.Length != HashLength) throw new ArgumentException("sourceHash");
            var table = new List<string>(); var index = new Dictionary<string, int>(StringComparer.Ordinal);
            int Idx(string s)
            {
                if (s == null) return 0;
                if (!index.TryGetValue(s, out var i)) { table.Add(s); i = table.Count; index[s] = i; }
                return i; // 0 = null, sinon rang + 1
            }
            var body = new Buf();
            body.Var(players.Length);
            foreach (var p in players)
            {
                body.Var(Idx(p.id)); body.Var(Idx(p.name)); body.Var(Idx(p.team)); body.Var(Idx(p.position)); body.Var(Idx(p.nationality));
                body.Var(Idx(p.preferredFoot)); body.Var(Idx(p.photo)); body.Var(Idx(p.source)); body.Var(Idx(p.assessment));
                body.Var(Idx(p.salarySource)); body.Var(Idx(p.valueSource)); body.Var(Idx(p.rosterSource)); body.Var(Idx(p.rosterAsOf));
                body.Var(Idx(p.surname)); body.Var(Idx(p.givenNames)); body.Var(Idx(p.birthDate)); body.Var(Idx(p.physiqueSource));
                body.Var(Idx(p.tmId)); body.Var(Idx(p.contractUntil)); body.Var(Idx(p.positionLevels));
                if (p.evidence == null) body.Byte(0); else { body.Byte(1); body.Var(Idx(p.evidence.birthDate)); }
                if (p.positions == null) body.Var(0); else { body.Var(p.positions.Length + 1); foreach (var s in p.positions) body.Var(Idx(s)); }
                body.Zig(p.age); body.Zig(p.number); body.Zig(p.unavailableDays); body.Zig(p.heightCm); body.Zig(p.weightKg); body.Zig(p.caps); body.Zig(p.capGoals);
                body.Float(p.injuryProneness); body.Float(p.development); body.Float(p.performanceModifier);
                body.Float(p.rating); body.Float(p.potential); body.Float(p.fitness); body.Float(p.morale);
                body.Zig(p.value); body.Zig(p.wage);
                if (p.attributes == null) body.Var(0);
                else
                {
                    body.Var(p.attributes.Length + 1);
                    foreach (var a in p.attributes)
                    {
                        if (a == null) throw new InvalidOperationException("attribut null non pris en charge");
                        body.Var(Idx(a.key));
                        int small = (int)a.value;
                        if (small >= 0 && small < 255 && BitConverter.SingleToInt32Bits(a.value) == BitConverter.SingleToInt32Bits(small)) body.Byte((byte)small);
                        else { body.Byte(255); body.Float(a.value); }
                    }
                }
            }
            var head = new Buf();
            head.Raw(Magic); head.Byte(Version); head.Raw(sourceHash);
            var rest = restJson == null ? null : Encoding.UTF8.GetBytes(restJson);
            head.Var(rest == null ? 0 : rest.Length + 1); if (rest != null) head.Raw(rest);
            head.Var(table.Count);
            foreach (var s in table) { var b = Encoding.UTF8.GetBytes(s); head.Var(b.Length); head.Raw(b); }
            head.Raw(body.ToArray());
            return head.ToArray();
        }

        // ---- Lecture ----
        // unityDefaults : reproduit ce que JsonUtility d'Unity donne pour une cle absente (chaine "", tableau vide,
        // sous-objet `evidence` instancie). Faux : valeurs exactes du JSON (null), comme le JsonUtility simule des tests.
        public static Decoded Decode(byte[] data, bool unityDefaults)
        {
            if (data == null || data.Length < 5 + HashLength || data[0] != Magic[0] || data[1] != Magic[1] || data[2] != Magic[2] || data[3] != Magic[3])
                throw new FormatException("database-compact : en-tete invalide");
            if (data[4] != Version) throw new FormatException("database-compact : version " + data[4] + " non prise en charge");
            var r = new Reader(data, 5);
            var hash = new byte[HashLength]; Array.Copy(data, r.pos, hash, 0, HashLength); r.pos += HashLength;
            int restLen = r.Var(); string rest = null;
            if (restLen > 0) { rest = Encoding.UTF8.GetString(data, r.pos, restLen - 1); r.pos += restLen - 1; }
            int n = r.Var();
            var table = new string[n + 1]; table[0] = unityDefaults ? "" : null;
            for (int i = 1; i <= n; i++) { int len = r.Var(); table[i] = len == 0 ? "" : Encoding.UTF8.GetString(data, r.pos, len); r.pos += len; }
            int count = r.Var(); var players = new PlayerData[count];
            for (int k = 0; k < count; k++)
            {
                var p = new PlayerData();
                p.id = table[r.Var()]; p.name = table[r.Var()]; p.team = table[r.Var()]; p.position = table[r.Var()]; p.nationality = table[r.Var()];
                p.preferredFoot = table[r.Var()]; p.photo = table[r.Var()]; p.source = table[r.Var()]; p.assessment = table[r.Var()];
                p.salarySource = table[r.Var()]; p.valueSource = table[r.Var()]; p.rosterSource = table[r.Var()]; p.rosterAsOf = table[r.Var()];
                p.surname = table[r.Var()]; p.givenNames = table[r.Var()]; p.birthDate = table[r.Var()]; p.physiqueSource = table[r.Var()];
                p.tmId = table[r.Var()]; p.contractUntil = table[r.Var()]; p.positionLevels = table[r.Var()];
                if (r.Byte() == 1) p.evidence = new PlayerIdentityEvidence { birthDate = table[r.Var()] };
                else if (unityDefaults) p.evidence = new PlayerIdentityEvidence { birthDate = "" };
                int pc = r.Var();
                if (pc == 0) p.positions = unityDefaults ? new string[0] : null;
                else { var pos = new string[pc - 1]; for (int i = 0; i < pos.Length; i++) pos[i] = table[r.Var()]; p.positions = pos; }
                p.age = (int)r.Zig(); p.number = (int)r.Zig(); p.unavailableDays = (int)r.Zig(); p.heightCm = (int)r.Zig(); p.weightKg = (int)r.Zig(); p.caps = (int)r.Zig(); p.capGoals = (int)r.Zig();
                p.injuryProneness = r.Float(); p.development = r.Float(); p.performanceModifier = r.Float();
                p.rating = r.Float(); p.potential = r.Float(); p.fitness = r.Float(); p.morale = r.Float();
                p.value = r.Zig(); p.wage = r.Zig();
                int ac = r.Var();
                if (ac == 0) p.attributes = unityDefaults ? new AttributeValue[0] : null;
                else
                {
                    var at = new AttributeValue[ac - 1];
                    for (int i = 0; i < at.Length; i++) { var key = table[r.Var()]; int b = r.Byte(); at[i] = new AttributeValue { key = key, value = b == 255 ? r.Float() : b }; }
                    p.attributes = at;
                }
                players[k] = p;
            }
            return new Decoded { players = players, restJson = rest, sourceHash = hash };
        }

        sealed class Buf
        {
            byte[] a = new byte[1 << 20]; int n;
            void Ensure(int k) { if (n + k > a.Length) Array.Resize(ref a, Math.Max(a.Length * 2, n + k)); }
            public void Byte(byte b) { Ensure(1); a[n++] = b; }
            public void Raw(byte[] b) { Ensure(b.Length); Array.Copy(b, 0, a, n, b.Length); n += b.Length; }
            public void Var(int v) { Var64((uint)v); }
            void Var64(ulong v) { Ensure(10); while (v >= 0x80) { a[n++] = (byte)(v | 0x80); v >>= 7; } a[n++] = (byte)v; }
            public void Zig(long v) { Var64((ulong)((v << 1) ^ (v >> 63))); }
            public void Float(float f) { Ensure(4); int b = BitConverter.SingleToInt32Bits(f); a[n++] = (byte)b; a[n++] = (byte)(b >> 8); a[n++] = (byte)(b >> 16); a[n++] = (byte)(b >> 24); }
            public byte[] ToArray() { var r = new byte[n]; Array.Copy(a, r, n); return r; }
        }

        struct Reader
        {
            readonly byte[] a; public int pos;
            public Reader(byte[] data, int start) { a = data; pos = start; }
            public byte Byte() => a[pos++];
            public int Var() { int v = 0, s = 0; while (true) { byte b = a[pos++]; v |= (b & 0x7F) << s; if (b < 0x80) return v; s += 7; } }
            public long Zig() { ulong v = 0; int s = 0; while (true) { byte b = a[pos++]; v |= (ulong)(b & 0x7F) << s; if (b < 0x80) break; s += 7; } return (long)(v >> 1) ^ -(long)(v & 1); }
            public float Float() { int b = a[pos] | a[pos + 1] << 8 | a[pos + 2] << 16 | a[pos + 3] << 24; pos += 4; return BitConverter.Int32BitsToSingle(b); }
        }
    }
}
