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
}
