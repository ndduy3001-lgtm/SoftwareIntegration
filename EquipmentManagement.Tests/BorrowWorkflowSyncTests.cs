using EquipmentManagement.API.Controllers;
using EquipmentManagement.API.DTOs;
using EquipmentManagement.API.Models;
using EquipmentManagement.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace EquipmentManagement.Tests;

[TestFixture]
public class BorrowWorkflowSyncTests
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
    public async Task CreateBorrowDetail_AvailableEquipment_SetsStatusToBorrowed()
    {
        var category = _db.SeedCategory();
        var eq = _db.SeedEquipment(category.CategoryId, "EQ-B01", "Oscilloscope", "Available");
        var borrower = _db.SeedBorrower();
        var record = _db.SeedBorrowRecord(borrower.BorrowerId);

        using var context = _db.CreateContext();
        var controller = new BorrowDetailController(context);

        var result = await controller.CreateBorrowDetail(new BorrowDetailDTO
        {
            BorrowRecordId = record.BorrowRecordId,
            EquipmentId = eq.EquipmentId,
            ActualReturnDate = null,
            ReturnCondition = "Borrowed"
        });

        Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
        using var verifyContext = _db.CreateContext();
        var reloadedEq = await verifyContext.Equipment.FindAsync(eq.EquipmentId);
        Assert.That(reloadedEq!.Status, Is.EqualTo("Borrowed"));
        Assert.That(await verifyContext.BorrowDetails.CountAsync(), Is.EqualTo(1));
    }

    [TestCase("Borrowed")]
    [TestCase("Maintenance")]
    public async Task CreateBorrowDetail_NonAvailableEquipment_ReturnsBadRequest(string status)
    {
        var category = _db.SeedCategory();
        var eq = _db.SeedEquipment(category.CategoryId, "EQ-NA-01", "Unavailable Unit", status);
        var borrower = _db.SeedBorrower();
        var record = _db.SeedBorrowRecord(borrower.BorrowerId);

        using var context = _db.CreateContext();
        var controller = new BorrowDetailController(context);

        var result = await controller.CreateBorrowDetail(new BorrowDetailDTO
        {
            BorrowRecordId = record.BorrowRecordId,
            EquipmentId = eq.EquipmentId,
            ActualReturnDate = null,
            ReturnCondition = "Borrowed"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
        using var verifyContext = _db.CreateContext();
        Assert.That(await verifyContext.BorrowDetails.CountAsync(), Is.EqualTo(0));
    }

    [Test]
    public async Task EditBorrowDetail_ReturnAsAvailable_SetsEquipmentAvailable()
    {
        var category = _db.SeedCategory();
        var eq = _db.SeedEquipment(category.CategoryId, "EQ-RET-01", "Multimeter", "Borrowed");
        var borrower = _db.SeedBorrower();
        var record = _db.SeedBorrowRecord(borrower.BorrowerId);
        var detail = _db.SeedBorrowDetail(record.BorrowRecordId, eq.EquipmentId, null, "Borrowed");

        using var context = _db.CreateContext();
        var controller = new BorrowDetailController(context);

        var result = await controller.EditBorrowDetail(detail.BorrowDetailId, new BorrowDetailDTO
        {
            BorrowRecordId = record.BorrowRecordId,
            EquipmentId = eq.EquipmentId,
            ActualReturnDate = DateTime.Today,
            ReturnCondition = "Available"
        });

        Assert.That(result, Is.InstanceOf<NoContentResult>());
        using var verifyContext = _db.CreateContext();
        var reloadedEq = await verifyContext.Equipment.FindAsync(eq.EquipmentId);
        Assert.That(reloadedEq!.Status, Is.EqualTo("Available"));
    }

    [Test]
    public async Task EditBorrowDetail_ReturnAsMaintenance_ShouldSetEquipmentMaintenance()
    {
        // Known bug candidate: BorrowDetailController.EditBorrowDetail always sets
        // equipment.Status = ActualReturnDate.HasValue ? "Available" : "Borrowed",
        // ignoring ReturnCondition == "Maintenance".
        var category = _db.SeedCategory();
        var eq = _db.SeedEquipment(category.CategoryId, "EQ-DMG-01", "Spectrometer", "Borrowed");
        var borrower = _db.SeedBorrower();
        var record = _db.SeedBorrowRecord(borrower.BorrowerId);
        var detail = _db.SeedBorrowDetail(record.BorrowRecordId, eq.EquipmentId, null, "Borrowed");

        using var context = _db.CreateContext();
        var controller = new BorrowDetailController(context);

        var result = await controller.EditBorrowDetail(detail.BorrowDetailId, new BorrowDetailDTO
        {
            BorrowRecordId = record.BorrowRecordId,
            EquipmentId = eq.EquipmentId,
            ActualReturnDate = DateTime.Today,
            ReturnCondition = "Maintenance"
        });

        Assert.That(result, Is.InstanceOf<NoContentResult>());
        using var verifyContext = _db.CreateContext();
        var reloadedEq = await verifyContext.Equipment.FindAsync(eq.EquipmentId);
        Assert.That(reloadedEq!.Status, Is.EqualTo("Maintenance"),
            "Returning damaged equipment with ReturnCondition='Maintenance' must update Equipment.Status to 'Maintenance'.");
    }

    [Test]
    public async Task DeleteBorrowDetail_ActiveDetail_RestoresEquipmentToAvailable()
    {
        var category = _db.SeedCategory();
        var eq = _db.SeedEquipment(category.CategoryId, "EQ-RST-01", "Signal Generator", "Borrowed");
        var borrower = _db.SeedBorrower();
        var record = _db.SeedBorrowRecord(borrower.BorrowerId);
        var detail = _db.SeedBorrowDetail(record.BorrowRecordId, eq.EquipmentId, null, "Borrowed");

        using var context = _db.CreateContext();
        var controller = new BorrowDetailController(context);

        var result = await controller.DeleteBorrowDetail([detail.BorrowDetailId]);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        using var verifyContext = _db.CreateContext();
        var reloadedEq = await verifyContext.Equipment.FindAsync(eq.EquipmentId);
        Assert.That(reloadedEq!.Status, Is.EqualTo("Available"));
        Assert.That(await verifyContext.BorrowDetails.CountAsync(), Is.EqualTo(0));
    }

    [Test]
    public async Task EditEquipment_ForceStatusChangeWhileBorrowed_ShouldBeRejected()
    {
        // Known bug candidate: EquipmentController.EditEquipment allows manually setting Status
        // to Available even while an active BorrowDetail (ActualReturnDate == null) exists.
        var category = _db.SeedCategory();
        var eq = _db.SeedEquipment(category.CategoryId, "EQ-SYNC-01", "Power Meter", "Borrowed");
        var borrower = _db.SeedBorrower();
        var record = _db.SeedBorrowRecord(borrower.BorrowerId);
        _db.SeedBorrowDetail(record.BorrowRecordId, eq.EquipmentId, null, "Borrowed");

        using var context = _db.CreateContext();
        var controller = new EquipmentController(context);

        var result = await controller.EditEquipment(eq.EquipmentId, new EquipmentDTO
        {
            EquipmentCode = "EQ-SYNC-01",
            EquipmentName = "Power Meter Updated",
            CategoryId = category.CategoryId,
            Status = "Available"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>().Or.InstanceOf<ConflictObjectResult>(),
            "Manually changing Status of equipment with an active BorrowDetail breaks state synchronization.");
    }

    [Test]
    public void DbConstraint_DoubleActiveBorrowDetail_ThrowsException()
    {
        var category = _db.SeedCategory();
        var eq = _db.SeedEquipment(category.CategoryId, "EQ-DBL-01", "Centrifuge", "Available");
        var borrower = _db.SeedBorrower();
        var r1 = _db.SeedBorrowRecord(borrower.BorrowerId);
        var r2 = _db.SeedBorrowRecord(borrower.BorrowerId);

        _db.SeedBorrowDetail(r1.BorrowRecordId, eq.EquipmentId, null, "Borrowed");

        using var context = _db.CreateContext();
        context.BorrowDetails.Add(new BorrowDetail
        {
            BorrowRecordId = r2.BorrowRecordId,
            EquipmentId = eq.EquipmentId,
            ActualReturnDate = null,
            ReturnCondition = "Borrowed"
        });

        Assert.That(() => context.SaveChanges(), Throws.InstanceOf<DbUpdateException>(),
            "Filtered unique index IX_BorrowDetails_EquipmentId_Active must block two active borrow records for the same equipment.");
    }
}

