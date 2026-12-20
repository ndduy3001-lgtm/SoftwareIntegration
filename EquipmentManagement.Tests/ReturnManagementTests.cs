using EquipmentManagement.API.Controllers;
using EquipmentManagement.API.DTOs;
using EquipmentManagement.API.Models;
using EquipmentManagement.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace EquipmentManagement.Tests;

/// <summary>
/// Kiểm thử chức năng "Quản lý trả thiết bị" (Minh) ở mức Controller + SQLite in-memory.
/// Mã Test Case: TC_RET_xxx (xem tài liệu Test Case Minh).
/// Các test gắn "[Defect candidate]" mô tả hành vi ĐÚNG theo nghiệp vụ; mã nguồn hiện tại
/// có thể không đạt. Không ghi Pass/Fail trước khi chạy thật.
/// </summary>
[TestFixture]
public class ReturnManagementTests
{
    private SqliteTestDatabase _db = null!;
    private int _categoryId;
    private int _borrowerId;
    private int _seq;

    [SetUp]
    public void SetUp()
    {
        _db = new SqliteTestDatabase();
        _categoryId = _db.SeedCategory().CategoryId;
        _borrowerId = _db.SeedBorrower().BorrowerId;
        _seq = 0;
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    // ------------------------------------------------------------------ helpers

    private sealed record Loan(BorrowRecord Record, List<Equipment> Equipments, List<BorrowDetail> Details);

    /// <summary>Tạo phiếu mượn có <paramref name="itemCount"/> thiết bị đang được mượn (chưa trả).</summary>
    private Loan SeedActiveLoan(int itemCount = 1, DateTime? borrowDate = null, DateTime? expectedReturnDate = null)
    {
        var bDate = (borrowDate ?? DateTime.Today.AddDays(-3)).Date;
        var eDate = (expectedReturnDate ?? bDate.AddDays(7)).Date;
        var record = _db.SeedBorrowRecord(_borrowerId, bDate, eDate);

        var equipments = new List<Equipment>();
        var details = new List<BorrowDetail>();
        for (int i = 0; i < itemCount; i++)
        {
            _seq++;
            var eq = _db.SeedEquipment(_categoryId, $"EQ-RT{_seq:000}", $"Return Unit {_seq}", "Borrowed");
            var det = _db.SeedBorrowDetail(record.BorrowRecordId, eq.EquipmentId, null, "Borrowed");
            equipments.Add(eq);
            details.Add(det);
        }
        return new Loan(record, equipments, details);
    }

    private async Task<IActionResult> ReturnAsync(BorrowDetail detail, DateTime? actualReturnDate, string condition)
    {
        using var context = _db.CreateContext();
        var controller = new BorrowDetailController(context);
        return await controller.EditBorrowDetail(detail.BorrowDetailId, new BorrowDetailDTO
        {
            BorrowRecordId = detail.BorrowRecordId,
            EquipmentId = detail.EquipmentId,
            ActualReturnDate = actualReturnDate,
            ReturnCondition = condition
        });
    }

    private string StatusOf(int equipmentId)
    {
        using var context = _db.CreateContext();
        return context.Equipment.AsNoTracking().Single(e => e.EquipmentId == equipmentId).Status;
    }

    private BorrowDetail Reload(BorrowDetail detail)
    {
        using var context = _db.CreateContext();
        return context.BorrowDetails.AsNoTracking().Single(d => d.BorrowDetailId == detail.BorrowDetailId);
    }

    private void AssertDataConsistent()
    {
        using var context = _db.CreateContext();
        Assert.That(ReturnConsistency.FindViolations(context), Is.Empty,
            "Equipment.Status phải khớp với các BorrowDetails chưa trả.");
    }

    // ------------------------------------------- 1. Ghi nhận ngày trả thực tế

    [Test] // TC_RET_001
    public async Task Return_GoodCondition_Today_RecordsDateAndSetsAvailable()
    {
        var loan = SeedActiveLoan();

        var result = await ReturnAsync(loan.Details[0], DateTime.Today, "Available");

        Assert.That(result, Is.InstanceOf<NoContentResult>());
        var saved = Reload(loan.Details[0]);
        Assert.That(saved.ActualReturnDate, Is.EqualTo(DateTime.Today));
        Assert.That(saved.ReturnCondition, Is.EqualTo("Available"));
        Assert.That(StatusOf(loan.Equipments[0].EquipmentId), Is.EqualTo("Available"));
        AssertDataConsistent();
    }

    [Test] // TC_RET_002 (biên: ngày trả = ngày mượn)
    public async Task Return_ActualDateEqualsBorrowDate_IsAccepted()
    {
        var borrowDate = DateTime.Today.AddDays(-2);
        var loan = SeedActiveLoan(1, borrowDate, borrowDate.AddDays(5));

        var result = await ReturnAsync(loan.Details[0], borrowDate, "Available");

        Assert.That(result, Is.InstanceOf<NoContentResult>());
        Assert.That(Reload(loan.Details[0]).ActualReturnDate, Is.EqualTo(borrowDate));
        Assert.That(StatusOf(loan.Equipments[0].EquipmentId), Is.EqualTo("Available"));
    }

    [Test] // TC_RET_003 (Business Rule: ngày trả thực tế không trước ngày mượn)
    public async Task Return_ActualDateBeforeBorrowDate_ReturnsBadRequestAndKeepsState()
    {
        var loan = SeedActiveLoan(1, DateTime.Today.AddDays(-2), DateTime.Today.AddDays(5));

        var result = await ReturnAsync(loan.Details[0], DateTime.Today.AddDays(-3), "Available");

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
        Assert.That(Reload(loan.Details[0]).ActualReturnDate, Is.Null);
        Assert.That(StatusOf(loan.Equipments[0].EquipmentId), Is.EqualTo("Borrowed"));
        AssertDataConsistent();
    }

    [Test] // TC_RET_004 (thành phần giờ phải bị loại bỏ)
    public async Task Return_ActualDateWithTimeComponent_IsStoredAsDateOnly()
    {
        var loan = SeedActiveLoan();
        var withTime = DateTime.Today.AddHours(15).AddMinutes(42);

        var result = await ReturnAsync(loan.Details[0], withTime, "Available");

        Assert.That(result, Is.InstanceOf<NoContentResult>());
        Assert.That(Reload(loan.Details[0]).ActualReturnDate, Is.EqualTo(DateTime.Today));
    }

    [Test] // TC_RET_005 (đặc tả không cấm ngày trả ở tương lai -> kiểm thử đặc trưng hành vi)
    public async Task Return_ActualDateInFuture_CharacterizationOfCurrentBehavior()
    {
        var loan = SeedActiveLoan();

        var result = await ReturnAsync(loan.Details[0], DateTime.Today.AddDays(5), "Available");

        // Đặc tả không có quy tắc về ngày trả tương lai. Test ghi lại hành vi hiện tại;
        // nếu nhóm quyết định cấm, đổi assertion sang BadRequestObjectResult.
        Assert.That(result, Is.InstanceOf<NoContentResult>());
    }

    [Test] // TC_RET_006 (trả muộn vẫn được chấp nhận)
    public async Task Return_LateReturnAfterExpectedDate_IsAcceptedAndSetsAvailable()
    {
        var loan = SeedActiveLoan(1, DateTime.Today.AddDays(-10), DateTime.Today.AddDays(-5));

        var result = await ReturnAsync(loan.Details[0], DateTime.Today, "Available");

        Assert.That(result, Is.InstanceOf<NoContentResult>());
        Assert.That(StatusOf(loan.Equipments[0].EquipmentId), Is.EqualTo("Available"));
        AssertDataConsistent();
    }

    // ----------------------------------------- 2. Ghi nhận tình trạng thiết bị

    [Test] // TC_RET_007 (Business Rule: trả tốt -> Available)
    public async Task Return_ConditionAvailable_SetsEquipmentAvailable()
    {
        var loan = SeedActiveLoan();

        await ReturnAsync(loan.Details[0], DateTime.Today, "Available");

        Assert.That(StatusOf(loan.Equipments[0].EquipmentId), Is.EqualTo("Available"));
    }

    [Test] // TC_RET_008 (điều kiện rỗng mặc định là tốt)
    public async Task Return_EmptyCondition_DefaultsToAvailable()
    {
        var loan = SeedActiveLoan();

        var result = await ReturnAsync(loan.Details[0], DateTime.Today, "");

        Assert.That(result, Is.InstanceOf<NoContentResult>());
        Assert.That(StatusOf(loan.Equipments[0].EquipmentId), Is.EqualTo("Available"));
    }

    [Test] // TC_RET_009 (Business Rule: cần bảo trì -> Maintenance)
    public async Task Return_ConditionMaintenance_SetsEquipmentMaintenance()
    {
        var loan = SeedActiveLoan();

        var result = await ReturnAsync(loan.Details[0], DateTime.Today, "Maintenance");

        Assert.That(result, Is.InstanceOf<NoContentResult>());
        Assert.That(StatusOf(loan.Equipments[0].EquipmentId), Is.EqualTo("Maintenance"));
        Assert.That(Reload(loan.Details[0]).ReturnCondition, Is.EqualTo("Maintenance"));
        AssertDataConsistent();
    }

    [TestCase("maintenance", "Maintenance")]
    [TestCase("MAINTENANCE", "Maintenance")]
    [TestCase("  Maintenance  ", "Maintenance")]
    [TestCase("available", "Available")]
    [TestCase("  AVAILABLE ", "Available")]
    public async Task Return_ConditionCaseAndWhitespace_IsNormalizedToStatus(string input, string expectedStatus) // TC_RET_010
    {
        var loan = SeedActiveLoan();

        var result = await ReturnAsync(loan.Details[0], DateTime.Today, input);

        Assert.That(result, Is.InstanceOf<NoContentResult>());
        Assert.That(StatusOf(loan.Equipments[0].EquipmentId), Is.EqualTo(expectedStatus));
        Assert.That(Reload(loan.Details[0]).ReturnCondition, Is.EqualTo(input.Trim()),
            "ReturnCondition lưu vào DB phải được Trim().");
    }

    [TestCase("Broken")]
    [TestCase("Damaged")]
    [TestCase("Borrowed")]
    [TestCase("Lost")]
    public async Task Return_InvalidCondition_ReturnsBadRequestAndKeepsState(string condition) // TC_RET_011
    {
        var loan = SeedActiveLoan();

        var result = await ReturnAsync(loan.Details[0], DateTime.Today, condition);

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
        Assert.That(Reload(loan.Details[0]).ActualReturnDate, Is.Null);
        Assert.That(StatusOf(loan.Equipments[0].EquipmentId), Is.EqualTo("Borrowed"));
        AssertDataConsistent();
    }

    // ---------------------------------------------- 3. Trạng thái sau khi trả

    [Test] // TC_RET_012
    public async Task Return_DoesNotDeleteBorrowHistory()
    {
        var loan = SeedActiveLoan();

        await ReturnAsync(loan.Details[0], DateTime.Today, "Available");

        using var context = _db.CreateContext();
        Assert.That(await context.BorrowDetails.CountAsync(), Is.EqualTo(1));
        Assert.That(await context.BorrowRecords.CountAsync(), Is.EqualTo(1));
    }

    [Test] // TC_RET_013
    public async Task AfterReturnAsMaintenance_EquipmentCannotBeBorrowedAgain()
    {
        var loan = SeedActiveLoan();
        await ReturnAsync(loan.Details[0], DateTime.Today, "Maintenance");
        var newRecord = _db.SeedBorrowRecord(_borrowerId, DateTime.Today, DateTime.Today.AddDays(3));

        using var context = _db.CreateContext();
        var controller = new BorrowDetailController(context);
        var result = await controller.CreateBorrowDetail(new BorrowDetailDTO
        {
            BorrowRecordId = newRecord.BorrowRecordId,
            EquipmentId = loan.Equipments[0].EquipmentId,
            ActualReturnDate = null,
            ReturnCondition = "Borrowed"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
        Assert.That(StatusOf(loan.Equipments[0].EquipmentId), Is.EqualTo("Maintenance"));
    }

    [Test] // TC_RET_014
    public async Task AfterReturnAsAvailable_EquipmentCanBeBorrowedAgain()
    {
        var loan = SeedActiveLoan();
        await ReturnAsync(loan.Details[0], DateTime.Today, "Available");
        var newRecord = _db.SeedBorrowRecord(_borrowerId, DateTime.Today, DateTime.Today.AddDays(3));

        using var context = _db.CreateContext();
        var controller = new BorrowDetailController(context);
        var result = await controller.CreateBorrowDetail(new BorrowDetailDTO
        {
            BorrowRecordId = newRecord.BorrowRecordId,
            EquipmentId = loan.Equipments[0].EquipmentId,
            ActualReturnDate = null,
            ReturnCondition = "Borrowed"
        });

        Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
        Assert.That(StatusOf(loan.Equipments[0].EquipmentId), Is.EqualTo("Borrowed"));
        AssertDataConsistent();
    }

    // ------------------------------------------------------ 4. Thiết bị chưa trả

    [Test] // TC_RET_015
    public async Task UnreturnedDetail_HasNullReturnDate_AndEquipmentStaysBorrowed()
    {
        var loan = SeedActiveLoan();

        using var context = _db.CreateContext();
        var controller = new BorrowDetailController(context);
        var result = await controller.GetBorrowDetailById(loan.Details[0].BorrowDetailId);

        var ok = result as OkObjectResult;
        Assert.That(ok, Is.Not.Null);
        var detail = (BorrowDetail)ok!.Value!;
        Assert.That(detail.ActualReturnDate, Is.Null);
        Assert.That(StatusOf(loan.Equipments[0].EquipmentId), Is.EqualTo("Borrowed"));
    }

    [Test] // TC_RET_016
    public async Task Return_NonExistentDetail_ReturnsNotFound()
    {
        using var context = _db.CreateContext();
        var controller = new BorrowDetailController(context);

        var result = await controller.EditBorrowDetail(9999, new BorrowDetailDTO
        {
            BorrowRecordId = 1,
            EquipmentId = 1,
            ActualReturnDate = DateTime.Today,
            ReturnCondition = "Available"
        });

        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }

    [Test] // TC_RET_017 (hủy ghi nhận trả: ActualReturnDate = null)
    public async Task ClearingReturnDate_ReopensLoanAndSetsEquipmentBorrowed()
    {
        var loan = SeedActiveLoan();
        await ReturnAsync(loan.Details[0], DateTime.Today, "Available");

        var result = await ReturnAsync(loan.Details[0], null, "");

        Assert.That(result, Is.InstanceOf<NoContentResult>());
        Assert.That(Reload(loan.Details[0]).ActualReturnDate, Is.Null);
        Assert.That(StatusOf(loan.Equipments[0].EquipmentId), Is.EqualTo("Borrowed"));
        AssertDataConsistent();
    }

    [Test] // TC_RET_018 [Defect candidate] trả lần hai cho chi tiết đã trả
    public async Task Return_AlreadyReturnedDetail_ShouldBeRejected()
    {
        var loan = SeedActiveLoan();
        await ReturnAsync(loan.Details[0], DateTime.Today.AddDays(-1), "Available");

        var secondReturn = await ReturnAsync(loan.Details[0], DateTime.Today, "Maintenance");

        Assert.That(secondReturn, Is.InstanceOf<BadRequestObjectResult>().Or.InstanceOf<ConflictObjectResult>(),
            "Chi tiết đã trả không nên bị ghi đè ngày trả/tình trạng bằng một lần trả khác.");
        Assert.That(Reload(loan.Details[0]).ActualReturnDate, Is.EqualTo(DateTime.Today.AddDays(-1)));
        Assert.That(StatusOf(loan.Equipments[0].EquipmentId), Is.EqualTo("Available"));
    }

    [Test] // TC_RET_019 [Defect candidate] mở lại phiếu đã trả khi thiết bị đang được mượn ở phiếu khác
    public async Task ReopenReturnedDetail_WhenEquipmentBorrowedElsewhere_ShouldNotThrow()
    {
        var first = SeedActiveLoan();
        await ReturnAsync(first.Details[0], DateTime.Today.AddDays(-1), "Available");
        var secondRecord = _db.SeedBorrowRecord(_borrowerId, DateTime.Today, DateTime.Today.AddDays(3));
        using (var ctx = _db.CreateContext())
        {
            var eq = ctx.Equipment.Single(e => e.EquipmentId == first.Equipments[0].EquipmentId);
            eq.Status = "Borrowed";
            ctx.SaveChanges();
        }
        _db.SeedBorrowDetail(secondRecord.BorrowRecordId, first.Equipments[0].EquipmentId, null, "Borrowed");

        IActionResult? result = null;
        await Assert.DoesNotThrowAsync(async () => result = await ReturnAsync(first.Details[0], null, ""),
            "Vi phạm unique index phải được API chuyển thành 400/409, không phải lỗi 500.");

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>().Or.InstanceOf<ConflictObjectResult>());
    }

    // ----------------------------------- 5. Phiếu nhiều thiết bị, trả một phần

    [Test] // TC_RET_020
    public async Task PartialReturn_OnlyReturnedItemChangesStatus()
    {
        var loan = SeedActiveLoan(2);

        var result = await ReturnAsync(loan.Details[0], DateTime.Today, "Available");

        Assert.That(result, Is.InstanceOf<NoContentResult>());
        Assert.That(StatusOf(loan.Equipments[0].EquipmentId), Is.EqualTo("Available"));
        Assert.That(StatusOf(loan.Equipments[1].EquipmentId), Is.EqualTo("Borrowed"));
        Assert.That(Reload(loan.Details[1]).ActualReturnDate, Is.Null);
        AssertDataConsistent();
    }

    [Test] // TC_RET_021
    public async Task PartialReturn_MixedConditions_EachItemGetsOwnStatus()
    {
        var loan = SeedActiveLoan(3);

        await ReturnAsync(loan.Details[0], DateTime.Today, "Available");
        await ReturnAsync(loan.Details[1], DateTime.Today, "Maintenance");

        Assert.That(StatusOf(loan.Equipments[0].EquipmentId), Is.EqualTo("Available"));
        Assert.That(StatusOf(loan.Equipments[1].EquipmentId), Is.EqualTo("Maintenance"));
        Assert.That(StatusOf(loan.Equipments[2].EquipmentId), Is.EqualTo("Borrowed"));
        AssertDataConsistent();
    }

    [Test] // TC_RET_022
    public async Task ReturnAllItems_LeavesNoActiveDetail()
    {
        var loan = SeedActiveLoan(2);

        await ReturnAsync(loan.Details[0], DateTime.Today, "Available");
        await ReturnAsync(loan.Details[1], DateTime.Today, "Maintenance");

        using var context = _db.CreateContext();
        Assert.That(await context.BorrowDetails.CountAsync(d => d.ActualReturnDate == null), Is.EqualTo(0));
        AssertDataConsistent();
    }

    // ------------------------------------------------------ 6. Xác định quá hạn

    private (BorrowRecord record, List<BorrowDetail> details) LoadRecord(int recordId)
    {
        using var context = _db.CreateContext();
        var record = context.BorrowRecords.AsNoTracking().Single(r => r.BorrowRecordId == recordId);
        var details = context.BorrowDetails.AsNoTracking().Where(d => d.BorrowRecordId == recordId).ToList();
        return (record, details);
    }

    [Test] // TC_RET_023 (Business Rule: quá hạn)
    public void Overdue_ExpectedDatePassed_WithUnreturnedItem_IsOverdue()
    {
        var loan = SeedActiveLoan(1, DateTime.Today.AddDays(-10), DateTime.Today.AddDays(-1));

        var (record, details) = LoadRecord(loan.Record.BorrowRecordId);

        Assert.That(OverdueRule.IsRecordOverdue(record, details, DateTime.Today), Is.True);
    }

    [Test] // TC_RET_024 (biên: ngày trả dự kiến = hôm nay)
    public void Overdue_ExpectedDateIsToday_IsNotOverdue()
    {
        var loan = SeedActiveLoan(1, DateTime.Today.AddDays(-3), DateTime.Today);

        var (record, details) = LoadRecord(loan.Record.BorrowRecordId);

        Assert.That(OverdueRule.IsRecordOverdue(record, details, DateTime.Today), Is.False);
    }

    [Test] // TC_RET_025
    public void Overdue_ExpectedDateInFuture_IsNotOverdue()
    {
        var loan = SeedActiveLoan(1, DateTime.Today.AddDays(-1), DateTime.Today.AddDays(5));

        var (record, details) = LoadRecord(loan.Record.BorrowRecordId);

        Assert.That(OverdueRule.IsRecordOverdue(record, details, DateTime.Today), Is.False);
    }

    [Test] // TC_RET_026
    public async Task Overdue_PastExpectedDate_ButAllReturned_IsNotOverdue()
    {
        var loan = SeedActiveLoan(2, DateTime.Today.AddDays(-10), DateTime.Today.AddDays(-4));
        await ReturnAsync(loan.Details[0], DateTime.Today, "Available");
        await ReturnAsync(loan.Details[1], DateTime.Today, "Available");

        var (record, details) = LoadRecord(loan.Record.BorrowRecordId);

        Assert.That(OverdueRule.IsRecordOverdue(record, details, DateTime.Today), Is.False);
    }

    [Test] // TC_RET_027
    public async Task Overdue_PartialReturn_StaysOverdueUntilLastItemReturned()
    {
        var loan = SeedActiveLoan(2, DateTime.Today.AddDays(-10), DateTime.Today.AddDays(-4));

        await ReturnAsync(loan.Details[0], DateTime.Today, "Available");
        var (record1, details1) = LoadRecord(loan.Record.BorrowRecordId);
        Assert.That(OverdueRule.IsRecordOverdue(record1, details1, DateTime.Today), Is.True,
            "Còn một thiết bị chưa trả thì phiếu vẫn quá hạn.");

        await ReturnAsync(loan.Details[1], DateTime.Today, "Available");
        var (record2, details2) = LoadRecord(loan.Record.BorrowRecordId);
        Assert.That(OverdueRule.IsRecordOverdue(record2, details2, DateTime.Today), Is.False);
    }

    [Test] // TC_RET_028
    public async Task Overdue_ItemCount_DecreasesAfterEachReturn()
    {
        var overdue = SeedActiveLoan(2, DateTime.Today.AddDays(-10), DateTime.Today.AddDays(-4));
        var onTime = SeedActiveLoan(1, DateTime.Today.AddDays(-1), DateTime.Today.AddDays(6));

        int Count()
        {
            using var context = _db.CreateContext();
            return OverdueRule.CountOverdueItems(
                context.BorrowRecords.AsNoTracking().ToList(),
                context.BorrowDetails.AsNoTracking().ToList(),
                DateTime.Today);
        }

        Assert.That(Count(), Is.EqualTo(2));
        await ReturnAsync(overdue.Details[0], DateTime.Today, "Available");
        Assert.That(Count(), Is.EqualTo(1));
        await ReturnAsync(overdue.Details[1], DateTime.Today, "Maintenance");
        Assert.That(Count(), Is.EqualTo(0));
        Assert.That(onTime.Details, Has.Count.EqualTo(1));
    }

    // -------------------- 7. Ghi nhận trả khi tạo chi tiết (POST /api/BorrowDetail)

    [Test] // TC_RET_029 [Defect candidate]
    public async Task CreateReturnedDetail_ActualDateBeforeBorrowDate_ShouldBeRejected()
    {
        var eq = _db.SeedEquipment(_categoryId, "EQ-RTC01", "Create Returned 1", "Available");
        var record = _db.SeedBorrowRecord(_borrowerId, DateTime.Today, DateTime.Today.AddDays(5));

        using var context = _db.CreateContext();
        var controller = new BorrowDetailController(context);
        var result = await controller.CreateBorrowDetail(new BorrowDetailDTO
        {
            BorrowRecordId = record.BorrowRecordId,
            EquipmentId = eq.EquipmentId,
            ActualReturnDate = DateTime.Today.AddDays(-5),
            ReturnCondition = "Available"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>(),
            "Business Rule: ngày trả thực tế không được trước ngày mượn, kể cả khi tạo chi tiết đã trả sẵn.");
    }

    [Test] // TC_RET_030 [Defect candidate]
    public async Task CreateReturnedDetail_InvalidCondition_ShouldBeRejected()
    {
        var eq = _db.SeedEquipment(_categoryId, "EQ-RTC02", "Create Returned 2", "Available");
        var record = _db.SeedBorrowRecord(_borrowerId, DateTime.Today, DateTime.Today.AddDays(5));

        using var context = _db.CreateContext();
        var controller = new BorrowDetailController(context);
        var result = await controller.CreateBorrowDetail(new BorrowDetailDTO
        {
            BorrowRecordId = record.BorrowRecordId,
            EquipmentId = eq.EquipmentId,
            ActualReturnDate = DateTime.Today,
            ReturnCondition = "Broken"
        });

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>(),
            "Tình trạng trả chỉ được là Available hoặc Maintenance (như EditBorrowDetail).");
    }
}