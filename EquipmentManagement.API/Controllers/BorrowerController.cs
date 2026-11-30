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
            Borrower borrower = new();
            borrower.FullName = borrowerDTO.FullName;
            borrower.Phone = borrowerDTO.Phone;
            borrower.Email= borrowerDTO.Email;
            borrower.Department= borrowerDTO.Department;
            await _context.Borrowers.AddAsync(borrower);
            await _context.SaveChangesAsync();
            return Created();
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> EditBorrower(int id, BorrowerDTO borrowerDTO) {
            var borrower = await _context.Borrowers.FindAsync(id);
            if (borrower == null) return NotFound();
            borrower.FullName= borrowerDTO.FullName;
            borrower.Email = borrowerDTO.Email;
            borrower.Phone= borrowerDTO.Phone;
            borrower.Department = borrowerDTO.Department;
            await _context.SaveChangesAsync();
            return Ok(borrower);
        }

        [HttpDelete]
        public async Task<IActionResult> DeleteBorrower([FromBody] List<int> ids)
        {
            await _context.Borrowers.Where(b => ids.Contains(b.BorrowerId)).ExecuteDeleteAsync();
            return Ok();
        }
    }
}
