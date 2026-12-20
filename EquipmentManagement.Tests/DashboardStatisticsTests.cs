using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipmentManagement.API.DTOs;
using EquipmentManagement.API.Models;
using EquipmentManagement.Tests.Infrastructure;
using NUnit.Framework;

namespace EquipmentManagement.Tests;

/// <summary>
/// Automated tests for Dashboard Statistics (Hưng – Section 3.5).
/// Mirrors the 5-endpoint parallel aggregation performed by EquipmentManagement.WPF.Views.DashboardView
/// (GET /api/Categories, /api/Equipment, /api/Borrower, /api/BorrowRecords, /api/BorrowDetail)
/// and verifies KPI accuracy across empty state, mixed statuses, overdue rules, and add/borrow/return/delete flows.
/// </summary>
[TestFixture]
public class DashboardStatisticsTests
{
    private EquipmentApiFactory _factory = null!;
    private HttpClient _client = null!;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private sealed record DashboardSnapshot(
        int TotalEquipment,
        int AvailableCount,
        int BorrowedCount,
        int MaintenanceCount,
        int TotalCategories,
        int TotalBorrowers,
        int ActiveLoanItemCount,
        int OverdueRecordCount,
        int OverdueItemCount,
        Dictionary<string, (int Total, int Available)> CategorySummary);

    [SetUp]
    public void SetUp()
    {
        _factory = new EquipmentApiFactory();
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }

