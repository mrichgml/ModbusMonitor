using ModbusMonitor.Core.Appearance;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class CustomThemeTests
{
    [TestMethod]
    public void RoundTrip_PreservesCustomTheme()
    {
        var path = Path.Combine(Path.GetTempPath(), "mm-theme-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var custom = CustomTheme.FromPalette(AppearanceCatalog.Forest, "Moss");
            custom.Colors["accent"] = "#112233";
            var settings = new AppearanceSettings
            {
                CustomThemeId = custom.Id,
                CustomThemes = [custom]
            };

            AppearanceStore.Save(settings, path);
            var loaded = AppearanceStore.Load(path);
            var palette = ThemeLibrary.Resolve(loaded);

            Assert.AreEqual(custom.Id, loaded.CustomThemeId);
            Assert.AreEqual(1, loaded.CustomThemes.Count);
            Assert.AreEqual("Moss", loaded.CustomThemes[0].Name);
            Assert.AreEqual("#112233", palette.Accent);
            Assert.IsFalse(palette.IsDark);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void Normalize_DropsMissingCustomTheme_AndRepairsColors()
    {
        var settings = new AppearanceSettings
        {
            Theme = ColorTheme.Paper,
            CustomThemeId = "missing"
        };
        settings.CustomThemes.Add(new CustomTheme
        {
            Id = "same",
            Name = " ",
            Colors = new Dictionary<string, string> { ["accent"] = "#abc", ["bg0"] = "nope" }
        });
        settings.CustomThemes.Add(new CustomTheme { Id = "same", Name = "Second" });

        settings.Normalize();

        Assert.IsNull(settings.CustomThemeId);
        Assert.AreEqual(ColorTheme.Paper, settings.Theme);
        Assert.AreEqual(1, settings.CustomThemes.Count);
        Assert.AreEqual("Custom", settings.CustomThemes[0].Name);
        Assert.AreEqual("#AABBCC", settings.CustomThemes[0].Colors["accent"]);
        Assert.AreEqual("#E4EBF3", settings.CustomThemes[0].Colors["bg0"]);
        Assert.AreEqual("#1A5F8A", AppearanceCatalog.Steel.Accent);
    }

    [TestMethod]
    public void Copy_DoesNotChangeBuiltInPalette()
    {
        var original = AppearanceCatalog.Midnight.Accent;
        var copy = CustomTheme.FromPalette(AppearanceCatalog.Midnight, "Night");
        copy.Colors["accent"] = "#FFFFFF";

        Assert.AreEqual(original, AppearanceCatalog.Midnight.Accent);
        Assert.AreEqual("#FFFFFF", copy.ToPalette().Accent);
        Assert.IsTrue(copy.ToPalette().IsDark);
    }

    [TestMethod]
    public void Clone_CopiesThemesIndependently()
    {
        var settings = new AppearanceSettings();
        settings.CustomThemes.Add(CustomTheme.FromPalette(AppearanceCatalog.Steel, "Mine"));
        settings.CustomThemeId = settings.CustomThemes[0].Id;

        var clone = settings.Clone();
        clone.CustomThemes[0].Name = "Other";
        clone.CustomThemes[0].Colors["text"] = "#010101";
        clone.CustomThemeId = null;

        Assert.AreEqual("Mine", settings.CustomThemes[0].Name);
        Assert.AreEqual("#1C2833", settings.CustomThemes[0].ToPalette().Text);
        Assert.AreEqual(settings.CustomThemes[0].Id, settings.CustomThemeId);
    }

    [TestMethod]
    public void Hex_AcceptsShortAndOpaqueForms()
    {
        Assert.IsTrue(ThemeColors.TryNormalize("#abc", out var shortHex));
        Assert.AreEqual("#AABBCC", shortHex);
        Assert.IsTrue(ThemeColors.TryNormalize("#FFAABBCC", out var opaque));
        Assert.AreEqual("#AABBCC", opaque);
        Assert.IsTrue(ThemeColors.TryNormalize("#80FF0000", out var translucent));
        Assert.AreEqual("#80FF0000", translucent);
        Assert.IsFalse(ThemeColors.TryNormalize("red", out _));
        Assert.IsFalse(ThemeColors.TryNormalize("#abcd", out _));
    }

    [TestMethod]
    public void Names_RejectBuiltInsAndDuplicates_CopyNamesIncrement()
    {
        var existing = new List<CustomTheme>
        {
            new() { Id = "a", Name = "Moss" },
            new() { Id = "b", Name = "Steel copy" }
        };

        Assert.IsNotNull(ThemeLibrary.NameError("  ", existing, null));
        Assert.IsNotNull(ThemeLibrary.NameError("steel", existing, null));
        Assert.IsNotNull(ThemeLibrary.NameError("moss", existing, "other"));
        Assert.IsNull(ThemeLibrary.NameError("Moss", existing, "a"));
        Assert.IsNull(ThemeLibrary.NameError("Pond", existing, null));
        Assert.AreEqual("Steel copy 2", ThemeLibrary.CopyName("Steel", existing.Select(theme => theme.Name)));
        Assert.AreEqual("Paper copy", ThemeLibrary.CopyName("Paper", existing.Select(theme => theme.Name)));
    }

    [TestMethod]
    public void Resolve_UsesBuiltInWhenNoCustomThemeIsSelected()
    {
        var settings = new AppearanceSettings { Theme = ColorTheme.HighContrast };
        Assert.AreEqual("#000000", ThemeLibrary.Resolve(settings).Accent);
        Assert.AreEqual("#FFFFFF", ThemeLibrary.Resolve(settings).StatusText);
    }
}
