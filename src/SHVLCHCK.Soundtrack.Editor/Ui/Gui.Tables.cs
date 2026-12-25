// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;

namespace SHVLCHCK.Soundtrack.Editor.Ui;

/// <summary>One column of a table.</summary>
internal sealed class GuiTableColumn
{
    public string Label = "";
    public bool Stretch;
    public float Request;
    public float Min, Max;
    public float ContentMin, ContentMax;
}

/// <summary>A table being filled: its columns, and the row and cell the cursor is in.</summary>
internal sealed class GuiTable
{
    public uint Id;
    public GuiTableFlags Flags;
    public GuiTableColumn[] Columns = [];
    public int SetupCount;
    public bool Laid;
    public Vector2 Origin;
    public float Width;
    public float RowY, RowBottom;
    public int Column = -1;
    public bool InRow;
    public int DataRows;
    public int BackgroundVertex = -1;
    public Vector2 SavedMax;
    public float SavedColumnsOffset, SavedWorkMin, SavedWorkMax;
    public float TotalBottom;
    public float RowTextBaseline;
}

internal static partial class Gui
{
    /// <summary>Starts a table. Add its columns with <see cref="TableSetupColumn"/>, then its cells with <see cref="TableNextColumn"/>.</summary>
    /// <param name="id">The table's identity.</param>
    /// <param name="columns">How many columns it has.</param>
    /// <param name="flags">How it is sized and drawn.</param>
    public static bool BeginTable(string id, int columns, GuiTableFlags flags = GuiTableFlags.None)
    {
        var window = Current;
        var tableId = GetID(id);
        var table = new GuiTable
        {
            Id = tableId,
            Flags = flags,
            Columns = new GuiTableColumn[columns],
            Origin = window.CursorPos,
            Width = Math.Max(1, window.WorkMaxX - window.CursorPos.X),
            SavedMax = window.CursorMaxPos,
            SavedColumnsOffset = window.ColumnsOffsetX,
            SavedWorkMin = window.WorkMinX,
            SavedWorkMax = window.WorkMaxX,
        };
        for (var i = 0; i < columns; i++)
            table.Columns[i] = new GuiTableColumn { Stretch = (flags & GuiTableFlags.SizingFixedFit) == 0, Request = 1 };
        table.TotalBottom = table.Origin.Y;
        window.Table = table;
        window.Ids.Add(tableId);
        return true;
    }

    /// <summary>Says what the next column is called and how wide.</summary>
    /// <param name="label">The heading.</param>
    /// <param name="flags">Whether the width is fixed, or a share of what is left.</param>
    /// <param name="width">The fixed width, or the weight of the share.</param>
    public static void TableSetupColumn(string label, GuiTableColumnFlags flags = GuiTableColumnFlags.None, float width = 0)
    {
        var table = Current.Table ?? throw new InvalidOperationException("There is no table.");
        var column = table.Columns[table.SetupCount++];
        column.Label = label;
        if ((flags & GuiTableColumnFlags.WidthFixed) != 0) column.Stretch = false;
        else if ((flags & GuiTableColumnFlags.WidthStretch) != 0) column.Stretch = true;
        column.Request = width > 0 ? width : column.Stretch ? 1 : CalcTextSize(label, true).X;
    }

    // Works out where the columns are. Each column is as wide as its fixed width and the room round its content, except that
    // the first has none at its left and the last none at its right. The columns that stretch share what is left.
    private static void TableLayout(GuiTable table)
    {
        if (table.Laid) return;
        table.Laid = true;
        var pad = _style.CellPadding.X;
        var count = table.Columns.Length;
        var fixedTotal = 0f;
        var weight = 0f;
        float Trim(int i) => (i == 0 ? pad : 0) + (i == count - 1 ? pad : 0);
        for (var i = 0; i < count; i++)
        {
            var column = table.Columns[i];
            if (column.Stretch) weight += column.Request;
            else fixedTotal += column.Request + 2 * pad - Trim(i);
        }

        var left = Math.Max(0, table.Width - fixedTotal);
        var x = table.Origin.X;
        for (var i = 0; i < count; i++)
        {
            var column = table.Columns[i];
            var width = column.Stretch ? left * column.Request / Math.Max(weight, 1e-6f) : column.Request + 2 * pad - Trim(i);
            column.Min = x;
            column.Max = i == count - 1 ? table.Origin.X + table.Width : MathF.Round(x + width);
            column.ContentMin = column.Min + (i == 0 ? 0 : pad);
            column.ContentMax = column.Max - (i == count - 1 ? 0 : pad);
            x = column.Max;
        }
    }

