using WeakestLink.Core;

namespace WeakestLink.Tests;

public sealed class OperatorRoundFlowRulesTests
{
    [Theory]
    [InlineData(GameState.Idle)]
    [InlineData(GameState.PlayerIntro)]
    [InlineData(GameState.RulesExplanation)]
    public void CanPrepareRound_AllowsOnlyRoundEntryStates(GameState state)
    {
        Assert.True(OperatorRoundFlowRules.CanPrepareRound(state));
    }

    [Theory]
    [InlineData(GameState.RoundReady)]
    [InlineData(GameState.Playing)]
    [InlineData(GameState.RoundSummary)]
    [InlineData(GameState.Voting)]
    [InlineData(GameState.Reveal)]
    [InlineData(GameState.Discussion)]
    [InlineData(GameState.Elimination)]
    [InlineData(GameState.FinalDuel)]
    public void CanPrepareRound_BlocksLiveAndPostRoundStates(GameState state)
    {
        Assert.False(OperatorRoundFlowRules.CanPrepareRound(state));
    }

    [Fact]
    public void CanCloseRoundBlock_AllowsOnlyElimination()
    {
        Assert.True(OperatorRoundFlowRules.CanCloseRoundBlock(GameState.Elimination));
        Assert.False(OperatorRoundFlowRules.CanCloseRoundBlock(GameState.Playing));
        Assert.False(OperatorRoundFlowRules.CanCloseRoundBlock(GameState.RoundSummary));
        Assert.False(OperatorRoundFlowRules.CanCloseRoundBlock(GameState.Idle));
    }
}
