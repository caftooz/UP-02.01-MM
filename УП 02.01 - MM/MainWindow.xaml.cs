using ClosedXML.Excel;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;

namespace UP02_01_MM;


public partial class MainWindow : Window
{
    private TableModel _model;
    private TableModel _modelOutput;
    public MainWindow()
    {
        InitializeComponent();

        int[,] matrix =
        {
            { 28, 27, 18, 27 ,24 },
            { 18, 26, 27, 32, 21 },
            { 27, 33, 23, 31, 34 },
        };
        int[] columns = { 190, 100, 120, 110, 130 };
        int[] rows = { 200, 250, 200 };

        _model = new TableModel(matrix, rows, columns);

        UpdateMatrixView();
    }

    public void UpdateMatrixView()
    {
        MyMatrix.ItemsSource = _model.Matrix;
        int[,] matrixoutput = new int[_model.GetCR().rows.Length, _model.GetCR().columns.Length];
        _modelOutput = new TableModel(matrixoutput, _model.GetCR().rows, _model.GetCR().columns, true);
        MyOutputMatrix.ItemsSource = _modelOutput.Matrix;
        ResultValueTextBlock.Text = "";
    }
    private void MyMatrix_AddColumnClicked(object sender, RoutedEventArgs e)
    {
        _model.AddEmptyColumn();
        UpdateMatrixView();
    }

    private void MyMatrix_DeleteColumnClicked(object sender, RoutedEventArgs e)
    {
        _model.DeleteColumn();
        UpdateMatrixView();
    }

    private void MyMatrix_AddRowClicked(object sender, RoutedEventArgs e)
    {
        _model.AddEmptyRow();
        UpdateMatrixView();
    }

    private void MyMatrix_DeleteRowClicked(object sender, RoutedEventArgs e)
    {
        _model.DeleteRow();
        UpdateMatrixView();
    }

    private void Button_Click(object sender, RoutedEventArgs e)
    {
        _model.StabilizeTable();
        UpdateMatrixView();
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        _model.ClearTable();
        UpdateMatrixView();
    }
    private void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            FileName = "Export.xlsx"
        };

        if (dialog.ShowDialog() != true)
            return;

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Данные");

        var row = _model.FillExelWorksheet(worksheet, 1);
        _modelOutput.FillExelWorksheet(worksheet, row);

        worksheet.Columns().AdjustToContents();
        workbook.SaveAs(dialog.FileName);
    }
    private void CalculateButton_Click(object sender, RoutedEventArgs e)
    {
        UpdateMatrixView();
        if (MethodComboBox.SelectedItem is ComboBoxItem selectedItem)
        {
            int result = 0;
            string selectedMethod = selectedItem.Uid;
            if (selectedMethod == "1")
            {
                result = _modelOutput.CalculateNorthWestCorner(_model.MatrixNumbers);
            }
            else if (selectedMethod == "2")
            {
                result = _modelOutput.CalculateMinElement(_model.MatrixNumbers);
            }
            MyOutputMatrix.ItemsSource = _modelOutput.Matrix;
            ResultValueTextBlock.Text = result != 0 ? result.ToString() : "";
        }
    }
}