using EquipmentManagement.API.DTOs;
using EquipmentManagement.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EquipmentManagement.API.Controllers
{
    [ApiController]
    [Route("/api/[controller]")]
    public class BorrowerController : Controller
    {
        private readonly EquipmentDbContext _context;

        public BorrowerController(EquipmentDbContext equipmentDbContext) { 
            _context = equipmentDbContext;
        }
        
        [HttpGet]
        public async Task<IActionResult> GetBorrowers() {
            var borrowers = await _context.Borrowers.ToListAsync();
            return Ok(borrowers);
        }
        
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetBorrowerById(int id)
        {
            var borrower = await _context.Borrowers.FindAsync(id);
            if (borrower == null) return NotFound();
            return Ok(borrower);
        }

        [HttpPost]
        public async Task<IActionResult> CreateBorrower(BorrowerDTO borrowerDTO)
        {
            if (string.IsNullOrWhiteSpace(borrowerDTO.FullName))
            {
                return BadRequest("Full name is required.");
            }
            if (await _context.Borrowers.AnyAsync(b=>b.FullName.Trim().ToLower() == borrowerDTO.FullName.Trim().ToLower())) 
            { 
                return BadRequest($"{borrowerDTO.FullName} is already existed!");
            }
            Borrower borrower = new()
            {
                FullName = borrowerDTO.FullName.Trim(),
                Phone = borrowerDTO.Phone.Trim(),
                Email = borrowerDTO.Email.Trim(),
                Department = borrowerDTO.Department.Trim()
            };
            await _context.Borrowers.AddAsync(borrower);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetBorrowerById), new { id = borrower.BorrowerId }, borrower);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> EditBorrower(int id, BorrowerDTO borrowerDTO) {
            var borrower = await _context.Borrowers.FindAsync(id);
            if (borrower == null) return NotFound();
            if (string.IsNullOrWhiteSpace(borrowerDTO.FullName))
            {
                return BadRequest("Full name is required.");
            }
            var trimmedName = borrowerDTO.FullName.Trim();
            var normalizedName = trimmedName.ToLower();
            if (await _context.Borrowers.AnyAsync(b => b.BorrowerId != id && b.FullName.Trim().ToLower() == normalizedName))
            {
                return BadRequest($"{trimmedName} is already existed!");
            }
            borrower.FullName = trimmedName;
            borrower.Email = borrowerDTO.Email.Trim();
            borrower.Phone = borrowerDTO.Phone.Trim();
            borrower.Department = borrowerDTO.Department.Trim();
            await _context.SaveChangesAsync();
            return Ok(borrower);
        }

        [HttpDelete]
        public async Task<IActionResult> DeleteBorrower([FromBody] List<int> ids)
        {
            if (ids == null || ids.Count == 0)
            {
                return BadRequest("No borrower IDs provided.");
            }
            bool hasRecords = await _context.BorrowRecords.AnyAsync(r => ids.Contains(r.BorrowerId));
            if (hasRecords)
            {
                return BadRequest("Cannot delete borrowers who have existing borrow records.");
            }
            await _context.Borrowers.Where(b => ids.Contains(b.BorrowerId)).ExecuteDeleteAsync();
            return Ok();
        }
    }
}
