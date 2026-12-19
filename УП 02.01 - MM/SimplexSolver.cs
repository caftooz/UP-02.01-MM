namespace UP02_01_MM;

internal enum Relation { LessOrEqual, Equal, GreaterOrEqual }
internal enum VariableDomain { NonNegative, NonPositive, Free }
internal enum SimplexStatus { Optimal, Infeasible, Unbounded }

internal sealed record LinearConstraint(double[] Coefficients, Relation Relation, double Bound);

internal sealed record LinearProblem(
    bool Maximize,
    double[] Objective,
    double Constant,
    VariableDomain[] Domains,
    LinearConstraint[] Constraints,
    bool IntegerVariables = false)
{
    public const int MaxVariables = 100;
    public const int MaxConstraints = 100;
}

internal sealed record SimplexResult(
    SimplexStatus Status, double[] Variables, double Value, int Iterations);

internal sealed class SimplexSolver
{
    private const double Epsilon = 1e-10;
    private const int IterationLimit = 10000;
    private readonly double[,] _table;
    private readonly int[] _basis;
    private readonly bool[] _redundant;
    private readonly int _objectiveRow;
    private readonly int _rightColumn;
    private int _iterations;

    private SimplexSolver(int rows, int columns)
    {
        _table = new double[rows + 1, columns + 1];
        _basis = new int[rows];
        _redundant = new bool[rows];
        _objectiveRow = rows;
        _rightColumn = columns;
    }

    public static SimplexResult Solve(LinearProblem problem)
    {
        // Свободную переменную заменяем разностью двух неотрицательных.
        var variables = new List<(int Index, int Sign)>();
        for (int i = 0; i < problem.Objective.Length; i++)
        {
            if (problem.Domains[i] != VariableDomain.NonPositive)
                variables.Add((i, 1));
            if (problem.Domains[i] != VariableDomain.NonNegative)
                variables.Add((i, -1));
        }

        Relation[] relations = problem.Constraints.Select(constraint => constraint.Bound < 0
            ? Reverse(constraint.Relation)
            : constraint.Relation).ToArray();
        int regularColumns = variables.Count + relations.Count(sign => sign != Relation.Equal);
        int totalColumns = regularColumns + relations.Count(sign => sign != Relation.LessOrEqual);
        var solver = new SimplexSolver(relations.Length, totalColumns);

        int slack = variables.Count;
        int artificial = regularColumns;
        for (int row = 0; row < relations.Length; row++)
        {
            LinearConstraint constraint = problem.Constraints[row];
            double scale = constraint.Coefficients.Max(value => Math.Abs(value));
            if (scale == 0)
                scale = constraint.Bound == 0 ? 1 : Math.Abs(constraint.Bound);
            if (constraint.Bound < 0)
                scale = -scale;

            for (int col = 0; col < variables.Count; col++)
            {
                var (index, sign) = variables[col];
                solver._table[row, col] = Finite(constraint.Coefficients[index] / scale * sign);
            }
            solver._table[row, totalColumns] = Finite(constraint.Bound / scale);

            switch (relations[row])
            {
                case Relation.LessOrEqual:
                    solver._table[row, slack] = 1;
                    solver._basis[row] = slack++;
                    break;
                case Relation.GreaterOrEqual:
                    solver._table[row, slack++] = -1;
                    goto case Relation.Equal;
                case Relation.Equal:
                    solver._table[row, artificial] = 1;
                    solver._basis[row] = artificial++;
                    break;
            }
        }

        // Масштабируем переменные, чтобы малые коэффициенты не исчезли при выборе ведущего столбца.
        var columnScales = new double[variables.Count];
        for (int col = 0; col < variables.Count; col++)
        {
            double scale = 0;
            for (int row = 0; row < relations.Length; row++)
                scale = Math.Max(scale, Math.Abs(solver._table[row, col]));

            columnScales[col] = scale == 0 ? 1 : scale;
            for (int row = 0; row < relations.Length; row++)
                solver._table[row, col] /= columnScales[col];
        }

        // Фаза 1. Максимизируем минус сумму искусственных переменных.
        if (totalColumns > regularColumns)
        {
            var phaseOne = new double[totalColumns];
            Array.Fill(phaseOne, -1, regularColumns, totalColumns - regularColumns);
            solver.SetObjective(phaseOne);
            if (!solver.Maximize(totalColumns))
                throw new ArithmeticException("Не удалось построить начальный допустимый план.");
            if (solver._table[solver._objectiveRow, totalColumns] < -Epsilon)
                return solver.WithoutPlan(SimplexStatus.Infeasible);

            solver.RemoveArtificialBasis(regularColumns);
        }

        // Фаза 2. Восстанавливаем целевую функцию и исключаем искусственные столбцы.
        double objectiveScale = problem.Objective.Max(value => Math.Abs(value));
        if (objectiveScale == 0)
            objectiveScale = 1;
        double direction = problem.Maximize ? 1 : -1;
        var objective = new double[regularColumns];
        for (int col = 0; col < variables.Count; col++)
        {
            var (index, sign) = variables[col];
            double scaledCost = problem.Objective[index] / objectiveScale / columnScales[col];
            objective[col] = Finite(scaledCost * direction * sign);
        }

        double costScale = objective.Max(value => Math.Abs(value));
        if (costScale > 0)
        {
            for (int col = 0; col < objective.Length; col++)
                objective[col] /= costScale;
        }

        solver.SetObjective(objective);
        if (!solver.Maximize(regularColumns))
            return solver.WithoutPlan(SimplexStatus.Unbounded);

        var plan = new double[problem.Objective.Length];
        for (int row = 0; row < relations.Length; row++)
        {
            int col = solver._basis[row];
            if (col < variables.Count)
            {
                var (index, sign) = variables[col];
                double amount = Math.Max(0, solver._table[row, totalColumns]) / columnScales[col];
                plan[index] = Finite(plan[index] + sign * amount);
            }
        }

        CheckPlan(problem, plan);
        double value = problem.Constant;
        for (int i = 0; i < plan.Length; i++)
            value = Finite(value + problem.Objective[i] * plan[i]);

        return new SimplexResult(SimplexStatus.Optimal, plan, value, solver._iterations);
    }

