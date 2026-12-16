using System.Security.Cryptography;
using System.Text.Json;

namespace TowersOfBabble.Core;

public sealed record GameCatalog(string FilePath, string Sha256, string? VerifiedBuild, IReadOnlyList<WordEntry> Words)
{
    private const string AuditedCatalog = "52F478231542FBC3C79BD776C36FD92F10BF08E366EED1B2024310462961CF6B";
    private const string AuditedBlacklist = "1D1DC7609C3B37C57B5CFEA067BB9AAA4028945FC8DB64AFBA50CA9618FB2140";

    public static GameCatalog Load(string unitsPath)
    {
        string path = Path.GetFullPath(unitsPath);
        string blacklistPath = Path.Combine(Path.GetDirectoryName(path)!, "blacklist.txt");
        using FileStream blacklist = File.OpenRead(blacklistPath);
        string blacklistHash = Convert.ToHexString(SHA256.HashData(blacklist));
        blacklist.Position = 0;
        var excluded = new HashSet<string>(StringComparer.Ordinal);
        using (var reader = new StreamReader(blacklist))
        {
            for (string? line = reader.ReadLine(); line is not null; line = reader.ReadLine())
            {
                string word = line.Trim().ToUpperInvariant();
                if (WordSearch.IsAsciiWord(word)) excluded.Add(word);
            }
        }

        using FileStream catalog = File.OpenRead(path);
        string hash = Convert.ToHexString(SHA256.HashData(catalog));
        catalog.Position = 0;
        using JsonDocument json = JsonDocument.Parse(catalog);
        if (json.RootElement.ValueKind != JsonValueKind.Object ||
            !json.RootElement.TryGetProperty("units", out JsonElement units) ||
            units.ValueKind != JsonValueKind.Array ||
            !json.RootElement.TryGetProperty("defaults", out JsonElement defaults) ||
            defaults.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("Unrecognized game dictionary format.");
        }

        var words = new List<WordEntry>(units.GetArrayLength());
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (JsonElement row in units.EnumerateArray())
        {
            string word = ReadString(row, "word").ToUpperInvariant();
            if (!WordSearch.IsAsciiWord(word) || !seen.Add(word))
                throw new InvalidDataException("The game dictionary contains an invalid or duplicate spelling.");
            WordKind kind = ReadString(row, "kind") switch
            {
                "TOWER" => WordKind.Tower,
                "HARVESTER" => WordKind.Harvester,
                "MODIFIER_QUALITY" or "MODIFIER_ACTION" => WordKind.Mod,
                _ => throw new InvalidDataException("The game dictionary contains an unsupported word type.")
            };
            if (!row.TryGetProperty("scrabble", out JsonElement score) || score.ValueKind != JsonValueKind.Number ||
                !score.TryGetInt32(out int points) || points < 0)
            {
                throw new InvalidDataException("The game dictionary contains an invalid base score.");
            }
            if (!excluded.Contains(word)) words.Add(new WordEntry(word, kind, points));
        }

        if (words.Count == 0) throw new InvalidDataException("The game dictionary contains no playable candidates.");
        string? build = hash == AuditedCatalog && blacklistHash == AuditedBlacklist ? "27163748" : null;
        return new GameCatalog(path, hash, build, words.AsReadOnly());
    }

    private static string ReadString(JsonElement element, string field)
    {
        if (element.ValueKind == JsonValueKind.Object && element.TryGetProperty(field, out JsonElement value) &&
            value.ValueKind == JsonValueKind.String && value.GetString() is { Length: > 0 } text)
        {
            return text;
        }
        throw new InvalidDataException($"The game dictionary is missing a valid '{field}' field.");
    }
}
