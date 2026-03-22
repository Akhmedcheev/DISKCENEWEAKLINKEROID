namespace WeakestLink.Views;

public sealed class PlayerCardModel : ObservableObject
{
    private string _name = string.Empty;
    private string _city = string.Empty;
    private string _occupation = string.Empty;
    private bool _isConfirmed;

    public int SlotNumber { get; init; }

    public string Name
    {
        get => _name;
        set
        {
            if (SetProperty(ref _name, value))
            {
                OnPropertyChanged(nameof(IsEmpty));
                OnPropertyChanged(nameof(DisplayName));
                OnPropertyChanged(nameof(DisplayOccupation));
                OnPropertyChanged(nameof(DisplayCity));
                OnPropertyChanged(nameof(DisplaySubtitle));
            }
        }
    }

    public string City
    {
        get => _city;
        set
        {
            if (SetProperty(ref _city, value))
            {
                OnPropertyChanged(nameof(DisplaySubtitle));
                OnPropertyChanged(nameof(DisplayCity));
            }
        }
    }

    public string Occupation
    {
        get => _occupation;
        set
        {
            if (SetProperty(ref _occupation, value))
            {
                OnPropertyChanged(nameof(DisplaySubtitle));
                OnPropertyChanged(nameof(DisplayOccupation));
            }
        }
    }

    public bool IsConfirmed
    {
        get => _isConfirmed;
        set => SetProperty(ref _isConfirmed, value);
    }

    public bool IsEmpty => string.IsNullOrWhiteSpace(Name);

    public string DisplayName => IsEmpty ? "Добавить игрока" : Name;

    public string DisplayOccupation => IsEmpty ? string.Empty : Occupation.Trim();

    public string DisplayCity => IsEmpty ? string.Empty : City.Trim();

    public string DisplaySubtitle =>
        IsEmpty
            ? "Нажмите, чтобы открыть досье"
            : ComposeSubtitle(DisplayOccupation, DisplayCity);

    private static string ComposeSubtitle(string occupation, string city)
    {
        var role = occupation.Trim();
        var location = city.Trim();

        if (!string.IsNullOrEmpty(role) && !string.IsNullOrEmpty(location))
        {
            return $"{role} из {location}";
        }

        return !string.IsNullOrEmpty(role)
            ? role
            : location;
    }
}
