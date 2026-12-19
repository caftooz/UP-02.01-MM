using Microsoft.Win32;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace UP02_01_MM;

public partial class SimplexPage : Page
{
    private TextBox[] _objective = [];
    private TextBox[][] _coefficients = [];
    private ComboBox[] _domains = [];
    private ComboBox[] _relations = [];
    private TextBox[] _bounds = [];
    private TextBox _constant = null!;
    private SimplexResult? _result;

    public SimplexPage()
    {
        InitializeComponent();
        LoadExample();
    }

    private void BuildTable(int variables, int constraints, bool preserve = false)
    {
        TextBox[] objective = preserve ? _objective : [];
        TextBox[][] coefficients = preserve ? _coefficients : [];
        ComboBox[] domains = preserve ? _domains : [];
        ComboBox[] relations = preserve ? _relations : [];
        TextBox[] bounds = preserve ? _bounds : [];
        string? constant = preserve ? _constant.Text : null;

        CoefficientTable.Children.Clear();
        CoefficientTable.RowDefinitions.Clear();
        CoefficientTable.ColumnDefinitions.Clear();

        CoefficientTable.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(78) });
        for (int col = 0; col < variables; col++)
            CoefficientTable.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(88) });
        CoefficientTable.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
        CoefficientTable.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(116) });
        for (int row = 0; row < constraints + 3; row++)
            CoefficientTable.RowDefinitions.Add(new RowDefinition { Height = new GridLength(35) });

        _objective = new TextBox[variables];
        _domains = new ComboBox[variables];
        _coefficients = new TextBox[constraints][];
        _relations = new ComboBox[constraints];
        _bounds = new TextBox[constraints];

        AddCell(null, 0, 0);
        AddLabel(1, 0, "Область");
        AddLabel(2, 0, "F");
        AddLabel(0, variables + 1, "Знак");
        AddLabel(0, variables + 2, "Правая часть");
        AddCell(null, 1, variables + 1);
        AddCell(null, 1, variables + 2);
        AddCell(null, 2, variables + 1);

        for (int col = 0; col < variables; col++)
        {
            string name = $"x{col + 1}";
            AddLabel(0, col + 1, name);
            _domains[col] = AddChoice(1, col + 1, $"Область {name}", SimplexWorkbook.Domains,
                domains.ElementAtOrDefault(col)?.SelectedIndex ?? 0);
            _objective[col] = AddNumber(2, col + 1, $"Целевая функция, {name}",
                objective.ElementAtOrDefault(col)?.Text);
        }

        _constant = AddNumber(2, variables + 2, "Константа целевой функции", constant);
        _constant.ToolTip = "Свободный член целевой функции";

        for (int row = 0; row < constraints; row++)
        {
            AddLabel(row + 3, 0, $"№ {row + 1}");
            _coefficients[row] = new TextBox[variables];
            for (int col = 0; col < variables; col++)
            {
                _coefficients[row][col] = AddNumber(row + 3, col + 1, $"Ограничение {row + 1}, x{col + 1}",
                    coefficients.ElementAtOrDefault(row)?.ElementAtOrDefault(col)?.Text);
            }

            _relations[row] = AddChoice(row + 3, variables + 1, $"Знак ограничения {row + 1}",
                SimplexWorkbook.Relations, relations.ElementAtOrDefault(row)?.SelectedIndex ?? 0);
            _bounds[row] = AddNumber(row + 3, variables + 2, $"Правая часть ограничения {row + 1}",
                bounds.ElementAtOrDefault(row)?.Text);
        }

        VariableCount.Text = variables.ToString();
        ConstraintCount.Text = constraints.ToString();
        InvalidateResult();
    }

    private void AddLabel(int row, int col, string text)
    {
        AddCell(new TextBlock
        {
            Text = text,
            FontWeight = row == 0 ? FontWeights.SemiBold : FontWeights.Normal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        }, row, col);
    }

    private TextBox AddNumber(int row, int col, string name, string? value)
    {
        var input = new TextBox
        {
            Text = value ?? "",
            MaxLength = 40,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            ToolTip = "Пустая ячейка считается нулём"
        };
        AutomationProperties.SetName(input, name);
        input.TextChanged += InputChanged;
        AddCell(input, row, col);
        return input;
    }

    private ComboBox AddChoice(int row, int col, string name, string[] options, int index)
    {
        var input = new ComboBox
        {
            Margin = new Thickness(3),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            ItemsSource = options,
            SelectedIndex = index
        };
        AutomationProperties.SetName(input, name);
        input.SelectionChanged += InputChanged;
        AddCell(input, row, col);
        return input;
    }

    private void AddCell(FrameworkElement? element, int row, int col)
    {
        bool lastColumn = col == CoefficientTable.ColumnDefinitions.Count - 1;
        bool lastRow = row == CoefficientTable.RowDefinitions.Count - 1;
        var cell = new Border
        {
            Child = element,
            BorderThickness = new Thickness(0, 0, lastColumn ? 0 : 1, lastRow ? 0 : 1)
        };
        cell.SetResourceReference(Border.BorderBrushProperty, SystemColors.ActiveBorderBrushKey);
        Grid.SetRow(cell, row);
        Grid.SetColumn(cell, col);
        CoefficientTable.Children.Add(cell);
    }

    private void InputChanged(object sender, RoutedEventArgs e) => InvalidateResult();

    private void InvalidateResult()
    {
        _result = null;
        if (ResultCard is not null)
            ResultCard.Visibility = Visibility.Collapsed;
    }

    private void ApplySize()
    {
        if (!int.TryParse(VariableCount.Text, out int variables) || variables < 1 ||
            variables > LinearProblem.MaxVariables)
            throw new FormatException($"Введите количество переменных от 1 до {LinearProblem.MaxVariables}.");

        if (!int.TryParse(ConstraintCount.Text, out int constraints) || constraints < 0 ||
            constraints > LinearProblem.MaxConstraints)
            throw new FormatException($"Введите количество ограничений от 0 до {LinearProblem.MaxConstraints}.");

        if (variables != _objective.Length || constraints != _coefficients.Length)
            BuildTable(variables, constraints, preserve: true);
    }

    private void Resize_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            ApplySize();
        }
        catch (FormatException error)
        {
            ShowResult(error.Message);
        }
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        BuildTable(_objective.Length, _coefficients.Length);
        Direction.SelectedIndex = 0;
    }

    private void Example_Click(object sender, RoutedEventArgs e) => LoadExample();

    private void LoadExample()
    {
        FillTable(new LinearProblem(true, [5, 13], 0,
            [VariableDomain.NonNegative, VariableDomain.NonNegative],
            [
                new([14, 40], Relation.LessOrEqual, 1200),
                new([15, 27], Relation.LessOrEqual, 993),
                new([20, 4], Relation.LessOrEqual, 1097)
            ], IntegerVariables: true));
    }

    private void FillTable(LinearProblem problem)
    {
        BuildTable(problem.Objective.Length, problem.Constraints.Length);
        Direction.SelectedIndex = problem.Maximize ? 0 : 1;
        IntegerVariables.IsChecked = problem.IntegerVariables;
        _constant.Text = problem.Constant.ToString(CultureInfo.InvariantCulture);
        for (int col = 0; col < _objective.Length; col++)
        {
            _objective[col].Text = problem.Objective[col].ToString(CultureInfo.InvariantCulture);
            _domains[col].SelectedIndex = (int)problem.Domains[col];
        }
        for (int row = 0; row < _coefficients.Length; row++)
        {
            LinearConstraint constraint = problem.Constraints[row];
            for (int col = 0; col < _objective.Length; col++)
                _coefficients[row][col].Text = constraint.Coefficients[col].ToString(CultureInfo.InvariantCulture);
            _bounds[row].Text = constraint.Bound.ToString(CultureInfo.InvariantCulture);
            _relations[row].SelectedIndex = (int)constraint.Relation;
        }
    }

    private LinearProblem ReadTable()
    {
        ApplySize();
        var constraints = new LinearConstraint[_coefficients.Length];
        for (int row = 0; row < constraints.Length; row++)
        {
            constraints[row] = new LinearConstraint(_coefficients[row].Select(ReadNumber).ToArray(),
                (Relation)_relations[row].SelectedIndex, ReadNumber(_bounds[row]));
        }

        return new LinearProblem(Direction.SelectedIndex == 0, _objective.Select(ReadNumber).ToArray(),
            ReadNumber(_constant), _domains.Select(input => (VariableDomain)input.SelectedIndex).ToArray(),
            constraints, IntegerVariables.IsChecked == true);
    }

    private static double ReadNumber(TextBox input)
    {
        string text = input.Text.Trim();
        if (text.Length == 0)
            return 0;

        if (double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture,
                out double value) && double.IsFinite(value))
            return value;

        input.Focus();
        input.SelectAll();
        throw new FormatException($"Введите число. Поле «{AutomationProperties.GetName(input)}».");
    }

    private async void Solve_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            LinearProblem problem = ReadTable();
            _result = null;
            Workspace.IsEnabled = false;
            ShowResult("Выполняется расчёт…");
            SimplexResult result = await Task.Run(() => problem.IntegerVariables
                ? IntegerLinearSolver.Solve(problem)
                : SimplexSolver.Solve(problem));
            _result = result;
            if (result.Status == SimplexStatus.Optimal)
            {
                string planFormat = problem.IntegerVariables ? "F0" : "G10";
                var values = result.Variables.Select((value, i) => $"x{i + 1} = {value.ToString(planFormat)}");
                ShowResult($"Оптимум F = {result.Value:G10}",
                    $"{string.Join('\n', values)}\nИтераций: {result.Iterations}");
            }
            else
            {
                ShowResult(SimplexWorkbook.StatusText(result.Status, problem.IntegerVariables));
            }
        }
        catch (Exception error) when (error is FormatException or ArithmeticException)
        {
            ShowResult(error.Message);
        }
        finally
        {
            Workspace.IsEnabled = true;
        }
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Книга Excel (*.xlsx)|*.xlsx" };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true)
            return;

        try
        {
            FillTable(SimplexWorkbook.Load(dialog.FileName));
        }
        catch (Exception error)
        {
            ShowResult("Не удалось открыть задачу", error.Message);
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            LinearProblem problem = ReadTable();
            var dialog = new SaveFileDialog { Filter = "Книга Excel (*.xlsx)|*.xlsx", FileName = "ЗЛП.xlsx" };
            if (dialog.ShowDialog(Window.GetWindow(this)) == true)
                SimplexWorkbook.Save(dialog.FileName, problem, _result);
        }
        catch (Exception error)
        {
            ShowResult("Не удалось сохранить задачу", error.Message);
        }
    }

    private void ShowResult(string title, string? details = null)
    {
        ResultTitle.Text = title;
        ResultText.Text = details ?? "";
        ResultText.Visibility = details is null ? Visibility.Collapsed : Visibility.Visible;
        ResultCard.Visibility = Visibility.Visible;
        ResultCard.BringIntoView();
    }
}
