using System.Text.Json.Serialization;
using EquipmentManagement.API.Models;

namespace EquipmentManagement.API.DTOs
{
    public class BorrowDetailDTO
    {
        public int BorrowRecordId { get; set; }
        public int EquipmentId { get; set; }
        public DateTime? ActualReturnDate { get; set; }
        public string ReturnCondition { get; set; } = string.Empty;

        [JsonIgnore]
        public BorrowRecord? BorrowRecord { get; set; }
        [JsonIgnore]
        public Equipment? Equipment { get; set; }
    }
}
