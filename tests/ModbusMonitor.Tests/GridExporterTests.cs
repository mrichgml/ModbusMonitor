using ModbusMonitor.Core.Export;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class GridExporterTests
{
    [TestMethod]
    public void ToCsv_Includes_Header_And_Escapes()
    {
        var csv = GridExporter.ToCsv(
        [
            new GridExporter.Row(40001, "Temp,C", "21.5", "Float32"),
            new GridExporter.Row(40003, "OK", "1", "U16")
        ], "Poll 1");

        StringAssert.Contains(csv, "# Poll 1");
        StringAssert.Contains(csv, "Address,Name,Value,Format");
        StringAssert.Contains(csv, "\"Temp,C\"");
        StringAssert.Contains(csv, "40003,OK,1,U16");
    }

    [TestMethod]
    public void ToHtml_Contains_Table_And_Print_Script()
    {
        var html = GridExporter.ToHtml(
        [
            new GridExporter.Row(1, "A", "10", "Hex")
        ], "Demo");

        StringAssert.Contains(html, "<h1>Demo</h1>");
        StringAssert.Contains(html, "<td>1</td>");
        StringAssert.Contains(html, "window.print()");
    }
}
