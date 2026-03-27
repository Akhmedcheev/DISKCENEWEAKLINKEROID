namespace WeakestLink.Core;

public static class BankChainProgress
{
    public static int GetNextTargetAmount(IReadOnlyList<int> ascendingChain, int currentChainIndex)
    {
        if (ascendingChain.Count == 0)
        {
            return 0;
        }

        var clampedIndex = Math.Clamp(currentChainIndex, 0, ascendingChain.Count - 1);
        return ascendingChain[clampedIndex];
    }

    public static int GetLastReachedAmount(IReadOnlyList<int> ascendingChain, int currentChainIndex)
    {
        if (ascendingChain.Count == 0 || currentChainIndex <= 0)
        {
            return 0;
        }

        var clampedIndex = Math.Clamp(currentChainIndex - 1, 0, ascendingChain.Count - 1);
        return ascendingChain[clampedIndex];
    }

    public static int GetActiveStepIndex(int stepCount, int currentChainIndex)
    {
        if (stepCount <= 0)
        {
            return -1;
        }

        var nextLevel = Math.Clamp(currentChainIndex + 1, 1, stepCount);
        return stepCount - nextLevel;
    }
}
