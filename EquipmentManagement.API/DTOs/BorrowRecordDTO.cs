namespace EquipmentManagement.API.DTOs
{
    public class BorrowRecordDTO
    {
        public int BorrowerId { get; set; }
        public DateTime BorrowDate { get; set; }
        public DateTime ExpectedReturnDate { get; set; }
        public string? Notes { get; set; }
    }
}
