using ClosedXML.Excel;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;

namespace UP02_01_MM;

public class TableModel : INotifyPropertyChanged
{
    internal const int MaxSize = 10;

    public TableModel(int[,] numbers, int[] rows, int[] columns, bool IsReadOnly = false)
    {
        _numbers = numbers;
        _rows = rows;
        _columns = columns;
        _isReadOnly = IsReadOnly;

        Matrix = CalculateView();
    }

    public int FillExelWorksheet(IXLWorksheet worksheet, int startRow, bool isOutput = false)
    {
        var range = worksheet.Range(1 + startRow, 3, 1 + startRow, 2 + _columns.Length).Merge();
        range.Value = "пункты потребления";
        range.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;

        var range4 = worksheet.Range(2 + startRow, 3, 2 + startRow, 2 + _columns.Length);
        range4.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        range4.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;


        var range6 = worksheet.Range(3 + startRow, _columns.Length + 3, _rows.Length + 2 + startRow, _columns.Length + 3);
        range6.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        range6.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;

        for (int i = 0; i < _rows.Length; i++)
        {
            var cell = worksheet.Cell(i + 3 + startRow, _columns.Length + 3);
            cell.Value = _rows[i];
            cell.Style.Fill.BackgroundColor = XLColor.LightSalmon;
            worksheet.Cell(i + 3 + startRow, 2).Value = $"A{i + 1}";
        }

        var range2 = worksheet.Range(3 + startRow, 1, 2 + startRow + _rows.Length, 1).Merge();
        range2.Value = "пункты поставки";
        range2.Style.Alignment.TextRotation = 90;
        range2.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;

        var range5 = worksheet.Range(3 + startRow, 2, 2 + startRow + _rows.Length, 2);
        range5.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        range5.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;

        var range7 = worksheet.Range(_rows.Length + 3 + startRow, 3, _rows.Length + 3 + startRow, 2 + _columns.Length);
        range7.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        range7.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;

        for (int i = 0; i < _columns.Length; i++)
        {
            var cell = worksheet.Cell(_rows.Length + 3 + startRow, i + 3);
            cell.Value = _columns[i];
            cell.Style.Fill.BackgroundColor = XLColor.LightSalmon;
            worksheet.Cell(2 + startRow, i + 3).Value = $"B{i + 1}";
        }

        var range3 = worksheet.Range(3 + startRow, 3, 2 + startRow + _rows.Length, 2 + _columns.Length);
        range3.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        range3.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;


        for (int i = 0; i < _numbers.GetLength(0); i++)
            for (int j = 0; j < _numbers.GetLength(1); j++)
            {
                var cell = worksheet.Cell(i + 3 + startRow, j + 3);
                cell.Value = _numbers[i, j];
                if (isOutput && _numbers[i, j] != 0)
                    cell.Style.Fill.BackgroundColor = XLColor.LightGreen;
                else
                    cell.Style.Fill.BackgroundColor = XLColor.LightSkyBlue;
            }

        return _rows.Length + startRow + 4;
    }

    public int[,] MatrixNumbers => _numbers;
    public void SetReadOnly(bool isReadOnly)
    {
        _isReadOnly = isReadOnly;
        Matrix = CalculateView();
    }
    public void ClearTable()
    {
        for (int i = 0; i < _rows.Length; i++)
            _rows[i] = 0;
        for (int i = 0; i < _columns.Length; i++)
            _columns[i] = 0;

        for (int i = 0; i < _numbers.GetLength(0); i++)
            for (int j = 0; j < _numbers.GetLength(1); j++)
                _numbers[i, j] = 0;

        Matrix = CalculateView();
    }

    public (int[] rows, int[] columns) GetCR()
    {
        return (_rows, _columns);
    }
    public (int, int) GetSize()
    {
        return (_rows.Length, _columns.Length);
    }

