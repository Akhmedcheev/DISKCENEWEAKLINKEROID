namespace WeakestLink.Core.Models;

public sealed class GamePreset
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Channel { get; set; } = string.Empty;

    public string BankChainRaw { get; set; } = string.Join(",", Constants.FallbackBankChain);

    public int RoundCount { get; set; } = 7;

    public int PlayerCount { get; set; } = 8;

    public int RoundSeconds { get; set; } = 150;

    public int FinalMultiplier { get; set; } = 2;

    public int MaxPrize { get; set; } = 400000;

    public bool IsDefault { get; set; }

    public bool IsBuiltIn { get; set; }

    public int[] BankChain =>
        BankChainRaw
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(value => int.TryParse(value, out var parsed) ? parsed : 0)
            .Where(value => value > 0)
            .ToArray() is { Length: > 0 } values
                ? values
                : Constants.FallbackBankChain;

    public int[] BankChainDisplay => [0, .. BankChain];

    public int ChainSteps => BankChain.Length;

    public string BuildSummary()
    {
        var timer = $"{RoundSeconds / 60}:{RoundSeconds % 60:00}";
        var chain = string.Join(" – ", BankChain.Select(FormatCompactAmount));
        return $"{Name}{Environment.NewLine}Раундов: {RoundCount}   Игроков: {PlayerCount}   Таймер: {timer}{Environment.NewLine}{chain}";
    }

    public override string ToString() => Name;

    private static string FormatCompactAmount(int value)
    {
        if (value >= 1000 && value % 1000 == 0)
        {
            return $"{value / 1000}k";
        }

        return value.ToString("N0").Replace(",", " ");
    }
}
