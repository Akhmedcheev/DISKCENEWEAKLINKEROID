using System.IO;
using System.Text.Json;
using WeakestLink.Core.Models;

namespace WeakestLink.Core.Services;

public sealed class OperatorPanelSettingsStore
{
    private readonly JsonSerializerOptions _readOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly JsonSerializerOptions _writeOptions = new()
    {
        WriteIndented = true
    };

    public OperatorPanelSettingsStore(string? rootPath = null)
    {
        RootPath = rootPath ?? AppContext.BaseDirectory;
        FilePath = Path.Combine(RootPath, Constants.AppSettingsFile);
    }

    public string RootPath { get; }

    public string FilePath { get; }

    public OperatorPanelSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return Normalize(null);
            }

            var json = File.ReadAllText(FilePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return Normalize(null);
            }

            var settings = JsonSerializer.Deserialize<OperatorPanelSettings>(json, _readOptions);
            return Normalize(settings);
        }
        catch
        {
            return Normalize(null);
        }
    }

    public void Save(OperatorPanelSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        Directory.CreateDirectory(RootPath);
        File.WriteAllText(
            FilePath,
            JsonSerializer.Serialize(Normalize(settings), _writeOptions));
    }

    private static OperatorPanelSettings Normalize(OperatorPanelSettings? settings)
    {
        return new OperatorPanelSettings
        {
            SkipIntro = settings?.SkipIntro ?? false,
            SoundEvents = settings?.SoundEvents ?? true,
            InlineVotingCollectionVariant = settings?.InlineVotingCollectionVariant ?? false,
            MusicVolume = Math.Clamp(settings?.MusicVolume ?? 0.8, 0, 1),
            SfxVolume = Math.Clamp(settings?.SfxVolume ?? 1.0, 0, 1),
            CurrentLanguage = NormalizeLanguage(settings?.CurrentLanguage),
            PinCode = NormalizePin(settings?.PinCode)
        };
    }

    private static string NormalizeLanguage(string? language)
    {
        return string.Equals(language?.Trim(), "EN", StringComparison.OrdinalIgnoreCase)
            ? "EN"
            : "RU";
    }

    private static string NormalizePin(string? pin)
    {
        return string.IsNullOrWhiteSpace(pin)
            ? "0000"
            : pin.Trim();
    }
}
