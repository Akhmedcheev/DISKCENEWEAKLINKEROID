namespace WeakestLink.Views;

public sealed class BankStepModel : ObservableObject
{
    private bool _isActive;
    private bool _isPassed;

    public required int Amount { get; init; }

    public string DisplayAmount => $"{Amount:N0} ₽".Replace(",", " ");

    public string DisplayAmountPlain => $"{Amount:N0}".Replace(",", " ");

    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }

    public bool IsPassed
    {
        get => _isPassed;
        set => SetProperty(ref _isPassed, value);
    }
}
