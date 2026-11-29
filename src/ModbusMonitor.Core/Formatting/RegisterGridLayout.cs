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

    /// <summary>
    /// Inverse of <see cref="CellIndex"/>: row and display-group for a flat cell index.
    /// </summary>
    public static bool TryLocate(int cellIndex, int quantity, int columns, out int row, out int column)
    {
        columns = ClampColumns(columns);
        var rows = RowCount(quantity, columns);
        row = 0;
        column = 0;
        if (cellIndex < 0 || cellIndex >= quantity || rows == 0)
        {
            return false;
        }

        column = cellIndex / rows;
        row = cellIndex % rows;
        return column < columns;
    }

    /// <summary>
    /// Excel-style fill: every occupied slot in the rectangle from source to dest,
    /// excluding the source index.
    /// </summary>
    public static IReadOnlyList<int> FillIndexes(
        int sourceIndex,
        int destIndex,
        int quantity,
        int columns)
    {
        if (sourceIndex == destIndex ||
            !TryLocate(sourceIndex, quantity, columns, out var sourceRow, out var sourceColumn) ||
            !TryLocate(destIndex, quantity, columns, out var destRow, out var destColumn))
        {
            return [];
        }

        var row0 = Math.Min(sourceRow, destRow);
        var row1 = Math.Max(sourceRow, destRow);
        var col0 = Math.Min(sourceColumn, destColumn);
        var col1 = Math.Max(sourceColumn, destColumn);
        var result = new List<int>();
        for (var row = row0; row <= row1; row++)
        {
            for (var column = col0; column <= col1; column++)
            {
                var index = CellIndex(row, column, quantity, columns);
                if (index >= 0 && index != sourceIndex)
                {
                    result.Add(index);
                }
            }
        }

        result.Sort();
        return result;
    }
}

public enum RegisterGridFillField
{
    Name,
    Value,
    Format
}
