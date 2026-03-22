namespace WeakestLink.Core;

public sealed class PlayerStats
{
    public int CorrectAnswers { get; set; }

    public int IncorrectAnswers { get; set; }

    public int Passes { get; set; }

    public int BankedMoney { get; set; }

    public int BankPressCount { get; set; }

    public int BurnedByWrongAnswers { get; set; }

    public int ExactDroppedMoney { get; set; }

    public int EffectiveWrongAnswers => IncorrectAnswers + Passes;

    public int TotalMistakes => EffectiveWrongAnswers;

    public int TotalLosses => BurnedByWrongAnswers + ExactDroppedMoney;

    public double SuccessPercentage
    {
        get
        {
            var totalAnswered = CorrectAnswers + EffectiveWrongAnswers;
            return totalAnswered == 0
                ? 0
                : Math.Round((double)CorrectAnswers / totalAnswered * 100, 2);
        }
    }

    public double AverageBankAmount =>
        BankPressCount == 0 ? 0 : Math.Round((double)BankedMoney / BankPressCount, 2);
}
