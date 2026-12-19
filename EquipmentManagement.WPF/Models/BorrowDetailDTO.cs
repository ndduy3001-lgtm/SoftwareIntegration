using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace EquipmentManagement.WPF.Models
{
    public class BorrowDetailDTO : INotifyPropertyChanged
    {
        private bool _isSelected;

        [JsonIgnore]
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged();
                }
            }
        }

        public int BorrowDetailId { get; set; }
        public int BorrowRecordId { get; set; }
        public int EquipmentId { get; set; }
        public string EquipmentCode { get; set; } = string.Empty;
        public string EquipmentName { get; set; } = string.Empty;
        public string BorrowerName { get; set; } = string.Empty;
        public DateTime? ActualReturnDate { get; set; }
        public string ReturnCondition { get; set; } = string.Empty;
        public string StatusLabel => ActualReturnDate.HasValue ? "Returned" : "Borrowed";

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class BorrowDetailCreateDTO
    {
        public int BorrowRecordId { get; set; }
        public int EquipmentId { get; set; }
        public DateTime? ActualReturnDate { get; set; }
        public string ReturnCondition { get; set; } = string.Empty;
    }
}

