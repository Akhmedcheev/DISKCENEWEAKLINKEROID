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
    private const string StylesDictionaryPath = "Views/Styles/ObsidianStyles.xaml";
    private const string ControlRoomBlueOverlayPath = "Views/Styles/Themes/Theme.ControlRoomBlue.xaml";
    private const string StudioContrastOverlayPath = "Views/Styles/Themes/Theme.StudioContrast.xaml";
    private const string StudioContrastStylesOverlayPath = "Views/Styles/Themes/Theme.StudioContrast.Styles.xaml";
    private const string CarbonMinimalOverlayPath = "Views/Styles/Themes/Theme.CarbonMinimal.xaml";
    private const string CarbonMinimalStylesOverlayPath = "Views/Styles/Themes/Theme.CarbonMinimal.Styles.xaml";
    private const string CarbonMinimalOverridePath = "Views/Styles/Themes/Theme.CarbonMinimal.Override.xaml";
    private const string MonolithDarkOverlayPath = "Views/Styles/Themes/Theme.MonolithDark.xaml";
    private const string MonolithDarkStylesOverlayPath = "Views/Styles/Themes/Theme.MonolithDark.Styles.xaml";
    private const string MonolithDarkOverridePath = "Views/Styles/Themes/Theme.MonolithDark.Override.xaml";

    public static AppSkin DefaultSkin => AppSkin.MonolithDark;

    public static void ApplySkin(ResourceDictionary resources, AppSkin skin)
    {
        ArgumentNullException.ThrowIfNull(resources);

        resources.MergedDictionaries.Clear();
        resources.MergedDictionaries.Add(CreateDictionary(BaseDictionaryPath));

        if (skin == AppSkin.CarbonMinimal || skin == AppSkin.MonolithDark)
        {
            var skinOverlayPath = skin == AppSkin.MonolithDark ? MonolithDarkOverlayPath : CarbonMinimalOverlayPath;
            var skinStylesPath = skin == AppSkin.MonolithDark ? MonolithDarkStylesOverlayPath : CarbonMinimalStylesOverlayPath;
            var skinOverridePath = skin == AppSkin.MonolithDark ? MonolithDarkOverridePath : CarbonMinimalOverridePath;

            resources.MergedDictionaries.Add(CreateDictionary(skinOverlayPath));
            resources.MergedDictionaries.Add(CreateDictionary(skinStylesPath));
            resources.MergedDictionaries.Add(CreateDictionary(skinOverridePath));
            return;
        }

        var overlayPath = skin switch
        {
            AppSkin.ControlRoomBlue => ControlRoomBlueOverlayPath,
            AppSkin.StudioContrast => StudioContrastOverlayPath,
            _ => null
        };

        if (!string.IsNullOrWhiteSpace(overlayPath))
        {
            resources.MergedDictionaries.Add(CreateDictionary(overlayPath));
        }

        resources.MergedDictionaries.Add(CreateDictionary(StylesDictionaryPath));

        var stylesOverlayPath = skin switch
        {
            AppSkin.StudioContrast => StudioContrastStylesOverlayPath,
            _ => null
        };

        if (!string.IsNullOrWhiteSpace(stylesOverlayPath))
        {
            resources.MergedDictionaries.Add(CreateDictionary(stylesOverlayPath));
        }
    }

    private static ResourceDictionary CreateDictionary(string source)
    {
        return new ResourceDictionary
        {
            Source = new Uri(source, UriKind.Relative)
        };
    }
}
