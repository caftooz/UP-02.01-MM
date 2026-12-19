using ClosedXML.Excel;

namespace UP02_01_MM;

internal static class SimplexWorkbook
{
    private const string SheetName = "ЗЛП";
    public static readonly string[] Relations = ["≤", "=", "≥"];
    public static readonly string[] Domains = ["≥ 0", "≤ 0", "любое"];

    public static LinearProblem Load(string path)
    {
        using var workbook = new XLWorkbook(path);
        if (!workbook.TryGetWorksheet(SheetName, out var sheet) || sheet.Cell("A1").GetString() != "Размеры")
            throw new FormatException("Выберите книгу с листом «ЗЛП», сохранённую из этой формы.");

        int variables = ReadCount(sheet.Cell("B1"), 1, LinearProblem.MaxVariables);
        int constraints = ReadCount(sheet.Cell("C1"), 0, LinearProblem.MaxConstraints);
        bool maximize = sheet.Cell("D1").GetString() switch
        {
            "MAX" => true,
            "MIN" => false,
            _ => throw new FormatException("В ячейке D1 укажите MAX или MIN.")
        };

        var objective = new double[variables];
        var domains = new VariableDomain[variables];
        for (int col = 0; col < variables; col++)
        {
            domains[col] = (VariableDomain)ReadChoice(sheet.Cell(3, col + 2), Domains);
            objective[col] = ReadNumber(sheet.Cell(4, col + 2));
        }

        int signColumn = variables + 2;
        int rightColumn = variables + 3;
        var rows = new LinearConstraint[constraints];
        for (int i = 0; i < constraints; i++)
        {
            int row = i + 5;
            var coefficients = new double[variables];
            for (int col = 0; col < variables; col++)
                coefficients[col] = ReadNumber(sheet.Cell(row, col + 2));

            rows[i] = new LinearConstraint(coefficients,
                (Relation)ReadChoice(sheet.Cell(row, signColumn), Relations), ReadNumber(sheet.Cell(row, rightColumn)));
        }

        bool integerVariables = sheet.Cell("E1").GetString() switch
        {
            "" => false,
            "Целые переменные" => true,
            _ => throw new FormatException("Неизвестный режим расчёта в ячейке E1.")
        };
        return new LinearProblem(maximize, objective, ReadNumber(sheet.Cell(4, rightColumn)), domains, rows,
            integerVariables);
    }

    public static void Save(string path, LinearProblem problem, SimplexResult? result)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(SheetName);
        int variables = problem.Objective.Length;
        int signColumn = variables + 2;
        int rightColumn = variables + 3;

        sheet.Cell("A1").Value = "Размеры";
        sheet.Cell("B1").Value = variables;
        sheet.Cell("C1").Value = problem.Constraints.Length;
        sheet.Cell("D1").Value = problem.Maximize ? "MAX" : "MIN";
        if (problem.IntegerVariables)
            sheet.Cell("E1").Value = "Целые переменные";
        sheet.Cell("A2").Value = "Строка";
        sheet.Cell("A3").Value = "Область";
        sheet.Cell("A4").Value = "F";
        sheet.Cell(2, signColumn).Value = "Связь";
        sheet.Cell(2, rightColumn).Value = "Правая часть / константа F";
        sheet.Cell(4, rightColumn).Value = problem.Constant;

        for (int col = 0; col < variables; col++)
        {
            sheet.Cell(2, col + 2).Value = $"x{col + 1}";
            sheet.Cell(3, col + 2).Value = Domains[(int)problem.Domains[col]];
            sheet.Cell(4, col + 2).Value = problem.Objective[col];
        }

        for (int i = 0; i < problem.Constraints.Length; i++)
        {
            LinearConstraint constraint = problem.Constraints[i];
            int row = i + 5;
            sheet.Cell(row, 1).Value = $"№ {i + 1}";
            for (int col = 0; col < variables; col++)
                sheet.Cell(row, col + 2).Value = constraint.Coefficients[col];

            sheet.Cell(row, signColumn).Value = Relations[(int)constraint.Relation];
            sheet.Cell(row, rightColumn).Value = constraint.Bound;
        }

        sheet.Row(2).Style.Font.Bold = true;
        sheet.ColumnsUsed().AdjustToContents();

        if (result is not null)
        {
            var solution = workbook.Worksheets.Add("Решение");
            solution.Cell("A1").Value = StatusText(result.Status, problem.IntegerVariables);
            solution.Cell("A2").Value = "Итераций";
            solution.Cell("B2").Value = result.Iterations;
            if (result.Status == SimplexStatus.Optimal)
            {
                solution.Cell("A3").Value = "F";
                solution.Cell("B3").Value = result.Value;
                for (int i = 0; i < result.Variables.Length; i++)
                {
                    solution.Cell(i + 4, 1).Value = $"x{i + 1}";
                    solution.Cell(i + 4, 2).Value = result.Variables[i];
                }
            }

            solution.ColumnsUsed().AdjustToContents();
        }

        workbook.SaveAs(path);
    }

    public static string StatusText(SimplexStatus status, bool integerVariables) => status switch
    {
        SimplexStatus.Optimal => "Оптимальный план найден",
        SimplexStatus.Infeasible => integerVariables ? "Нет допустимых целочисленных решений" : "Нет допустимых решений",
        _ => "Целевая функция не ограничена"
    };

    private static int ReadCount(IXLCell cell, int minimum, int maximum)
    {
        if (cell.TryGetValue(out double value) && value >= minimum && value <= maximum && value == Math.Truncate(value))
            return (int)value;

        throw new FormatException($"В ячейке {cell.Address} ожидается целое число от {minimum} до {maximum}.");
    }

    private static double ReadNumber(IXLCell cell)
    {
        if (cell.IsEmpty())
            return 0;
        if (cell.TryGetValue(out double value) && double.IsFinite(value))
            return value;

        throw new FormatException($"В ячейке {cell.Address} ожидается число.");
    }

    private static int ReadChoice(IXLCell cell, string[] options)
    {
        int value = Array.IndexOf(options, cell.GetString().Trim());
        if (value >= 0)
            return value;

        throw new FormatException($"В ячейке {cell.Address} допустимы значения {string.Join(", ", options)}.");
    }
}
