using EquipmentManagement.API.DTOs;
using EquipmentManagement.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EquipmentManagement.API.Controllers
{
    [ApiController]
    [Route("/api/[controller]")]
    public class BorrowDetailController : Controller
    {
        private readonly EquipmentDbContext _context;

        public BorrowDetailController(EquipmentDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetBorrowDetails() { 
            var borrowDetails = await _context.BorrowDetails.ToListAsync();
            return Ok(borrowDetails);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetBorrowDetailById(int id) { 
            var borrowDetail = await _context.BorrowDetails.FindAsync(id);
            if (borrowDetail == null) return NotFound();
            return Ok(borrowDetail);
        }
        [HttpPost]
        public async Task<IActionResult> CreateBorrowDetail(BorrowDetailDTO borrowDetailDTO)
        {
            BorrowDetail newBorrowDetail = new BorrowDetail
            {
                BorrowRecordId = borrowDetailDTO.BorrowRecordId,
                EquipmentId = borrowDetailDTO.EquipmentId,
                ActualReturnDate = borrowDetailDTO.ActualReturnDate,
                Equipment = borrowDetailDTO.Equipment,
                ReturnCondition = borrowDetailDTO.ReturnCondition,
            };

            await _context.BorrowDetails.AddAsync(newBorrowDetail);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                actionName: nameof(CreateBorrowDetail),
                routeValues: new { id = newBorrowDetail.BorrowDetailId },
                value: newBorrowDetail
            );
        }
        [HttpPut("{id:int}")]
        public async Task<IActionResult> EditBorrowDetail(int id, BorrowDetailDTO borrowDetailDTO) {
            var borrowDetail = await _context.BorrowDetails.FindAsync(id);
            if (borrowDetail == null) return NotFound();
            borrowDetail.Equipment = borrowDetailDTO.Equipment;
            borrowDetail.BorrowRecord = borrowDetailDTO.BorrowRecord;
            borrowDetail.ActualReturnDate = borrowDetailDTO.ActualReturnDate;
            borrowDetail.ReturnCondition = borrowDetailDTO.ReturnCondition;
            return NoContent();
        }
        [HttpDelete]
        public async Task<IActionResult> DeleteBorrowDetail([FromBody] List<int> ids)
        {
            int deleted = await _context.BorrowDetails.Where(b => ids.Contains(b.BorrowDetailId)).ExecuteDeleteAsync();
            return Ok(deleted);
        }
    }
}
