namespace WeakestLink.Core.Models;

public sealed class RoundAnalyticsSnapshot
{
    public int RoundNumber { get; init; }

    public int RoundDurationSeconds { get; init; }

    public int SavedRoundBank { get; init; }

    public int RoundBurned { get; init; }

    public int GamesPlayed { get; init; }

    public double AverageBank { get; init; }

    public double Efficiency { get; init; }

    public string StrongestLink { get; init; } = string.Empty;

    public string WeakestLink { get; init; } = string.Empty;

    public string EliminationPrediction { get; init; } = string.Empty;

    public string EliminationReason { get; init; } = string.Empty;

    public string PanicBanker { get; init; } = string.Empty;

    public IReadOnlyList<RoundPlayerAnalytics> PlayerRows { get; init; } = Array.Empty<RoundPlayerAnalytics>();
}
