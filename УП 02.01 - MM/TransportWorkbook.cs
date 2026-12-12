using ClosedXML.Excel;
using System.Globalization;

namespace UP02_01_MM;

internal static class TransportWorkbook
{
    public static (int[,] Tariffs, int[] Supplies, int[] Demands) Load(string path)
    {
        using var workbook = new XLWorkbook(path);
        foreach (var sheet in workbook.Worksheets)
        {
            // В экспорте приложения и в учебной книге A1 стоит под B1 на один столбец левее.
            var headers = sheet.CellsUsed(XLCellsUsedOptions.Contents)
                .Where(cell => LabelNumber(cell, 'B', 'В') == 1)
                .OrderBy(cell => cell.Address.RowNumber)
                .ThenBy(cell => cell.Address.ColumnNumber);

            foreach (var cell in headers)
            {
                int row = cell.Address.RowNumber;
                int col = cell.Address.ColumnNumber;
                if (col > 1 && row < XLHelper.MaxRowNumber &&
                    LabelNumber(sheet.Cell(row + 1, col - 1), 'A', 'А') == 1)
                    return ReadTable(sheet, row, col);
            }
        }

        throw new FormatException("Не найдена таблица с поставщиками A1, A2, … и потребителями B1, B2, …");
    }

    private static (int[,] Tariffs, int[] Supplies, int[] Demands) ReadTable(
        IXLWorksheet sheet, int headerRow, int firstColumn)
    {
        int firstRow = headerRow + 1;
        int supplierCount = CountLabels(sheet, firstRow, firstColumn - 1, 1, 0, 'A', 'А');
        int consumerCount = CountLabels(sheet, headerRow, firstColumn, 0, 1, 'B', 'В');
        var tariffs = new int[supplierCount, consumerCount];
        var supplies = new int[supplierCount];
        var demands = new int[consumerCount];

        for (int i = 0; i < supplierCount; i++)
        {
            supplies[i] = ReadNumber(sheet.Cell(firstRow + i, firstColumn + consumerCount));
            for (int j = 0; j < consumerCount; j++)
                tariffs[i, j] = ReadNumber(sheet.Cell(firstRow + i, firstColumn + j), allowEmpty: true);
        }

        for (int j = 0; j < consumerCount; j++)
            demands[j] = ReadNumber(sheet.Cell(firstRow + supplierCount, firstColumn + j));

        return (tariffs, supplies, demands);
    }

    private static int CountLabels(IXLWorksheet sheet, int row, int col,
        int rowStep, int colStep, char latin, char cyrillic)
    {
        int count = 0;
        while (row <= XLHelper.MaxRowNumber && col <= XLHelper.MaxColumnNumber)
        {
            var cell = sheet.Cell(row, col);
            int? number = LabelNumber(cell, latin, cyrillic);
            if (number is null)
                return count;

            if (++count != number)
                throw new FormatException($"Нарушена нумерация в ячейке {cell.Address} на листе «{sheet.Name}».");
            if (count > TableModel.MaxSize)
                throw new FormatException($"Таблица поддерживает до {TableModel.MaxSize} поставщиков и потребителей.");

            row += rowStep;
            col += colStep;
        }

        throw new FormatException($"На листе «{sheet.Name}» не хватает места для запасов или потребностей.");
    }

    private static int? LabelNumber(IXLCell cell, char latin, char cyrillic)
    {
        if (cell.HasFormula || cell.DataType != XLDataType.Text)
            return null;

        string text = cell.GetString().Trim();
        if (text.Length < 2)
            return null;

        char prefix = char.ToUpperInvariant(text[0]);
        return (prefix == latin || prefix == cyrillic) &&
            int.TryParse(text.AsSpan(1).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int number)
            ? number : null;
    }

    private static int ReadNumber(IXLCell cell, bool allowEmpty = false)
    {
        XLCellValue value = cell.Value;
        if (allowEmpty && value.IsBlank)
            return 0;

        if (value.IsNumber)
        {
            double number = value.GetNumber();
            if (number >= 0 && number <= int.MaxValue && number == Math.Truncate(number))
                return (int)number;
        }
        else if (value.IsText && int.TryParse(value.GetText(), out int number) && number >= 0)
        {
            return number;
        }

        throw new FormatException($"В ячейке {cell.Address} на листе «{cell.Worksheet.Name}» ожидается целое число от 0 до {int.MaxValue}.");
    }
}
