using System.Linq;
using System.Windows.Media;

namespace WeakestLink.Views;

public sealed class SidePanelPlayerViewModel
{
    public required string Name { get; init; }

    public int CorrectCount { get; init; }

    public int WrongCount { get; init; }

    public int BankTotal { get; init; }

    public double SuccessRate { get; init; }

    public bool IsCurrent { get; init; }

    public bool IsActive { get; init; }

    public bool IsEliminated { get; init; }

    public bool IsStrongest { get; init; }

    public bool IsWeakest { get; init; }

    public bool IsPredicted { get; init; }

    public int TotalAnswers => CorrectCount + WrongCount;

    public string Initials
    {
        get
        {
            var parts = Name
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Take(2)
                .Select(part => char.ToUpperInvariant(part[0]))
                .ToArray();

            return parts.Length == 0 ? "??" : new string(parts);
        }
    }

    public string SuccessRateText => $"{SuccessRate:0}%";

    public string StatusText => IsEliminated
        ? "ВЫБЫЛ"
        : IsActive
            ? "АКТИВ"
            : "ГОТОВ";

    public string HighlightText => IsStrongest
        ? "СИЛЬНОЕ ЗВЕНО"
        : IsWeakest
            ? "СЛАБОЕ ЗВЕНО"
            : IsPredicted
                ? "ПРОГНОЗ"
                : string.Empty;

    public Brush StatusBrush => IsEliminated
        ? new SolidColorBrush(Color.FromRgb(255, 99, 99))
        : IsActive
            ? new SolidColorBrush(Color.FromRgb(88, 221, 198))
            : new SolidColorBrush(Color.FromRgb(166, 174, 192));

    public Brush HighlightBrush => IsStrongest
        ? new SolidColorBrush(Color.FromRgb(88, 221, 198))
        : IsWeakest
            ? new SolidColorBrush(Color.FromRgb(255, 99, 99))
            : IsPredicted
                ? new SolidColorBrush(Color.FromRgb(229, 194, 58))
                : new SolidColorBrush(Color.FromRgb(166, 174, 192));

    public Brush NameBrush => IsCurrent
        ? new SolidColorBrush(Color.FromRgb(112, 143, 255))
        : IsStrongest
            ? new SolidColorBrush(Color.FromRgb(88, 221, 198))
            : IsWeakest
                ? new SolidColorBrush(Color.FromRgb(255, 99, 99))
                : IsPredicted
                    ? new SolidColorBrush(Color.FromRgb(229, 194, 58))
                    : new SolidColorBrush(Color.FromRgb(233, 238, 250));

    public Brush RowBorderBrush => IsCurrent
        ? new SolidColorBrush(Color.FromRgb(73, 105, 214))
        : IsStrongest
            ? new SolidColorBrush(Color.FromRgb(38, 100, 76))
            : IsWeakest
                ? new SolidColorBrush(Color.FromRgb(122, 50, 58))
                : IsPredicted
                    ? new SolidColorBrush(Color.FromRgb(112, 90, 38))
                    : new SolidColorBrush(Color.FromRgb(30, 40, 52));

    public Brush RowAccentBrush => IsCurrent
        ? new SolidColorBrush(Color.FromRgb(112, 143, 255))
        : IsStrongest
            ? new SolidColorBrush(Color.FromRgb(88, 221, 198))
            : IsWeakest
                ? new SolidColorBrush(Color.FromRgb(255, 99, 99))
                : IsPredicted
                    ? new SolidColorBrush(Color.FromRgb(229, 194, 58))
                    : new SolidColorBrush(Color.FromRgb(47, 60, 77));

    public double RowAccentOpacity => IsCurrent || IsStrongest || IsWeakest || IsPredicted
        ? 1
        : 0.32;

    public Brush RowBackground => IsCurrent
        ? new SolidColorBrush(Color.FromRgb(24, 33, 60))
        : IsStrongest
            ? new SolidColorBrush(Color.FromRgb(28, 56, 34))
            : IsWeakest
                ? new SolidColorBrush(Color.FromRgb(64, 28, 31))
                : IsPredicted
                    ? new SolidColorBrush(Color.FromRgb(61, 48, 21))
                    : new SolidColorBrush(Color.FromRgb(25, 29, 37));
}
