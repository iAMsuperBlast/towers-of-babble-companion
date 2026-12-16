namespace TowersOfBabble.Core;

public sealed record ContainsRule(string Sequence, string AnyLetters)
{
    public static ContainsRule Parse(string text)
    {
        text = text.Trim();
        int open = text.IndexOf('[');
        if (open < 0) return new(WordSearch.NormalizeLetters(text), "");
        if (!text.EndsWith(']'))
            throw new ArgumentException("Close the bracket after the upgraded letters.");

        string sequence = WordSearch.NormalizeLetters(text[..open]);
        string letters = WordSearch.NormalizeLetters(text[(open + 1)..^1]);
        return new(sequence, letters);
    }

    public bool Matches(string word) =>
        word.Contains(Sequence, StringComparison.Ordinal) &&
        (AnyLetters.Length == 0 || word.AsSpan().ContainsAny(AnyLetters.AsSpan()));

    public ContainsRule AddAnyLetters(string letters)
    {
        string added = WordSearch.NormalizeLetters(letters);
        return new(Sequence, string.Concat((AnyLetters + added).Distinct().Order()));
    }

    public override string ToString() =>
        AnyLetters.Length == 0 ? Sequence : $"{Sequence} [{AnyLetters}]".TrimStart();
}
