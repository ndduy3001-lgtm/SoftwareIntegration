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
                return BadRequest("Equipment code and name cannot be empty.");
            }
            if (await _context.Equipment.AnyAsync(e => e.EquipmentCode == equipmentDTO.EquipmentCode.Trim()))
            {
                return BadRequest($"Equipment code {equipmentDTO.EquipmentCode} is already existed.");
            }
            if (!await _context.Categories.AnyAsync(c => c.CategoryId == equipmentDTO.CategoryId))
            {
                return BadRequest("Category not found.");
            }
            if (await _context.Equipment.AnyAsync(e=>e.EquipmentName.Trim().ToLower().Equals(equipmentDTO.EquipmentName.Trim().ToLower())))
            {
                return BadRequest($"{equipmentDTO.EquipmentName} is already existed.");
            }
            var allowedStatuses = new[] { "Available", "Borrowed", "Maintenance" };
            var status = string.IsNullOrWhiteSpace(equipmentDTO.Status) ? "Available" : equipmentDTO.Status.Trim();
            if (!allowedStatuses.Contains(status))
            {
                return BadRequest("Invalid status (Available, Borrowed, Maintenance).");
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
                return NotFound("Equipment not found");
            }
            var code = equipmentDTO.EquipmentCode.Trim();
            if (await _context.Equipment.AnyAsync(e => e.EquipmentId != id && e.EquipmentCode == code))
            {
                return BadRequest($"Equipment code {equipmentDTO.EquipmentCode} is already existed.");
            }
            if (!await _context.Categories.AnyAsync(c => c.CategoryId == equipmentDTO.CategoryId))
            {
                return BadRequest("Category not found.");
            }
            if (await _context.Equipment.AnyAsync(e => e.EquipmentName.Trim().ToLower().Equals(equipmentDTO.EquipmentName.Trim().ToLower())))
            {
                return BadRequest($"{equipmentDTO.EquipmentName} is already existed.");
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
                    return BadRequest("Invalid status (Available, Borrowed, Maintenance).");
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
                return BadRequest("Equipment is not selected.");
            }
            bool hasDetails = await _context.BorrowDetails.AnyAsync(d => ids.Contains(d.EquipmentId));
            if (hasDetails)
            {
                return BadRequest("Cannot remove equipments that are in borrow record.");
            }
            int delete = await _context.Equipment.Where(p => ids.Contains(p.EquipmentId)).ExecuteDeleteAsync();
            return Ok(delete);
        }
    }
}
