using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;

namespace UP02_01_MM;

public class TableModel : INotifyPropertyChanged
{
    public TableModel(int[,] numbers, int[] rows, int[] columns, bool IsReadOnly = false)
    {
        _numbers = numbers;
        _rows = rows;
        _columns = columns;
        _isReadOnly = IsReadOnly;

        Matrix = CalculateView();
    }

    public void SetReadOnly(bool isReadOnly)
    {
        _isReadOnly = isReadOnly;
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

    public void AddEmptyRow()
    {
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
                if (value is null || value.Length > 3) return;
                if (x >= 1 && y >= 1)
                {
                    int n = 0;
                    if (String.IsNullOrEmpty(value))
                    {
                        _text = "";
                        OnPropertyChanged();
                        return;
                    }
                    else
                    {
                        if (!int.TryParse(value, out n))
                            return;
                    }

                    if (n == 0)
                    {
                        _text = "";
                        OnPropertyChanged();
                        return;
                    }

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

                    _text = value;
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

    public ObservableCollection<ObservableCollection<CellModel>> CalculateView()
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
        }
        for (int i = 0; i < _columns.Length; i++)
        {
            var cm = view[0][i + 1];
            cm.Text = "В" + (i + 1);
            cm.Border = GetCellBorder(0, i + 1, totalRows, totalColumns);
        }

        for (int i = 0; i < _rows.Length; i++)
        {
            for (int j = 0; j < _columns.Length; j++)
            {
                var cm = view[i + 1][j + 1];
                cm.Text = _numbers[i, j].ToString();
                cm.Border = GetCellBorder(i + 1, j + 1, totalRows, totalColumns);
                cm.Background = Brushes.LightBlue;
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