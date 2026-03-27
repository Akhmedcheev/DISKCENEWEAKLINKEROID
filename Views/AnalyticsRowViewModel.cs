using System.Windows;

namespace WeakestLink.Views;

public sealed class AnalyticsRowViewModel : ObservableObject
{
    public required string PlayerName { get; init; }

    public int CorrectAnswers { get; init; }

    public int IncorrectAnswers { get; init; }

    public int Losses { get; init; }

    public int BankedMoney { get; init; }

    public string SuccessText { get; init; } = "---";

    public string AgainstVotesText { get; init; } = string.Empty;

    public FrameworkElement? AgainstVoteEditor { get; init; }

    public Visibility AgainstVoteEditorVisibility { get; init; } = Visibility.Collapsed;

    public Visibility AgainstVoteTextVisibility { get; init; } = Visibility.Visible;

    public bool IsStrongest { get; init; }

    public bool IsWeakest { get; init; }

    public bool IsPredicted { get; init; }

    public string? VoteAgainst { get; set; }
}
