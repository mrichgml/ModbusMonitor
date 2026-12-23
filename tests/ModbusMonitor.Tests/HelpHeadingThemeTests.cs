using ModbusMonitor.Core.Appearance;
using ModbusMonitor.Core.Help;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class HelpHeadingThemeTests
{
    [TestMethod]
    public void HeadingAndLink_FollowPaletteAccent_OnEveryBuiltInTheme()
    {
        foreach (var theme in new[]
                 {
                     AppearanceCatalog.Steel,
                     AppearanceCatalog.Paper,
                     AppearanceCatalog.Forest,
                     AppearanceCatalog.HighContrast,
                     AppearanceCatalog.Midnight
                 })
        {
            Assert.AreEqual(theme.Accent, HelpHeadingTheme.HeadingForeground(theme), theme.Name);
            Assert.AreEqual(theme.Accent, HelpHeadingTheme.LinkForeground(theme), theme.Name);
            Assert.AreEqual(theme.Text, HelpHeadingTheme.BodyForeground(theme), theme.Name);
        }
    }

    [TestMethod]
    public void MidnightHeading_UsesLightAccent_NotSteelDarkBlue()
    {
        var heading = HelpHeadingTheme.HeadingForeground(AppearanceCatalog.Midnight);

        Assert.AreEqual("#4EA0D8", heading);
        Assert.AreNotEqual(AppearanceCatalog.Steel.Accent, heading);
        Assert.IsTrue(AppearanceCatalog.Midnight.IsDark);
    }

    [TestMethod]
    public void DarkCustomTheme_HeadingFollowsThatThemeAccent()
    {
        var dark = CustomTheme.FromPalette(AppearanceCatalog.Midnight, "Night copy");
        dark.IsDark = true;
        dark.Colors["accent"] = "#F0C14A";
        dark.Colors["text"] = "#F4F7FA";
        var palette = dark.ToPalette();

        Assert.AreEqual("#F0C14A", HelpHeadingTheme.HeadingForeground(palette));
        Assert.AreEqual("#F4F7FA", HelpHeadingTheme.BodyForeground(palette));
    }

    [TestMethod]
    public void BuiltInHeadingAndBody_ContrastAgainstHelpBackground()
    {
        foreach (var theme in new[]
                 {
                     AppearanceCatalog.Steel,
                     AppearanceCatalog.Paper,
                     AppearanceCatalog.Forest,
                     AppearanceCatalog.HighContrast,
                     AppearanceCatalog.Midnight
                 })
        {
            var headingContrast = HelpHeadingTheme.ContrastRatio(
                HelpHeadingTheme.HeadingForeground(theme),
                theme.Bg1);
            var bodyContrast = HelpHeadingTheme.ContrastRatio(
                HelpHeadingTheme.BodyForeground(theme),
                theme.Bg1);

            Assert.IsTrue(
                headingContrast >= 3.0,
                $"{theme.Name} heading contrast {headingContrast:0.00} on {theme.Bg1}");
            Assert.IsTrue(
                bodyContrast >= 4.5,
                $"{theme.Name} body contrast {bodyContrast:0.00} on {theme.Bg1}");
        }
    }
}
