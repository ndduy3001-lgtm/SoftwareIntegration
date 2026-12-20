using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipmentManagement.API.DTOs;
using EquipmentManagement.API.Models;
using EquipmentManagement.Tests.Infrastructure;
using NUnit.Framework;

namespace EquipmentManagement.Tests;

/// <summary>
/// Kiểm thử tích hợp luồng trả thiết bị qua HTTP thật (routing, JSON, status code, EF Core, SQLite).
/// Phối hợp với Hưng cho INT-05, đóng góp cho INT-07 và INT-08.
/// Phạm vi: Backend API + Database. Tầng WPF (giao diện) không nằm trong các test này.
/// </summary>
[TestFixture]
public class ReturnApiIntegrationTests
{
    private EquipmentApiFactory _factory = null!;
    private HttpClient _client = null!;
    private int _categoryId;
    private int _seq;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    [SetUp]
    public void SetUp()
    {
        _factory = new EquipmentApiFactory();
        _client = _factory.CreateClient();
        _seq = 0;
        _categoryId = _factory.ExecuteDb(db =>
        {
            var category = new Category { CategoryName = "Return Integration", Description = "INT-05" };
            db.Categories.Add(category);
            db.SaveChanges();
            return category.CategoryId;
        });
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    // ------------------------------------------------------------------ helpers

    private sealed record LoanSeed(int RecordId, int[] EquipmentIds, int[] DetailIds, int BorrowerId);

    /// <summary>Ghi thẳng vào DB một phiếu mượn đang hoạt động (ngày mượn trong quá khứ nên không đi qua POST BorrowRecords).</summary>
    private LoanSeed SeedLoan(int itemCount, DateTime borrowDate, DateTime expectedReturnDate)
    {
        _seq++;
        int seq = _seq;
        return _factory.ExecuteDb(db =>
        {
            var borrower = new Borrower
            {
                FullName = $"Tran Thi {seq}",
                Email = $"user{seq}@lab.edu.vn",
                Phone = $"09000000{seq:00}",
                Department = "Physics"
            };
            db.Borrowers.Add(borrower);
            db.SaveChanges();

            var record = new BorrowRecord
            {
                BorrowerId = borrower.BorrowerId,
                BorrowDate = borrowDate.Date,
                ExpectedReturnDate = expectedReturnDate.Date
            };
            db.BorrowRecords.Add(record);
            db.SaveChanges();

            var equipments = Enumerable.Range(1, itemCount).Select(i => new Equipment
            {
                EquipmentCode = $"EQ-I{seq:00}-{i:00}",
                EquipmentName = $"Integration Unit {seq}-{i}",
                CategoryId = _categoryId,
                Status = "Borrowed"
            }).ToList();
            db.Equipment.AddRange(equipments);
            db.SaveChanges();

            var details = equipments.Select(e => new BorrowDetail
            {
                BorrowRecordId = record.BorrowRecordId,
                EquipmentId = e.EquipmentId,
                ActualReturnDate = null,
                ReturnCondition = "Borrowed"
            }).ToList();
            db.BorrowDetails.AddRange(details);
            db.SaveChanges();

            return new LoanSeed(
                record.BorrowRecordId,
                equipments.Select(e => e.EquipmentId).ToArray(),
                details.Select(d => d.BorrowDetailId).ToArray(),
                borrower.BorrowerId);
        });
    }

    private Task<HttpResponseMessage> ReturnViaApi(LoanSeed loan, int index, DateTime? actualReturnDate, string condition)
        => _client.PutAsJsonAsync($"/api/BorrowDetail/{loan.DetailIds[index]}", new BorrowDetailDTO
        {
            BorrowRecordId = loan.RecordId,
            EquipmentId = loan.EquipmentIds[index],
            ActualReturnDate = actualReturnDate,
            ReturnCondition = condition
        });

    private async Task<string> EquipmentStatusViaApi(int equipmentId)
    {
        var equipment = await _client.GetFromJsonAsync<Equipment>($"/api/Equipment/{equipmentId}", JsonOptions);
        return equipment!.Status;
    }

    private async Task<BorrowDetail> DetailViaApi(int detailId)
    {
        var detail = await _client.GetFromJsonAsync<BorrowDetail>($"/api/BorrowDetail/{detailId}", JsonOptions);
        return detail!;
    }

    private void AssertConsistent()
    {
        var violations = _factory.ExecuteDb(db => ReturnConsistency.FindViolations(db));
        Assert.That(violations, Is.Empty, "BorrowDetails và Equipment.Status phải nhất quán.");
    }

    // -------------------------------------------------------------- INT-05 chính

    [Test] // INT-05a: trả thiết bị tốt
    public async Task INT05a_ReturnGoodEquipment_ThroughHttp_UpdatesDetailAndEquipment()
    {
        var loan = SeedLoan(1, DateTime.Today.AddDays(-3), DateTime.Today.AddDays(4));

        var response = await ReturnViaApi(loan, 0, DateTime.Today, "Available");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var detail = await DetailViaApi(loan.DetailIds[0]);
        Assert.That(detail.ActualReturnDate, Is.EqualTo(DateTime.Today));
        Assert.That(detail.ReturnCondition, Is.EqualTo("Available"));
        Assert.That(await EquipmentStatusViaApi(loan.EquipmentIds[0]), Is.EqualTo("Available"));
        AssertConsistent();
    }

    [Test] // INT-05b: trả thiết bị cần bảo trì
    public async Task INT05b_ReturnDamagedEquipment_ThroughHttp_SetsMaintenance()
    {
        var loan = SeedLoan(1, DateTime.Today.AddDays(-3), DateTime.Today.AddDays(4));

        var response = await ReturnViaApi(loan, 0, DateTime.Today, "Maintenance");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await EquipmentStatusViaApi(loan.EquipmentIds[0]), Is.EqualTo("Maintenance"));
        Assert.That((await DetailViaApi(loan.DetailIds[0])).ReturnCondition, Is.EqualTo("Maintenance"));
        AssertConsistent();
    }

