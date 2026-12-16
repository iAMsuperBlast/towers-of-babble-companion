namespace TowersOfBabble.Core;

public enum WordKind
{
    Tower,
    Harvester,
    Mod
}

[Flags]
public enum QuestPattern
{
    None = 0,
    TripleLetter = 1 << 0,
    QuadrupleLetter = 1 << 1,
    DoublePair = 1 << 2,
    YOnlyVowel = 1 << 3,
    VowelHeavy = 1 << 4,
    Bookended = 1 << 5,
    Palindrome = 1 << 6
}

public sealed record WordEntry(string Word, WordKind Kind, int BasePoints)
{
    public int Length => Word.Length;
}

public sealed record WordFilters(
    string Prefix = "",
    string Suffix = "",
    string Contains = "",
    int MinimumLength = 3,
    int? MaximumLength = null,
    int MinimumPoints = 0,
    WordKind? Kind = null,
    QuestPattern QuestPatterns = QuestPattern.None,
    LevelWordRules? LevelRules = null);

public sealed record WordMatch(WordEntry Entry, string FlexibleLetters)
{
    public string Word => Entry.Word;
    public int Length => Entry.Length;
    public int BasePoints => Entry.BasePoints;
    public string Kind => Entry.Kind.ToString();
}

public sealed class WordSearch
{
    private readonly ILookup<int, IndexedWord> wordsByLength;

    public WordSearch(IEnumerable<WordEntry> words)
    {
        wordsByLength = words.Select(entry =>
            {
                LetterCount[] letters = CountLetters(entry.Word);
                return new IndexedWord(entry, letters, GetQuestPatterns(entry.Word, letters),
                    letters.Length < entry.Length);
            })
            .ToLookup(word => word.Entry.Length);
    }

    public static string NormalizeRack(string rack) => Normalize(rack, allowFlexible: true);

    public static string NormalizeLetters(string letters) => Normalize(letters, allowFlexible: false);

    public IReadOnlyList<WordMatch> Find(string rack, WordFilters filters)
    {
        if (filters.MinimumLength < 1 || filters.MaximumLength < filters.MinimumLength ||
            filters.MinimumPoints < 0)
        {
            throw new ArgumentException("Enter a valid length range and nonnegative score.");
        }

        rack = NormalizeRack(rack);
        string prefix = NormalizeLetters(filters.Prefix);
        string suffix = NormalizeLetters(filters.Suffix);
        ContainsRule contains = ContainsRule.Parse(filters.Contains);
        LevelWordRules? levelRules = filters.LevelRules?.Normalize();
        var available = new int[26];
        int flexible = 0;
        foreach (char tile in rack)
        {
            if (tile == '?')
                flexible++;
            else
                available[tile - 'A']++;
        }

        int maxLength = Math.Min(rack.Length, filters.MaximumLength ?? int.MaxValue);
        var matches = new List<WordMatch>();
        for (int length = filters.MinimumLength; length <= maxLength; length++)
        {
            foreach (IndexedWord candidate in wordsByLength[length])
            {
                WordEntry entry = candidate.Entry;
                if (entry.BasePoints < filters.MinimumPoints ||
                    (filters.Kind.HasValue && entry.Kind != filters.Kind.Value) ||
                    (candidate.QuestPatterns & filters.QuestPatterns) != filters.QuestPatterns ||
                    !entry.Word.StartsWith(prefix, StringComparison.Ordinal) ||
                    !entry.Word.EndsWith(suffix, StringComparison.Ordinal) ||
                    !contains.Matches(entry.Word) ||
                    (levelRules is not null && !levelRules.Matches(entry.Word, candidate.HasRepeat)))
                {
                    continue;
                }

                int missing = 0;
                foreach (LetterCount requirement in candidate.Letters)
                {
                    missing += Math.Max(0, requirement.Count - available[requirement.Index]);
                    if (missing > flexible) break;
                }
                if (missing > flexible) continue;

                string flexibleLetters = missing == 0 ? "" : string.Create(missing, candidate.Letters,
                    (span, requirements) =>
                    {
                        int position = 0;
                        foreach (LetterCount requirement in requirements)
                        {
                            int count = Math.Max(0, requirement.Count - available[requirement.Index]);
                            span.Slice(position, count).Fill((char)('A' + requirement.Index));
                            position += count;
                        }
                    });
                matches.Add(new WordMatch(entry, flexibleLetters));
            }
        }

        return matches.OrderByDescending(match => match.BasePoints)
            .ThenByDescending(match => match.Length)
            .ThenBy(match => match.Word, StringComparer.Ordinal)
            .ToArray();
    }

    internal static bool IsAsciiWord(string word) =>
        word.Length > 0 && word.All(letter => letter is >= 'A' and <= 'Z');

    private static string Normalize(string input, bool allowFlexible)
    {
        string compact = string.Concat(input.Where(character => !char.IsWhiteSpace(character)))
            .ToUpperInvariant();
        if (compact.Any(character => character is not (>= 'A' and <= 'Z') &&
                                     !(allowFlexible && character == '?')))
        {
            throw new ArgumentException(allowFlexible
                ? "Enter letters A–Z and ? for a planning tile."
                : "Enter letters A–Z.");
        }
        return compact;
    }

    private static LetterCount[] CountLetters(string word)
    {
        if (!IsAsciiWord(word)) throw new ArgumentException("Index requires an uppercase ASCII word.");
        return word.GroupBy(letter => letter)
            .OrderBy(group => group.Key)
            .Select(group => new LetterCount(group.Key - 'A', group.Count()))
            .ToArray();
    }

    // Word-formation predicates from Quests.OnWordFormed in build 27163748.
    private static QuestPattern GetQuestPatterns(string word, LetterCount[] letters)
    {
        QuestPattern matches = QuestPattern.None;
        int maxRepeat = 0;
        int pairs = 0;
        int consonants = 0;
        foreach (LetterCount letter in letters)
        {
            maxRepeat = Math.Max(maxRepeat, letter.Count);
            if (letter.Count >= 2) pairs++;
            if (!"AEIOUY".Contains((char)('A' + letter.Index))) consonants += letter.Count;
        }

        if (maxRepeat >= 3) matches |= QuestPattern.TripleLetter;
        if (maxRepeat >= 4) matches |= QuestPattern.QuadrupleLetter;
        if (pairs >= 2) matches |= QuestPattern.DoublePair;
        if (word.Contains('Y') && !word.AsSpan().ContainsAny("AEIOU")) matches |= QuestPattern.YOnlyVowel;
        if (word.Length >= 6 && consonants <= 2) matches |= QuestPattern.VowelHeavy;
        if (word[0] == word[^1]) matches |= QuestPattern.Bookended;
        if (word.Length >= 3 && IsPalindrome(word)) matches |= QuestPattern.Palindrome;
        return matches;
    }

    private static bool IsPalindrome(string word)
    {
        for (int left = 0, right = word.Length - 1; left < right; left++, right--)
            if (word[left] != word[right]) return false;
        return true;
    }

    private sealed record IndexedWord(WordEntry Entry, LetterCount[] Letters, QuestPattern QuestPatterns,
        bool HasRepeat);
    private readonly record struct LetterCount(int Index, int Count);
}
