using ModbusMonitor.Core.Appearance;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class AppearanceSettingsTests
{
    [TestMethod]
    public void RoundTrip_PreservesChoices()
    {
        var path = TempFile();
        try
        {
            var settings = new AppearanceSettings
            {
                Style = UiStyle.Modern,
                Theme = ColorTheme.Midnight,
                UiFont = "Verdana",
                UiFontSize = 14,
                GridFont = "Courier New",
                GridFontSize = 16,
                Density = GridDensity.Compact
            };

            AppearanceStore.Save(settings, path);
            var json = File.ReadAllText(path);
            StringAssert.Contains(json, "midnight");
            StringAssert.Contains(json, "modern");

            var loaded = AppearanceStore.Load(path);
            Assert.AreEqual(UiStyle.Modern, loaded.Style);
            Assert.AreEqual(ColorTheme.Midnight, loaded.Theme);
            Assert.AreEqual("Verdana", loaded.UiFont);
            Assert.AreEqual(14, loaded.UiFontSize);
            Assert.AreEqual("Courier New", loaded.GridFont);
            Assert.AreEqual(16, loaded.GridFontSize);
            Assert.AreEqual(GridDensity.Compact, loaded.Density);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void Load_MissingOrCorruptFile_ReturnsDefaults()
    {
        var missing = AppearanceStore.Load(Path.Combine(Path.GetTempPath(), "mm-missing-" + Guid.NewGuid().ToString("N") + ".json"));
        Assert.AreEqual(UiStyle.Classic, missing.Style);
        Assert.AreEqual(ColorTheme.Steel, missing.Theme);
        Assert.AreEqual("Segoe UI", missing.UiFont);
        Assert.AreEqual(12, missing.UiFontSize);
        Assert.AreEqual(GridDensity.Normal, missing.Density);

        var path = TempFile();
        File.WriteAllText(path, "{ not json");
        try
        {
            var loaded = AppearanceStore.Load(path);
            Assert.AreEqual(ColorTheme.Steel, loaded.Theme);
            Assert.AreEqual(UiStyle.Classic, loaded.Style);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void Save_ClampsFontSize_AndFillsBlankFonts()
    {
        var path = TempFile();
        try
        {
            var settings = new AppearanceSettings
            {
                UiFontSize = 4,
                GridFontSize = 40,
                UiFont = " ",
                GridFont = ""
            };

            AppearanceStore.Save(settings, path);
            var loaded = AppearanceStore.Load(path);
            Assert.AreEqual(10, loaded.UiFontSize);
            Assert.AreEqual(22, loaded.GridFontSize);
            Assert.AreEqual("Segoe UI", loaded.UiFont);
            Assert.AreEqual("Consolas", loaded.GridFont);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void Clone_IsIndependent()
    {
        var original = new AppearanceSettings { Theme = ColorTheme.Forest, UiFont = "Arial" };
        var clone = original.Clone();
        clone.Theme = ColorTheme.Paper;
        clone.UiFont = "Verdana";

        Assert.AreEqual(ColorTheme.Forest, original.Theme);
        Assert.AreEqual("Arial", original.UiFont);
    }

    [TestMethod]
    public void Catalog_StyleCorner_AndDensity()
    {
        Assert.AreEqual(0, AppearanceCatalog.CornerRadius(UiStyle.Classic));
        Assert.AreEqual(6, AppearanceCatalog.CornerRadius(UiStyle.Modern));
        Assert.AreEqual(18, AppearanceCatalog.RowHeight(GridDensity.Compact));
        Assert.AreEqual(22, AppearanceCatalog.RowHeight(GridDensity.Normal));
        Assert.AreEqual(28, AppearanceCatalog.RowHeight(GridDensity.Comfortable));
    }

    [TestMethod]
    public void Catalog_OnlyMidnightIsDark_SteelMatchesShippedChrome()
    {
        Assert.IsTrue(AppearanceCatalog.GetPalette(ColorTheme.Midnight).IsDark);
        Assert.IsFalse(AppearanceCatalog.GetPalette(ColorTheme.Steel).IsDark);
        Assert.IsFalse(AppearanceCatalog.GetPalette(ColorTheme.Paper).IsDark);
        Assert.IsFalse(AppearanceCatalog.GetPalette(ColorTheme.Forest).IsDark);
        Assert.IsFalse(AppearanceCatalog.GetPalette(ColorTheme.HighContrast).IsDark);
        Assert.AreEqual("#E4EBF3", AppearanceCatalog.Steel.Bg0);
        Assert.AreEqual("#1A5F8A", AppearanceCatalog.Steel.Accent);
        Assert.AreEqual("#1C2833", AppearanceCatalog.Steel.StatusText);
        Assert.AreEqual("#FFFFFF", AppearanceCatalog.HighContrast.StatusText);
    }

    private static string TempFile() =>
        Path.Combine(Path.GetTempPath(), "mm-appearance-" + Guid.NewGuid().ToString("N") + ".json");
}
