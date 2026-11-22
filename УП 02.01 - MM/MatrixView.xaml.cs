using System.Collections;
using System.Windows;
using System.Windows.Controls;

namespace UP02_01_MM
{
    /// <summary>
    /// Логика взаимодействия для MatrixView.xaml
    /// </summary>
    public partial class MatrixView : UserControl
    {
        public MatrixView()
        {
            InitializeComponent();
        }

        public static readonly DependencyProperty ItemsSourceProperty =
            DependencyProperty.Register(nameof(ItemsSource), typeof(IEnumerable), typeof(MatrixView));

        public IEnumerable ItemsSource
        {
            get => (IEnumerable)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public static readonly DependencyProperty TopHeaderProperty =
            DependencyProperty.Register(nameof(TopHeader), typeof(string), typeof(MatrixView), new PropertyMetadata("потребители"));

        public string TopHeader
        {
            get => (string)GetValue(TopHeaderProperty);
            set => SetValue(TopHeaderProperty, value);
        }

        public static readonly DependencyProperty LeftHeaderProperty =
            DependencyProperty.Register(nameof(LeftHeader), typeof(string), typeof(MatrixView), new PropertyMetadata("поставщики"));

        public string LeftHeader
        {
            get => (string)GetValue(LeftHeaderProperty);
            set => SetValue(LeftHeaderProperty, value);
        }

        public event RoutedEventHandler? AddColumnClicked;

        private void AddColumnButton_Click(object sender, RoutedEventArgs e)
        {
            AddColumnClicked?.Invoke(this, e);
        }
        public event RoutedEventHandler? DeleteColumnClicked;

        private void DeleteColumnButton_Click(object sender, RoutedEventArgs e)
        {
            DeleteColumnClicked?.Invoke(this, e);
        }


        public event RoutedEventHandler? AddRowClicked;

        private void AddRowButton_Click(object sender, RoutedEventArgs e)
        {
            AddRowClicked?.Invoke(this, e);
        }
        public event RoutedEventHandler? DeleteRowClicked;

        private void DeleteRowButton_Click(object sender, RoutedEventArgs e)
        {
            DeleteRowClicked?.Invoke(this, e);
        }
    }
}
