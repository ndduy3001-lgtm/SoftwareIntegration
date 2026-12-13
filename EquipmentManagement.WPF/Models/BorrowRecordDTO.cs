namespace EquipmentManagement.WPF.Models
{
    public class BorrowRecordDTO
    {
        public int BorrowRecordId { get; set; }
        public int BorrowerId { get; set; }
        public string BorrowerName { get; set; } = string.Empty;
        public DateTime BorrowDate { get; set; }
        public DateTime ExpectedReturnDate { get; set; }
        public string? Notes { get; set; }
    }

    public class BorrowRecordCreateDTO
    {
        public int BorrowerId { get; set; }
        public DateTime BorrowDate { get; set; }
        public DateTime ExpectedReturnDate { get; set; }
        public string? Notes { get; set; }
    }
}

