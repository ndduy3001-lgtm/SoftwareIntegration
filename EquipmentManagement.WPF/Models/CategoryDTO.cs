using System;
using System.Collections.Generic;
using System.Text;

namespace EquipmentManagement.WPF.Models
{
    public class CategoryDTO
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public string? Description { get; set; }
    }

    public class CategoryCreateDTO
    {
        public string CategoryName { get; set; }
        public string? Description { get; set; }
    }
}
