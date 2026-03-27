namespace WeakestLink.Network;

public sealed class WebRemoteVoteSnapshot
{
    public string GameState { get; init; } = "Idle";

    public string StageLabel { get; init; } = string.Empty;

    public string Header { get; init; } = "Пульт голосования";

    public string Subtitle { get; init; } = "Ожидание состояния игры.";

    public string StatusText { get; init; } = string.Empty;

    public string ProgressText { get; init; } = string.Empty;

    public string VoterName { get; init; } = string.Empty;

    public string SelectedTarget { get; init; } = string.Empty;

    public bool IsRegistered { get; init; }

    public bool CanRegister { get; init; }

    public bool CanVote { get; init; }

    public bool VoteSubmitted { get; init; }

    public bool VotesAccepted { get; init; }

    public bool ShowVoteCard { get; init; }

    public int VotesSubmittedCount { get; init; }

    public int ExpectedVotesCount { get; init; }

    public IReadOnlyList<string> ActivePlayers { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> Candidates { get; init; } = Array.Empty<string>();
}
