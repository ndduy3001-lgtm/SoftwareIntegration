using EquipmentManagement.API.DTOs;
using EquipmentManagement.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace EquipmentManagement.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CategoriesController : ControllerBase
    {
        private readonly EquipmentDbContext _context;

        public CategoriesController(EquipmentDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetCategories()
        {
            var categories = await _context.Categories.ToListAsync();
            return Ok(categories);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetCategoryById(int id) {
            var category = await _context.Categories.FindAsync(id);
            if (category == null) 
                return NotFound();
            return Ok(category);
        }

        [HttpPost]
        public async Task<IActionResult> CreateCategory(CategoryDTO categoryDTO)
        {
            if (string.IsNullOrWhiteSpace(categoryDTO.CategoryName))
            {
                return BadRequest("Category name is required and cannot be empty.");
            }
            if (await _context.Categories.AnyAsync(c => c.CategoryName.Trim().ToLower().Equals(categoryDTO.CategoryName.Trim().ToLower())))
            {
                return BadRequest($"{categoryDTO.CategoryName} is already existed.");
            }
            Category newCategory = new Category
            {
                CategoryName = categoryDTO.CategoryName.Trim(),
                Description = categoryDTO.Description?.Trim()
            };
            await _context.Categories.AddAsync(newCategory);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                actionName: nameof(GetCategoryById),
                routeValues: new { id = newCategory.CategoryId },
                value: newCategory
            );
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> EditCategory(int id, CategoryDTO categoryDTO)
        {
            var currentCategory = await _context.Categories.FindAsync(id);
            if (currentCategory == null)
            {
                return NotFound();
            }
            if (string.IsNullOrWhiteSpace(categoryDTO.CategoryName))
            {
                return BadRequest("Category name is required and cannot be empty.");
            }
            var trimmedName = categoryDTO.CategoryName.Trim();
            var normalizedName = trimmedName.ToLower();
            if (await _context.Categories.AnyAsync(c => c.CategoryId != id && c.CategoryName.Trim().ToLower() == normalizedName))
            {
                return BadRequest($"{trimmedName} is already existed.");
            }
            currentCategory.CategoryName = trimmedName;
            currentCategory.Description = categoryDTO.Description?.Trim();
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete]
        public async Task<IActionResult> DeleteCategory([FromBody] List<int> ids) {
            if (ids == null || ids.Count == 0)
            {
                return BadRequest("No category IDs provided.");
            }
            bool hasEquipment = await _context.Equipment.AnyAsync(e => ids.Contains(e.CategoryId));
            if (hasEquipment)
            {
                return BadRequest("Cannot delete categories that still have equipment assigned.");
            }
            int deleted = await _context.Categories.Where(c => ids.Contains(c.CategoryId)).ExecuteDeleteAsync();
            return Ok(deleted);
        }
    }
}
