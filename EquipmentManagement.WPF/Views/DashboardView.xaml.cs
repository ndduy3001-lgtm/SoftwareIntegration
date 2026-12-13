using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EquipmentManagement.WPF.Services;

namespace EquipmentManagement.WPF.Views
{
    public partial class DashboardView : UserControl
    {
        private readonly CategoryAPIService _categoryService = new();
        private readonly EquipmentAPIService _equipmentService = new();
        private readonly BorrowerAPIService _borrowerService = new();
        private readonly BorrowRecordAPIService _recordService = new();
        private readonly BorrowDetailAPIService _detailService = new();

        private sealed class ActiveLoanRow
        {
            public int BorrowRecordId { get; set; }
            public string BorrowerName { get; set; } = string.Empty;
            public string EquipmentName { get; set; } = string.Empty;
            public DateTime ExpectedReturnDate { get; set; }
            public string LoanStatus { get; set; } = string.Empty;
        }

        private sealed class CategorySummaryRow
        {
            public string CategoryName { get; set; } = string.Empty;
            public int Total { get; set; }
            public int Available { get; set; }
        }

        public DashboardView()
        {
            InitializeComponent();
        }

        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadDashboardAsync();
        }

        private async void Refresh_Click(object sender, RoutedEventArgs e)
        {
            await LoadDashboardAsync();
        }

        private async Task LoadDashboardAsync()
        {
            try
            {
                BtnRefresh.IsEnabled = false;
                var categoriesTask = _categoryService.GetAllCategories();
                var equipmentTask = _equipmentService.GetAllEquipment();
                var borrowersTask = _borrowerService.GetAllBorrowers();
                var recordsTask = _recordService.GetAllBorrowRecords();
                var detailsTask = _detailService.GetAllBorrowDetails();

                await Task.WhenAll(categoriesTask, equipmentTask, borrowersTask, recordsTask, detailsTask);

                var categories = categoriesTask.Result;
                var equipments = equipmentTask.Result;
                var borrowers = borrowersTask.Result;
                var records = recordsTask.Result;
                var details = detailsTask.Result;

                int availableCount = equipments.Count(e => e.Status == "Available");
                int borrowedCount = equipments.Count(e => e.Status == "Borrowed");
                int maintenanceCount = equipments.Count(e => e.Status == "Maintenance");

                LblTotalEquipment.Text = equipments.Count.ToString();
                LblAvailableEquipment.Text = $"{availableCount} available";
                LblBorrowedEquipment.Text = borrowedCount.ToString();
                LblMaintenanceEquipment.Text = $"{maintenanceCount} in maintenance";
                LblTotalCategories.Text = categories.Count.ToString();
                LblTotalBorrowers.Text = borrowers.Count.ToString();

                var borrowerMap = borrowers.ToDictionary(b => b.BorrowerId, b => b.FullName);
                var equipmentMap = equipments.ToDictionary(e => e.EquipmentId);
                var recordMap = records.ToDictionary(r => r.BorrowRecordId);

                var activeRows = new List<ActiveLoanRow>();
                int overdueCount = 0;

                foreach (var det in details.Where(d => !d.ActualReturnDate.HasValue))
                {
                    recordMap.TryGetValue(det.BorrowRecordId, out var rec);
                    equipmentMap.TryGetValue(det.EquipmentId, out var eq);
                    string borrowerName = rec != null && borrowerMap.TryGetValue(rec.BorrowerId, out var bName)
                        ? bName
                        : "Unknown";
                    DateTime expected = rec?.ExpectedReturnDate ?? DateTime.Today;
                    bool isOverdue = expected.Date < DateTime.Today;
                    if (isOverdue) overdueCount++;

                    activeRows.Add(new ActiveLoanRow
                    {
                        BorrowRecordId = det.BorrowRecordId,
                        BorrowerName = borrowerName,
                        EquipmentName = eq != null ? $"{eq.EquipmentCode} - {eq.EquipmentName}" : $"#{det.EquipmentId}",
                        ExpectedReturnDate = expected,
                        LoanStatus = isOverdue ? "Overdue" : "On Time"
                    });
                }

                LblOverdueLoans.Text = $"{overdueCount} overdue item(s)";
                LblOverdueLoans.Foreground = overdueCount > 0
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626"))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748B"));

                DgActiveLoans.ItemsSource = activeRows;

                DgCategorySummary.ItemsSource = categories.Select(c => new CategorySummaryRow
                {
                    CategoryName = c.CategoryName,
                    Total = equipments.Count(e => e.CategoryId == c.CategoryId),
                    Available = equipments.Count(e => e.CategoryId == c.CategoryId && e.Status == "Available")
                }).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not connect to API at https://localhost:7010.\nMake sure EquipmentManagement.API is running.\n\nDetails: {ex.Message}",
                    "Connection Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                BtnRefresh.IsEnabled = true;
            }
        }
    }
}

