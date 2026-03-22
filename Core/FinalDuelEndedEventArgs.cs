namespace WeakestLink.Core;

public sealed class FinalDuelEndedEventArgs : EventArgs
{
    public required string WinnerName { get; init; }

    public required int Winnings { get; init; }
}
