namespace WeakestLink.Core.Models;

public sealed class OperatorPanelSettings
{
    public bool SkipIntro { get; set; }

    public bool SoundEvents { get; set; } = true;

    public bool InlineVotingCollectionVariant { get; set; }

    public double MusicVolume { get; set; } = 0.8;

    public double SfxVolume { get; set; } = 1.0;

    public string CurrentLanguage { get; set; } = "RU";

    public string PinCode { get; set; } = "0000";
}