    public void StabilizeTable()
    {
        long difference = _rows.Sum(value => (long)value) - _columns.Sum(value => (long)value);
        if (Math.Abs(difference) > int.MaxValue ||
            (difference > 0 && _columns.Length >= MaxSize) ||
            (difference < 0 && _rows.Length >= MaxSize))
        {
            MessageBox.Show("Невозможно добавить фиктивного поставщика или потребителя в пределах размеров таблицы и диапазона чисел.");
            return;
        }

        if (difference > 0)
        {
            AddEmptyColumn();
            _columns[^1] = (int)difference;
        }
        else if (difference < 0)
        {
            AddEmptyRow();
            _rows[^1] = (int)-difference;
        }

        for (int i = 0; i < _rows.Length; i++)
        {
            bool allEmpty = false;
            if (_rows[i] == 0)
            {
                allEmpty = true;
                for (int j = 0; j < _columns.Length; j++)
                {
                    if (_numbers[i, j] != 0)
                    {
                        allEmpty = false;
                        break;
                    }
                }
            }
            if (allEmpty)
            {
                var temp = _rows;
                _rows = new int[_rows.Length - 1];
                for (int j = 0; j < _rows.Length; j++)
                {
                    if (j < i)
                        _rows[j] = temp[j];
                    else if (j >= i)
                        _rows[j] = temp[j + 1];
                }

                var tempNumbers = _numbers;
                _numbers = new int[_rows.Length, _columns.Length];

                for (int j = 0; j < _rows.Length; j++)
                {
                    for (int k = 0; k < _columns.Length; k++)
                    {
                        if (j < i)
                            _numbers[j, k] = tempNumbers[j, k];
                        else if (j >= i)
                            _numbers[j, k] = tempNumbers[j + 1, k];
                    }
                }
                i--;
            }
        }

        for (int j = 0; j < _columns.Length; j++)
        {
            bool allEmptyCol = false;
            if (_columns[j] == 0)
            {
                allEmptyCol = true;
                for (int k = 0; k < _rows.Length; k++)
                {
                    if (_numbers[k, j] != 0)
                    {
                        allEmptyCol = false;
                        break;
                    }
                }
            }
            if (allEmptyCol)
            {
                var temp = _columns;
                _columns = new int[_columns.Length - 1];
                for (int k = 0; k < _columns.Length; k++)
                {
                    if (k < j)
                        _columns[k] = temp[k];
                    else if (k >= j)
                        _columns[k] = temp[k + 1];
                }
                var tempNumbers = _numbers;
                _numbers = new int[_rows.Length, _columns.Length];
                for (int k = 0; k < _rows.Length; k++)
                {
                    for (int l = 0; l < _columns.Length; l++)
                    {
                        if (l < j)
                            _numbers[k, l] = tempNumbers[k, l];
                        else if (l >= j)
                            _numbers[k, l] = tempNumbers[k, l + 1];
                    }
                }
                j--;
            }
        }


        Matrix = CalculateView();
    }
    public bool CheckTable(out string message)
    {
        for (int i = 0; i < _rows.Length; i++)
        {
            int sum = 0;
            for (int j = 0; j < _columns.Length; j++)
            {
                sum += _numbers[i, j];
            }
            if (sum != _rows[i])
            {
                message = $"Сумма значений в строке {i + 1} не соответствует заданному значению.";
                return false;
            }
        }

        for (int j = 0; j < _columns.Length; j++)
        {
            int sum = 0;
            for (int i = 0; i < _rows.Length; i++)
            {
                sum += _numbers[i, j];
            }
            if (sum != _columns[j])
            {
                message = $"Сумма значений в столбце {j + 1} не соответствует заданному значению.";
                return false;
            }
        }

        message = "Таблица корректна.";
        return true;
    }
    private bool _isReadOnly;

    public decimal CalculateMinElement(int[,] matrix)
    {
        if (_rows.Sum(value => (long)value) != _columns.Sum(value => (long)value))
        {
            MessageBox.Show("Сумма значений в строках и столбцах не совпадает. Пожалуйста, сбалансируйте таблицу перед расчетом.");
            return 0;
        }


        List<int> r = new(_rows.Length);
        List<int> c = new(_columns.Length);
        for (int i = 0; i < _rows.Length; i++)
            r.Add(i);
        for (int j = 0; j < _columns.Length; j++)
            c.Add(j);

        var tmpRows = new int[_rows.Length];
        var tmpCols = new int[_columns.Length];

        foreach (var i in r)
            tmpRows[i] = _rows[i];
        foreach (var j in c)
            tmpCols[j] = _columns[j];

        while (r.Count > 0 && c.Count > 0)
        {
            int minValue = int.MaxValue;
            int minRow = -1;
            int minCol = -1;
            foreach (var i in r)
            {
                foreach (var j in c)
                {
                    if (minRow < 0 || matrix[i, j] < minValue)
                    {
                        minValue = matrix[i, j];
                        minRow = i;
                        minCol = j;
                    }
                }
            }
            int allocation = Math.Min(tmpRows[minRow], tmpCols[minCol]);
            _numbers[minRow, minCol] = allocation;
            tmpRows[minRow] -= allocation;
            tmpCols[minCol] -= allocation;
            if (tmpRows[minRow] == 0)
                r.Remove(minRow);
            if (tmpCols[minCol] == 0)
                c.Remove(minCol);
        }

        Matrix = CalculateView(true);
        return CalculateResult(matrix);
    }

