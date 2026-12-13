using EquipmentManagement.API.Models;
using System.ComponentModel.DataAnnotations;

namespace EquipmentManagement.API.DTOs
{
    public class EquipmentDTO
    {
        public string EquipmentCode { get; set; } = string.Empty;
        public string EquipmentName { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public string Status { get; set; } = "Available";
        public string? Note { get; set; }
    }
}
