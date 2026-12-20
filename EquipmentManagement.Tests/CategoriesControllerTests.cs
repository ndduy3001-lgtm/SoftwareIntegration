using EquipmentManagement.API.Controllers;
using EquipmentManagement.API.DTOs;
using EquipmentManagement.API.Models;
using EquipmentManagement.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace EquipmentManagement.Tests;

[TestFixture]
public class CategoriesControllerTests
{
    private SqliteTestDatabase _db = null!;

    [SetUp]
    public void SetUp()
    {
        _db = new SqliteTestDatabase();
    }

    [TearDown]
    public void TearDown()
    {
        _db.Dispose();
    }

    [Test]
    public async Task CreateCategory_ValidPayload_ReturnsCreatedAndPersists()
    {
        using var context = _db.CreateContext();
        var controller = new CategoriesController(context);

        var result = await controller.CreateCategory(new CategoryDTO
        {
            CategoryName = "  Optics  ",
            Description = "  Optical lab devices  "
        });

        Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
        var created = (CreatedAtActionResult)result;
        Assert.That(created.StatusCode, Is.EqualTo(201));

        var payload = created.Value as Category;
        Assert.That(payload, Is.Not.Null);
        Assert.That(payload!.CategoryId, Is.GreaterThan(0));
        Assert.That(payload.CategoryName, Is.EqualTo("Optics"));
        Assert.That(payload.Description, Is.EqualTo("Optical lab devices"));

        using var verifyContext = _db.CreateContext();
        var saved = await verifyContext.Categories.SingleOrDefaultAsync(c => c.CategoryId == payload.CategoryId);
        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.CategoryName, Is.EqualTo("Optics"));
        Assert.That(saved.Description, Is.EqualTo("Optical lab devices"));
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task CreateCategory_BlankName_ReturnsBadRequest(string name)
    {
        using var context = _db.CreateContext();
        var controller = new CategoriesController(context);

        var result = await controller.CreateCategory(new CategoryDTO { CategoryName = name });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.Categories.CountAsync(), Is.EqualTo(0));
    }

    [TestCase("Sensors")]
    [TestCase("sensors")]
    [TestCase("  SENSORS  ")]
    public async Task CreateCategory_DuplicateName_Rejected(string duplicateName)
    {
        _db.SeedCategory("Sensors", "Existing sensor category");
        using var context = _db.CreateContext();
        var controller = new CategoriesController(context);

        var result = await controller.CreateCategory(new CategoryDTO { CategoryName = duplicateName });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>().Or.InstanceOf<ConflictObjectResult>());
        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.Categories.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task EditCategory_ValidNewNameAndDescription_UpdatesDatabase()
    {
        var category = _db.SeedCategory("Sensors", "Old desc");
        using var context = _db.CreateContext();
        var controller = new CategoriesController(context);

        var result = await controller.EditCategory(category.CategoryId, new CategoryDTO
        {
            CategoryName = "  Advanced Sensors  ",
            Description = "  Updated desc  "
        });

        Assert.That(result, Is.InstanceOf<NoContentResult>());
        using var verifyContext = _db.CreateContext();
        var updated = await verifyContext.Categories.FindAsync(category.CategoryId);
        Assert.That(updated, Is.Not.Null);
        Assert.That(updated!.CategoryName, Is.EqualTo("Advanced Sensors"));
        Assert.That(updated.Description, Is.EqualTo("Updated desc"));
    }

    [Test]
    public async Task EditCategory_KeepingSameName_ShouldSucceed()
    {
        // Known bug candidate: CategoriesController.EditCategory checks AnyAsync(c => name == ...)
        // without excluding c.CategoryId != id.
        var category = _db.SeedCategory("Sensors", "Old desc");
        using var context = _db.CreateContext();
        var controller = new CategoriesController(context);

        var result = await controller.EditCategory(category.CategoryId, new CategoryDTO
        {
            CategoryName = "Sensors",
            Description = "Updated description only"
        });

        Assert.That(result, Is.InstanceOf<NoContentResult>(),
            "Updating a category description while keeping its own name must succeed (expected 204 NoContent).");

        using var verifyContext = _db.CreateContext();
        var updated = await verifyContext.Categories.FindAsync(category.CategoryId);
        Assert.That(updated!.Description, Is.EqualTo("Updated description only"));
    }

    [TestCase("Sensors")]
    [TestCase("  sensors  ")]
    public async Task EditCategory_DuplicateNameOfAnother_Rejected(string duplicateName)
    {
        _db.SeedCategory("Sensors");
        var cat2 = _db.SeedCategory("Optics");
        using var context = _db.CreateContext();
        var controller = new CategoriesController(context);

        var result = await controller.EditCategory(cat2.CategoryId, new CategoryDTO
        {
            CategoryName = duplicateName,
            Description = "Try collide"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>().Or.InstanceOf<ConflictObjectResult>());
        using var verifyContext = _db.CreateContext();
        var reloaded = await verifyContext.Categories.FindAsync(cat2.CategoryId);
        Assert.That(reloaded!.CategoryName, Is.EqualTo("Optics"));
    }

    [Test]
    public async Task EditCategory_WhitespaceOnlyName_ShouldReturnBadRequest()
    {
        // Known bug candidate: EditCategory uses IsNullOrEmpty() instead of string.IsNullOrWhiteSpace().
        var category = _db.SeedCategory("Sensors");
        using var context = _db.CreateContext();
        var controller = new CategoriesController(context);

        var result = await controller.EditCategory(category.CategoryId, new CategoryDTO
        {
            CategoryName = "   ",
            Description = "Invalid name"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>(),
            "Whitespace-only category name should be rejected with 400 BadRequest.");
    }

    [Test]
    public async Task EditCategory_NonExistentId_ReturnsNotFound()
    {
        using var context = _db.CreateContext();
        var controller = new CategoriesController(context);

        var result = await controller.EditCategory(9999, new CategoryDTO
        {
            CategoryName = "Brand New Category"
        });

        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }

    [Test]
    public async Task DeleteCategory_WithoutEquipment_DeletesRecord()
    {
        var category = _db.SeedCategory("Unused Category");
        using var context = _db.CreateContext();
        var controller = new CategoriesController(context);

        var result = await controller.DeleteCategory([category.CategoryId]);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        Assert.That(((OkObjectResult)result).Value, Is.EqualTo(1));

        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.Categories.FindAsync(category.CategoryId), Is.Null);
    }

    [Test]
    public async Task DeleteCategory_WithAssignedEquipment_BlockedAndPreserved()
    {
        var category = _db.SeedCategory("Active Category");
        _db.SeedEquipment(category.CategoryId, "EQ-CAT-01", "Assigned Device");
        using var context = _db.CreateContext();
        var controller = new CategoriesController(context);

        var result = await controller.DeleteCategory([category.CategoryId]);

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
        var bad = (BadRequestObjectResult)result;
        Assert.That(bad.Value?.ToString(), Does.Contain("equipment").IgnoreCase);

        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.Categories.FindAsync(category.CategoryId), Is.Not.Null);
    }

    [Test]
    public async Task DeleteCategory_EmptyList_ReturnsBadRequest()
    {
        using var context = _db.CreateContext();
        var controller = new CategoriesController(context);

        var result = await controller.DeleteCategory([]);

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
    }
}

