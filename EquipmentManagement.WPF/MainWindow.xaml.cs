using System.Windows;
using EquipmentManagement.WPF.Views;

namespace EquipmentManagement.WPF
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            NavDashboard.IsChecked = true;
        }

        private void Dashboard_Click(object sender, RoutedEventArgs e)
        {
            if (MainContent != null)
                MainContent.Content = new DashboardView();
        }

        private void Category_Click(object sender, RoutedEventArgs e)
        {
            if (MainContent != null)
                MainContent.Content = new CategoriesView();
        }

        private void Equipment_Click(object sender, RoutedEventArgs e)
        {
            if (MainContent != null)
                MainContent.Content = new EquipmentView();
        }

        private void Borrower_Click(object sender, RoutedEventArgs e)
        {
            if (MainContent != null)
                MainContent.Content = new BorrowersView();
        }

        private void Borrowing_Click(object sender, RoutedEventArgs e)
        {
            if (MainContent != null)
                MainContent.Content = new BorrowingView();
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void Maximize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