    [Test] // INT-05c: phiếu nhiều thiết bị, trả từng phần
    public async Task INT05c_PartialReturnOfMultiItemLoan_ThroughHttp_KeepsRemainingBorrowed()
    {
        var loan = SeedLoan(3, DateTime.Today.AddDays(-5), DateTime.Today.AddDays(2));

        Assert.That((await ReturnViaApi(loan, 0, DateTime.Today, "Available")).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That((await ReturnViaApi(loan, 1, DateTime.Today, "Maintenance")).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        Assert.That(await EquipmentStatusViaApi(loan.EquipmentIds[0]), Is.EqualTo("Available"));
        Assert.That(await EquipmentStatusViaApi(loan.EquipmentIds[1]), Is.EqualTo("Maintenance"));
        Assert.That(await EquipmentStatusViaApi(loan.EquipmentIds[2]), Is.EqualTo("Borrowed"));
        Assert.That((await DetailViaApi(loan.DetailIds[2])).ActualReturnDate, Is.Null);
        AssertConsistent();
    }

    [Test] // INT-05d: yêu cầu không hợp lệ không để lại tác dụng phụ
    public async Task INT05d_InvalidReturnRequests_ThroughHttp_DoNotChangeData()
    {
        var loan = SeedLoan(1, DateTime.Today.AddDays(-2), DateTime.Today.AddDays(5));

        var beforeBorrow = await ReturnViaApi(loan, 0, DateTime.Today.AddDays(-3), "Available");
        var badCondition = await ReturnViaApi(loan, 0, DateTime.Today, "Broken");

        Assert.That(beforeBorrow.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(badCondition.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await DetailViaApi(loan.DetailIds[0])).ActualReturnDate, Is.Null);
        Assert.That(await EquipmentStatusViaApi(loan.EquipmentIds[0]), Is.EqualTo("Borrowed"));
        AssertConsistent();
    }

    [Test] // INT-05e: trả chi tiết không tồn tại
    public async Task INT05e_ReturnUnknownDetail_ThroughHttp_Returns404()
    {
        var response = await _client.PutAsJsonAsync("/api/BorrowDetail/9999", new BorrowDetailDTO
        {
            BorrowRecordId = 1,
            EquipmentId = 1,
            ActualReturnDate = DateTime.Today,
            ReturnCondition = "Available"
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test] // INT-05f: vòng đời mượn -> trả -> mượn lại
    public async Task INT05f_BorrowReturnBorrowAgain_ThroughHttp_StaysConsistent()
    {
        var loan = SeedLoan(1, DateTime.Today.AddDays(-4), DateTime.Today.AddDays(3));
        await ReturnViaApi(loan, 0, DateTime.Today, "Available");

        var recordResp = await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = loan.BorrowerId,
            BorrowDate = DateTime.Today,
            ExpectedReturnDate = DateTime.Today.AddDays(7)
        });
        Assert.That(recordResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var newRecord = await recordResp.Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions);

        var detailResp = await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = newRecord!.BorrowRecordId,
            EquipmentId = loan.EquipmentIds[0],
            ActualReturnDate = null,
            ReturnCondition = "Borrowed"
        });

        Assert.That(detailResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(await EquipmentStatusViaApi(loan.EquipmentIds[0]), Is.EqualTo("Borrowed"));
        AssertConsistent();
    }

    [Test] // INT-05g: thiết bị trả vào bảo trì không thể mượn qua API
    public async Task INT05g_EquipmentInMaintenanceAfterReturn_CannotBeBorrowedThroughHttp()
    {
        var loan = SeedLoan(1, DateTime.Today.AddDays(-4), DateTime.Today.AddDays(3));
        await ReturnViaApi(loan, 0, DateTime.Today, "Maintenance");

        var recordResp = await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = loan.BorrowerId,
            BorrowDate = DateTime.Today,
            ExpectedReturnDate = DateTime.Today.AddDays(7)
        });
        var newRecord = await recordResp.Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions);

        var detailResp = await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = newRecord!.BorrowRecordId,
            EquipmentId = loan.EquipmentIds[0],
            ActualReturnDate = null,
            ReturnCondition = "Borrowed"
        });

        Assert.That(detailResp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await EquipmentStatusViaApi(loan.EquipmentIds[0]), Is.EqualTo("Maintenance"));
    }

    // --------------------------------------------------- INT-01: hợp đồng JSON

    [Test] // INT-01-R1
    public async Task JsonContract_BorrowDetail_ExposesFieldsUsedByWpf()
    {
        var loan = SeedLoan(1, DateTime.Today.AddDays(-2), DateTime.Today.AddDays(5));
        await ReturnViaApi(loan, 0, DateTime.Today, "Maintenance");

        var json = await _client.GetStringAsync($"/api/BorrowDetail/{loan.DetailIds[0]}");
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.That(root.TryGetProperty("borrowDetailId", out _), Is.True);
        Assert.That(root.TryGetProperty("borrowRecordId", out _), Is.True);
        Assert.That(root.TryGetProperty("equipmentId", out _), Is.True);
        Assert.That(root.TryGetProperty("actualReturnDate", out var date), Is.True);
        Assert.That(date.ValueKind, Is.EqualTo(JsonValueKind.String));
        Assert.That(root.TryGetProperty("returnCondition", out var condition), Is.True);
        Assert.That(condition.GetString(), Is.EqualTo("Maintenance"));
    }

    [Test] // INT-01-R2
    public async Task JsonContract_UnreturnedDetail_HasNullActualReturnDate()
    {
        var loan = SeedLoan(1, DateTime.Today.AddDays(-2), DateTime.Today.AddDays(5));

        using var doc = JsonDocument.Parse(await _client.GetStringAsync($"/api/BorrowDetail/{loan.DetailIds[0]}"));

        Assert.That(doc.RootElement.TryGetProperty("actualReturnDate", out var date), Is.True);
        Assert.That(date.ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    // ------------------------------------ INT-07 / INT-08: quá hạn và nhất quán

    [Test] // INT-07-R (số quá hạn thay đổi sau khi trả)
    public async Task INT07_OverdueCountFromApiData_DropsAfterReturn()
    {
        var overdue = SeedLoan(2, DateTime.Today.AddDays(-10), DateTime.Today.AddDays(-3));
        SeedLoan(1, DateTime.Today.AddDays(-1), DateTime.Today.AddDays(6));

        async Task<int> OverdueCount()
        {
            var records = await _client.GetFromJsonAsync<List<BorrowRecord>>("/api/BorrowRecords", JsonOptions);
            var details = await _client.GetFromJsonAsync<List<BorrowDetail>>("/api/BorrowDetail", JsonOptions);
            return OverdueRule.CountOverdueItems(records!, details!, DateTime.Today);
        }

        Assert.That(await OverdueCount(), Is.EqualTo(2));
        await ReturnViaApi(overdue, 0, DateTime.Today, "Available");
        Assert.That(await OverdueCount(), Is.EqualTo(1));
        await ReturnViaApi(overdue, 1, DateTime.Today, "Maintenance");
        Assert.That(await OverdueCount(), Is.EqualTo(0));
    }

    [Test] // INT-08-R (phần trả): sau chuỗi trả nhiều phiếu, dữ liệu vẫn nhất quán
    public async Task INT08_ConsistencyAfterSeveralReturns_BorrowDetailsMatchEquipmentStatus()
    {
        var a = SeedLoan(2, DateTime.Today.AddDays(-6), DateTime.Today.AddDays(1));
        var b = SeedLoan(2, DateTime.Today.AddDays(-4), DateTime.Today.AddDays(3));
        AssertConsistent();

        await ReturnViaApi(a, 0, DateTime.Today, "Available");
        await ReturnViaApi(b, 1, DateTime.Today, "Maintenance");
        await ReturnViaApi(a, 1, DateTime.Today, "Available");

        AssertConsistent();
        Assert.That(await EquipmentStatusViaApi(b.EquipmentIds[0]), Is.EqualTo("Borrowed"));
        Assert.That(await EquipmentStatusViaApi(b.EquipmentIds[1]), Is.EqualTo("Maintenance"));
    }

    // ------------------------------------------------ Defect candidates qua HTTP

    [Test] // INT-05h (bản HTTP của TC_RET_019) [Defect candidate]
    public async Task ReopenReturnedDetail_WhenEquipmentBorrowedElsewhere_ShouldNotCauseServerError()
    {
        var loan = SeedLoan(1, DateTime.Today.AddDays(-4), DateTime.Today.AddDays(3));
        await ReturnViaApi(loan, 0, DateTime.Today.AddDays(-1), "Available");

        _factory.ExecuteDb(db =>
        {
            var eq = db.Equipment.Single(e => e.EquipmentId == loan.EquipmentIds[0]);
            eq.Status = "Borrowed";
            var record = new BorrowRecord
            {
                BorrowerId = loan.BorrowerId,
                BorrowDate = DateTime.Today,
                ExpectedReturnDate = DateTime.Today.AddDays(3)
            };
            db.BorrowRecords.Add(record);
            db.SaveChanges();
            db.BorrowDetails.Add(new BorrowDetail
            {
                BorrowRecordId = record.BorrowRecordId,
                EquipmentId = eq.EquipmentId,
                ActualReturnDate = null,
                ReturnCondition = "Borrowed"
            });
            db.SaveChanges();
        });

        HttpResponseMessage? response = null;
        Exception? error = null;
        try { response = await ReturnViaApi(loan, 0, null, ""); }
        catch (Exception ex) { error = ex; }

        Assert.That(error, Is.Null, "API ném ngoại lệ chưa xử lý khi vi phạm unique index.");
        Assert.That((int)response!.StatusCode, Is.LessThan(500),
            "Vi phạm unique index nên được trả về 400/409 thay vì 500.");
    }
}
