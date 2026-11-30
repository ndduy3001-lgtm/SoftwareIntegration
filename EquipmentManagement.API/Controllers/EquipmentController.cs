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
            if (await _context.Equipment.AllAsync(e=>e.EquipmentCode==equipmentDTO.EquipmentCode))
            {
                return BadRequest("Mã thiết bị đã tồn tại");
            }
            Equipment newEquipment = new Equipment();
            newEquipment.EquipmentCode = equipmentDTO.EquipmentCode;
            newEquipment.EquipmentName = equipmentDTO.EquipmentName;
            newEquipment.CategoryId = equipmentDTO.CategoryId;
            newEquipment.Note = equipmentDTO.Note;
            await _context.Equipment.AddAsync(newEquipment);
            await _context.SaveChangesAsync();
            return CreatedAtAction(
                actionName: nameof(CreateEquipment),
                routeValues: new {id=newEquipment.EquipmentId},
                value: newEquipment
            );
        }
        [HttpPut("{id}")]
        public async Task<IActionResult> EditEquipment(int id, EquipmentDTO equipmentDTO) {
            Equipment current = await _context.Equipment.FindAsync(id);
            if (current == null) {
                return NotFound("Thiết bị không tồn tại");
            }
            current.CategoryId = equipmentDTO.CategoryId;
            current.Note = equipmentDTO.Note;
            current.EquipmentCode = equipmentDTO.EquipmentCode;
            current.EquipmentName = equipmentDTO.EquipmentName;
            current.CategoryId = equipmentDTO.CategoryId;
            await _context.SaveChangesAsync();
            return Ok();
        }
        [HttpDelete]
        public async Task<IActionResult> DeleteEquipment([FromBody] List<int> ids) {
            int delete = await _context.Equipment.Where(p => ids.Contains(p.EquipmentId)).ExecuteDeleteAsync();
            return Ok("Da xoa "+delete+" Equipment");
        }
    }
}
