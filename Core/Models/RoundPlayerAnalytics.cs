namespace WeakestLink.Core.Models;

public sealed class RoundPlayerAnalytics
{
    public required string PlayerName { get; init; }

    public required PlayerStats Stats { get; init; }

    public bool IsStrongestLink { get; init; }

    public bool IsWeakestLink { get; init; }

    public bool IsPanicBanker { get; init; }

    public bool IsEliminationPrediction { get; init; }
}
