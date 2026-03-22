namespace WeakestLink.Network;

public sealed class MessageReceivedEventArgs : EventArgs
{
    public required string Message { get; init; }
}
