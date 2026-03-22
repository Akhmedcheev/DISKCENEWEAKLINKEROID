namespace WeakestLink.Audio;

public sealed class AudioLogEventArgs : EventArgs
{
    public required string Message { get; init; }
}
