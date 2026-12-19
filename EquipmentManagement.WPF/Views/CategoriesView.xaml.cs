using System.Windows;
using System.Windows.Controls;
using EquipmentManagement.WPF.Models;
using EquipmentManagement.WPF.Services;

namespace EquipmentManagement.WPF.Views
{
    public partial class CategoriesView : UserControl
    {
        private readonly CategoryAPIService _categoryService = new();
        private CategoryDTO? _selectedCategory;

        public CategoriesView()
        {
            InitializeComponent();
        }

        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadCategoriesAsync();
        }

        private async Task LoadCategoriesAsync()
        {
            try
            {
                var categories = await _categoryService.GetAllCategories();
                DgCategories.ItemsSource = categories;
                ChkSelectAllCategories.IsChecked = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load categories:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SelectAllCategories_Click(object sender, RoutedEventArgs e)
        {
            bool isChecked = ChkSelectAllCategories.IsChecked == true;
            if (DgCategories.ItemsSource is IEnumerable<CategoryDTO> currentItems)
            {
                foreach (var item in currentItems)
                    item.IsSelected = isChecked;
            }
        }

        private void CategoryCheckBox_Click(object sender, RoutedEventArgs e)
        {
            if (DgCategories.ItemsSource is IEnumerable<CategoryDTO> currentItems)
            {
                var list = currentItems.ToList();
                ChkSelectAllCategories.IsChecked = list.Count > 0 && list.All(c => c.IsSelected);
            }
            else
            {
                ChkSelectAllCategories.IsChecked = false;
            }
        }

        private void DgCategories_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgCategories.SelectedItem is CategoryDTO category)
            {
                _selectedCategory = category;
                TxtCategoryName.Text = category.CategoryName;
                TxtDescription.Text = category.Description ?? string.Empty;
            }
        }

        private async void Add_Click(object sender, RoutedEventArgs e)
        {
            var name = TxtCategoryName.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Please enter a category name.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtCategoryName.Focus();
                return;
            }

            try
            {
                BtnAdd.IsEnabled = false;
                await _categoryService.CreateCategory(new CategoryCreateDTO
                {
                    CategoryName = name,
                    Description = string.IsNullOrWhiteSpace(TxtDescription.Text) ? null : TxtDescription.Text.Trim()
                });
                ClearForm();
                await LoadCategoriesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to add category:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnAdd.IsEnabled = true;
            }
        }

        private async void Update_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedCategory == null)
            {
                MessageBox.Show("Please select a category from the table to update.", "Notice", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var name = TxtCategoryName.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Category name cannot be empty.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtCategoryName.Focus();
                return;
            }

            try
            {
                BtnUpdate.IsEnabled = false;
                await _categoryService.UpdateCategory(_selectedCategory.CategoryId, new CategoryCreateDTO
                {
                    CategoryName = name,
                    Description = string.IsNullOrWhiteSpace(TxtDescription.Text) ? null : TxtDescription.Text.Trim()
                });
                ClearForm();
                await LoadCategoriesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to update category:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnUpdate.IsEnabled = true;
            }
        }

        private async void Delete_Click(object sender, RoutedEventArgs e)
        {
            var currentItems = DgCategories.ItemsSource as IEnumerable<CategoryDTO> ?? Enumerable.Empty<CategoryDTO>();
            var selectedIds = currentItems
                .Where(c => c.IsSelected)
                .Select(c => c.CategoryId)
                .ToList();

            if (selectedIds.Count == 0)
            {
                selectedIds = DgCategories.SelectedItems
                    .OfType<CategoryDTO>()
                    .Select(c => c.CategoryId)
                    .ToList();
            }

            if (selectedIds.Count == 0)
            {
                MessageBox.Show("Please check or select at least one category to delete.", "Notice", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var confirm = MessageBox.Show(
                $"Delete {selectedIds.Count} selected category(s)?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes)
                return;

            try
            {
                BtnDelete.IsEnabled = false;
                await _categoryService.DeleteCategories(selectedIds);
                ClearForm();
                await LoadCategoriesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to delete category:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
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
            _selectedCategory = null;
            TxtCategoryName.Clear();
            TxtDescription.Clear();
            DgCategories.SelectedItem = null;
        }
    }
}

