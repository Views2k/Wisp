using System.IO;
using Wisp.App;
using Xunit;

namespace Wisp.App.Tests;

public sealed class LocalizationSettingsTests
{
    [Fact]
    public void LanguageDefaultsToEnglish()
    {
        Assert.Equal("en", new AppSettings().Language);
    }

    [Theory]
    [InlineData("zh-CN", "zh-CN")]
    [InlineData("zh", "zh-CN")]
    [InlineData("zh-Hans", "zh-CN")]
    [InlineData("en-US", "en")]
    [InlineData("fr", "en")]
    [InlineData(null, "en")]
    [InlineData("", "en")]
    public void LanguageNormalizesToASupportedValue(string? language, string expected)
    {
        var settings = new AppSettings { Language = language! };

        settings.MigrateSettings();

        Assert.Equal(expected, settings.Language);
    }

    [Fact]
    public void LanguageRoundTripsThroughTheSettingsFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"wisp-language-{Guid.NewGuid():N}.json");
        try
        {
            var service = new SettingsService(path);
            service.Save(new AppSettings { Language = "zh-CN" });

            var loaded = service.Load();

            Assert.Equal("zh-CN", loaded.Language);
        }
        finally
        {
            foreach (var file in new[] { path, path + ".bak", path + ".unreadable" })
            {
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }
        }
    }
}
