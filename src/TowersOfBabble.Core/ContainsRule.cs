namespace TowersOfBabble.Core;

public sealed record ContainsRule(string Sequence, string RequiredLetters, string AnyLetters)
{
    public static ContainsRule Parse(string text)
    {
        int open = text.IndexOf('[');
        if (open < 0) return new(WordSearch.NormalizeLetters(text), "", "");

        string sequence = WordSearch.NormalizeLetters(text[..open]);
        string remaining = text[open..].TrimEnd();
        string requiredLetters = "";
        string anyLetters = "";
        while (remaining.Length > 0)
        {
            if (remaining[0] != '[')
                throw new ArgumentException("Put letter groups in square brackets after the exact sequence.");

            int close = remaining.IndexOf(']');
            if (close < 0)
                throw new ArgumentException("Close the bracket after the letters.");

            string letters = WordSearch.NormalizeLetters(remaining[1..close]);
            if (letters.Distinct().Count() < letters.Length)
            {
                if (requiredLetters.Length > 0)
                    throw new ArgumentException("Use one bracket group for letters that must all appear.");
                requiredLetters = letters;
            }
            else if (letters.Length > 0)
            {
                if (anyLetters.Length > 0)
                    throw new ArgumentException("Put all letter choices in the same bracket group.");
                anyLetters = letters;
            }

            remaining = remaining[(close + 1)..].TrimStart();
        }

        return new(sequence, requiredLetters, anyLetters);
    }

    public bool Matches(string word)
    {
        if (!word.Contains(Sequence, StringComparison.Ordinal) ||
            (AnyLetters.Length > 0 && !word.AsSpan().ContainsAny(AnyLetters.AsSpan())))
            return false;

        if (RequiredLetters.Length == 0) return true;
        if (RequiredLetters.Length > word.Length) return false;

        Span<int> counts = stackalloc int[26];
        counts.Clear();
        foreach (char letter in word)
            counts[letter - 'A']++;
        foreach (char letter in RequiredLetters)
            if (--counts[letter - 'A'] < 0) return false;

        return true;
    }

    public ContainsRule AddAnyLetters(string letters)
    {
        string added = WordSearch.NormalizeLetters(letters);
        return this with { AnyLetters = string.Concat((AnyLetters + added).Distinct().Order()) };
    }

    public override string ToString()
    {
        string required = RequiredLetters.Length == 0 ? "" : $" [{RequiredLetters}]";
        string any = AnyLetters.Length == 0 ? "" : $" [{AnyLetters}]";
        return (Sequence + required + any).TrimStart();
    }
}