    private static Relation Reverse(Relation relation) => relation switch
    {
        Relation.LessOrEqual => Relation.GreaterOrEqual,
        Relation.GreaterOrEqual => Relation.LessOrEqual,
        _ => Relation.Equal
    };

    private void SetObjective(double[] costs)
    {
        for (int col = 0; col <= _rightColumn; col++)
            _table[_objectiveRow, col] = col < costs.Length ? -costs[col] : 0;

        for (int row = 0; row < _objectiveRow; row++)
        {
            if (_redundant[row] || costs[_basis[row]] == 0)
                continue;

            AddRow(_objectiveRow, row, costs[_basis[row]]);
            _table[_objectiveRow, _basis[row]] = 0;
        }
    }

    private bool Maximize(int columns)
    {
        while (true)
        {
            // Правило Бланда помогает избежать зацикливания в вырожденных задачах.
            int entering = 0;
            while (entering < columns && _table[_objectiveRow, entering] >= -Epsilon)
                entering++;

            if (entering == columns)
                return true;

            int leaving = -1;
            double bestRatio = 0;
            for (int row = 0; row < _objectiveRow; row++)
            {
                double coefficient = _table[row, entering];
                if (_redundant[row] || coefficient <= Epsilon)
                    continue;

                double ratio = Finite(Math.Max(0, _table[row, _rightColumn]) / coefficient);
                bool tied = Math.Abs(ratio - bestRatio) <= Epsilon * Math.Max(ratio, bestRatio);
                if (leaving < 0 || (tied ? _basis[row] < _basis[leaving] : ratio < bestRatio))
                {
                    leaving = row;
                    bestRatio = ratio;
                }
            }

            if (leaving < 0)
                return false;

            Pivot(leaving, entering);
        }
    }

    private void RemoveArtificialBasis(int regularColumns)
    {
        for (int row = 0; row < _objectiveRow; row++)
        {
            if (_basis[row] < regularColumns)
                continue;

            // Искусственная базисная переменная после первой фазы равна нулю.
            _table[row, _rightColumn] = 0;
            int col = 0;
            while (col < regularColumns && Math.Abs(_table[row, col]) <= Epsilon)
                col++;

            // Строка без обычных переменных дублирует уже учтённые ограничения.
            if (col == regularColumns)
                _redundant[row] = true;
            else
                Pivot(row, col);
        }
    }

    private void Pivot(int pivotRow, int pivotCol)
    {
        if (++_iterations > IterationLimit)
            throw new ArithmeticException("Превышено допустимое число итераций симплексного метода.");

        double pivot = _table[pivotRow, pivotCol];
        for (int col = 0; col <= _rightColumn; col++)
            _table[pivotRow, col] = Finite(_table[pivotRow, col] / pivot);

        for (int row = 0; row <= _objectiveRow; row++)
        {
            if (row == pivotRow || (row < _objectiveRow && _redundant[row]))
                continue;

            if (_table[row, pivotCol] != 0)
                AddRow(row, pivotRow, -_table[row, pivotCol]);

            _table[row, pivotCol] = 0;
        }

        _basis[pivotRow] = pivotCol;
    }

    private void AddRow(int target, int source, double factor)
    {
        for (int col = 0; col <= _rightColumn; col++)
            _table[target, col] = Finite(_table[target, col] + factor * _table[source, col]);
    }

    private SimplexResult WithoutPlan(SimplexStatus status) => new(status, [], 0, _iterations);

    private static void CheckPlan(LinearProblem problem, double[] plan)
    {
        foreach (LinearConstraint constraint in problem.Constraints)
        {
            double difference = -constraint.Bound;
            double scale = Math.Abs(constraint.Bound);
            for (int i = 0; i < plan.Length; i++)
            {
                double term = constraint.Coefficients[i] * plan[i];
                difference = Finite(difference + term);
                scale = Math.Max(scale, Math.Abs(term));
            }

            double tolerance = 100 * Epsilon * scale;
            bool valid = constraint.Relation switch
            {
                Relation.LessOrEqual => difference <= tolerance,
                Relation.GreaterOrEqual => difference >= -tolerance,
                _ => Math.Abs(difference) <= tolerance
            };

            if (!valid)
                throw new ArithmeticException("Из-за масштаба коэффициентов не удалось получить допустимый план с нужной точностью.");
        }
    }

    private static double Finite(double value)
    {
        if (!double.IsFinite(value))
            throw new ArithmeticException("Слишком большой разброс чисел для расчёта. Попробуйте изменить масштаб задачи.");

        return value;
    }
}
