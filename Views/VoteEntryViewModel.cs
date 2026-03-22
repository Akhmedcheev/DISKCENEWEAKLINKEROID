using System.Collections.ObjectModel;

namespace WeakestLink.Views;

public sealed class VoteEntryViewModel : ObservableObject
{
    private string? _selectedTarget;

    public required string PlayerName { get; init; }

    public ObservableCollection<string> Options { get; } = [];

    public string? SelectedTarget
    {
        get => _selectedTarget;
        set => SetProperty(ref _selectedTarget, value);
    }
}
