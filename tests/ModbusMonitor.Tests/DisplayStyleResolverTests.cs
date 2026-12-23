using ModbusMonitor.Core.Display;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class DisplayStyleResolverTests
{
    [TestMethod]
    public void Resolves_Value_Name()
    {
        var label = DisplayStyleResolver.ResolveLabel(1, "1",
        [
            new ValueNameEntry { Value = 0, Name = "Off" },
            new ValueNameEntry { Value = 1, Name = "On" }
        ]);
        Assert.AreEqual("On", label);
    }

    [TestMethod]
    public void Resolves_Conditional_Color()
    {
        var color = DisplayStyleResolver.ResolveForeground(150,
        [
            new ConditionalColorRule { Min = 100, Max = null, Foreground = "#B00020" },
            new ConditionalColorRule { Min = null, Max = 99, Foreground = "#006400" }
        ]);
        Assert.AreEqual("#B00020", color);
    }

    [TestMethod]
    public void No_Color_Rule_Uses_Theme_Foreground()
    {
        Assert.AreEqual(string.Empty, DisplayStyleResolver.ResolveForeground(0, null));
        Assert.AreEqual(string.Empty, DisplayStyleResolver.ResolveForeground(0, []));
        Assert.IsTrue(DisplayStyleResolver.UsesThemeForeground(null));
        Assert.IsTrue(DisplayStyleResolver.UsesThemeForeground(""));
        Assert.IsTrue(DisplayStyleResolver.UsesThemeForeground("#1A1A1A"));
        Assert.IsFalse(DisplayStyleResolver.UsesThemeForeground("#B00020"));
    }
}
