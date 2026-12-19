using System.Windows;
using System.Windows.Controls;
using EquipmentManagement.WPF.Models;
using EquipmentManagement.WPF.Services;

namespace EquipmentManagement.WPF.Views
{
    public partial class EquipmentView : UserControl
    {
        private readonly EquipmentAPIService _equipmentService = new();
        private readonly CategoryAPIService _categoryService = new();
        private List<EquipmentDTO> _allEquipment = new();
        private List<CategoryDTO> _categories = new();
        private EquipmentDTO? _selectedEquipment;

        public EquipmentView()
        {
            InitializeComponent();
            CboStatus.SelectedIndex = 0;
        }

        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                _categories = await _categoryService.GetAllCategories();
                CboCategory.ItemsSource = _categories;
                if (_categories.Count > 0 && CboCategory.SelectedValue == null)
                    CboCategory.SelectedIndex = 0;

                var categoryMap = _categories.ToDictionary(c => c.CategoryId, c => c.CategoryName);
                _allEquipment = await _equipmentService.GetAllEquipment();
                foreach (var item in _allEquipment)
                {
                    item.CategoryName = categoryMap.TryGetValue(item.CategoryId, out var catName)
                        ? catName
                        : $"#{item.CategoryId}";
                }

                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load equipment:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ApplyFilter()
        {
            var q = TxtSearch.Text.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(q))
            {
                DgEquipment.ItemsSource = _allEquipment;
            }
            else
            {
                DgEquipment.ItemsSource = _allEquipment.Where(e =>
                    e.EquipmentCode.ToLowerInvariant().Contains(q) ||
                    e.EquipmentName.ToLowerInvariant().Contains(q) ||
                    e.CategoryName.ToLowerInvariant().Contains(q) ||
                    e.Status.ToLowerInvariant().Contains(q)).ToList();
            }

            UpdateSelectAllEquipmentCheckBox();
        }

        private void UpdateSelectAllEquipmentCheckBox()
        {
            if (DgEquipment.ItemsSource is IEnumerable<EquipmentDTO> currentItems)
            {
                var list = currentItems.ToList();
                ChkSelectAllEquipment.IsChecked = list.Count > 0 && list.All(x => x.IsSelected);
            }
            else
            {
                ChkSelectAllEquipment.IsChecked = false;
            }
        }

        private void SelectAllEquipment_Click(object sender, RoutedEventArgs e)
        {
            bool isChecked = ChkSelectAllEquipment.IsChecked == true;
            if (DgEquipment.ItemsSource is IEnumerable<EquipmentDTO> currentItems)
            {
                foreach (var item in currentItems)
                    item.IsSelected = isChecked;
            }
        }

        private void EquipmentCheckBox_Click(object sender, RoutedEventArgs e)
        {
            UpdateSelectAllEquipmentCheckBox();
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilter();
        }

        private void DgEquipment_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgEquipment.SelectedItem is EquipmentDTO eq)
            {
                _selectedEquipment = eq;
                TxtCode.Text = eq.EquipmentCode;
                TxtName.Text = eq.EquipmentName;
                CboCategory.SelectedValue = eq.CategoryId;
                TxtNote.Text = eq.Note ?? string.Empty;

                foreach (ComboBoxItem item in CboStatus.Items)
                {
                    if (string.Equals(item.Content?.ToString(), eq.Status, StringComparison.OrdinalIgnoreCase))
                    {
                        CboStatus.SelectedItem = item;
                        break;
                    }
                }
            }
        }

        private string GetSelectedStatus()
        {
            return (CboStatus.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Available";
        }

        private async void Add_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtCode.Text) || string.IsNullOrWhiteSpace(TxtName.Text))
            {
                MessageBox.Show("Equipment code and name are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (CboCategory.SelectedValue is not int categoryId)
            {
                MessageBox.Show("Please select a category.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                BtnAdd.IsEnabled = false;
                await _equipmentService.CreateEquipment(new EquipmentCreateDTO
                {
                    EquipmentCode = TxtCode.Text.Trim(),
                    EquipmentName = TxtName.Text.Trim(),
                    CategoryId = categoryId,
                    Status = GetSelectedStatus(),
                    Note = string.IsNullOrWhiteSpace(TxtNote.Text) ? null : TxtNote.Text.Trim()
                });
                ClearForm();
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to add equipment:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnAdd.IsEnabled = true;
            }
        }

        private async void Update_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedEquipment == null)
            {
                MessageBox.Show("Please select an equipment item to update.", "Notice", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (string.IsNullOrWhiteSpace(TxtCode.Text) || string.IsNullOrWhiteSpace(TxtName.Text))
            {
                MessageBox.Show("Equipment code and name are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (CboCategory.SelectedValue is not int categoryId)
            {
                MessageBox.Show("Please select a category.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                BtnUpdate.IsEnabled = false;
                await _equipmentService.UpdateEquipment(_selectedEquipment.EquipmentId, new EquipmentCreateDTO
                {
                    EquipmentCode = TxtCode.Text.Trim(),
                    EquipmentName = TxtName.Text.Trim(),
                    CategoryId = categoryId,
                    Status = GetSelectedStatus(),
                    Note = string.IsNullOrWhiteSpace(TxtNote.Text) ? null : TxtNote.Text.Trim()
                });
                ClearForm();
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to update equipment:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnUpdate.IsEnabled = true;
            }
        }

        private async void Delete_Click(object sender, RoutedEventArgs e)
        {
            var currentItems = DgEquipment.ItemsSource as IEnumerable<EquipmentDTO> ?? Enumerable.Empty<EquipmentDTO>();
            var selectedIds = currentItems
                .Where(x => x.IsSelected)
                .Select(x => x.EquipmentId)
                .ToList();

            if (selectedIds.Count == 0)
            {
                selectedIds = DgEquipment.SelectedItems
                    .OfType<EquipmentDTO>()
                    .Select(x => x.EquipmentId)
                    .ToList();
            }

            if (selectedIds.Count == 0)
            {
                MessageBox.Show("Please check or select at least one equipment item to delete.", "Notice", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var confirm = MessageBox.Show(
                $"Delete {selectedIds.Count} selected equipment item(s)?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes)
                return;

            try
            {
                BtnDelete.IsEnabled = false;
                await _equipmentService.DeleteEquipment(selectedIds);
                ClearForm();
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to delete equipment:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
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
            _selectedEquipment = null;
            TxtCode.Clear();
            TxtName.Clear();
            TxtNote.Clear();
            CboStatus.SelectedIndex = 0;
            if (_categories.Count > 0)
                CboCategory.SelectedIndex = 0;
            DgEquipment.SelectedItem = null;
        }
    }
}

