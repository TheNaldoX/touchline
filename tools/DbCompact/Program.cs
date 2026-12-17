// Usage : dotnet run -c Release --project tools/DbCompact [database.json [database-compact.bytes]]
// Sans argument : chemins du depot. Ecrit le fichier compact ; `--check` verifie seulement qu'il est a jour.
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Touchline.Core;

static class Program
{
    static int Main(string[] args)
    {
        bool check = args.Contains("--check"); var paths = args.Where(a => !a.StartsWith("--")).ToArray();
        string dir = FindDataDir();
        string json = paths.Length > 0 ? paths[0] : Path.Combine(dir, "database.json");
        string bin = paths.Length > 1 ? paths[1] : Path.Combine(dir, "database-compact.bytes");
        var raw = File.ReadAllBytes(json); var hash = SHA256.HashData(raw);
        if (check && File.Exists(bin))
        {
            var cur = CompactDatabase.Decode(File.ReadAllBytes(bin), false);
            if (cur.sourceHash.SequenceEqual(hash)) { Console.WriteLine("database-compact.bytes a jour."); return 0; }
            Console.Error.WriteLine("database-compact.bytes perime : relancer `dotnet run -c Release --project tools/DbCompact`."); return 1;
        }
        if (check) { Console.Error.WriteLine("database-compact.bytes absent."); return 1; }
        var text = Encoding.UTF8.GetString(raw);
        var db = UnityEngine.JsonUtility.FromJson<Database>(text);
        string rest = RestJson(raw);
        var data = CompactDatabase.Encode(db.players, rest, hash);
        File.WriteAllBytes(bin, data);
        Console.WriteLine($"{db.players.Length} joueurs, json {raw.Length / 1048576.0:F1} Mo -> {data.Length / 1048576.0:F1} Mo (reste JSON {rest.Length / 1048576.0:F2} Mo)");
        return 0;
    }

    // Tout le JSON sauf la propriete "players", copie telle quelle.
    static string RestJson(byte[] raw)
    {
        using var doc = JsonDocument.Parse(raw);
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            foreach (var p in doc.RootElement.EnumerateObject()) if (p.Name != "players") p.WriteTo(w);
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    static string FindDataDir()
    {
        foreach (var start in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory })
            for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
            { var f = Path.Combine(d.FullName, "unity", "Touchline", "Assets", "Touchline", "Resources", "Data"); if (Directory.Exists(f)) return f; }
        throw new DirectoryNotFoundException("Resources/Data introuvable");
    }
}
