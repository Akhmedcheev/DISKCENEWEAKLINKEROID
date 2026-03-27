namespace WeakestLink.Core;

public static class OperatorRoundFlowRules
{
    public static bool CanPrepareRound(GameState state) =>
        state is GameState.Idle or GameState.PlayerIntro or GameState.RulesExplanation;

    public static bool CanCloseRoundBlock(GameState state) =>
        state == GameState.Elimination;

    public static bool CanContinueFromRoundSummary(GameState state) =>
        state == GameState.RoundSummary;
}
