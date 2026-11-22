using System.Windows;

namespace UP02_01_MM;


public partial class MainWindow : Window
{
    private TableModel _model;
    public MainWindow()
    {
        InitializeComponent();

        int[,] matrix =
        {
            { 1, 2, 3 },
            { 4, 5, 6 },
            { 7, 2, 4 },
            { 7, 8, 9 }
        };
        int[] columns = { 10, 20, 25 };
        int[] rows = { 13, 20, 25, 17 };

        _model = new TableModel(matrix, rows, columns);

        MyMatrix.ItemsSource = _model.Matrix;
    }
    private void MyMatrix_AddColumnClicked(object sender, RoutedEventArgs e)
    {
        _model.AddEmptyColumn();
        MyMatrix.ItemsSource = _model.Matrix;
    }

    private void MyMatrix_DeleteColumnClicked(object sender, RoutedEventArgs e)
    {
        _model.DeleteColumn();
        MyMatrix.ItemsSource = _model.Matrix;
    }

    private void MyMatrix_AddRowClicked(object sender, RoutedEventArgs e)
    {
        _model.AddEmptyRow();
        MyMatrix.ItemsSource = _model.Matrix;
    }

    private void MyMatrix_DeleteRowClicked(object sender, RoutedEventArgs e)
    {
        _model.DeleteRow();
        MyMatrix.ItemsSource = _model.Matrix;
    }

    private void Button_Click(object sender, RoutedEventArgs e)
    {
        if (_model.CheckTable(out string message))
        {
            CheckTB.Text = message;
        }
        else
        {
            CheckTB.Text = message;
        }
    }
}