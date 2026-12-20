using EquipmentManagement.API.Controllers;
using EquipmentManagement.API.DTOs;
using EquipmentManagement.API.Models;
using EquipmentManagement.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace EquipmentManagement.Tests;

/// <summary>
/// Unit & controller-level automated tests for Borrower Management (Mạnh).
/// Covers CRUD, input validation, required fields, not-found handling,
/// delete restrictions with borrow history, and DB foreign-key constraints.
/// </summary>
[TestFixture]
public class BorrowerControllerTests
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

    // ==================== CREATE BORROWER ====================

    [Test]
    public async Task CreateBorrower_ValidPayload_ReturnsCreatedAndPersists()
    {
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.CreateBorrower(new BorrowerDTO
        {
            FullName = "Nguyen Van Manh",
            Email = "manh.nv@lab.edu.vn",
            Phone = "0912345678",
            Department = "Computer Science"
        });

        Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
        var created = (CreatedAtActionResult)result;
        Assert.That(created.StatusCode, Is.EqualTo(201));

        var payload = created.Value as Borrower;
        Assert.That(payload, Is.Not.Null);
        Assert.That(payload!.BorrowerId, Is.GreaterThan(0));
        Assert.That(payload.FullName, Is.EqualTo("Nguyen Van Manh"));
        Assert.That(payload.Email, Is.EqualTo("manh.nv@lab.edu.vn"));
        Assert.That(payload.Phone, Is.EqualTo("0912345678"));
        Assert.That(payload.Department, Is.EqualTo("Computer Science"));

        using var verifyContext = _db.CreateContext();
        var saved = await verifyContext.Borrowers.SingleOrDefaultAsync(b => b.BorrowerId == payload.BorrowerId);
        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.FullName, Is.EqualTo("Nguyen Van Manh"));
        Assert.That(saved.Email, Is.EqualTo("manh.nv@lab.edu.vn"));
        Assert.That(saved.Phone, Is.EqualTo("0912345678"));
        Assert.That(saved.Department, Is.EqualTo("Computer Science"));
    }

    [Test]
    public async Task CreateBorrower_TrimsWhitespace_BeforePersisting()
    {
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.CreateBorrower(new BorrowerDTO
        {
            FullName = "  Tran Quoc Bao  ",
            Email = "  bao.tq@lab.edu.vn  ",
            Phone = "  0988777666  ",
            Department = "  Physics  "
        });

        Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
        var payload = ((CreatedAtActionResult)result).Value as Borrower;
        Assert.That(payload, Is.Not.Null);

        using var verifyContext = _db.CreateContext();
        var saved = await verifyContext.Borrowers.FindAsync(payload!.BorrowerId);
        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.FullName, Is.EqualTo("Tran Quoc Bao"));
        Assert.That(saved.Email, Is.EqualTo("bao.tq@lab.edu.vn"));
        Assert.That(saved.Phone, Is.EqualTo("0988777666"));
        Assert.That(saved.Department, Is.EqualTo("Physics"));
    }

    [Test]
    public async Task CreateBorrower_VietnameseUnicode_PersistsIntact()
    {
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.CreateBorrower(new BorrowerDTO
        {
            FullName = "Nguyễn Văn Mạnh",
            Email = "manh.nguyen@lab.edu.vn",
            Phone = "0905123456",
            Department = "Khoa Công Nghệ Thông Tin"
        });

        Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
        var payload = ((CreatedAtActionResult)result).Value as Borrower;
        Assert.That(payload, Is.Not.Null);

        using var verifyContext = _db.CreateContext();
        var saved = await verifyContext.Borrowers.FindAsync(payload!.BorrowerId);
        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.FullName, Is.EqualTo("Nguyễn Văn Mạnh"));
        Assert.That(saved.Department, Is.EqualTo("Khoa Công Nghệ Thông Tin"));
    }

    [Test]
    public async Task CreateBorrower_MaxSchemaFieldLengths_ReturnsCreated()
    {
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var fullName100 = new string('A', 100);
        var email150 = new string('e', 138) + "@lab.edu.vn1";
        var phone20 = new string('9', 20);
        var dept100 = new string('D', 100);

        Assert.That(email150.Length, Is.EqualTo(150));

        var result = await controller.CreateBorrower(new BorrowerDTO
        {
            FullName = fullName100,
            Email = email150,
            Phone = phone20,
            Department = dept100
        });

        Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
        using var verifyContext = _db.CreateContext();
        var saved = await verifyContext.Borrowers.SingleAsync();
        Assert.That(saved.FullName.Length, Is.EqualTo(100));
        Assert.That(saved.Email.Length, Is.EqualTo(150));
        Assert.That(saved.Phone.Length, Is.EqualTo(20));
        Assert.That(saved.Department.Length, Is.EqualTo(100));
    }

    [TestCase("Nguyen Van A")]
    [TestCase("  Nguyen Van A  ")]
    [TestCase("nguyen van a")]
    public async Task CreateBorrower_DuplicateFullName_ExactTrimCase_Rejected(string duplicateName)
    {
        _db.SeedBorrower("Nguyen Van A", "a@lab.edu.vn", "0901111111", "Electronics");
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.CreateBorrower(new BorrowerDTO
        {
            FullName = duplicateName,
            Email = "other@lab.edu.vn",
            Phone = "0902222222",
            Department = "Physics"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>().Or.InstanceOf<ConflictObjectResult>());
        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.Borrowers.CountAsync(), Is.EqualTo(1));
    }

    // ==================== VALIDATION & INVALID INPUTS ====================

    [TestCase("")]
    [TestCase("   ")]
    public async Task CreateBorrower_BlankFullName_ReturnsBadRequest(string blankName)
    {
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.CreateBorrower(new BorrowerDTO
        {
            FullName = blankName,
            Email = "valid@lab.edu.vn",
            Phone = "0901234567",
            Department = "Electronics"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.Borrowers.CountAsync(), Is.EqualTo(0));
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task CreateBorrower_BlankEmail_ShouldReturnBadRequest(string blankEmail)
    {
        // Defect candidate (DEF-BRW-001): DB schema & WPF require Email, but BorrowerController does not validate it.
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.CreateBorrower(new BorrowerDTO
        {
            FullName = "Le Minh Tam",
            Email = blankEmail,
            Phone = "0901234567",
            Department = "Electronics"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>(),
            "Email is a required field in EquipmentDbContext and WPF BorrowersView; blank Email must be rejected with 400 BadRequest.");
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task CreateBorrower_BlankPhone_ShouldReturnBadRequest(string blankPhone)
    {
        // Defect candidate (DEF-BRW-001): Borrower.Phone has [Required] and DB IsRequired(), but controller omits check.
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.CreateBorrower(new BorrowerDTO
        {
            FullName = "Pham Thu Ha",
            Email = "ha.pt@lab.edu.vn",
            Phone = blankPhone,
            Department = "Chemistry"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>(),
            "Phone is marked [Required] on Borrower entity and WPF BorrowersView; blank Phone must be rejected with 400 BadRequest.");
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task CreateBorrower_BlankDepartment_ShouldReturnBadRequest(string blankDepartment)
    {
        // Defect candidate (DEF-BRW-001): Department is IsRequired() in DB and required in WPF, but controller omits check.
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.CreateBorrower(new BorrowerDTO
        {
            FullName = "Hoang Gia Huy",
            Email = "huy.hg@lab.edu.vn",
            Phone = "0903456789",
            Department = blankDepartment
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>(),
            "Department is required in EquipmentDbContext and WPF BorrowersView; blank Department must be rejected with 400 BadRequest.");
    }

    [TestCase("not-an-email")]
    [TestCase("abc@")]
    [TestCase("@lab.edu.vn")]
    public async Task CreateBorrower_InvalidEmailFormat_ShouldReturnBadRequest(string invalidEmail)
    {
        // Defect candidate (DEF-BRW-002): Neither BorrowerDTO nor BorrowerController validates email syntax.
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.CreateBorrower(new BorrowerDTO
        {
            FullName = "Do Van Khanh",
            Email = invalidEmail,
            Phone = "0901234567",
            Department = "Mechanics"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>(),
            $"Invalid email format '{invalidEmail}' must be rejected with 400 BadRequest.");
    }

    [TestCase("abc-invalid-phone")]
    [TestCase("123")]
    public async Task CreateBorrower_InvalidPhoneFormat_ShouldReturnBadRequest(string invalidPhone)
    {
        // Defect candidate (DEF-BRW-003): Neither BorrowerDTO nor BorrowerController validates phone format.
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.CreateBorrower(new BorrowerDTO
        {
            FullName = "Bui Thanh Son",
            Email = "son.bt@lab.edu.vn",
            Phone = invalidPhone,
            Department = "Mechanics"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>(),
            $"Invalid phone format '{invalidPhone}' must be rejected with 400 BadRequest.");
    }

    // ==================== READ & NOT FOUND ====================

    [Test]
    public async Task GetBorrowers_WhenEmpty_ReturnsEmptyList()
    {
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.GetBorrowers();

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        var borrowers = ((OkObjectResult)result).Value as List<Borrower>;
        Assert.That(borrowers, Is.Not.Null);
        Assert.That(borrowers!, Is.Empty);
    }

    [Test]
    public async Task GetBorrowers_WithData_ReturnsAllBorrowers()
    {
        _db.SeedBorrower("Nguyen Van A", "a@lab.edu.vn", "0901111111", "Electronics");
        _db.SeedBorrower("Tran Thi B", "b@lab.edu.vn", "0902222222", "Chemistry");
        _db.SeedBorrower("Le Van C", "c@lab.edu.vn", "0903333333", "Physics");

        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.GetBorrowers();

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        var borrowers = ((OkObjectResult)result).Value as List<Borrower>;
        Assert.That(borrowers, Is.Not.Null);
        Assert.That(borrowers!, Has.Count.EqualTo(3));
        Assert.That(borrowers.Select(b => b.FullName),
            Is.EquivalentTo(new[] { "Nguyen Van A", "Tran Thi B", "Le Van C" }));
    }

    [Test]
    public async Task GetBorrowerById_ExistingId_ReturnsOkWithBorrower()
    {
        var seeded = _db.SeedBorrower("Nguyen Van A", "a@lab.edu.vn", "0901111111", "Electronics");
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.GetBorrowerById(seeded.BorrowerId);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        var borrower = ((OkObjectResult)result).Value as Borrower;
        Assert.That(borrower, Is.Not.Null);
        Assert.That(borrower!.BorrowerId, Is.EqualTo(seeded.BorrowerId));
        Assert.That(borrower.FullName, Is.EqualTo("Nguyen Van A"));
        Assert.That(borrower.Email, Is.EqualTo("a@lab.edu.vn"));
    }

    [Test]
    public async Task GetBorrowerById_NonExistentId_ReturnsNotFound()
    {
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.GetBorrowerById(9999);

        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }

    // ==================== UPDATE BORROWER ====================

    [Test]
    public async Task EditBorrower_AllFieldsValid_UpdatesDatabaseAndTrims()
    {
        var seeded = _db.SeedBorrower("Nguyen Van A", "old@lab.edu.vn", "0901111111", "Electronics");
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.EditBorrower(seeded.BorrowerId, new BorrowerDTO
        {
            FullName = "  Nguyen Van A Updated  ",
            Email = "  new@lab.edu.vn  ",
            Phone = "  0999888777  ",
            Department = "  Robotics  "
        });

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        using var verifyContext = _db.CreateContext();
        var updated = await verifyContext.Borrowers.FindAsync(seeded.BorrowerId);
        Assert.That(updated, Is.Not.Null);
        Assert.That(updated!.FullName, Is.EqualTo("Nguyen Van A Updated"));
        Assert.That(updated.Email, Is.EqualTo("new@lab.edu.vn"));
        Assert.That(updated.Phone, Is.EqualTo("0999888777"));
        Assert.That(updated.Department, Is.EqualTo("Robotics"));
    }

    [Test]
    public async Task EditBorrower_KeepingSameFullName_Succeeds()
    {
        var seeded = _db.SeedBorrower("Nguyen Van A", "a@lab.edu.vn", "0901111111", "Electronics");
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.EditBorrower(seeded.BorrowerId, new BorrowerDTO
        {
            FullName = "Nguyen Van A",
            Email = "a.updated@lab.edu.vn",
            Phone = "0909999999",
            Department = "Automation"
        });

        Assert.That(result, Is.InstanceOf<OkObjectResult>(),
            "Updating contact details while keeping the borrower's own FullName must succeed.");

        using var verifyContext = _db.CreateContext();
        var updated = await verifyContext.Borrowers.FindAsync(seeded.BorrowerId);
        Assert.That(updated!.Email, Is.EqualTo("a.updated@lab.edu.vn"));
        Assert.That(updated.Phone, Is.EqualTo("0909999999"));
        Assert.That(updated.Department, Is.EqualTo("Automation"));
    }

    [TestCase("Nguyen Van A")]
    [TestCase("  nguyen van a  ")]
    public async Task EditBorrower_DuplicateFullNameOfAnother_Rejected(string duplicateName)
    {
        _db.SeedBorrower("Nguyen Van A", "a@lab.edu.vn", "0901111111", "Electronics");
        var b2 = _db.SeedBorrower("Tran Thi B", "b@lab.edu.vn", "0902222222", "Chemistry");

        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.EditBorrower(b2.BorrowerId, new BorrowerDTO
        {
            FullName = duplicateName,
            Email = "b@lab.edu.vn",
            Phone = "0902222222",
            Department = "Chemistry"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>().Or.InstanceOf<ConflictObjectResult>());
        using var verifyContext = _db.CreateContext();
        var reloaded = await verifyContext.Borrowers.FindAsync(b2.BorrowerId);
        Assert.That(reloaded!.FullName, Is.EqualTo("Tran Thi B"));
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task EditBorrower_BlankFullName_ReturnsBadRequest(string blankName)
    {
        var seeded = _db.SeedBorrower("Nguyen Van A", "a@lab.edu.vn", "0901111111", "Electronics");
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.EditBorrower(seeded.BorrowerId, new BorrowerDTO
        {
            FullName = blankName,
            Email = "a@lab.edu.vn",
            Phone = "0901111111",
            Department = "Electronics"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
        using var verifyContext = _db.CreateContext();
        var reloaded = await verifyContext.Borrowers.FindAsync(seeded.BorrowerId);
        Assert.That(reloaded!.FullName, Is.EqualTo("Nguyen Van A"));
    }

    [TestCase("", "0901234567", "Electronics")]
    [TestCase("a@lab.edu.vn", "   ", "Electronics")]
    [TestCase("a@lab.edu.vn", "0901234567", "")]
    public async Task EditBorrower_BlankRequiredContactOrDepartment_ShouldReturnBadRequest(
        string email, string phone, string department)
    {
        // Defect candidate (DEF-BRW-001): EditBorrower only validates FullName, allowing blank Email/Phone/Department.
        var seeded = _db.SeedBorrower("Nguyen Van A", "a@lab.edu.vn", "0901111111", "Electronics");
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.EditBorrower(seeded.BorrowerId, new BorrowerDTO
        {
            FullName = "Nguyen Van A",
            Email = email,
            Phone = phone,
            Department = department
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>(),
            "Updating a borrower with blank Email, Phone, or Department must be rejected with 400 BadRequest.");
    }

    [Test]
    public async Task EditBorrower_NonExistentId_ReturnsNotFound()
    {
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.EditBorrower(9999, new BorrowerDTO
        {
            FullName = "Ghost User",
            Email = "ghost@lab.edu.vn",
            Phone = "0900000000",
            Department = "Unknown"
        });

        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }

    // ==================== DELETE BORROWER ====================

    [Test]
    public async Task DeleteBorrower_WithoutBorrowRecords_DeletesRecord()
    {
        var borrower = _db.SeedBorrower("Unused Borrower", "unused@lab.edu.vn", "0901111111", "Physics");
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.DeleteBorrower([borrower.BorrowerId]);

        Assert.That(result, Is.InstanceOf<OkResult>().Or.InstanceOf<OkObjectResult>());
        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.Borrowers.FindAsync(borrower.BorrowerId), Is.Null);
    }

    [Test]
    public async Task DeleteBorrower_MultipleWithoutBorrowRecords_DeletesOnlySelected()
    {
        var b1 = _db.SeedBorrower("Borrower 1", "b1@lab.edu.vn", "0901111111", "IT");
        var b2 = _db.SeedBorrower("Borrower 2", "b2@lab.edu.vn", "0902222222", "IT");
        var b3 = _db.SeedBorrower("Borrower 3", "b3@lab.edu.vn", "0903333333", "IT");

        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.DeleteBorrower([b1.BorrowerId, b2.BorrowerId]);

        Assert.That(result, Is.InstanceOf<OkResult>().Or.InstanceOf<OkObjectResult>());
        using var verifyContext = _db.CreateContext();
        var remaining = await verifyContext.Borrowers.ToListAsync();
        Assert.That(remaining, Has.Count.EqualTo(1));
        Assert.That(remaining[0].BorrowerId, Is.EqualTo(b3.BorrowerId));
    }

    [Test]
    public async Task DeleteBorrower_WithActiveBorrowRecord_BlockedAndPreserved()
    {
        var cat = _db.SeedCategory();
        var eq = _db.SeedEquipment(cat.CategoryId, "EQ-BRW-01", "Oscilloscope", "Borrowed");
        var borrower = _db.SeedBorrower("Active Borrower", "active@lab.edu.vn", "0904444444", "Electronics");
        var record = _db.SeedBorrowRecord(borrower.BorrowerId);
        _db.SeedBorrowDetail(record.BorrowRecordId, eq.EquipmentId, null, "Borrowed");

        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.DeleteBorrower([borrower.BorrowerId]);

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
        var bad = (BadRequestObjectResult)result;
        Assert.That(bad.Value?.ToString(), Does.Contain("borrow records").IgnoreCase);

        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.Borrowers.FindAsync(borrower.BorrowerId), Is.Not.Null);
        Assert.That(await verifyContext.BorrowRecords.FindAsync(record.BorrowRecordId), Is.Not.Null);
    }

    [Test]
    public async Task DeleteBorrower_WithReturnedBorrowHistory_BlockedAndPreserved()
    {
        var cat = _db.SeedCategory();
        var eq = _db.SeedEquipment(cat.CategoryId, "EQ-HIST-01", "Multimeter", "Available");
        var borrower = _db.SeedBorrower("Historical Borrower", "hist@lab.edu.vn", "0905555555", "Physics");
        var record = _db.SeedBorrowRecord(borrower.BorrowerId, DateTime.Today.AddDays(-5), DateTime.Today.AddDays(-1));
        _db.SeedBorrowDetail(record.BorrowRecordId, eq.EquipmentId, DateTime.Today.AddDays(-2), "Available");

        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.DeleteBorrower([borrower.BorrowerId]);

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>(),
            "Borrowers with past (even returned) borrow history must not be deleted.");
        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.Borrowers.FindAsync(borrower.BorrowerId), Is.Not.Null);
    }

    [Test]
    public async Task DeleteBorrower_MixedBatchWithAndWithoutHistory_RejectsEntireBatchAtomically()
    {
        var freeBorrower = _db.SeedBorrower("Free Borrower", "free@lab.edu.vn", "0906666666", "IT");
        var linkedBorrower = _db.SeedBorrower("Linked Borrower", "linked@lab.edu.vn", "0907777777", "IT");
        _db.SeedBorrowRecord(linkedBorrower.BorrowerId);

        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.DeleteBorrower([freeBorrower.BorrowerId, linkedBorrower.BorrowerId]);

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.Borrowers.CountAsync(), Is.EqualTo(2),
            "When any borrower in a batch has borrow records, neither borrower should be deleted.");
    }

    [Test]
    public async Task DeleteBorrower_EmptyList_ReturnsBadRequest()
    {
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.DeleteBorrower([]);

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
    }

    [Test]
    public async Task DeleteBorrower_NullList_ReturnsBadRequest()
    {
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.DeleteBorrower(null!);

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
    }

    [Test]
    public async Task DeleteBorrower_NonExistentId_ShouldReturnNotFoundOrZeroCount()
    {
        // Defect candidate (DEF-BRW-006): DeleteBorrower returns empty Ok() (200) instead of 404 NotFound or Ok(0)
        // consistent with CategoriesController/EquipmentController/BorrowRecordsController.
        using var context = _db.CreateContext();
        var controller = new BorrowerController(context);

        var result = await controller.DeleteBorrower([9999]);

        var isNotFound = result is NotFoundResult or NotFoundObjectResult;
        var isZeroCount = result is OkObjectResult ok && ok.Value is int count && count == 0;

        Assert.That(isNotFound || isZeroCount, Is.True,
            "Deleting a non-existent borrower ID should return 404 NotFound or 200 OK with deleted count = 0, not an empty 200 OK.");
    }

    [Test]
    public void DbConstraint_DeleteBorrowerWithBorrowRecord_ThrowsForeignKeyException()
    {
        var borrower = _db.SeedBorrower("FK Borrower", "fk@lab.edu.vn", "0908888888", "Lab");
        _db.SeedBorrowRecord(borrower.BorrowerId);

        using var context = _db.CreateContext();
        var entity = context.Borrowers.Find(borrower.BorrowerId)!;
        context.Borrowers.Remove(entity);

        Assert.That(() => context.SaveChanges(), Throws.InstanceOf<DbUpdateException>(),
            "Foreign key ON DELETE RESTRICT between BorrowRecords and Borrowers must block direct DB deletion.");
    }
}
