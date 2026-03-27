using WeakestLink.Core;

namespace WeakestLink.Tests;

public sealed class BankChainProgressTests
{
    [Fact]
    public void GetNextTargetAmount_AtRoundStart_ReturnsFirstStep()
    {
        var amount = BankChainProgress.GetNextTargetAmount([1000, 2000, 5000], 0);

        Assert.Equal(1000, amount);
    }

    [Fact]
    public void GetNextTargetAmount_AfterFirstCorrect_ReturnsSecondStep()
    {
        var amount = BankChainProgress.GetNextTargetAmount([1000, 2000, 5000], 1);

        Assert.Equal(2000, amount);
    }

    [Fact]
    public void GetActiveStepIndex_AfterFirstCorrect_ShiftsHighlightToNextChip()
    {
        var index = BankChainProgress.GetActiveStepIndex(3, 1);

        Assert.Equal(1, index);
    }
}
