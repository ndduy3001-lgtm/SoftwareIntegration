using System.Windows;
using System.Windows.Controls;
using EquipmentManagement.WPF.Models;
using EquipmentManagement.WPF.Services;

namespace EquipmentManagement.WPF.Views
{
    public partial class BorrowersView : UserControl
    {
        private readonly BorrowerAPIService _borrowerService = new();
        private List<BorrowerDTO> _allBorrowers = new();
        private BorrowerDTO? _selectedBorrower;

        public BorrowersView()
        {
            InitializeComponent();
        }

        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadBorrowersAsync();
        }

        private async Task LoadBorrowersAsync()
        {
            try
            {
                _allBorrowers = await _borrowerService.GetAllBorrowers();
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load borrowers:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ApplyFilter()
        {
            var q = TxtSearch.Text.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(q))
            {
                DgBorrowers.ItemsSource = _allBorrowers;
            }
            else
            {
                DgBorrowers.ItemsSource = _allBorrowers.Where(b =>
                    b.FullName.ToLowerInvariant().Contains(q) ||
                    b.Email.ToLowerInvariant().Contains(q) ||
                    b.Phone.ToLowerInvariant().Contains(q) ||
                    b.Department.ToLowerInvariant().Contains(q)).ToList();
            }

            UpdateSelectAllBorrowersCheckBox();
        }

        private void UpdateSelectAllBorrowersCheckBox()
        {
            if (DgBorrowers.ItemsSource is IEnumerable<BorrowerDTO> currentItems)
            {
                var list = currentItems.ToList();
                ChkSelectAllBorrowers.IsChecked = list.Count > 0 && list.All(b => b.IsSelected);
            }
            else
            {
                ChkSelectAllBorrowers.IsChecked = false;
            }
        }

        private void SelectAllBorrowers_Click(object sender, RoutedEventArgs e)
        {
            bool isChecked = ChkSelectAllBorrowers.IsChecked == true;
            if (DgBorrowers.ItemsSource is IEnumerable<BorrowerDTO> currentItems)
            {
                foreach (var item in currentItems)
                    item.IsSelected = isChecked;
            }
        }

        private void BorrowerCheckBox_Click(object sender, RoutedEventArgs e)
        {
            UpdateSelectAllBorrowersCheckBox();
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilter();
        }

        private void DgBorrowers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgBorrowers.SelectedItem is BorrowerDTO borrower)
            {
                _selectedBorrower = borrower;
                TxtFullName.Text = borrower.FullName;
                TxtEmail.Text = borrower.Email;
                TxtPhone.Text = borrower.Phone;
                TxtDepartment.Text = borrower.Department;
            }
        }

        private bool ValidateInputs()
        {
            if (string.IsNullOrWhiteSpace(TxtFullName.Text) ||
                string.IsNullOrWhiteSpace(TxtEmail.Text) ||
                string.IsNullOrWhiteSpace(TxtPhone.Text) ||
                string.IsNullOrWhiteSpace(TxtDepartment.Text))
            {
                MessageBox.Show("Full Name, Email, Phone, and Department are all required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        private async void Add_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInputs()) return;

            try
            {
                BtnAdd.IsEnabled = false;
                await _borrowerService.CreateBorrower(new BorrowerCreateDTO
                {
                    FullName = TxtFullName.Text.Trim(),
                    Email = TxtEmail.Text.Trim(),
                    Phone = TxtPhone.Text.Trim(),
                    Department = TxtDepartment.Text.Trim()
                });
                ClearForm();
                await LoadBorrowersAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to add borrower:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnAdd.IsEnabled = true;
            }
        }

        private async void Update_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedBorrower == null)
            {
                MessageBox.Show("Please select a borrower to update.", "Notice", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (!ValidateInputs()) return;

            try
            {
                BtnUpdate.IsEnabled = false;
                await _borrowerService.UpdateBorrower(_selectedBorrower.BorrowerId, new BorrowerCreateDTO
                {
                    FullName = TxtFullName.Text.Trim(),
                    Email = TxtEmail.Text.Trim(),
                    Phone = TxtPhone.Text.Trim(),
                    Department = TxtDepartment.Text.Trim()
                });
                ClearForm();
                await LoadBorrowersAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to update borrower:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnUpdate.IsEnabled = true;
            }
        }

        private async void Delete_Click(object sender, RoutedEventArgs e)
        {
            var currentItems = DgBorrowers.ItemsSource as IEnumerable<BorrowerDTO> ?? Enumerable.Empty<BorrowerDTO>();
            var selectedIds = currentItems
                .Where(b => b.IsSelected)
                .Select(b => b.BorrowerId)
                .ToList();

            if (selectedIds.Count == 0)
            {
                selectedIds = DgBorrowers.SelectedItems
                    .OfType<BorrowerDTO>()
                    .Select(b => b.BorrowerId)
                    .ToList();
            }

            if (selectedIds.Count == 0)
            {
                MessageBox.Show("Please check or select at least one borrower to delete.", "Notice", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var confirm = MessageBox.Show(
                $"Delete {selectedIds.Count} selected borrower(s)?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes)
                return;

            try
            {
                BtnDelete.IsEnabled = false;
                await _borrowerService.DeleteBorrowers(selectedIds);
                ClearForm();
                await LoadBorrowersAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to delete borrower:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnDelete.IsEnabled = true;
            }
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
        }

        private void ClearForm()
        {
            _selectedBorrower = null;
            TxtFullName.Clear();
            TxtEmail.Clear();
            TxtPhone.Clear();
            TxtDepartment.Clear();
            DgBorrowers.SelectedItem = null;
        }
    }
}

