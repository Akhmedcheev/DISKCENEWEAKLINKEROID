using WeakestLink.Core;
using WeakestLink.Network;
using System.Windows.Media.Imaging;

namespace WeakestLink.Views;

public sealed class SidePanelSnapshot
{
    public required string SessionStatus { get; init; }

    public required string Phase { get; init; }

    public required GameState CurrentState { get; init; }

    public required int RoundNumber { get; init; }

    public required string TimerText { get; init; }

    public required string QuestionCounter { get; init; }

    public required int RoundBank { get; init; }

    public required int SavedRoundBank { get; init; }

    public required int RoundBurned { get; init; }

    public required int TotalBank { get; init; }

    public required int RoundTargetBank { get; init; }

    public required int CurrentChainIndex { get; init; }

    public required int CurrentPotentialBank { get; init; }

    public required IReadOnlyList<int> BankChain { get; init; }

    public required int ActivePlayerCount { get; init; }

    public required int EliminatedPlayerCount { get; init; }

    public string? CurrentPlayer { get; init; }

    public required string LastAction { get; init; }

    public required string QuestionText { get; init; }

    public required string AnswerText { get; init; }

    public required string StrongestLink { get; init; }

    public required string WeakestLink { get; init; }

    public required string PredictionName { get; init; }

    public required string PredictionReason { get; init; }

    public required IReadOnlyList<SidePanelPlayerViewModel> PlayerRows { get; init; }

    public required IReadOnlyList<SidePanelPlayerViewModel> LiveRows { get; init; }

    public required IReadOnlyList<SidePanelPlayerViewModel> AnalyticsRows { get; init; }

    public IReadOnlyList<string> Finalists { get; init; } = Array.Empty<string>();

    public string? FinalDuelCurrentPlayer { get; init; }

    public int FinalistOneScore { get; init; }

    public int FinalistTwoScore { get; init; }

    public int FinalistOneAnswered { get; init; }

    public int FinalistTwoAnswered { get; init; }

    public bool IsSuddenDeath { get; init; }

    public string? RemoteUrl { get; init; }

    public string? RemoteStatus { get; init; }

    public string? PresetName { get; init; }

    public string? PresetSummary { get; init; }

    public BitmapSource? BroadcastCapture { get; init; }

    public VotingBroadcastPayload? VotingPayload { get; init; }

    public bool IsSessionStarted { get; init; }

    public bool IsLocalhostOnly { get; init; }
}
