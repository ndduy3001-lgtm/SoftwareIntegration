using System.Windows;
using System.Windows.Controls;
using EquipmentManagement.WPF.Models;
using EquipmentManagement.WPF.Services;

namespace EquipmentManagement.WPF.Views
{
    public partial class BorrowingView : UserControl
    {
        private readonly BorrowRecordAPIService _recordService = new();
        private readonly BorrowDetailAPIService _detailService = new();
        private readonly BorrowerAPIService _borrowerService = new();
        private readonly EquipmentAPIService _equipmentService = new();

        private List<BorrowerDTO> _borrowers = new();
        private List<EquipmentDTO> _equipments = new();
        private List<BorrowRecordDTO> _records = new();
        private List<BorrowDetailDTO> _details = new();

        private BorrowRecordDTO? _selectedRecord;
        private BorrowDetailDTO? _selectedDetail;

        private sealed class EquipmentOption
        {
            public int EquipmentId { get; set; }
            public string DisplayLabel { get; set; } = string.Empty;
        }

        public BorrowingView()
        {
            InitializeComponent();
            DpBorrowDate.SelectedDate = DateTime.Today;
            DpExpectedReturnDate.SelectedDate = DateTime.Today.AddDays(7);
        }

        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadAllAsync();
        }

        private async Task LoadAllAsync(int? reselectRecordId = null)
        {
            try
            {
                _borrowers = await _borrowerService.GetAllBorrowers();
                _equipments = await _equipmentService.GetAllEquipment();
                _records = await _recordService.GetAllBorrowRecords();
                _details = await _detailService.GetAllBorrowDetails();

                var borrowerMap = _borrowers.ToDictionary(b => b.BorrowerId, b => b.FullName);
                var equipmentMap = _equipments.ToDictionary(e => e.EquipmentId);

                foreach (var rec in _records)
                {
                    rec.BorrowerName = borrowerMap.TryGetValue(rec.BorrowerId, out var name)
                        ? name
                        : $"Borrower #{rec.BorrowerId}";
                }

                foreach (var det in _details)
                {
                    if (equipmentMap.TryGetValue(det.EquipmentId, out var eq))
                    {
                        det.EquipmentCode = eq.EquipmentCode;
                        det.EquipmentName = eq.EquipmentName;
                    }
                    else
                    {
                        det.EquipmentCode = $"#{det.EquipmentId}";
                    }
                }

                foreach (var rec in _records)
                {
                    var activeEquipmentNames = _details
                        .Where(d => d.BorrowRecordId == rec.BorrowRecordId
                                    && !d.ActualReturnDate.HasValue
                                    && !string.IsNullOrWhiteSpace(d.EquipmentName))
                        .Select(d => d.EquipmentName)
                        .ToList();
                    rec.BorrowedEquipments = string.Join(", ", activeEquipmentNames);
                }

                CboBorrower.ItemsSource = _borrowers;
                if (_borrowers.Count > 0 && CboBorrower.SelectedValue == null)
                    CboBorrower.SelectedIndex = 0;

                CboEquipment.ItemsSource = _equipments.Select(e => new EquipmentOption
                {
                    EquipmentId = e.EquipmentId,
                    DisplayLabel = $"{e.EquipmentCode} - {e.EquipmentName} ({e.Status})"
                }).ToList();

                DgBorrowRecords.ItemsSource = _records;
                ChkSelectAllRecords.IsChecked = false;

                if (reselectRecordId.HasValue)
                {
                    var match = _records.FirstOrDefault(r => r.BorrowRecordId == reselectRecordId.Value);
                    if (match != null)
                        DgBorrowRecords.SelectedItem = match;
                }
                else if (_records.Count > 0 && _selectedRecord == null)
                {
                    DgBorrowRecords.SelectedIndex = 0;
                }

                RefreshDetailsGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load borrowing data:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshDetailsGrid()
        {
            if (_selectedRecord == null)
            {
                TxtDetailsHeader.Text = "Borrowed Equipment Items (Select a record above)";
                DgBorrowDetails.ItemsSource = null;
                ChkSelectAllDetails.IsChecked = false;
                return;
            }

            TxtDetailsHeader.Text = $"Borrowed Equipment Items — Record #{_selectedRecord.BorrowRecordId} ({_selectedRecord.BorrowerName})";
            var recordDetails = _details
                .Where(d => d.BorrowRecordId == _selectedRecord.BorrowRecordId)
                .ToList();
            foreach (var det in recordDetails)
                det.IsSelected = false;
            DgBorrowDetails.ItemsSource = recordDetails;
            ChkSelectAllDetails.IsChecked = false;
        }

        private void DgBorrowRecords_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgBorrowRecords.SelectedItem is BorrowRecordDTO rec)
            {
                _selectedRecord = rec;
                CboBorrower.SelectedValue = rec.BorrowerId;
                DpBorrowDate.SelectedDate = rec.BorrowDate;
                DpExpectedReturnDate.SelectedDate = rec.ExpectedReturnDate;
                TxtNotes.Text = rec.Notes ?? string.Empty;
                ClearDetailForm();
                RefreshDetailsGrid();
            }
        }

