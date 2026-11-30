using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace EquipmentManagement.WPF
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            ShowDashboard();
        }

        private void ShowDashboard()
        {
            MainContent.Content = new TextBlock
            {
                Text = "Welcome to the Dashboard of Equipment Management System!",
                FontSize = 30,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(20)
            };
        }
        private void Dashboard_Click(object sender, RoutedEventArgs e)
        {
            
        }

        private void Category_Click(object sender, RoutedEventArgs e)
        {

        }

        private void Borrower_Click(object sender, RoutedEventArgs e)
        {

        }

        private void Borrowing_Click(object sender, RoutedEventArgs e)
        {

        }

        private void Equipment_Click(object sender, RoutedEventArgs e)
        {

        }
    }
}