namespace WeakestLink.Core;

public sealed class StateChangedEventArgs : EventArgs
{
    public StateChangedEventArgs(GameState previousState, GameState currentState)
    {
        PreviousState = previousState;
        CurrentState = currentState;
    }

    public GameState PreviousState { get; }

    public GameState CurrentState { get; }
}
