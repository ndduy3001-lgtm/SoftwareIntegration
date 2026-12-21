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
            var borrowRecord = await _context.BorrowRecords.FindAsync(borrowDetailDTO.BorrowRecordId);
            if (borrowRecord == null)
            {
                return BadRequest("Borrow record does not exist.");
            }
            var equipment = await _context.Equipment.FindAsync(borrowDetailDTO.EquipmentId);
            if (equipment == null)
            {
                return BadRequest("Equipment does not exist.");
            }
            bool alreadyBorrowed = await _context.BorrowDetails
                .AnyAsync(d => d.EquipmentId == borrowDetailDTO.EquipmentId && d.ActualReturnDate == null);
            if (alreadyBorrowed || equipment.Status == "Borrowed")
            {
                return BadRequest("This equipment is currently borrowed and has not been returned.");
            }
            if (equipment.Status == "Maintenance")
            {
                return BadRequest("This equipment is currently under maintenance.");
            }
            if (borrowDetailDTO.ActualReturnDate.HasValue)
            {
                if (borrowDetailDTO.ActualReturnDate.Value.Date < borrowRecord.BorrowDate.Date)
                {
                    return BadRequest("Actual return date cannot be earlier than borrow date.");
                }
                var createCondition = borrowDetailDTO.ReturnCondition?.Trim() ?? string.Empty;
                if (!string.IsNullOrEmpty(createCondition)
                    && !string.Equals(createCondition, "Available", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(createCondition, "Maintenance", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest("Invalid return condition when returning equipment. Allowed values: Available, Maintenance.");
                }
            }

            BorrowDetail newBorrowDetail = new BorrowDetail
            {
                BorrowRecordId = borrowDetailDTO.BorrowRecordId,
                EquipmentId = borrowDetailDTO.EquipmentId,
                ActualReturnDate = borrowDetailDTO.ActualReturnDate?.Date,
                ReturnCondition = borrowDetailDTO.ReturnCondition?.Trim() ?? string.Empty
            };

            if (newBorrowDetail.ActualReturnDate == null)
            {
                equipment.Status = "Borrowed";
            }

            await _context.BorrowDetails.AddAsync(newBorrowDetail);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("This equipment is currently borrowed and has not been returned.");
            }

            return CreatedAtAction(
                actionName: nameof(GetBorrowDetailById),
                routeValues: new { id = newBorrowDetail.BorrowDetailId },
                value: newBorrowDetail
            );
        }
        [HttpPut("{id:int}")]
        public async Task<IActionResult> EditBorrowDetail(int id, BorrowDetailDTO borrowDetailDTO) {
            var borrowDetail = await _context.BorrowDetails.FindAsync(id);
            if (borrowDetail == null) return NotFound();

            var condition = borrowDetailDTO.ReturnCondition?.Trim() ?? string.Empty;
            string? targetEquipmentStatus = null;

            if (borrowDetailDTO.ActualReturnDate.HasValue)
            {
                if (borrowDetail.ActualReturnDate.HasValue)
                {
                    return BadRequest("This borrow detail has already been returned.");
                }
                var borrowRecord = await _context.BorrowRecords.FindAsync(borrowDetail.BorrowRecordId);
                if (borrowRecord != null && borrowDetailDTO.ActualReturnDate.Value.Date < borrowRecord.BorrowDate.Date)
                {
                    return BadRequest("Actual return date cannot be earlier than borrow date.");
                }

                if (string.IsNullOrEmpty(condition) || string.Equals(condition, "Available", StringComparison.OrdinalIgnoreCase))
                {
                    targetEquipmentStatus = "Available";
                }
                else if (string.Equals(condition, "Maintenance", StringComparison.OrdinalIgnoreCase))
                {
                    targetEquipmentStatus = "Maintenance";
                }
                else
                {
                    return BadRequest("Invalid return condition when returning equipment. Allowed values: Available, Maintenance.");
                }
            }
            else
            {
                var eq = await _context.Equipment.FindAsync(borrowDetail.EquipmentId);
                if (eq != null && eq.Status == "Maintenance" && borrowDetail.ActualReturnDate.HasValue)
                {
                    return BadRequest("Cannot reopen borrow detail while equipment is under maintenance.");
                }
                bool activeByAnother = await _context.BorrowDetails.AnyAsync(d =>
                    d.BorrowDetailId != id &&
                    d.EquipmentId == borrowDetail.EquipmentId &&
                    d.ActualReturnDate == null);
                if (activeByAnother)
                {
                    return BadRequest("This equipment is currently borrowed by another borrow record.");
                }
                targetEquipmentStatus = "Borrowed";
            }

            var equipment = await _context.Equipment.FindAsync(borrowDetail.EquipmentId);
            borrowDetail.ActualReturnDate = borrowDetailDTO.ActualReturnDate?.Date;
            borrowDetail.ReturnCondition = condition;

            if (equipment != null && targetEquipmentStatus != null)
            {
                equipment.Status = targetEquipmentStatus;
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("This equipment is currently borrowed by another borrow record.");
            }
            return NoContent();
        }
        [HttpDelete]
        public async Task<IActionResult> DeleteBorrowDetail([FromBody] List<int> ids)
        {
            if (ids == null || ids.Count == 0)
            {
                return BadRequest("No borrow detail IDs provided.");
            }
            var details = await _context.BorrowDetails.Where(b => ids.Contains(b.BorrowDetailId)).ToListAsync();
            var activeEquipmentIds = details.Where(d => d.ActualReturnDate == null).Select(d => d.EquipmentId).ToList();
            if (activeEquipmentIds.Count > 0)
            {
                var equipments = await _context.Equipment.Where(e => activeEquipmentIds.Contains(e.EquipmentId)).ToListAsync();
                foreach (var eq in equipments)
                {
                    eq.Status = "Available";
                }
            }
            _context.BorrowDetails.RemoveRange(details);
            int deleted = await _context.SaveChangesAsync();
            return Ok(deleted);
        }
    }
}