    public decimal CalculateResult(int[,] matrix)
    {
        decimal totalCost = 0;
        for (int i = 0; i < _rows.Length; i++)
        {
            for (int j = 0; j < _columns.Length; j++)
            {
                totalCost += (decimal)matrix[i, j] * _numbers[i, j];
            }
        }
        return totalCost;
    }
    public decimal CalculateNorthWestCorner(int[,] matrix)
    {
        if (_rows.Sum(value => (long)value) != _columns.Sum(value => (long)value))
        {
            MessageBox.Show("Сумма значений в строках и столбцах не совпадает. Пожалуйста, сбалансируйте таблицу перед расчетом.");
            return 0;
        }

        List<int> r = new(_rows.Length);
        List<int> c = new(_columns.Length);
        for (int i = 0; i < _rows.Length; i++)
            r.Add(i);
        for (int j = 0; j < _columns.Length; j++)
            c.Add(j);

        var tmpRows = new int[_rows.Length];
        var tmpCols = new int[_columns.Length];

        foreach (var i in r)
            tmpRows[i] = _rows[i];
        foreach (var j in c)
            tmpCols[j] = _columns[j];

        while (r.Count > 0 && c.Count > 0)
        {
            int i = r[0];
            int j = c[0];
            int minValue = Math.Min(tmpRows[i], tmpCols[j]);
            _numbers[i, j] = minValue;
            tmpRows[i] -= minValue;
            tmpCols[j] -= minValue;
            if (tmpRows[i] == 0)
                r.RemoveAt(0);
            if (tmpCols[j] == 0)
                c.RemoveAt(0);
        }

        Matrix = CalculateView(true);
        return CalculateResult(matrix);
    }

    public void AddEmptyRow()
    {
        if (_rows.Length >= MaxSize)
            return;
        int newRowIndex = _rows.Length;
        Array.Resize(ref _rows, newRowIndex + 1);
        _rows[newRowIndex] = 0;
        var temp = _numbers;
        _numbers = new int[newRowIndex + 1, _columns.Length];
        for (int i = 0; i < temp.GetLength(0); i++)
        {
            for (int j = 0; j < temp.GetLength(1); j++)
            {
                _numbers[i, j] = temp[i, j];
            }
        }
        for (int j = 0; j < _columns.Length; j++)
        {
            _numbers[newRowIndex, j] = 0;
        }
        Matrix = CalculateView();
    }
    public void DeleteRow()
    {
        if (_rows.Length <= 2)
            return;
        Array.Resize(ref _rows, _rows.Length - 1);
        var temp = _numbers;
        _numbers = new int[_rows.Length, _columns.Length];
        for (int i = 0; i < _numbers.GetLength(0); i++)
        {
            for (int j = 0; j < _numbers.GetLength(1); j++)
            {
                _numbers[i, j] = temp[i, j];
            }
        }
        Matrix = CalculateView();
    }

    public void DeleteColumn()
    {
        if (_columns.Length <= 2)
            return;
        Array.Resize(ref _columns, _columns.Length - 1);
        var temp = _numbers;
        _numbers = new int[_rows.Length, _columns.Length];
        for (int i = 0; i < _numbers.GetLength(0); i++)
        {
            for (int j = 0; j < _numbers.GetLength(1); j++)
            {
                _numbers[i, j] = temp[i, j];
            }
        }
        Matrix = CalculateView();
    }
    public void AddEmptyColumn()
    {
        if (_columns.Length >= MaxSize)
            return;
        int newColumnIndex = _columns.Length;
        Array.Resize(ref _columns, newColumnIndex + 1);
        _columns[newColumnIndex] = 0;
        int newRowCount = _rows.Length;
        var temp = _numbers;
        _numbers = new int[_rows.Length, newColumnIndex + 1];
        for (int i = 0; i < temp.GetLength(0); i++)
        {
            for (int j = 0; j < temp.GetLength(1); j++)
            {
                _numbers[i, j] = temp[i, j];
            }
        }
        for (int i = 0; i < newRowCount; i++)
        {
            _numbers[i, newColumnIndex] = 0;
        }
        Matrix = CalculateView();
    }

    private int[,] _numbers;
    private int[] _rows;
    private int[] _columns;
    private ObservableCollection<ObservableCollection<CellModel>> _matrix;

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public ObservableCollection<ObservableCollection<CellModel>> Matrix
    {
        get => _matrix;
        set
        {
            _matrix = value;
            OnPropertyChanged("Matrix");
        }
    }
    public class CellModel(int x, int y, int[,] numbers, int[] columns, int[] rows) : INotifyPropertyChanged
    {
        private string? _text;
        private Brush _background = Brushes.Transparent;
        private bool _isReadOnly = true;
        public bool Focusable => !_isReadOnly;
        public bool IsReadOnly
        {
            get => _isReadOnly;
            set { _isReadOnly = !value; OnPropertyChanged(); }
        }

