namespace WeakestLink.Network;

public sealed class WebRemoteStateSnapshot
{
    public string GameState { get; init; } = "Idle";

    public string Question { get; init; } = string.Empty;

    public string Answer { get; init; } = string.Empty;

    public string Timer { get; init; } = "0:00";

    public string Bank { get; init; } = "0";

    public string TotalBank { get; init; } = "0";

    public int Round { get; init; }

    public string CurrentPlayer { get; init; } = string.Empty;

    public IReadOnlyList<string> ActivePlayers { get; init; } = Array.Empty<string>();

    public int ChainIndex { get; init; }

    public bool IsActive { get; init; }

    public bool IsPlaying { get; init; }

    public bool IsFinalDuel { get; init; }

    public bool IsVoting { get; init; }

    public bool IsRoundReady { get; init; }

    public bool IsIdle { get; init; }

    public bool IsPreGame { get; init; }

    public string Finalist1 { get; init; } = string.Empty;

    public string Finalist2 { get; init; } = string.Empty;

    public int QuestionCount { get; init; }

    public string VotingStage { get; init; } = string.Empty;

    public string VotingTally { get; init; } = string.Empty;

    public string VotingTie { get; init; } = string.Empty;

    public string SelectedEliminationPlayer { get; init; } = string.Empty;

    public bool VotesAccepted { get; init; }
}
