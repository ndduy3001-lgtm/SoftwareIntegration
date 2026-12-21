using System.Net.Mail;
using System.Text.RegularExpressions;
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
        
        private static readonly Regex PhoneRegex = new(@"^[0-9+\-\s()]{7,20}$", RegexOptions.Compiled);

        private static string? ValidateBorrowerFields(BorrowerDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.FullName))
                return "Full name is required.";
            if (string.IsNullOrWhiteSpace(dto.Email))
                return "Email is required.";
            if (string.IsNullOrWhiteSpace(dto.Phone))
                return "Phone is required.";
            if (string.IsNullOrWhiteSpace(dto.Department))
                return "Department is required.";

            var trimmedEmail = dto.Email.Trim();
            if (!MailAddress.TryCreate(trimmedEmail, out var mail) || mail.Address != trimmedEmail || !trimmedEmail.Contains('.'))
                return "Invalid email format.";

            var trimmedPhone = dto.Phone.Trim();
            if (!PhoneRegex.IsMatch(trimmedPhone))
                return "Invalid phone format.";

            return null;
        }

        [HttpGet]
        public async Task<IActionResult> GetBorrowers([FromQuery] string? search = null) {
            var query = _context.Borrowers.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(b => b.FullName.ToLower().Contains(term));
            }
            var borrowers = await query.ToListAsync();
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
            var validationError = ValidateBorrowerFields(borrowerDTO);
            if (validationError != null)
            {
                return BadRequest(validationError);
            }
            var trimmedName = borrowerDTO.FullName.Trim();
            var normalizedName = trimmedName.ToLower();
            if (await _context.Borrowers.AnyAsync(b => b.FullName.Trim().ToLower() == normalizedName))
            {
                return BadRequest($"{trimmedName} is already existed!");
            }
            Borrower borrower = new()
            {
                FullName = trimmedName,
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
            var validationError = ValidateBorrowerFields(borrowerDTO);
            if (validationError != null)
            {
                return BadRequest(validationError);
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
            int deleted = await _context.Borrowers.Where(b => ids.Contains(b.BorrowerId)).ExecuteDeleteAsync();
            return Ok(deleted);
        }
    }
}