    private static void TableBeginRow(GuiWindow window, GuiTable table, float height, uint? colour)
    {
        TableLayout(table);
        table.InRow = true;
        table.Column = -1;
        table.RowY = table.TotalBottom;
        table.RowBottom = table.RowY + _style.CellPadding.Y * 2;
        table.BackgroundVertex = -1;
        table.RowTextBaseline = 0;
        var fill = colour ?? (table.DataRows % 2 == 1 ? GetColorU32(GuiCol.TableRowBgAlt) : GetColorU32(GuiCol.TableRowBg));
        if ((table.Flags & GuiTableFlags.RowBg) == 0 && colour is null) return;

        // The row's color is put down at a guess of the height, and the guess is corrected when the row is finished.
        var draw = window.Draw;
        var before = draw.VertexCount;
        draw.AddRectFilled(new Vector2(table.Origin.X, table.RowY), new Vector2(table.Origin.X + table.Width, table.RowY + Math.Max(height, 2)), fill);
        if (draw.VertexCount == before + 4) table.BackgroundVertex = before;
    }

    private static void TableEndRow(GuiWindow window, GuiTable table, bool header = false)
    {
        table.InRow = false;
        table.TotalBottom = table.RowBottom;
        if (table.BackgroundVertex >= 0)
        {
            var draw = window.Draw;
            for (var i = 0; i < 4; i++)
            {
                ref var vertex = ref draw.Vertices[table.BackgroundVertex + i];
                if (vertex.Position.Y > table.RowY + 0.5f) vertex.Position.Y = table.RowBottom;
            }
        }

        if (!header) table.DataRows++;
    }

    private static void TableBeginCell(GuiWindow window, GuiTable table, int column)
    {
        var c = table.Columns[column];
        table.Column = column;
        window.Ids[^1] = Hash(column.ToString(), table.Id);
        window.ColumnsOffsetX = c.ContentMin - (window.Pos.X + window.IndentX);
        window.WorkMinX = c.ContentMin;
        window.WorkMaxX = c.ContentMax;
        window.CursorPos = new Vector2(c.ContentMin, table.RowY + _style.CellPadding.Y);
        window.CursorMaxPos = window.CursorPos;
        window.CursorPosPrevLine = window.CursorPos;
        window.PrevLineSize = window.CurrLineSize = Vector2.Zero;
        window.PrevLineTextBaseOffset = 0;
        window.CurrLineTextBaseOffset = table.RowTextBaseline;
        window.IsSameLine = window.IsSetPos = false;
        window.Draw.PushClipRect(new Vector2(c.ContentMin, table.RowY), new Vector2(c.ContentMax, table.RowY + 100000), intersect: true);
    }

    private static void TableEndCell(GuiWindow window, GuiTable table)
    {
        table.RowTextBaseline = Math.Max(table.RowTextBaseline, window.PrevLineTextBaseOffset);
        window.Draw.PopClipRect();
        table.RowBottom = Math.Max(table.RowBottom, window.CursorMaxPos.Y + _style.CellPadding.Y);
    }

    /// <summary>Writes the headings of the columns, as the first row.</summary>
    public static void TableHeadersRow()
    {
        var window = Current;
        var table = window.Table ?? throw new InvalidOperationException("There is no table.");
        var height = _fontSize + _style.CellPadding.Y * 2;
        TableBeginRow(window, table, height, GetColorU32(GuiCol.TableHeaderBg));
        table.RowBottom = table.RowY + height;
        for (var i = 0; i < table.Columns.Length; i++)
        {
            var c = table.Columns[i];
            if (c.Label.Length == 0) continue;
            window.Draw.PushClipRect(new Vector2(c.ContentMin, table.RowY), new Vector2(c.ContentMax, table.RowY + height), intersect: true);
            window.Draw.AddText(GetFont(), _fontSize, new Vector2(c.ContentMin, table.RowY + _style.CellPadding.Y), GetColorU32(GuiCol.Text), ShownPart(c.Label));
            window.Draw.PopClipRect();
        }

        TableEndRow(window, table, header: true);
    }

    /// <summary>Moves to the next cell, starting a new row after the last column.</summary>
    public static bool TableNextColumn()
    {
        var window = Current;
        var table = window.Table ?? throw new InvalidOperationException("There is no table.");
        TableLayout(table);
        if (table.InRow && table.Column + 1 < table.Columns.Length)
        {
            TableEndCell(window, table);
            TableBeginCell(window, table, table.Column + 1);
            return true;
        }

        if (table.InRow)
        {
            TableEndCell(window, table);
            TableEndRow(window, table);
        }

        TableBeginRow(window, table, _fontSize, null);
        TableBeginCell(window, table, 0);
        return true;
    }

    /// <summary>Ends a table.</summary>
    public static void EndTable()
    {
        var window = Current;
        var table = window.Table ?? throw new InvalidOperationException("There is no table.");
        if (table.InRow)
        {
            TableEndCell(window, table);
            TableEndRow(window, table);
        }

        window.Ids.RemoveAt(window.Ids.Count - 1);
        window.Table = null;
        window.ColumnsOffsetX = table.SavedColumnsOffset;
        window.WorkMinX = table.SavedWorkMin;
        window.WorkMaxX = table.SavedWorkMax;
        window.CursorMaxPos = table.SavedMax;
        window.CursorPos = table.Origin;
        window.IsSameLine = false;
        window.CurrLineSize = Vector2.Zero;
        ItemSize(window, new Vector2(table.Width, table.TotalBottom - table.Origin.Y));
    }
}
