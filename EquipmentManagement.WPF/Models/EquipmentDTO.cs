namespace EquipmentManagement.WPF.Models
{
    public class EquipmentDTO
    {
        public int EquipmentId { get; set; }
        public string EquipmentCode { get; set; } = string.Empty;
        public string EquipmentName { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string Status { get; set; } = "Available";
        public string? Note { get; set; }
    }

    public class EquipmentCreateDTO
    {
        public string EquipmentCode { get; set; } = string.Empty;
        public string EquipmentName { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public string Status { get; set; } = "Available";
        public string? Note { get; set; }
    }
}

