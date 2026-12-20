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
        public async Task<IActionResult> GetEquipment(
            [FromQuery] string? search = null,
            [FromQuery] int? categoryId = null,
            [FromQuery] string? status = null,
            [FromQuery] int? page = null,
            [FromQuery] int? pageSize = null)
        {
            var query = _context.Equipment.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(e =>
                    e.EquipmentCode.ToLower().Contains(term) ||
                    e.EquipmentName.ToLower().Contains(term));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(e => e.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                var normalizedStatus = status.Trim().ToLower();
                query = query.Where(e => e.Status.ToLower() == normalizedStatus);
            }

            if (page.HasValue && pageSize.HasValue && page.Value > 0 && pageSize.Value > 0)
            {
                query = query
                    .OrderBy(e => e.EquipmentId)
                    .Skip((page.Value - 1) * pageSize.Value)
                    .Take(pageSize.Value);
            }

            var equipments = await query.ToListAsync();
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
            var trimmedCode = equipmentDTO.EquipmentCode.Trim();
            var normalizedCode = trimmedCode.ToLower();
            var trimmedName = equipmentDTO.EquipmentName.Trim();
            var normalizedName = trimmedName.ToLower();

            if (await _context.Equipment.AnyAsync(e => e.EquipmentCode.Trim().ToLower() == normalizedCode))
            {
                return BadRequest($"Equipment code {trimmedCode} is already existed.");
            }
            if (!await _context.Categories.AnyAsync(c => c.CategoryId == equipmentDTO.CategoryId))
            {
                return BadRequest("Category not found.");
            }
            if (await _context.Equipment.AnyAsync(e => e.EquipmentName.Trim().ToLower() == normalizedName))
            {
                return BadRequest($"{trimmedName} is already existed.");
            }
            var allowedStatuses = new[] { "Available", "Maintenance" };
            var status = string.IsNullOrWhiteSpace(equipmentDTO.Status) ? "Available" : equipmentDTO.Status.Trim();
            if (status == "Borrowed")
            {
                return BadRequest("Equipment cannot be created directly with status 'Borrowed'. Use the borrowing workflow instead.");
            }
            if (!allowedStatuses.Contains(status))
            {
                return BadRequest("Invalid status (Available, Borrowed, Maintenance).");
            }
            Equipment newEquipment = new Equipment
            {
                EquipmentCode = trimmedCode,
                EquipmentName = trimmedName,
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
            if (string.IsNullOrWhiteSpace(equipmentDTO.EquipmentCode) || string.IsNullOrWhiteSpace(equipmentDTO.EquipmentName))
            {
                return BadRequest("Equipment code and name cannot be empty.");
            }
            var trimmedCode = equipmentDTO.EquipmentCode.Trim();
            var normalizedCode = trimmedCode.ToLower();
            var trimmedName = equipmentDTO.EquipmentName.Trim();
            var normalizedName = trimmedName.ToLower();

            if (await _context.Equipment.AnyAsync(e => e.EquipmentId != id && e.EquipmentCode.Trim().ToLower() == normalizedCode))
            {
                return BadRequest($"Equipment code {trimmedCode} is already existed.");
            }
            if (!await _context.Categories.AnyAsync(c => c.CategoryId == equipmentDTO.CategoryId))
            {
                return BadRequest("Category not found.");
            }
            if (await _context.Equipment.AnyAsync(e => e.EquipmentId != id && e.EquipmentName.Trim().ToLower() == normalizedName))
            {
                return BadRequest($"{trimmedName} is already existed.");
            }
            if (!string.IsNullOrWhiteSpace(equipmentDTO.Status))
            {
                var targetStatus = equipmentDTO.Status.Trim();
                var allowedStatuses = new[] { "Available", "Borrowed", "Maintenance" };
                if (!allowedStatuses.Contains(targetStatus))
                {
                    return BadRequest("Invalid status (Available, Borrowed, Maintenance).");
                }

                bool hasActiveBorrow = await _context.BorrowDetails
                    .AnyAsync(d => d.EquipmentId == id && d.ActualReturnDate == null);

                if (hasActiveBorrow && targetStatus != "Borrowed")
                {
                    return BadRequest("Cannot change equipment status while it has an active borrow record.");
                }
                if (!hasActiveBorrow && targetStatus == "Borrowed")
                {
                    return BadRequest("Cannot manually set status to 'Borrowed' without an active borrow record.");
                }

                current.Status = targetStatus;
            }
            current.CategoryId = equipmentDTO.CategoryId;
            current.Note = equipmentDTO.Note?.Trim();
            current.EquipmentCode = trimmedCode;
            current.EquipmentName = trimmedName;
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
