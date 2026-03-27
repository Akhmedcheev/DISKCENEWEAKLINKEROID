using System;
using System.Windows;

namespace WeakestLink.Views.Styles;

public enum AppSkin
{
    ObsidianClassic,
    ControlRoomBlue,
    StudioContrast,
    CarbonMinimal,
    MonolithDark
}

public static class ThemeManager
{
    private const string BaseDictionaryPath = "Views/Styles/UIConstants.xaml";
    private const string PremiumStylesPath = "Views/Styles/PremiumDarkStyles.xaml";

    public static AppSkin DefaultSkin => AppSkin.MonolithDark;

    public static void ApplySkin(ResourceDictionary resources, AppSkin skin)
    {
        ArgumentNullException.ThrowIfNull(resources);

        resources.MergedDictionaries.Clear();
        resources.MergedDictionaries.Add(CreateDictionary(BaseDictionaryPath));
        resources.MergedDictionaries.Add(CreateDictionary(PremiumStylesPath));
    }

    private static ResourceDictionary CreateDictionary(string source)
    {
        return new ResourceDictionary
        {
            Source = new Uri(source, UriKind.Relative)
        };
    }
}
