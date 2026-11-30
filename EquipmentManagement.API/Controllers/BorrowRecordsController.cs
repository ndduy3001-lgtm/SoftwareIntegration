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
            BorrowRecord newBorrowRecord = new BorrowRecord
            {
                BorrowDate = borrowRecordDTO.BorrowDate,
                BorrowerId = borrowRecordDTO.BorrowerId,
                ExpectedReturnDate = borrowRecordDTO.ExpectedReturnDate,
                Notes = borrowRecordDTO.Notes
            };

            await _context.BorrowRecords.AddAsync(newBorrowRecord);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                actionName: nameof(CreateBorrowRecord),
                routeValues: new { id = newBorrowRecord.BorrowRecordId },
                value: newBorrowRecord
            );
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> EditBorrowRecord(int id, BorrowRecordDTO borrowRecordDTO)
        {
            var borrowRecord = await _context.BorrowRecords.FindAsync(id);
            if (borrowRecord == null) return NotFound();
            borrowRecord.BorrowDate = borrowRecordDTO.BorrowDate;
            borrowRecord.BorrowerId = borrowRecordDTO.BorrowerId;
            borrowRecord.ExpectedReturnDate = borrowRecordDTO.ExpectedReturnDate;
            borrowRecord.Notes = borrowRecordDTO.Notes;
            return NoContent();
        }
        [HttpDelete]
        public async Task<IActionResult> DeleteBorrowRecord([FromBody] List<int> ids)
        {
            int deleted = await _context.BorrowRecords.Where(b => ids.Contains(b.BorrowRecordId)).ExecuteDeleteAsync();
            return Ok(deleted);
        }
    }
}