        public string? Text
        {
            get => _text;
            set
            {
                if (value is null) return;
                if (x >= 1 && y >= 1)
                {
                    int n = 0;
                    if (String.IsNullOrEmpty(value))
                        _text = "";
                    else if (!int.TryParse(value, out n))
                        return;
                    else if (n == 0)
                        _text = "";
                    else
                        _text = value;

                    if (x == rows.Length + 1)
                    {
                        if (y == columns.Length + 1)
                        {
                            return;
                        }
                        columns[y - 1] = n;
                    }
                    else if (y == columns.Length + 1)
                    {
                        rows[x - 1] = n;
                    }
                    else
                        numbers[x - 1, y - 1] = n;

                    OnPropertyChanged();
                    return;

                }
                else
                {
                    _text = value;
                    OnPropertyChanged();
                    return;
                }
            }
        }

        public Brush Background
        {
            get => _background;
            set { _background = value; OnPropertyChanged(); }
        }

        public Thickness Border { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
    private Thickness GetCellBorder(int i, int j, int rows, int cols)
    {
        bool isTop = (i == 0);
        bool isBottom = (i == rows - 1);
        bool isLeft = (j == 0);
        bool isRight = (j == cols - 1);

        if ((isTop || isBottom) && (isLeft || isRight))
            return new Thickness(0);

        if (isTop)
            return new Thickness(1, 1, j == cols - 2 ? 1 : 0, 1);

        if (isBottom)
            return new Thickness(1, 1, j == cols - 2 ? 1 : 0, 1);

        if (isLeft)
            return new Thickness(1, 1, 0, i == rows - 2 ? 1 : 0);

        if (isRight)
            return new Thickness(1, 1, 1, i == rows - 2 ? 1 : 0);

        return new Thickness(1, i == 1 ? 0 : 1, 0, 0);

    }

    public ObservableCollection<ObservableCollection<CellModel>> CalculateView(bool isView = false)
    {
        int totalRows = _rows.Length + 2;
        int totalColumns = _columns.Length + 2;

        var view = new List<List<CellModel>>(totalRows);

        for (int i = 0; i < totalRows; i++)
        {
            var row = new List<CellModel>(totalColumns);
            for (int j = 0; j < totalColumns; j++)
                row.Add(new CellModel(i, j, _numbers, _columns, _rows));
            view.Add(row);
        }

        for (int i = 0; i < _rows.Length; i++)
        {
            var cm = view[i + 1][0];
            cm.Text = "А" + (i + 1);
            cm.Border = GetCellBorder(i + 1, 0, totalRows, totalColumns);
            cm.Background = Brushes.White;
        }
        for (int i = 0; i < _columns.Length; i++)
        {
            var cm = view[0][i + 1];
            cm.Text = "В" + (i + 1);
            cm.Border = GetCellBorder(0, i + 1, totalRows, totalColumns);
            cm.Background = Brushes.White;
        }

        for (int i = 0; i < _rows.Length; i++)
        {
            for (int j = 0; j < _columns.Length; j++)
            {
                var cm = view[i + 1][j + 1];
                cm.Text = _numbers[i, j].ToString();
                cm.Border = GetCellBorder(i + 1, j + 1, totalRows, totalColumns);
                cm.Background = isView && _numbers[i, j] != 0 ? Brushes.LightGreen : Brushes.LightBlue;
                cm.IsReadOnly = !_isReadOnly;
            }
        }

        for (int i = 0; i < _rows.Length; i++)
        {
            var cm = view[i + 1][totalColumns - 1];
            cm.Text = _rows[i].ToString();
            cm.Border = GetCellBorder(i + 1, totalColumns - 1, totalRows, totalColumns);
            cm.Background = Brushes.Orange;
            cm.IsReadOnly = !_isReadOnly;
        }
        for (int i = 0; i < _columns.Length; i++)
        {
            var cm = view[totalRows - 1][i + 1];
            cm.Text = _columns[i].ToString();
            cm.Border = GetCellBorder(totalRows - 1, i + 1, totalRows, totalColumns);
            cm.Background = Brushes.Orange;
            cm.IsReadOnly = !_isReadOnly;
        }

        return new ObservableCollection<ObservableCollection<CellModel>>(
            view.Select(row => new ObservableCollection<CellModel>(row)));
    }
}