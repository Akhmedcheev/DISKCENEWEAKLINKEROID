namespace WeakestLink.Network;

public sealed class ConnectionStateChangedEventArgs : EventArgs
{
    public required bool IsConnected { get; init; }

    public string? Endpoint { get; init; }
}
