namespace TowersOfBabble.Core;

public enum WordEdge
{
    Any,
    Vowel,
    Consonant
}

public enum RepeatedLetters
{
    Any,
    Required,
    Forbidden
}

public enum ValuableLetters
{
    Any,
    OneWorthTwo,
    OneWorthThree,
    TwoWorthTwo
}

public sealed record LevelWordRules(
    WordEdge Start = WordEdge.Any,
    WordEdge End = WordEdge.Any,
    RepeatedLetters Repeat = RepeatedLetters.Any,
    ValuableLetters Value = ValuableLetters.Any,
    string RequiredLetter = "")
{
    internal LevelWordRules Normalize()
    {
        string requiredLetter = WordSearch.NormalizeLetters(RequiredLetter);
        if (requiredLetter.Length > 1) throw new ArgumentException("Enter one required level letter.");
        return this with { RequiredLetter = requiredLetter };
    }

    // WordRuleFail in Steam build 27163748 checks each letter occurrence.
    internal bool Matches(string word, bool hasRepeat)
    {
        if (!MatchesEdge(word[0], Start) || !MatchesEdge(word[^1], End) ||
            !word.Contains(RequiredLetter, StringComparison.Ordinal) ||
            (Repeat == RepeatedLetters.Required && !hasRepeat) ||
            (Repeat == RepeatedLetters.Forbidden && hasRepeat))
            return false;

        return Value switch
        {
            ValuableLetters.OneWorthTwo => word.AsSpan().ContainsAny("DGBCMPFHVWYKJXQZ"),
            ValuableLetters.OneWorthThree => word.AsSpan().ContainsAny("BCMPFHVWYKJXQZ"),
            ValuableLetters.TwoWorthTwo => word.Count(letter => !"AEIOULNSTR".Contains(letter)) >= 2,
            _ => true
        };
    }

    private static bool MatchesEdge(char letter, WordEdge edge) => edge switch
    {
        WordEdge.Vowel => "AEIOUY".Contains(letter),
        // The game accepts Y for both edge restrictions.
        WordEdge.Consonant => !"AEIOU".Contains(letter),
        _ => true
    };
}
