using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace UP02_01_MM;

public partial class MainWindow : Window
{
    private readonly TransportPage _transportPage;
    private SimplexPage? _simplexPage;

    public MainWindow()
    {
        InitializeComponent();
        _transportPage = new TransportPage();
        ShowPage(_transportPage);
    }

    private void Transport_Click(object sender, RoutedEventArgs e) => ShowPage(_transportPage);

    private void Simplex_Click(object sender, RoutedEventArgs e) => ShowPage(_simplexPage ??= new SimplexPage());

    private void ShowPage(Page page)
    {
        if (TaskFrame.Content != page)
            TaskFrame.Navigate(page);
    }

    private void TaskFrame_LoadCompleted(object sender, NavigationEventArgs e)
    {
        while (TaskFrame.RemoveBackEntry() is not null)
        {
        }
    }
}