        private void DgBorrowDetails_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgBorrowDetails.SelectedItem is BorrowDetailDTO det)
            {
                _selectedDetail = det;
                CboEquipment.SelectedValue = det.EquipmentId;
                DpActualReturnDate.SelectedDate = det.ActualReturnDate;
                SetSelectedReturnCondition(det.ReturnCondition);
            }
        }

        private string GetSelectedReturnCondition()
        {
            return (CboReturnCondition.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? string.Empty;
        }

        private void SetSelectedReturnCondition(string? condition)
        {
            if (string.IsNullOrWhiteSpace(condition))
            {
                CboReturnCondition.SelectedItem = null;
                return;
            }

            foreach (var item in CboReturnCondition.Items.OfType<ComboBoxItem>())
            {
                if (string.Equals(item.Content?.ToString(), condition.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    CboReturnCondition.SelectedItem = item;
                    return;
                }
            }

            CboReturnCondition.SelectedItem = null;
        }

        private async void AddRecord_Click(object sender, RoutedEventArgs e)
        {
            if (CboBorrower.SelectedValue is not int borrowerId)
            {
                MessageBox.Show("Please select a borrower.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var borrowDate = DpBorrowDate.SelectedDate ?? DateTime.Today;
            var expectedDate = DpExpectedReturnDate.SelectedDate ?? DateTime.Today.AddDays(7);
            if (expectedDate.Date < borrowDate.Date)
            {
                MessageBox.Show("Expected return date must be on or after borrow date.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                BtnAddRecord.IsEnabled = false;
                var created = await _recordService.CreateBorrowRecord(new BorrowRecordCreateDTO
                {
                    BorrowerId = borrowerId,
                    BorrowDate = borrowDate,
                    ExpectedReturnDate = expectedDate,
                    Notes = string.IsNullOrWhiteSpace(TxtNotes.Text) ? null : TxtNotes.Text.Trim()
                });
                ClearRecordForm();
                await LoadAllAsync(created?.BorrowRecordId);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to create borrow record:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnAddRecord.IsEnabled = true;
            }
        }

        private async void UpdateRecord_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRecord == null)
            {
                MessageBox.Show("Please select a borrow record to update.", "Notice", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (CboBorrower.SelectedValue is not int borrowerId)
            {
                MessageBox.Show("Please select a borrower.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var borrowDate = DpBorrowDate.SelectedDate ?? DateTime.Today;
            var expectedDate = DpExpectedReturnDate.SelectedDate ?? DateTime.Today.AddDays(7);
            if (expectedDate.Date < borrowDate.Date)
            {
                MessageBox.Show("Expected return date must be on or after borrow date.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                BtnUpdateRecord.IsEnabled = false;
                var recId = _selectedRecord.BorrowRecordId;
                await _recordService.UpdateBorrowRecord(recId, new BorrowRecordCreateDTO
                {
                    BorrowerId = borrowerId,
                    BorrowDate = borrowDate,
                    ExpectedReturnDate = expectedDate,
                    Notes = string.IsNullOrWhiteSpace(TxtNotes.Text) ? null : TxtNotes.Text.Trim()
                });
                await LoadAllAsync(recId);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to update borrow record:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnUpdateRecord.IsEnabled = true;
            }
        }

        private void SelectAllRecords_Click(object sender, RoutedEventArgs e)
        {
            bool isChecked = ChkSelectAllRecords.IsChecked == true;
            foreach (var rec in _records)
                rec.IsSelected = isChecked;
        }

        private void RecordCheckBox_Click(object sender, RoutedEventArgs e)
        {
            ChkSelectAllRecords.IsChecked = _records.Count > 0 && _records.All(r => r.IsSelected);
        }

        private void SelectAllDetails_Click(object sender, RoutedEventArgs e)
        {
            bool isChecked = ChkSelectAllDetails.IsChecked == true;
            if (DgBorrowDetails.ItemsSource is IEnumerable<BorrowDetailDTO> currentDetails)
            {
                foreach (var det in currentDetails)
                    det.IsSelected = isChecked;
            }
        }

        private void DetailCheckBox_Click(object sender, RoutedEventArgs e)
        {
            if (DgBorrowDetails.ItemsSource is IEnumerable<BorrowDetailDTO> currentDetails)
            {
                var list = currentDetails.ToList();
                ChkSelectAllDetails.IsChecked = list.Count > 0 && list.All(d => d.IsSelected);
            }
            else
            {
                ChkSelectAllDetails.IsChecked = false;
            }
        }

        private async void DeleteRecord_Click(object sender, RoutedEventArgs e)
        {
            var selectedIds = _records
                .Where(r => r.IsSelected)
                .Select(r => r.BorrowRecordId)
                .ToList();

            if (selectedIds.Count == 0)
            {
                selectedIds = DgBorrowRecords.SelectedItems
                    .OfType<BorrowRecordDTO>()
                    .Select(r => r.BorrowRecordId)
                    .ToList();
            }

            if (selectedIds.Count == 0)
            {
                MessageBox.Show("Please check or select at least one borrow record to delete.", "Notice", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (MessageBox.Show($"Delete {selectedIds.Count} selected borrow record(s)?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                BtnDeleteRecord.IsEnabled = false;
                await _recordService.DeleteBorrowRecords(selectedIds);
                ClearRecordForm();
                await LoadAllAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to delete borrow record:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnDeleteRecord.IsEnabled = true;
            }
        }

        private void ClearRecord_Click(object sender, RoutedEventArgs e)
        {
            ClearRecordForm();
        }

        private void ClearRecordForm()
        {
            _selectedRecord = null;
            DpBorrowDate.SelectedDate = DateTime.Today;
            DpExpectedReturnDate.SelectedDate = DateTime.Today.AddDays(7);
            TxtNotes.Clear();
            DgBorrowRecords.SelectedItem = null;
            ClearDetailForm();
            RefreshDetailsGrid();
        }

        private void ClearDetailForm()
        {
            _selectedDetail = null;
            CboEquipment.SelectedItem = null;
            DpActualReturnDate.SelectedDate = null;
            CboReturnCondition.SelectedItem = null;
            DgBorrowDetails.SelectedItem = null;
        }

        private async void AddDetail_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRecord == null)
            {
                MessageBox.Show("Please select a borrow record first.", "Notice", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (CboEquipment.SelectedValue is not int equipmentId)
            {
                MessageBox.Show("Please select an equipment item.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                BtnAddDetail.IsEnabled = false;
                var recId = _selectedRecord.BorrowRecordId;
                var selectedCondition = GetSelectedReturnCondition();
                await _detailService.CreateBorrowDetail(new BorrowDetailCreateDTO
                {
                    BorrowRecordId = recId,
                    EquipmentId = equipmentId,
                    ActualReturnDate = DpActualReturnDate.SelectedDate,
                    ReturnCondition = string.IsNullOrWhiteSpace(selectedCondition) ? "Borrowed" : selectedCondition
                });
                ClearDetailForm();
                await LoadAllAsync(recId);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to add equipment item:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnAddDetail.IsEnabled = true;
            }
        }

        private async void MarkReturned_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedDetail == null || _selectedRecord == null)
            {
                MessageBox.Show("Please select an item from the Borrowed Equipment table.", "Notice", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                BtnMarkReturned.IsEnabled = false;
                var recId = _selectedRecord.BorrowRecordId;
                var selectedCondition = GetSelectedReturnCondition();
                var condition = string.IsNullOrWhiteSpace(selectedCondition) || selectedCondition == "Borrowed"
                    ? "Available"
                    : selectedCondition;

                await _detailService.UpdateBorrowDetail(_selectedDetail.BorrowDetailId, new BorrowDetailCreateDTO
                {
                    BorrowRecordId = _selectedDetail.BorrowRecordId,
                    EquipmentId = _selectedDetail.EquipmentId,
                    ActualReturnDate = DpActualReturnDate.SelectedDate ?? DateTime.Today,
                    ReturnCondition = condition
                });
                ClearDetailForm();
                await LoadAllAsync(recId);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to mark item returned:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnMarkReturned.IsEnabled = true;
            }
        }

        private async void UpdateDetail_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedDetail == null || _selectedRecord == null)
            {
                MessageBox.Show("Please select an item from the Borrowed Equipment table.", "Notice", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                BtnUpdateDetail.IsEnabled = false;
                var recId = _selectedRecord.BorrowRecordId;
                await _detailService.UpdateBorrowDetail(_selectedDetail.BorrowDetailId, new BorrowDetailCreateDTO
                {
                    BorrowRecordId = _selectedDetail.BorrowRecordId,
                    EquipmentId = _selectedDetail.EquipmentId,
                    ActualReturnDate = DpActualReturnDate.SelectedDate,
                    ReturnCondition = GetSelectedReturnCondition()
                });
                ClearDetailForm();
                await LoadAllAsync(recId);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to update item:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnUpdateDetail.IsEnabled = true;
            }
        }

        private async void DeleteDetail_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRecord == null) return;
            var currentDetails = DgBorrowDetails.ItemsSource as IEnumerable<BorrowDetailDTO> ?? Enumerable.Empty<BorrowDetailDTO>();
            var selectedIds = currentDetails
                .Where(d => d.IsSelected)
                .Select(d => d.BorrowDetailId)
                .ToList();

            if (selectedIds.Count == 0)
            {
                selectedIds = DgBorrowDetails.SelectedItems
                    .OfType<BorrowDetailDTO>()
                    .Select(d => d.BorrowDetailId)
                    .ToList();
            }

            if (selectedIds.Count == 0)
            {
                MessageBox.Show("Please check or select at least one item to delete.", "Notice", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (MessageBox.Show($"Delete {selectedIds.Count} selected item(s)?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                BtnDeleteDetail.IsEnabled = false;
                var recId = _selectedRecord.BorrowRecordId;
                await _detailService.DeleteBorrowDetails(selectedIds);
                ClearDetailForm();
                await LoadAllAsync(recId);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to delete item:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnDeleteDetail.IsEnabled = true;
            }
        }
    }
}

