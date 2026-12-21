using EquipmentManagement.API.DTOs;
using EquipmentManagement.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EquipmentManagement.API.Controllers
{
    [ApiController]
    [Route("/api/[controller]")]
    public class BorrowRecordsController : Controller
    {
        private readonly EquipmentDbContext _context;

        public BorrowRecordsController(EquipmentDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetBorrowRecords()
        {
            var borrowRecords = await _context.BorrowRecords.ToListAsync();
            return Ok(borrowRecords);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetBorrowRecordById(int id)
        {
            var borrowRecord = await _context.BorrowRecords.FindAsync(id);
            if (borrowRecord == null) return NotFound();
            return Ok(borrowRecord);
        }
        [HttpPost]
        public async Task<IActionResult> CreateBorrowRecord(BorrowRecordDTO borrowRecordDTO)
        {
            if (!await _context.Borrowers.AnyAsync(b => b.BorrowerId == borrowRecordDTO.BorrowerId))
            {
                return BadRequest("Borrower does not exist.");
            }
            if (borrowRecordDTO.BorrowDate.Date != DateTime.Now.Date)
            {
                return BadRequest("Borrow date cannot be earlier or later than today.");
            }
            if (borrowRecordDTO.ExpectedReturnDate.Date < borrowRecordDTO.BorrowDate.Date)
            {
                return BadRequest("Expected return date must be on or after borrow date.");
            }
            BorrowRecord newBorrowRecord = new BorrowRecord
            {
                BorrowDate = borrowRecordDTO.BorrowDate.Date,
                BorrowerId = borrowRecordDTO.BorrowerId,
                ExpectedReturnDate = borrowRecordDTO.ExpectedReturnDate.Date,
                Notes = borrowRecordDTO.Notes?.Trim()
            };

            await _context.BorrowRecords.AddAsync(newBorrowRecord);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                actionName: nameof(GetBorrowRecordById),
                routeValues: new { id = newBorrowRecord.BorrowRecordId },
                value: newBorrowRecord
            );
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> EditBorrowRecord(int id, BorrowRecordDTO borrowRecordDTO)
        {
            var borrowRecord = await _context.BorrowRecords.FindAsync(id);
            if (borrowRecord == null) return NotFound();
            if (!await _context.Borrowers.AnyAsync(b => b.BorrowerId == borrowRecordDTO.BorrowerId))
            {
                return BadRequest("Borrower does not exist.");
            }
            if (borrowRecordDTO.ExpectedReturnDate.Date < borrowRecordDTO.BorrowDate.Date)
            {
                return BadRequest("Expected return date must be on or after borrow date.");
            }
            bool hasEarlierActualReturn = await _context.BorrowDetails.AnyAsync(d =>
                d.BorrowRecordId == id &&
                d.ActualReturnDate.HasValue &&
                d.ActualReturnDate.Value < borrowRecordDTO.BorrowDate.Date);
            if (hasEarlierActualReturn)
            {
                return BadRequest("Borrow date cannot be later than an existing actual return date.");
            }
            borrowRecord.BorrowDate = borrowRecordDTO.BorrowDate.Date;
            borrowRecord.BorrowerId = borrowRecordDTO.BorrowerId;
            borrowRecord.ExpectedReturnDate = borrowRecordDTO.ExpectedReturnDate.Date;
            borrowRecord.Notes = borrowRecordDTO.Notes?.Trim();
            await _context.SaveChangesAsync();
            return NoContent();
        }
        [HttpDelete]
        public async Task<IActionResult> DeleteBorrowRecord([FromBody] List<int> ids)
        {
            if (ids == null || ids.Count == 0)
            {
                return BadRequest("No borrow record IDs provided.");
            }
            bool hasDetails = await _context.BorrowDetails.AnyAsync(d => ids.Contains(d.BorrowRecordId));
            if (hasDetails)
            {
                return BadRequest("Cannot delete borrow records that still have borrow details.");
            }
            int deleted = await _context.BorrowRecords.Where(b => ids.Contains(b.BorrowRecordId)).ExecuteDeleteAsync();
            return Ok(deleted);
        }
    }
}
