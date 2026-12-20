using EquipmentManagement.API.Controllers;
using EquipmentManagement.API.DTOs;
using EquipmentManagement.API.Models;
using EquipmentManagement.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace EquipmentManagement.Tests;

[TestFixture]
public class EquipmentControllerTests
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

    private static IEnumerable<TestCaseData> ValidCreatePayloads()
    {
        yield return new TestCaseData("EQ-100", "Oscilloscope Tektronix", "Available", "Lab A")
            .SetName("CreateEquipment_Valid_Available");
        yield return new TestCaseData("EQ-101", "Power Supply DC", "Maintenance", "Needs calibration")
            .SetName("CreateEquipment_Valid_Maintenance");
    }

    [TestCaseSource(nameof(ValidCreatePayloads))]
    public async Task CreateEquipment_ValidPayload_ReturnsCreatedAndPersists(
        string code, string name, string status, string note)
    {
        var category = _db.SeedCategory();
        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.CreateEquipment(new EquipmentDTO
        {
            EquipmentCode = code,
            EquipmentName = name,
            CategoryId = category.CategoryId,
            Status = status,
            Note = note
        });

        Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
        var created = (CreatedAtActionResult)result;
        Assert.That(created.StatusCode, Is.EqualTo(201));

        var eq = created.Value as Equipment;
        Assert.That(eq, Is.Not.Null);
        Assert.That(eq!.EquipmentId, Is.GreaterThan(0));
        Assert.That(eq.EquipmentCode, Is.EqualTo(code));
        Assert.That(eq.EquipmentName, Is.EqualTo(name));
        Assert.That(eq.CategoryId, Is.EqualTo(category.CategoryId));
        Assert.That(eq.Status, Is.EqualTo(status));
        Assert.That(eq.Note, Is.EqualTo(note));

        using var verifyContext = _db.CreateContext();
        var saved = await verifyContext.Equipment.FindAsync(eq.EquipmentId);
        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.EquipmentCode, Is.EqualTo(code));
        Assert.That(saved.Status, Is.EqualTo(status));
    }

    [Test]
    public async Task CreateEquipment_EmptyStatus_DefaultsToAvailable()
    {
        var category = _db.SeedCategory();
        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.CreateEquipment(new EquipmentDTO
        {
            EquipmentCode = "EQ-DEF-01",
            EquipmentName = "Default Status Unit",
            CategoryId = category.CategoryId,
            Status = ""
        });

        Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
        var created = (Equipment)((CreatedAtActionResult)result).Value!;
        Assert.That(created.Status, Is.EqualTo("Available"));

        using var verifyContext = _db.CreateContext();
        var saved = await verifyContext.Equipment.FindAsync(created.EquipmentId);
        Assert.That(saved!.Status, Is.EqualTo("Available"));
    }

    [Test]
    public async Task CreateEquipment_TrimsWhitespace_BeforePersisting()
    {
        var category = _db.SeedCategory();
        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.CreateEquipment(new EquipmentDTO
        {
            EquipmentCode = "  EQ-TRIM-01  ",
            EquipmentName = "  Digital Multimeter  ",
            CategoryId = category.CategoryId,
            Status = "  Available  ",
            Note = "  Stored in cabinet B  "
        });

        Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
        var eq = (Equipment)((CreatedAtActionResult)result).Value!;
        Assert.That(eq.EquipmentCode, Is.EqualTo("EQ-TRIM-01"));
        Assert.That(eq.EquipmentName, Is.EqualTo("Digital Multimeter"));
        Assert.That(eq.Status, Is.EqualTo("Available"));
        Assert.That(eq.Note, Is.EqualTo("Stored in cabinet B"));
    }

    [Test]
    public async Task CreateEquipment_MaxFieldLengths_ReturnsCreated()
    {
        var category = _db.SeedCategory();
        var maxCode = new string('C', 20);
        var maxName = new string('N', 150);
        var maxNote = new string('X', 255);

        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.CreateEquipment(new EquipmentDTO
        {
            EquipmentCode = maxCode,
            EquipmentName = maxName,
            CategoryId = category.CategoryId,
            Status = "Available",
            Note = maxNote
        });

        Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
        var eq = (Equipment)((CreatedAtActionResult)result).Value!;
        Assert.That(eq.EquipmentCode, Has.Length.EqualTo(20));
        Assert.That(eq.EquipmentName, Has.Length.EqualTo(150));
        Assert.That(eq.Note, Has.Length.EqualTo(255));
    }

    [TestCase("", "Valid Name")]
    [TestCase("   ", "Valid Name")]
    [TestCase("EQ-BLANK-1", "")]
    [TestCase("EQ-BLANK-2", "   ")]
    public async Task CreateEquipment_MissingCodeOrName_ReturnsBadRequest(string code, string name)
    {
        var category = _db.SeedCategory();
        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.CreateEquipment(new EquipmentDTO
        {
            EquipmentCode = code,
            EquipmentName = name,
            CategoryId = category.CategoryId,
            Status = "Available"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.Equipment.CountAsync(), Is.EqualTo(0));
    }

    [Test]
    public async Task CreateEquipment_NonExistentCategory_ReturnsBadRequest()
    {
        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.CreateEquipment(new EquipmentDTO
        {
            EquipmentCode = "EQ-NOCAT",
            EquipmentName = "Orphan Equipment",
            CategoryId = 9999,
            Status = "Available"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
        Assert.That(((BadRequestObjectResult)result).Value?.ToString(), Does.Contain("Category"));
    }

    [TestCase("Retired")]
    [TestCase("Broken")]
    [TestCase("Unknown")]
    [TestCase("available")]
    public async Task CreateEquipment_InvalidStatus_ReturnsBadRequest(string invalidStatus)
    {
        var category = _db.SeedCategory();
        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.CreateEquipment(new EquipmentDTO
        {
            EquipmentCode = "EQ-BADSTS",
            EquipmentName = "Bad Status Unit",
            CategoryId = category.CategoryId,
            Status = invalidStatus
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.Equipment.CountAsync(), Is.EqualTo(0));
    }

    [Test]
    public async Task CreateEquipment_DirectlyAsBorrowed_ShouldBeRejectedOrFlagged()
    {
        // Per business rule: Equipment becomes Borrowed only via BorrowDetails workflow.
        var category = _db.SeedCategory();
        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.CreateEquipment(new EquipmentDTO
        {
            EquipmentCode = "EQ-BRW-01",
            EquipmentName = "Ghost Borrowed Unit",
            CategoryId = category.CategoryId,
            Status = "Borrowed"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>().Or.InstanceOf<ConflictObjectResult>(),
            "Creating equipment directly in 'Borrowed' status without a BorrowDetail violates state sync.");
    }

    [TestCase("EQ-001")]
    [TestCase("  EQ-001  ")]
    public async Task CreateEquipment_DuplicateCode_ExactOrTrimmed_Rejected(string duplicateCode)
    {
        var category = _db.SeedCategory();
        _db.SeedEquipment(category.CategoryId, "EQ-001", "Original Device");
        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.CreateEquipment(new EquipmentDTO
        {
            EquipmentCode = duplicateCode,
            EquipmentName = "Another Device",
            CategoryId = category.CategoryId,
            Status = "Available"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>().Or.InstanceOf<ConflictObjectResult>());
        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.Equipment.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task CreateEquipment_DuplicateCode_DifferentCase_ShouldBeRejected()
    {
        // Known bug candidate: EquipmentController checks e.EquipmentCode == code without case normalization.
        // SQL Server default collation hides this, while SQLite/InMemory/CS collations allow duplicates.
        var category = _db.SeedCategory();
        _db.SeedEquipment(category.CategoryId, "EQ-001", "Original Device");
        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.CreateEquipment(new EquipmentDTO
        {
            EquipmentCode = "eq-001",
            EquipmentName = "Lowercase Duplicate Device",
            CategoryId = category.CategoryId,
            Status = "Available"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>().Or.InstanceOf<ConflictObjectResult>(),
            "Duplicate equipment code with different casing ('eq-001' vs 'EQ-001') should be rejected.");
    }

    [TestCase("Digital Oscilloscope")]
    [TestCase("digital oscilloscope")]
    [TestCase("  DIGITAL OSCILLOSCOPE  ")]
    public async Task CreateEquipment_DuplicateName_Rejected(string duplicateName)
    {
        var category = _db.SeedCategory();
        _db.SeedEquipment(category.CategoryId, "EQ-001", "Digital Oscilloscope");
        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.CreateEquipment(new EquipmentDTO
        {
            EquipmentCode = "EQ-002",
            EquipmentName = duplicateName,
            CategoryId = category.CategoryId,
            Status = "Available"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>().Or.InstanceOf<ConflictObjectResult>());
        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.Equipment.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task EditEquipment_AllFieldsValid_UpdatesDatabase()
    {
        var cat1 = _db.SeedCategory("Measurement");
        var cat2 = _db.SeedCategory("Optics");
        var eq = _db.SeedEquipment(cat1.CategoryId, "EQ-001", "Old Scope", "Available", "Old note");

        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.EditEquipment(eq.EquipmentId, new EquipmentDTO
        {
            EquipmentCode = "  EQ-001-U  ",
            EquipmentName = "  Updated Scope  ",
            CategoryId = cat2.CategoryId,
            Status = "Maintenance",
            Note = "  Sent for calibration  "
        });

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        using var verifyContext = _db.CreateContext();
        var updated = await verifyContext.Equipment.FindAsync(eq.EquipmentId);
        Assert.That(updated, Is.Not.Null);
        Assert.That(updated!.EquipmentCode, Is.EqualTo("EQ-001-U"));
        Assert.That(updated.EquipmentName, Is.EqualTo("Updated Scope"));
        Assert.That(updated.CategoryId, Is.EqualTo(cat2.CategoryId));
        Assert.That(updated.Status, Is.EqualTo("Maintenance"));
        Assert.That(updated.Note, Is.EqualTo("Sent for calibration"));
    }

    [Test]
    public async Task EditEquipment_KeepingSameName_ShouldSucceed()
    {
        // Known bug candidate: EditEquipment checks AnyAsync(e => e.EquipmentName == ...)
        // without excluding e.EquipmentId != id.
        var category = _db.SeedCategory();
        var eq = _db.SeedEquipment(category.CategoryId, "EQ-001", "Digital Oscilloscope", "Available", "Old note");

        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.EditEquipment(eq.EquipmentId, new EquipmentDTO
        {
            EquipmentCode = "EQ-001",
            EquipmentName = "Digital Oscilloscope",
            CategoryId = category.CategoryId,
            Status = "Maintenance",
            Note = "Updated note only"
        });

        Assert.That(result, Is.InstanceOf<OkObjectResult>(),
            "Updating equipment note/status while keeping its own EquipmentName must succeed.");

        using var verifyContext = _db.CreateContext();
        var updated = await verifyContext.Equipment.FindAsync(eq.EquipmentId);
        Assert.That(updated!.Status, Is.EqualTo("Maintenance"));
        Assert.That(updated.Note, Is.EqualTo("Updated note only"));
    }

    [TestCase("EQ-001")]
    [TestCase("  EQ-001  ")]
    public async Task EditEquipment_DuplicateCodeOfAnother_Rejected(string duplicateCode)
    {
        var category = _db.SeedCategory();
        _db.SeedEquipment(category.CategoryId, "EQ-001", "Device One");
        var eq2 = _db.SeedEquipment(category.CategoryId, "EQ-002", "Device Two");

        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.EditEquipment(eq2.EquipmentId, new EquipmentDTO
        {
            EquipmentCode = duplicateCode,
            EquipmentName = "Device Two Renamed",
            CategoryId = category.CategoryId,
            Status = "Available"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>().Or.InstanceOf<ConflictObjectResult>());
        using var verifyContext = _db.CreateContext();
        var reloaded = await verifyContext.Equipment.FindAsync(eq2.EquipmentId);
        Assert.That(reloaded!.EquipmentCode, Is.EqualTo("EQ-002"));
    }

    [Test]
    public async Task EditEquipment_DuplicateCodeDifferentCase_ShouldBeRejected()
    {
        var category = _db.SeedCategory();
        _db.SeedEquipment(category.CategoryId, "EQ-001", "Device One");
        var eq2 = _db.SeedEquipment(category.CategoryId, "EQ-002", "Device Two");

        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.EditEquipment(eq2.EquipmentId, new EquipmentDTO
        {
            EquipmentCode = "eq-001",
            EquipmentName = "Device Two Renamed",
            CategoryId = category.CategoryId,
            Status = "Available"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>().Or.InstanceOf<ConflictObjectResult>(),
            "Updating equipment code to match another code with different casing should be rejected.");
    }

    [Test]
    public async Task EditEquipment_DuplicateNameOfAnother_Rejected()
    {
        var category = _db.SeedCategory();
        _db.SeedEquipment(category.CategoryId, "EQ-001", "Scope A");
        var eq2 = _db.SeedEquipment(category.CategoryId, "EQ-002", "Scope B");

        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.EditEquipment(eq2.EquipmentId, new EquipmentDTO
        {
            EquipmentCode = "EQ-002",
            EquipmentName = "  scope a  ",
            CategoryId = category.CategoryId,
            Status = "Available"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>().Or.InstanceOf<ConflictObjectResult>());
        using var verifyContext = _db.CreateContext();
        var reloaded = await verifyContext.Equipment.FindAsync(eq2.EquipmentId);
        Assert.That(reloaded!.EquipmentName, Is.EqualTo("Scope B"));
    }

    [TestCase("   ", "Valid Renamed")]
    [TestCase("EQ-001", "   ")]
    public async Task EditEquipment_BlankCodeOrName_ShouldReturnBadRequest(string code, string name)
    {
        // Known bug candidate: EditEquipment does not validate IsNullOrWhiteSpace for code/name.
        var category = _db.SeedCategory();
        var eq = _db.SeedEquipment(category.CategoryId, "EQ-001", "Valid Device");

        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.EditEquipment(eq.EquipmentId, new EquipmentDTO
        {
            EquipmentCode = code,
            EquipmentName = name,
            CategoryId = category.CategoryId,
            Status = "Available"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>(),
            "Editing equipment with blank code or name should return 400 BadRequest.");
    }

    [Test]
    public async Task EditEquipment_InvalidStatus_ReturnsBadRequest()
    {
        var category = _db.SeedCategory();
        var eq = _db.SeedEquipment(category.CategoryId, "EQ-001", "Original Name");

        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.EditEquipment(eq.EquipmentId, new EquipmentDTO
        {
            EquipmentCode = "EQ-001",
            EquipmentName = "Renamed Device",
            CategoryId = category.CategoryId,
            Status = "Scrapped"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
    }

    [Test]
    public async Task EditEquipment_NonExistentId_ReturnsNotFound()
    {
        var category = _db.SeedCategory();
        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.EditEquipment(9999, new EquipmentDTO
        {
            EquipmentCode = "EQ-999",
            EquipmentName = "Ghost",
            CategoryId = category.CategoryId,
            Status = "Available"
        });

        Assert.That(result, Is.InstanceOf<NotFoundObjectResult>());
    }

    [Test]
    public async Task GetEquipment_WhenEmpty_ReturnsEmptyList()
    {
        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.GetEquipment();

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        var list = ((OkObjectResult)result).Value as List<Equipment>;
        Assert.That(list, Is.Not.Null);
        Assert.That(list!, Is.Empty);
    }

    [Test]
    public async Task GetEquipment_WithData_ReturnsAllItems()
    {
        var category = _db.SeedCategory();
        _db.SeedEquipment(category.CategoryId, "EQ-01", "Item 1");
        _db.SeedEquipment(category.CategoryId, "EQ-02", "Item 2");
        _db.SeedEquipment(category.CategoryId, "EQ-03", "Item 3");

        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.GetEquipment();

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        var list = ((OkObjectResult)result).Value as List<Equipment>;
        Assert.That(list, Has.Count.EqualTo(3));
    }

    [Test]
    public async Task GetEquipmentById_ExistingAndNotFound_ReturnsExpected()
    {
        var category = _db.SeedCategory();
        var eq = _db.SeedEquipment(category.CategoryId, "EQ-01", "Item 1");
        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var foundResult = await controller.GetEquipmentById(eq.EquipmentId);
        var notFoundResult = await controller.GetEquipmentById(9999);

        Assert.That(foundResult, Is.InstanceOf<OkObjectResult>());
        Assert.That(((Equipment)((OkObjectResult)foundResult).Value!).EquipmentCode, Is.EqualTo("EQ-01"));
        Assert.That(notFoundResult, Is.InstanceOf<NotFoundResult>());
    }

    [Test]
    public async Task DeleteEquipment_WithoutBorrowHistory_DeletesRecord()
    {
        var category = _db.SeedCategory();
        var eq = _db.SeedEquipment(category.CategoryId, "EQ-DEL-01", "Deletable Device");

        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.DeleteEquipment([eq.EquipmentId]);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        Assert.That(((OkObjectResult)result).Value, Is.EqualTo(1));

        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.Equipment.FindAsync(eq.EquipmentId), Is.Null);
    }

    [Test]
    public async Task DeleteEquipment_MultipleWithoutHistory_DeletesOnlySelected()
    {
        var category = _db.SeedCategory();
        var eq1 = _db.SeedEquipment(category.CategoryId, "EQ-D1", "Item 1");
        var eq2 = _db.SeedEquipment(category.CategoryId, "EQ-D2", "Item 2");
        var eq3 = _db.SeedEquipment(category.CategoryId, "EQ-D3", "Item 3");

        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.DeleteEquipment([eq1.EquipmentId, eq2.EquipmentId]);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        Assert.That(((OkObjectResult)result).Value, Is.EqualTo(2));

        using var verifyContext = _db.CreateContext();
        var remaining = await verifyContext.Equipment.ToListAsync();
        Assert.That(remaining, Has.Count.EqualTo(1));
        Assert.That(remaining[0].EquipmentId, Is.EqualTo(eq3.EquipmentId));
    }

    [Test]
    public async Task DeleteEquipment_WithBorrowHistory_BlockedAndPreserved()
    {
        var category = _db.SeedCategory();
        var eq = _db.SeedEquipment(category.CategoryId, "EQ-HIST-01", "Borrowed Before");
        var borrower = _db.SeedBorrower();
        var record = _db.SeedBorrowRecord(borrower.BorrowerId);
        // Even returned history must prevent deletion
        _db.SeedBorrowDetail(record.BorrowRecordId, eq.EquipmentId, DateTime.Today, "Available");

        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.DeleteEquipment([eq.EquipmentId]);

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
        Assert.That(((BadRequestObjectResult)result).Value?.ToString(), Does.Contain("borrow").IgnoreCase);

        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.Equipment.FindAsync(eq.EquipmentId), Is.Not.Null);
    }

    [Test]
    public async Task DeleteEquipment_EmptyList_ReturnsBadRequest()
    {
        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.DeleteEquipment([]);

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
    }

    [Test]
    public async Task DeleteEquipment_NonExistentId_ReturnsZeroDeleted()
    {
        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.DeleteEquipment([9999]);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        Assert.That(((OkObjectResult)result).Value, Is.EqualTo(0));
    }

    [Test]
    public async Task CreateBorrower_DuplicateFullName_Rejected()
    {
        _db.SeedBorrower("Nguyen Van A");
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.CreateBorrower(new BorrowerDTO
        {
            FullName = "  nguyen van a  ",
            Email = "dup@lab.edu.vn",
            Phone = "0909999999",
            Department = "Physics"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>().Or.InstanceOf<ConflictObjectResult>());
        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.Borrowers.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task EditBorrower_DuplicateFullNameOfAnother_ShouldBeRejected()
    {
        // Known bug candidate: BorrowerController.EditBorrower lacks duplicate FullName validation.
        _db.SeedBorrower("Nguyen Van A");
        var b2 = _db.SeedBorrower("Tran Thi B", "b.tran@lab.edu.vn", "0902222222", "Chemistry");
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.EditBorrower(b2.BorrowerId, new BorrowerDTO
        {
            FullName = "  nguyen van a  ",
            Email = "b.tran@lab.edu.vn",
            Phone = "0902222222",
            Department = "Chemistry"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>().Or.InstanceOf<ConflictObjectResult>(),
            "Editing a borrower's FullName to duplicate another borrower should be rejected.");
    }

    [Test]
    public void DbConstraint_EquipmentInvalidStatus_ThrowsException()
    {
        var category = _db.SeedCategory();
        using var context = _db.CreateContext();
        context.Equipment.Add(new Equipment
        {
            CategoryId = category.CategoryId,
            EquipmentCode = "EQ-SQLCHK",
            EquipmentName = "Constraint Test",
            Status = "InvalidStatus"
        });

        Assert.That(() => context.SaveChanges(), Throws.InstanceOf<DbUpdateException>());
    }
}

