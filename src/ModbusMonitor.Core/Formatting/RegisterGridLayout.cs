namespace ModbusMonitor.Core.Formatting;

/// <summary>
/// Column-major layout for repeating Addr/Name/Value/Format groups.
/// Registers fill down each column group, then continue in the next group.
/// </summary>
public static class RegisterGridLayout
{
    public static int ClampColumns(int columns) => Math.Clamp(columns, 1, 8);

    public static int RowCount(int quantity, int columns)
    {
        columns = ClampColumns(columns);
        quantity = Math.Max(0, quantity);
        if (quantity == 0)
        {
            return 0;
        }

        return (quantity + columns - 1) / columns;
    }

    /// <summary>
    /// Flat cell index for a grid position, or -1 when the slot is empty.
    /// </summary>
    public static int CellIndex(int row, int column, int quantity, int columns)
    {
        columns = ClampColumns(columns);
        var rows = RowCount(quantity, columns);
        if (row < 0 || column < 0 || column >= columns || rows == 0)
        {
            return -1;
        }

        var index = column * rows + row;
        return index < quantity ? index : -1;
    }
}
