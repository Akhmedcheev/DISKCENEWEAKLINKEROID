using WeakestLink.Core.Models;
using WeakestLink.Core.Services;

namespace WeakestLink.Tests;

public sealed class OperatorPanelSettingsStoreTests
{
    [Fact]
    public void Load_WhenFileIsMissing_ReturnsDefaults()
    {
        var tempDirectory = CreateTempDirectory();

        try
        {
            var store = new OperatorPanelSettingsStore(tempDirectory);

            var settings = store.Load();

            Assert.False(settings.SkipIntro);
            Assert.True(settings.SoundEvents);
            Assert.False(settings.InlineVotingCollectionVariant);
            Assert.Equal(0.8, settings.MusicVolume);
            Assert.Equal(1.0, settings.SfxVolume);
            Assert.Equal("RU", settings.CurrentLanguage);
            Assert.Equal("0000", settings.PinCode);
        }
        finally
        {
            Directory.Delete(tempDirectory, true);
        }
    }

    [Fact]
    public void Save_AndLoad_NormalizesPersistedValues()
    {
        var tempDirectory = CreateTempDirectory();

        try
        {
            var store = new OperatorPanelSettingsStore(tempDirectory);
            store.Save(new OperatorPanelSettings
            {
                SkipIntro = true,
                SoundEvents = false,
                InlineVotingCollectionVariant = true,
                MusicVolume = 1.75,
                SfxVolume = -0.25,
                CurrentLanguage = "de",
                PinCode = "   "
            });

            var settings = store.Load();

            Assert.True(settings.SkipIntro);
            Assert.False(settings.SoundEvents);
            Assert.True(settings.InlineVotingCollectionVariant);
            Assert.Equal(1.0, settings.MusicVolume);
            Assert.Equal(0.0, settings.SfxVolume);
            Assert.Equal("RU", settings.CurrentLanguage);
            Assert.Equal("0000", settings.PinCode);
        }
        finally
        {
            Directory.Delete(tempDirectory, true);
        }
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
