namespace UP02_01_MM;

internal static class IntegerLinearSolver
{
    private const int NodeLimit = 10000;
    private const double IntegerTolerance = 1e-8;

    public static SimplexResult Solve(LinearProblem problem)
    {
        // Свободный член не влияет на сравнение планов.
        var relaxation = problem with { Constant = 0 };
        var first = SimplexSolver.Solve(relaxation);
        if (first.Status == SimplexStatus.Infeasible)
            return first;

        bool findFeasible = first.Status == SimplexStatus.Unbounded;
        var search = findFeasible
            ? relaxation with { Objective = new double[problem.Objective.Length] }
            : relaxation;

        int size = problem.Objective.Length;
        var coefficients = new double[size][];
        for (int i = 0; i < size; i++)
        {
            coefficients[i] = new double[size];
            coefficients[i][i] = 1;
        }

        // Каждый узел хранит только самые строгие границы для каждой переменной.
        var pending = new Stack<(double[] Lower, double[] Upper)>();
        pending.Push((Enumerable.Repeat(double.NegativeInfinity, size).ToArray(),
            Enumerable.Repeat(double.PositiveInfinity, size).ToArray()));

        SimplexResult? best = null;
        int nodes = findFeasible ? 1 : 0;
        int iterations = findFeasible ? first.Iterations : 0;
        while (pending.TryPop(out var bounds))
        {
            if (++nodes > NodeLimit)
                throw new ArithmeticException($"Превышен лимит ветвления ({NodeLimit} подзадач). Оптимум не подтверждён.");

            var constraints = new List<LinearConstraint>(problem.Constraints);
            for (int i = 0; i < size; i++)
            {
                if (double.IsFinite(bounds.Lower[i]))
                    constraints.Add(new LinearConstraint(coefficients[i], Relation.GreaterOrEqual, bounds.Lower[i]));
                if (double.IsFinite(bounds.Upper[i]))
                    constraints.Add(new LinearConstraint(coefficients[i], Relation.LessOrEqual, bounds.Upper[i]));
            }

            var node = search with { Constraints = constraints.ToArray() };
            var result = !findFeasible && nodes == 1 ? first : SimplexSolver.Solve(node);
            iterations += result.Iterations;
            if (result.Status == SimplexStatus.Infeasible)
                continue;
            if (result.Status != SimplexStatus.Optimal)
                throw new ArithmeticException("Не удалось надёжно оценить целочисленную подзадачу.");

            if (best is not null && (problem.Maximize ? result.Value <= best.Value : result.Value >= best.Value))
                continue;

            var rounded = new double[size];
            int branch = 0;
            double largestFraction = 0;
            for (int i = 0; i < size; i++)
            {
                rounded[i] = Math.Round(result.Variables[i]);
                double fraction = Math.Abs(result.Variables[i] - rounded[i]);
                if (fraction > largestFraction)
                {
                    branch = i;
                    largestFraction = fraction;
                }
            }

            if (largestFraction <= IntegerTolerance && IsFeasible(node, rounded))
            {
                // У неограниченной релаксации рациональной задачи проверяем существование целого плана.
                if (findFeasible)
                    return new(SimplexStatus.Unbounded, [], 0, iterations);

                double value = Evaluate(relaxation, rounded);
                if (best is null || (problem.Maximize ? value > best.Value : value < best.Value))
                    best = new(SimplexStatus.Optimal, rounded, value, iterations);
                continue;
            }

            double variable = result.Variables[branch];
            double floor = Math.Floor(variable);
            double ceiling = Math.Ceiling(variable);
            if (floor == ceiling || floor >= bounds.Upper[branch] || ceiling <= bounds.Lower[branch])
                throw new ArithmeticException("Не удалось проверить целочисленный план с требуемой точностью.");

            if (ceiling <= bounds.Upper[branch])
            {
                var lower = (double[])bounds.Lower.Clone();
                lower[branch] = ceiling;
                pending.Push((lower, bounds.Upper));
            }

            if (floor >= bounds.Lower[branch])
            {
                var upper = (double[])bounds.Upper.Clone();
                upper[branch] = floor;
                pending.Push((bounds.Lower, upper));
            }
        }

        if (best is null)
            return new(SimplexStatus.Infeasible, [], 0, iterations);

        return best with { Value = Evaluate(problem, best.Variables), Iterations = iterations };
    }

    private static double Evaluate(LinearProblem problem, double[] plan)
    {
        double value = problem.Constant;
        for (int i = 0; i < plan.Length; i++)
            value += problem.Objective[i] * plan[i];

        if (!double.IsFinite(value))
            throw new ArithmeticException("Слишком большой масштаб целевой функции.");

        return value;
    }

    private static bool IsFeasible(LinearProblem problem, double[] plan)
    {
        foreach (var constraint in problem.Constraints)
        {
            double residual = -constraint.Bound;
            double scale = Math.Abs(constraint.Bound);
            for (int i = 0; i < plan.Length; i++)
            {
                double term = constraint.Coefficients[i] * plan[i];
                residual += term;
                scale = Math.Max(scale, Math.Abs(term));
            }

            // Проверяем округлённый план отдельно. Допуск учитывает погрешность сложения.
            if (!double.IsFinite(residual))
                return false;

            double tolerance = 8 * Math.ScaleB(1, -52) * (plan.Length + 1) * scale;
            bool satisfied = constraint.Relation switch
            {
                Relation.LessOrEqual => residual <= tolerance,
                Relation.GreaterOrEqual => residual >= -tolerance,
                _ => Math.Abs(residual) <= tolerance
            };
            if (!satisfied)
                return false;
        }

        return true;
    }
}
