namespace WeakestLink.Core;

public sealed class BankChangedEventArgs : EventArgs
{
    public required int CurrentChainIndex { get; init; }

    public required int RoundBank { get; init; }

    public required int TotalBank { get; init; }

    public required int RoundBurned { get; init; }

    public required int CurrentRound { get; init; }

    public required IReadOnlyList<string> ActivePlayers { get; init; }

    public string? CurrentPlayer { get; init; }
}
