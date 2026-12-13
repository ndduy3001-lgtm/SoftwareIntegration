using EquipmentManagement.API.Models;
using EquipmentManagement.API.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EquipmentManagement.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EquipmentController : Controller
    {
        private readonly EquipmentDbContext _context;
        public EquipmentController(EquipmentDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<IActionResult> GetEquipment() {
            var equipments = await _context.Equipment.ToListAsync();
            return Ok(equipments);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetEquipmentById(int id) {
            var equipment = await _context.Equipment.FindAsync(id);
            if (equipment == null) return NotFound();
            return Ok(equipment);
        }

        [HttpPost]
        public async Task<IActionResult> CreateEquipment(EquipmentDTO equipmentDTO)
        {
            if (string.IsNullOrWhiteSpace(equipmentDTO.EquipmentCode) || string.IsNullOrWhiteSpace(equipmentDTO.EquipmentName))
            {
                return BadRequest("Mã thiết bị và tên thiết bị không được để trống.");
            }
            if (await _context.Equipment.AnyAsync(e => e.EquipmentCode == equipmentDTO.EquipmentCode.Trim()))
            {
                return BadRequest("Mã thiết bị đã tồn tại");
            }
            if (!await _context.Categories.AnyAsync(c => c.CategoryId == equipmentDTO.CategoryId))
            {
                return BadRequest("Danh mục không tồn tại.");
            }
            var allowedStatuses = new[] { "Available", "Borrowed", "Maintenance" };
            var status = string.IsNullOrWhiteSpace(equipmentDTO.Status) ? "Available" : equipmentDTO.Status.Trim();
            if (!allowedStatuses.Contains(status))
            {
                return BadRequest("Trạng thái không hợp lệ (Available, Borrowed, Maintenance).");
            }
            Equipment newEquipment = new Equipment
            {
                EquipmentCode = equipmentDTO.EquipmentCode.Trim(),
                EquipmentName = equipmentDTO.EquipmentName.Trim(),
                CategoryId = equipmentDTO.CategoryId,
                Status = status,
                Note = equipmentDTO.Note?.Trim()
            };
            await _context.Equipment.AddAsync(newEquipment);
            await _context.SaveChangesAsync();
            return CreatedAtAction(
                actionName: nameof(GetEquipmentById),
                routeValues: new { id = newEquipment.EquipmentId },
                value: newEquipment
            );
        }
        [HttpPut("{id}")]
        public async Task<IActionResult> EditEquipment(int id, EquipmentDTO equipmentDTO) {
            Equipment? current = await _context.Equipment.FindAsync(id);
            if (current == null) {
                return NotFound("Thiết bị không tồn tại");
            }
            var code = equipmentDTO.EquipmentCode.Trim();
            if (await _context.Equipment.AnyAsync(e => e.EquipmentId != id && e.EquipmentCode == code))
            {
                return BadRequest("Mã thiết bị đã tồn tại");
            }
            if (!await _context.Categories.AnyAsync(c => c.CategoryId == equipmentDTO.CategoryId))
            {
                return BadRequest("Danh mục không tồn tại.");
            }
            current.CategoryId = equipmentDTO.CategoryId;
            current.Note = equipmentDTO.Note?.Trim();
            current.EquipmentCode = code;
            current.EquipmentName = equipmentDTO.EquipmentName.Trim();
            if (!string.IsNullOrWhiteSpace(equipmentDTO.Status))
            {
                var allowedStatuses = new[] { "Available", "Borrowed", "Maintenance" };
                if (!allowedStatuses.Contains(equipmentDTO.Status.Trim()))
                {
                    return BadRequest("Trạng thái không hợp lệ (Available, Borrowed, Maintenance).");
                }
                current.Status = equipmentDTO.Status.Trim();
            }
            await _context.SaveChangesAsync();
            return Ok(current);
        }
        [HttpDelete]
        public async Task<IActionResult> DeleteEquipment([FromBody] List<int> ids) {
            if (ids == null || ids.Count == 0)
            {
                return BadRequest("Chưa chọn thiết bị cần xóa.");
            }
            bool hasDetails = await _context.BorrowDetails.AnyAsync(d => ids.Contains(d.EquipmentId));
            if (hasDetails)
            {
                return BadRequest("Không thể xóa thiết bị đang có lịch sử mượn trả.");
            }
            int delete = await _context.Equipment.Where(p => ids.Contains(p.EquipmentId)).ExecuteDeleteAsync();
            return Ok("Da xoa "+delete+" Equipment");
        }
    }
}
