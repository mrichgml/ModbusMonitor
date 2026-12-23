using ModbusMonitor.Core.Help;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class HelpLinkTests
{
    [TestMethod]
    public void Parse_Fragment_IsInDocumentNavigation()
    {
        var target = HelpLink.Parse("#11-scanning-for-addresses-and-slaves");

        Assert.AreEqual(HelpLink.TargetKind.Fragment, target.Kind);
        Assert.AreEqual("11-scanning-for-addresses-and-slaves", target.Value);
    }

    [TestMethod]
    public void Parse_Https_IsExternal()
    {
        var target = HelpLink.Parse("https://github.com/mrichgml/ModbusMonitor");

        Assert.AreEqual(HelpLink.TargetKind.ExternalHttp, target.Kind);
        Assert.AreEqual("https://github.com/mrichgml/ModbusMonitor", target.Value);
    }

    [TestMethod]
    [DataRow("#")]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("javascript:alert(1)")]
    [DataRow("file:///C:/Windows/notepad.exe")]
    [DataRow("../LICENSE")]
    public void Parse_UnsafeOrEmpty_IsIgnored(string url)
    {
        var target = HelpLink.Parse(url);
        Assert.AreEqual(HelpLink.TargetKind.None, target.Kind);
    }

    [TestMethod]
    public void CrashUrl_FromHelpHeadingClick_IsAFragment()
    {
        // Event log: Process.Start("#11-scanning-for-addresses-and-slaves")
        var target = HelpLink.Parse("#11-scanning-for-addresses-and-slaves");
        Assert.AreEqual(HelpLink.TargetKind.Fragment, target.Kind);
        Assert.AreNotEqual(HelpLink.TargetKind.ExternalHttp, target.Kind);
    }
}
