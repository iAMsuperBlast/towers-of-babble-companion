namespace TowersOfBabble.Core;

public enum UpgradeTier
{
    Silver,
    Gold,
    Diamond
}

public sealed record RackUpgrades(string SilverLetters, string GoldLetters, string DiamondLetters)
{
    public string LettersFor(string rack, UpgradeTier? tier)
    {
        rack = WordSearch.NormalizeRack(rack);
        string silver = WordSearch.NormalizeLetters(SilverLetters);
        string gold = WordSearch.NormalizeLetters(GoldLetters);
        string diamond = WordSearch.NormalizeLetters(DiamondLetters);
        string all = silver + gold + diamond;

        foreach (char tile in rack.Distinct())
        {
            int tiers = (silver.Contains(tile) ? 1 : 0) + (gold.Contains(tile) ? 1 : 0) +
                        (diamond.Contains(tile) ? 1 : 0);
            if (tiers > 1) throw new ArgumentException($"{tile} can only belong to one upgrade tier.");
        }

        string selected = tier switch
        {
            UpgradeTier.Silver => silver,
            UpgradeTier.Gold => gold,
            UpgradeTier.Diamond => diamond,
            null => all,
            _ => throw new ArgumentOutOfRangeException(nameof(tier))
        };
        return string.Concat(selected.Where(rack.Contains).Distinct().Order());
    }
}
