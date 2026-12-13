namespace EquipmentManagement.WPF.Models
{
    public class BorrowDetailDTO
    {
        public int BorrowDetailId { get; set; }
        public int BorrowRecordId { get; set; }
        public int EquipmentId { get; set; }
        public string EquipmentCode { get; set; } = string.Empty;
        public string EquipmentName { get; set; } = string.Empty;
        public string BorrowerName { get; set; } = string.Empty;
        public DateTime? ActualReturnDate { get; set; }
        public string ReturnCondition { get; set; } = string.Empty;
        public string StatusLabel => ActualReturnDate.HasValue ? "Returned" : "Borrowed";
    }

    public class BorrowDetailCreateDTO
    {
        public int BorrowRecordId { get; set; }
        public int EquipmentId { get; set; }
        public DateTime? ActualReturnDate { get; set; }
        public string ReturnCondition { get; set; } = string.Empty;
    }
}