    /// <summary>
    /// Fetches all 5 API resources used by DashboardView.LoadDashboardAsync
    /// (awaited sequentially to avoid SQLite single-connection contention in the test harness)
    /// and computes both spec-level (overdue borrow records) and item-level (overdue active items) metrics.
    /// </summary>
    private async Task<DashboardSnapshot> FetchDashboardSnapshotAsync()
    {
        var categoriesResp = await _client.GetAsync("/api/Categories");
        var equipmentResp = await _client.GetAsync("/api/Equipment");
        var borrowersResp = await _client.GetAsync("/api/Borrower");
        var recordsResp = await _client.GetAsync("/api/BorrowRecords");
        var detailsResp = await _client.GetAsync("/api/BorrowDetail");

        Assert.That(categoriesResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(equipmentResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(borrowersResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(recordsResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(detailsResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var categories = await categoriesResp.Content.ReadFromJsonAsync<List<Category>>(JsonOptions) ?? [];
        var equipments = await equipmentResp.Content.ReadFromJsonAsync<List<Equipment>>(JsonOptions) ?? [];
        var borrowers = await borrowersResp.Content.ReadFromJsonAsync<List<Borrower>>(JsonOptions) ?? [];
        var records = await recordsResp.Content.ReadFromJsonAsync<List<BorrowRecord>>(JsonOptions) ?? [];
        var details = await detailsResp.Content.ReadFromJsonAsync<List<BorrowDetail>>(JsonOptions) ?? [];

        int availableCount = equipments.Count(e => e.Status == "Available");
        int borrowedCount = equipments.Count(e => e.Status == "Borrowed");
        int maintenanceCount = equipments.Count(e => e.Status == "Maintenance");

        var recordMap = records.ToDictionary(r => r.BorrowRecordId);
        var activeDetails = details.Where(d => !d.ActualReturnDate.HasValue).ToList();

        // Item-level overdue count (matching DashboardView.xaml.cs)
        int overdueItemCount = activeDetails.Count(d =>
            recordMap.TryGetValue(d.BorrowRecordId, out var rec) && rec.ExpectedReturnDate.Date < DateTime.Today);

        // Record-level overdue count (Business Rule #9: record is overdue if ExpectedReturnDate < Today and >= 1 unreturned item)
        int overdueRecordCount = records.Count(r =>
            r.ExpectedReturnDate.Date < DateTime.Today &&
            details.Any(d => d.BorrowRecordId == r.BorrowRecordId && !d.ActualReturnDate.HasValue));

        var categorySummary = categories.ToDictionary(
            c => c.CategoryName,
            c => (
                Total: equipments.Count(e => e.CategoryId == c.CategoryId),
                Available: equipments.Count(e => e.CategoryId == c.CategoryId && e.Status == "Available")
            ));

        return new DashboardSnapshot(
            TotalEquipment: equipments.Count,
            AvailableCount: availableCount,
            BorrowedCount: borrowedCount,
            MaintenanceCount: maintenanceCount,
            TotalCategories: categories.Count,
            TotalBorrowers: borrowers.Count,
            ActiveLoanItemCount: activeDetails.Count,
            OverdueRecordCount: overdueRecordCount,
            OverdueItemCount: overdueItemCount,
            CategorySummary: categorySummary);
    }

    private async Task<Category> CreateCategoryAsync(string name, string? description = null)
    {
        var resp = await _client.PostAsJsonAsync("/api/Categories", new CategoryDTO
        {
            CategoryName = name,
            Description = description
        });
        Assert.That(resp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        return (await resp.Content.ReadFromJsonAsync<Category>(JsonOptions))!;
    }

    private async Task<Equipment> CreateEquipmentAsync(int categoryId, string code, string name, string status = "Available")
    {
        var resp = await _client.PostAsJsonAsync("/api/Equipment", new EquipmentDTO
        {
            CategoryId = categoryId,
            EquipmentCode = code,
            EquipmentName = name,
            Status = status,
            Note = "Dashboard test unit"
        });
        Assert.That(resp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        return (await resp.Content.ReadFromJsonAsync<Equipment>(JsonOptions))!;
    }

    private async Task<Borrower> CreateBorrowerAsync(string fullName, string email = "hung.test@lab.edu.vn")
    {
        var resp = await _client.PostAsJsonAsync("/api/Borrower", new BorrowerDTO
        {
            FullName = fullName,
            Email = email,
            Phone = "0901234567",
            Department = "Physics Lab"
        });
        Assert.That(resp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        return (await resp.Content.ReadFromJsonAsync<Borrower>(JsonOptions))!;
    }

    // ==================== TC_DASH_001: EMPTY STATE ====================

    [Test]
    public async Task Dashboard_EmptyDatabase_ReturnsAllZeroMetrics()
    {
        var snapshot = await FetchDashboardSnapshotAsync();

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.TotalEquipment, Is.EqualTo(0));
            Assert.That(snapshot.AvailableCount, Is.EqualTo(0));
            Assert.That(snapshot.BorrowedCount, Is.EqualTo(0));
            Assert.That(snapshot.MaintenanceCount, Is.EqualTo(0));
            Assert.That(snapshot.TotalCategories, Is.EqualTo(0));
            Assert.That(snapshot.TotalBorrowers, Is.EqualTo(0));
            Assert.That(snapshot.ActiveLoanItemCount, Is.EqualTo(0));
            Assert.That(snapshot.OverdueRecordCount, Is.EqualTo(0));
            Assert.That(snapshot.OverdueItemCount, Is.EqualTo(0));
            Assert.That(snapshot.CategorySummary, Is.Empty);
        });
    }

    // ==================== TC_DASH_002: MIXED EQUIPMENT STATUSES ====================

    [Test]
    public async Task Dashboard_MixedEquipmentStatuses_CountsEachStatusAccurately()
    {
        var catOptics = await CreateCategoryAsync("Optics");
        var catElec = await CreateCategoryAsync("Electronics");

        await CreateEquipmentAsync(catOptics.CategoryId, "EQ-D01", "Laser Diode", "Available");
        await CreateEquipmentAsync(catOptics.CategoryId, "EQ-D02", "Optical Bench", "Available");
        await CreateEquipmentAsync(catOptics.CategoryId, "EQ-D03", "Broken Lens", "Maintenance");
        var eqToBorrow = await CreateEquipmentAsync(catElec.CategoryId, "EQ-D04", "Oscilloscope", "Available");
        await CreateEquipmentAsync(catElec.CategoryId, "EQ-D05", "Faulty Multimeter", "Maintenance");

        var borrower = await CreateBorrowerAsync("Nguyen Van Hung");
        var recordResp = await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = borrower.BorrowerId,
            BorrowDate = DateTime.Today,
            ExpectedReturnDate = DateTime.Today.AddDays(5),
            Notes = "Lab session"
        });
        Assert.That(recordResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var record = (await recordResp.Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions))!;

        var detailResp = await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = record.BorrowRecordId,
            EquipmentId = eqToBorrow.EquipmentId,
            ActualReturnDate = null,
            ReturnCondition = "Borrowed"
        });
        Assert.That(detailResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var snapshot = await FetchDashboardSnapshotAsync();

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.TotalEquipment, Is.EqualTo(5));
            Assert.That(snapshot.AvailableCount, Is.EqualTo(2));
            Assert.That(snapshot.BorrowedCount, Is.EqualTo(1));
            Assert.That(snapshot.MaintenanceCount, Is.EqualTo(2));
            Assert.That(snapshot.AvailableCount + snapshot.BorrowedCount + snapshot.MaintenanceCount,
                Is.EqualTo(snapshot.TotalEquipment));
            Assert.That(snapshot.TotalCategories, Is.EqualTo(2));
            Assert.That(snapshot.TotalBorrowers, Is.EqualTo(1));
            Assert.That(snapshot.ActiveLoanItemCount, Is.EqualTo(1));
            Assert.That(snapshot.OverdueRecordCount, Is.EqualTo(0));
            Assert.That(snapshot.CategorySummary["Optics"], Is.EqualTo((3, 2)));
            Assert.That(snapshot.CategorySummary["Electronics"], Is.EqualTo((2, 0)));
        });
    }

    // ==================== TC_DASH_003 - TC_DASH_005: OVERDUE LOGIC ====================

    [Test]
    public async Task Dashboard_OverdueLogic_DistinguishesOverdueReturnedAndOnTimeRecords()
    {
        // Seed directly into DB because POST /api/BorrowRecords restricts BorrowDate == Today,
        // so historical overdue records exist from previous days.
        _factory.ExecuteDb(db =>
        {
            var cat = new Category { CategoryName = "Measurement" };
            db.Categories.Add(cat);
            var borrower = new Borrower
            {
                FullName = "Tran Minh Duc",
                Email = "duc.tm@lab.edu.vn",
                Phone = "0911223344",
                Department = "EE"
            };
            db.Borrowers.Add(borrower);
            db.SaveChanges();

            var eq1 = new Equipment { CategoryId = cat.CategoryId, EquipmentCode = "OV-01", EquipmentName = "Meter 1", Status = "Borrowed" };
            var eq2 = new Equipment { CategoryId = cat.CategoryId, EquipmentCode = "OV-02", EquipmentName = "Meter 2", Status = "Available" };
            var eq3 = new Equipment { CategoryId = cat.CategoryId, EquipmentCode = "OV-03", EquipmentName = "Meter 3", Status = "Borrowed" };
            var eq4 = new Equipment { CategoryId = cat.CategoryId, EquipmentCode = "OV-04", EquipmentName = "Meter 4", Status = "Borrowed" };
            db.Equipment.AddRange(eq1, eq2, eq3, eq4);
            db.SaveChanges();

            // Record 1: Overdue (ExpectedReturnDate = yesterday) with 1 unreturned item -> OVERDUE
            var recOverdue = new BorrowRecord
            {
                BorrowerId = borrower.BorrowerId,
                BorrowDate = DateTime.Today.AddDays(-5),
                ExpectedReturnDate = DateTime.Today.AddDays(-1)
            };
            // Record 2: Past ExpectedReturnDate, but item already returned -> NOT OVERDUE
            var recReturnedLate = new BorrowRecord
            {
                BorrowerId = borrower.BorrowerId,
                BorrowDate = DateTime.Today.AddDays(-10),
                ExpectedReturnDate = DateTime.Today.AddDays(-3)
            };
            // Record 3: Due today (ExpectedReturnDate == Today) -> NOT OVERDUE
            var recDueToday = new BorrowRecord
            {
                BorrowerId = borrower.BorrowerId,
                BorrowDate = DateTime.Today.AddDays(-2),
                ExpectedReturnDate = DateTime.Today
            };
            // Record 4: Future ExpectedReturnDate -> NOT OVERDUE
            var recFuture = new BorrowRecord
            {
                BorrowerId = borrower.BorrowerId,
                BorrowDate = DateTime.Today,
                ExpectedReturnDate = DateTime.Today.AddDays(4)
            };
            db.BorrowRecords.AddRange(recOverdue, recReturnedLate, recDueToday, recFuture);
            db.SaveChanges();

            db.BorrowDetails.AddRange(
                new BorrowDetail { BorrowRecordId = recOverdue.BorrowRecordId, EquipmentId = eq1.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed" },
                new BorrowDetail { BorrowRecordId = recReturnedLate.BorrowRecordId, EquipmentId = eq2.EquipmentId, ActualReturnDate = DateTime.Today.AddDays(-1), ReturnCondition = "Available" },
                new BorrowDetail { BorrowRecordId = recDueToday.BorrowRecordId, EquipmentId = eq3.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed" },
                new BorrowDetail { BorrowRecordId = recFuture.BorrowRecordId, EquipmentId = eq4.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed" }
            );
            db.SaveChanges();
        });

        var snapshot = await FetchDashboardSnapshotAsync();

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.TotalEquipment, Is.EqualTo(4));
            Assert.That(snapshot.BorrowedCount, Is.EqualTo(3));
            Assert.That(snapshot.AvailableCount, Is.EqualTo(1));
            Assert.That(snapshot.ActiveLoanItemCount, Is.EqualTo(3));
            Assert.That(snapshot.OverdueRecordCount, Is.EqualTo(1), "Only Record 1 is past ExpectedReturnDate with unreturned equipment.");
            Assert.That(snapshot.OverdueItemCount, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task Dashboard_MultiItemOverdueRecord_CountsAsOneOverdueRecordAndRemainsOverdueOnPartialReturn()
    {
        int detail1Id = 0;
        int eq1Id = 0;
        int recId = 0;

        _factory.ExecuteDb(db =>
        {
            var cat = new Category { CategoryName = "Chemistry" };
            db.Categories.Add(cat);
            var borrower = new Borrower
            {
                FullName = "Le Thi Lan",
                Email = "lan.lt@lab.edu.vn",
                Phone = "0922334455",
                Department = "Chemistry"
            };
            db.Borrowers.Add(borrower);
            db.SaveChanges();

            var eq1 = new Equipment { CategoryId = cat.CategoryId, EquipmentCode = "CH-01", EquipmentName = "Pipette A", Status = "Borrowed" };
            var eq2 = new Equipment { CategoryId = cat.CategoryId, EquipmentCode = "CH-02", EquipmentName = "Pipette B", Status = "Borrowed" };
            db.Equipment.AddRange(eq1, eq2);
            db.SaveChanges();

            var rec = new BorrowRecord
            {
                BorrowerId = borrower.BorrowerId,
                BorrowDate = DateTime.Today.AddDays(-7),
                ExpectedReturnDate = DateTime.Today.AddDays(-2)
            };
            db.BorrowRecords.Add(rec);
            db.SaveChanges();

            var d1 = new BorrowDetail { BorrowRecordId = rec.BorrowRecordId, EquipmentId = eq1.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed" };
            var d2 = new BorrowDetail { BorrowRecordId = rec.BorrowRecordId, EquipmentId = eq2.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed" };
            db.BorrowDetails.AddRange(d1, d2);
            db.SaveChanges();

            detail1Id = d1.BorrowDetailId;
            eq1Id = eq1.EquipmentId;
            recId = rec.BorrowRecordId;
        });

        // Before partial return: 1 overdue record, 2 overdue items
        var beforePartial = await FetchDashboardSnapshotAsync();
        Assert.Multiple(() =>
        {
            Assert.That(beforePartial.OverdueRecordCount, Is.EqualTo(1), "One overdue BorrowRecord with 2 items must count as 1 overdue record (BR #9).");
            Assert.That(beforePartial.OverdueItemCount, Is.EqualTo(2));
            Assert.That(beforePartial.BorrowedCount, Is.EqualTo(2));
        });

        // Partial return: return item 1 as Available -> record is still overdue because item 2 is unreturned
        var returnResp = await _client.PutAsJsonAsync($"/api/BorrowDetail/{detail1Id}", new BorrowDetailDTO
        {
            BorrowRecordId = recId,
            EquipmentId = eq1Id,
            ActualReturnDate = DateTime.Today,
            ReturnCondition = "Available"
        });
        Assert.That(returnResp.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        var afterPartial = await FetchDashboardSnapshotAsync();
        Assert.Multiple(() =>
        {
            Assert.That(afterPartial.OverdueRecordCount, Is.EqualTo(1), "Partially returned overdue record must still be counted as overdue.");
            Assert.That(afterPartial.OverdueItemCount, Is.EqualTo(1));
            Assert.That(afterPartial.AvailableCount, Is.EqualTo(1));
            Assert.That(afterPartial.BorrowedCount, Is.EqualTo(1));
        });
    }

    // ==================== TC_DASH_006 - TC_DASH_009: DYNAMIC UPDATES AFTER TRANSACTIONS ====================

    [Test]
    public async Task Dashboard_DynamicLifecycle_UpdatesAfterAddBorrowAndReturn()
    {
        var cat = await CreateCategoryAsync("Robotics");
        var borrower = await CreateBorrowerAsync("Pham Quoc Huy");

        // Step 1: Add 3 equipment (2 Available, 1 Maintenance)
        var eq1 = await CreateEquipmentAsync(cat.CategoryId, "RB-01", "Servo Motor", "Available");
        var eq2 = await CreateEquipmentAsync(cat.CategoryId, "RB-02", "Lidar Sensor", "Available");
        await CreateEquipmentAsync(cat.CategoryId, "RB-03", "Damaged Arm", "Maintenance");

        var afterAdd = await FetchDashboardSnapshotAsync();
        Assert.Multiple(() =>
        {
            Assert.That(afterAdd.TotalEquipment, Is.EqualTo(3));
            Assert.That(afterAdd.AvailableCount, Is.EqualTo(2));
            Assert.That(afterAdd.BorrowedCount, Is.EqualTo(0));
            Assert.That(afterAdd.MaintenanceCount, Is.EqualTo(1));
            Assert.That(afterAdd.CategorySummary["Robotics"], Is.EqualTo((3, 2)));
        });

        // Step 2: Borrow both available units (eq1 & eq2)
        var recResp = await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = borrower.BorrowerId,
            BorrowDate = DateTime.Today,
            ExpectedReturnDate = DateTime.Today.AddDays(3)
        });
        Assert.That(recResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var rec = (await recResp.Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions))!;

        var d1Resp = await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec.BorrowRecordId,
            EquipmentId = eq1.EquipmentId,
            ActualReturnDate = null,
            ReturnCondition = "Borrowed"
        });
        var d2Resp = await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec.BorrowRecordId,
            EquipmentId = eq2.EquipmentId,
            ActualReturnDate = null,
            ReturnCondition = "Borrowed"
        });
        Assert.That(d1Resp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(d2Resp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var d1 = (await d1Resp.Content.ReadFromJsonAsync<BorrowDetail>(JsonOptions))!;
        var d2 = (await d2Resp.Content.ReadFromJsonAsync<BorrowDetail>(JsonOptions))!;

        var afterBorrow = await FetchDashboardSnapshotAsync();
        Assert.Multiple(() =>
        {
            Assert.That(afterBorrow.TotalEquipment, Is.EqualTo(3));
            Assert.That(afterBorrow.AvailableCount, Is.EqualTo(0));
            Assert.That(afterBorrow.BorrowedCount, Is.EqualTo(2));
            Assert.That(afterBorrow.MaintenanceCount, Is.EqualTo(1));
            Assert.That(afterBorrow.ActiveLoanItemCount, Is.EqualTo(2));
            Assert.That(afterBorrow.CategorySummary["Robotics"], Is.EqualTo((3, 0)));
        });

        // Step 3: Return eq1 as Available
        var ret1Resp = await _client.PutAsJsonAsync($"/api/BorrowDetail/{d1.BorrowDetailId}", new BorrowDetailDTO
        {
            BorrowRecordId = rec.BorrowRecordId,
            EquipmentId = eq1.EquipmentId,
            ActualReturnDate = DateTime.Today,
            ReturnCondition = "Available"
        });
        Assert.That(ret1Resp.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        var afterReturnGood = await FetchDashboardSnapshotAsync();
        Assert.Multiple(() =>
        {
            Assert.That(afterReturnGood.TotalEquipment, Is.EqualTo(3));
            Assert.That(afterReturnGood.AvailableCount, Is.EqualTo(1));
            Assert.That(afterReturnGood.BorrowedCount, Is.EqualTo(1));
            Assert.That(afterReturnGood.MaintenanceCount, Is.EqualTo(1));
            Assert.That(afterReturnGood.ActiveLoanItemCount, Is.EqualTo(1));
            Assert.That(afterReturnGood.CategorySummary["Robotics"], Is.EqualTo((3, 1)));
        });

        // Step 4: Return eq2 as Maintenance
        var ret2Resp = await _client.PutAsJsonAsync($"/api/BorrowDetail/{d2.BorrowDetailId}", new BorrowDetailDTO
        {
            BorrowRecordId = rec.BorrowRecordId,
            EquipmentId = eq2.EquipmentId,
            ActualReturnDate = DateTime.Today,
            ReturnCondition = "Maintenance"
        });
        Assert.That(ret2Resp.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        var afterReturnMaint = await FetchDashboardSnapshotAsync();
        Assert.Multiple(() =>
        {
            Assert.That(afterReturnMaint.TotalEquipment, Is.EqualTo(3));
            Assert.That(afterReturnMaint.AvailableCount, Is.EqualTo(1));
            Assert.That(afterReturnMaint.BorrowedCount, Is.EqualTo(0));
            Assert.That(afterReturnMaint.MaintenanceCount, Is.EqualTo(2));
            Assert.That(afterReturnMaint.ActiveLoanItemCount, Is.EqualTo(0));
            Assert.That(afterReturnMaint.CategorySummary["Robotics"], Is.EqualTo((3, 1)));
        });
    }

    [Test]
    public async Task Dashboard_AfterDeletingUnborrowedEquipmentAndActiveDetail_ReflectsAccurateCounts()
    {
        var cat = await CreateCategoryAsync("Audio");
        var eq1 = await CreateEquipmentAsync(cat.CategoryId, "AU-01", "Microphone", "Available");
        var eq2 = await CreateEquipmentAsync(cat.CategoryId, "AU-02", "Audio Interface", "Available");
        var borrower = await CreateBorrowerAsync("Vo Thi Mai");

        // Borrow eq2
        var recResp = await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = borrower.BorrowerId,
            BorrowDate = DateTime.Today,
            ExpectedReturnDate = DateTime.Today.AddDays(2)
        });
        var rec = (await recResp.Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions))!;
        var detResp = await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec.BorrowRecordId,
            EquipmentId = eq2.EquipmentId,
            ActualReturnDate = null,
            ReturnCondition = "Borrowed"
        });
        var det = (await detResp.Content.ReadFromJsonAsync<BorrowDetail>(JsonOptions))!;

        // Delete unborrowed eq1
        using var delEqReq = new HttpRequestMessage(HttpMethod.Delete, "/api/Equipment")
        {
            Content = JsonContent.Create(new List<int> { eq1.EquipmentId })
        };
        var delEqResp = await _client.SendAsync(delEqReq);
        Assert.That(delEqResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var afterDeleteEq = await FetchDashboardSnapshotAsync();
        Assert.Multiple(() =>
        {
            Assert.That(afterDeleteEq.TotalEquipment, Is.EqualTo(1));
            Assert.That(afterDeleteEq.AvailableCount, Is.EqualTo(0));
            Assert.That(afterDeleteEq.BorrowedCount, Is.EqualTo(1));
        });

        // Delete active borrow detail -> eq2 must restore to Available
        using var delDetReq = new HttpRequestMessage(HttpMethod.Delete, "/api/BorrowDetail")
        {
            Content = JsonContent.Create(new List<int> { det.BorrowDetailId })
        };
        var delDetResp = await _client.SendAsync(delDetReq);
        Assert.That(delDetResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var afterDeleteDet = await FetchDashboardSnapshotAsync();
        Assert.Multiple(() =>
        {
            Assert.That(afterDeleteDet.TotalEquipment, Is.EqualTo(1));
            Assert.That(afterDeleteDet.AvailableCount, Is.EqualTo(1));
            Assert.That(afterDeleteDet.BorrowedCount, Is.EqualTo(0));
            Assert.That(afterDeleteDet.ActiveLoanItemCount, Is.EqualTo(0));
        });
    }
}
