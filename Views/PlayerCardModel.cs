namespace WeakestLink.Views;

public sealed class PlayerCardModel : ObservableObject
{
    private string _name = string.Empty;
    private string _city = string.Empty;
    private string _occupation = string.Empty;
    private string _fullName = string.Empty;
    private string _bio = string.Empty;
    private string _photoPath = string.Empty;
    private int _age;
    private int _remoteNumber;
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
                OnPropertyChanged(nameof(HasPhoto));
                OnPropertyChanged(nameof(DisplayName));
                OnPropertyChanged(nameof(DisplayHeadlineName));
                OnPropertyChanged(nameof(DisplayInitials));
                OnPropertyChanged(nameof(DisplayStatusChip));
                OnPropertyChanged(nameof(DisplayStatusCaption));
                OnPropertyChanged(nameof(DisplayOccupation));
                OnPropertyChanged(nameof(DisplayOccupationLabel));
                OnPropertyChanged(nameof(DisplayRoleLine));
                OnPropertyChanged(nameof(DisplayCity));
                OnPropertyChanged(nameof(DisplayCityValue));
                OnPropertyChanged(nameof(DisplayCityLabel));
                OnPropertyChanged(nameof(DisplaySubtitle));
                OnPropertyChanged(nameof(DisplayAgeLabel));
                OnPropertyChanged(nameof(DisplayProfileLine));
                OnPropertyChanged(nameof(DisplayIdentityLine));
                OnPropertyChanged(nameof(DisplayCardNote));
                OnPropertyChanged(nameof(DisplayFooterLine));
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
                OnPropertyChanged(nameof(DisplayCityValue));
                OnPropertyChanged(nameof(DisplayCityLabel));
                OnPropertyChanged(nameof(DisplayRoleLine));
                OnPropertyChanged(nameof(DisplayProfileLine));
                OnPropertyChanged(nameof(DisplayIdentityLine));
                OnPropertyChanged(nameof(DisplayCardNote));
                OnPropertyChanged(nameof(DisplayFooterLine));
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
                OnPropertyChanged(nameof(DisplayOccupationLabel));
                OnPropertyChanged(nameof(DisplayRoleLine));
                OnPropertyChanged(nameof(DisplayProfileLine));
                OnPropertyChanged(nameof(DisplayIdentityLine));
                OnPropertyChanged(nameof(DisplayCardNote));
                OnPropertyChanged(nameof(DisplayFooterLine));
            }
        }
    }

    public string FullName
    {
        get => _fullName;
        set
        {
            if (SetProperty(ref _fullName, value))
            {
                OnPropertyChanged(nameof(DisplayHeadlineName));
                OnPropertyChanged(nameof(DisplayIdentityLine));
                OnPropertyChanged(nameof(DisplayCardNote));
            }
        }
    }

    public string Bio
    {
        get => _bio;
        set
        {
            if (SetProperty(ref _bio, value))
            {
                OnPropertyChanged(nameof(DisplayCardNote));
            }
        }
    }

    public string PhotoPath
    {
        get => _photoPath;
        set
        {
            if (SetProperty(ref _photoPath, value))
            {
                OnPropertyChanged(nameof(HasPhoto));
            }
        }
    }

    public int Age
    {
        get => _age;
        set
        {
            if (SetProperty(ref _age, value))
            {
                OnPropertyChanged(nameof(DisplayAge));
                OnPropertyChanged(nameof(DisplayAgeValue));
                OnPropertyChanged(nameof(DisplayAgeLabel));
                OnPropertyChanged(nameof(DisplayProfileLine));
                OnPropertyChanged(nameof(DisplayIdentityLine));
                OnPropertyChanged(nameof(DisplayCardNote));
            }
        }
    }

    public int RemoteNumber
    {
        get => _remoteNumber;
        set
        {
            if (SetProperty(ref _remoteNumber, value))
            {
                OnPropertyChanged(nameof(DisplayRemoteNumber));
                OnPropertyChanged(nameof(DisplayRemoteValue));
                OnPropertyChanged(nameof(DisplayFooterLine));
            }
        }
    }

    public bool IsConfirmed
    {
        get => _isConfirmed;
        set
        {
            if (SetProperty(ref _isConfirmed, value))
            {
                OnPropertyChanged(nameof(DisplayStatusChip));
                OnPropertyChanged(nameof(DisplayStatusCaption));
            }
        }
    }

    public bool IsEmpty => string.IsNullOrWhiteSpace(Name);

    public bool HasPhoto => !IsEmpty && !string.IsNullOrWhiteSpace(PhotoPath);

    public string DisplayName => IsEmpty ? "Добавить игрока" : Name;

    public string DisplayHeadlineName => IsEmpty
        ? DisplayName
        : !string.IsNullOrWhiteSpace(FullName)
            ? FullName.Trim()
            : DisplayName;

    public string DisplayInitials => IsEmpty ? "+" : BuildInitials(Name);

    public string DisplayStatusChip => IsEmpty
        ? "ЗАПОЛНИТЬ"
        : IsConfirmed
            ? "ГОТОВ"
            : "ДОСЬЕ";

    public string DisplayStatusCaption => IsEmpty
        ? "Новый игрок"
        : IsConfirmed
            ? "Состав подтверждён"
            : "Анкета заполнена";

    public string DisplayOccupation => IsEmpty ? string.Empty : Occupation.Trim();

    public string DisplayOccupationLabel => IsEmpty
        ? string.Empty
        : FormatLeadingUpper(DisplayOccupation, "Участник");

    public string DisplayRoleLine => IsEmpty
        ? string.Empty
        : !string.IsNullOrWhiteSpace(DisplayOccupation)
            ? DisplayOccupation
            : DisplayCityValue;

    public string DisplayCity => IsEmpty ? string.Empty : City.Trim();

    public string DisplayCityValue => string.IsNullOrWhiteSpace(DisplayCity) ? "Не указан" : DisplayCity;

    public string DisplayCityLabel => IsEmpty ? string.Empty : FormatCityLabel(DisplayCity);

    public string DisplayAge => Age > 0 ? $"{Age} лет" : "Возраст не указан";

    public string DisplayAgeValue => Age > 0 ? Age.ToString() : "—";

    public string DisplayAgeLabel => Age > 0 ? $"Возраст: {Age}" : "Возраст: —";

    public string DisplayRemoteNumber => RemoteNumber > 0 ? $"Пульт {RemoteNumber}" : "Без пульта";

    public string DisplayRemoteValue => RemoteNumber > 0 ? RemoteNumber.ToString() : "не выдан";

    public string DisplaySubtitle =>
        IsEmpty
            ? "Нажмите, чтобы открыть досье"
            : ComposeSubtitle(DisplayOccupation, DisplayCity);

    public string DisplayProfileLine =>
        IsEmpty
            ? "Добавьте игрока, чтобы карточка заполнилась."
            : ComposeProfileLine(DisplayOccupation, DisplayCity, Age);

    public string DisplayIdentityLine =>
        IsEmpty
            ? string.Empty
            : !string.IsNullOrWhiteSpace(FullName)
                ? FullName.Trim()
                : DisplayProfileLine;

    public string DisplayCardNote =>
        IsEmpty
            ? string.Empty
            : ComposeCardNote(Bio, FullName, DisplayProfileLine);

    public string DisplayFooterLine =>
        IsEmpty
            ? string.Empty
            : ComposeFooterLine(DisplayCity, DisplayRemoteNumber);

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

    private static string ComposeProfileLine(string occupation, string city, int age)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(occupation))
        {
            parts.Add(occupation.Trim());
        }

        if (!string.IsNullOrWhiteSpace(city))
        {
            parts.Add(city.Trim());
        }

        if (age > 0)
        {
            parts.Add($"{age} лет");
        }

        return parts.Count == 0 ? "Анкета игрока ещё не заполнена." : string.Join(" • ", parts);
    }

    private static string BuildInitials(string name)
    {
        var parts = name
            .Split([' ', '-', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(part => part.Length > 0)
            .Take(2)
            .ToArray();

        if (parts.Length == 0)
        {
            return "•";
        }

        return string.Concat(parts.Select(part => char.ToUpperInvariant(part[0])));
    }

    private static string ComposeCardNote(string bio, string fullName, string profileLine)
    {
        var bioText = NormalizeSingleLine(bio);
        if (!string.IsNullOrEmpty(bioText))
        {
            return TrimToLength(bioText, 68);
        }

        var fullNameText = NormalizeSingleLine(fullName);
        if (!string.IsNullOrEmpty(fullNameText))
        {
            return TrimToLength(fullNameText, 68);
        }

        return TrimToLength(NormalizeSingleLine(profileLine), 68);
    }

    private static string ComposeFooterLine(string city, string remoteNumber)
    {
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(city))
        {
            parts.Add(city.Trim());
        }

        if (!string.IsNullOrWhiteSpace(remoteNumber))
        {
            parts.Add(remoteNumber.Trim());
        }

        return parts.Count == 0 ? "Данные игрока пока не заполнены." : string.Join(" • ", parts);
    }

    private static string NormalizeSingleLine(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return string.Join(
            " ",
            value.Split(['\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    private static string TrimToLength(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
        {
            return value;
        }

        return $"{value[..Math.Max(0, maxLength - 1)].TrimEnd()}…";
    }

    private static string FormatLeadingUpper(string value, string fallback)
    {
        var text = string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        if (text.Length == 1)
        {
            return text.ToUpperInvariant();
        }

        return char.ToUpperInvariant(text[0]) + text[1..];
    }

    private static string FormatCityLabel(string city)
    {
        var text = city.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return "Город не указан";
        }

        return text.StartsWith("г.", StringComparison.OrdinalIgnoreCase) ||
               text.StartsWith("город ", StringComparison.OrdinalIgnoreCase)
            ? text
            : $"г. {text}";
    }
}
