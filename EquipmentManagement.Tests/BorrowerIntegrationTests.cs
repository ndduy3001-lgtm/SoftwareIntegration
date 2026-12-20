using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using EquipmentManagement.API.DTOs;
using EquipmentManagement.API.Models;
using EquipmentManagement.Tests.Infrastructure;
using NUnit.Framework;

namespace EquipmentManagement.Tests;

/// <summary>
/// HTTP-level functional & integration tests for Borrower Management and INT-06 (Mạnh + Kiên + Hưng).
/// Tests end-to-end ASP.NET Core routing, JSON serialization, ModelState validation,
/// server-side search by name, and Borrower <-> BorrowRecord <-> BorrowDetail <-> Equipment linkages.
/// </summary>
[TestFixture]
public class BorrowerIntegrationTests
{
    private EquipmentApiFactory _factory = null!;
    private HttpClient _client = null!;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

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

    // ==================== HTTP CRUD & VALIDATION ====================

    [Test]
    public async Task HttpRoundTrip_CreateReadUpdateDeleteBorrower_WorksEndToEnd()
    {
        // 1. Create
        var createResp = await _client.PostAsJsonAsync("/api/Borrower", new BorrowerDTO
        {
            FullName = "Nguyen Van Manh",
            Email = "manh@lab.edu.vn",
            Phone = "0912345678",
            Department = "Software Engineering"
        });
        Assert.That(createResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var created = await createResp.Content.ReadFromJsonAsync<Borrower>(JsonOptions);
        Assert.That(created, Is.Not.Null);
        Assert.That(created!.BorrowerId, Is.GreaterThan(0));

        // 2. Get by ID
        var getResp = await _client.GetAsync($"/api/Borrower/{created.BorrowerId}");
        Assert.That(getResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var fetched = await getResp.Content.ReadFromJsonAsync<Borrower>(JsonOptions);
        Assert.That(fetched!.FullName, Is.EqualTo("Nguyen Van Manh"));

        // 3. Update
        var putResp = await _client.PutAsJsonAsync($"/api/Borrower/{created.BorrowerId}", new BorrowerDTO
        {
            FullName = "Nguyen Van Manh Updated",
            Email = "manh.updated@lab.edu.vn",
            Phone = "0987654321",
            Department = "QA Lab"
        });
        Assert.That(putResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        // 4. Delete
        using var deleteReq = new HttpRequestMessage(HttpMethod.Delete, "/api/Borrower")
        {
            Content = JsonContent.Create(new List<int> { created.BorrowerId })
        };
        var deleteResp = await _client.SendAsync(deleteReq);
        Assert.That(deleteResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        // 5. Verify deleted -> 404
        var afterDeleteResp = await _client.GetAsync($"/api/Borrower/{created.BorrowerId}");
        Assert.That(afterDeleteResp.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [TestCase("FullName", 101)]
    [TestCase("Email", 151)]
    [TestCase("Phone", 21)]
    [TestCase("Department", 101)]
    public async Task HttpValidation_BorrowerExceedingMaxLengths_ShouldReturn400(string fieldName, int length)
    {
        // Defect candidate (DEF-BRW-004): BorrowerDTO lacks [StringLength]/[MaxLength] attributes matching DB schema.
        var dto = new BorrowerDTO
        {
            FullName = fieldName == "FullName" ? new string('N', length) : "Valid Name",
            Email = fieldName == "Email" ? new string('e', length - 11) + "@lab.edu.vn" : "valid@lab.edu.vn",
            Phone = fieldName == "Phone" ? new string('9', length) : "0901234567",
            Department = fieldName == "Department" ? new string('D', length) : "IT"
        };

        var response = await _client.PostAsJsonAsync("/api/Borrower", dto);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
            $"BorrowerDTO.{fieldName} exceeding DB max length ({length} chars) should return 400 BadRequest rather than risking SQL Server truncation error.");
    }

    [Test]
    public async Task HttpValidation_NullRequiredFieldPayload_Returns400()
    {
        const string json = """{"fullName": null, "email": null, "phone": null, "department": null}""";
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/Borrower", content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task HttpGetBorrower_NonNumericRouteId_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/Borrower/abc");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    // ==================== SEARCH BORROWER BY NAME ====================

    private void SeedSearchBorrowers()
    {
        _factory.ExecuteDb(db =>
        {
            db.Borrowers.AddRange(
                new Borrower { FullName = "Nguyen Van A", Email = "a@lab.edu.vn", Phone = "0901111111", Department = "Electronics" },
                new Borrower { FullName = "Tran Thi Bich", Email = "bich@lab.edu.vn", Phone = "0902222222", Department = "Chemistry" },
                new Borrower { FullName = "Tran Quoc Cuong", Email = "cuong@lab.edu.vn", Phone = "0903333333", Department = "Physics" }
            );
            db.SaveChanges();
        });
    }

    [Test]
    public async Task SearchBorrower_ExactName_ShouldReturnMatchingBorrower()
    {
        // Defect candidate (DEF-BRW-005): GET /api/Borrower does not support server-side ?search= filtering.
        SeedSearchBorrowers();

        var response = await _client.GetAsync("/api/Borrower?search=Nguyen%20Van%20A");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var items = await response.Content.ReadFromJsonAsync<List<Borrower>>(JsonOptions);
        Assert.That(items, Is.Not.Null);
        Assert.That(items!.Select(b => b.FullName), Is.EquivalentTo(new[] { "Nguyen Van A" }),
            "GET /api/Borrower?search= should return only borrowers matching the exact name.");
    }

    [Test]
    public async Task SearchBorrower_PartialNameCaseInsensitive_ShouldReturnMatches()
    {
        // Defect candidate (DEF-BRW-005): GET /api/Borrower ignores ?search= query parameter.
        SeedSearchBorrowers();

        var response = await _client.GetAsync("/api/Borrower?search=tran");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var items = await response.Content.ReadFromJsonAsync<List<Borrower>>(JsonOptions);
        Assert.That(items, Is.Not.Null);
        Assert.That(items!.Select(b => b.FullName),
            Is.EquivalentTo(new[] { "Tran Thi Bich", "Tran Quoc Cuong" }),
            "GET /api/Borrower?search=tran should filter borrowers case-insensitively by partial name.");
    }

    [Test]
    public async Task SearchBorrower_NoMatches_ShouldReturnEmptyList()
    {
        // Defect candidate (DEF-BRW-005): GET /api/Borrower returns all borrowers when ?search= has no matches.
        SeedSearchBorrowers();

        var response = await _client.GetAsync("/api/Borrower?search=KhongTonTaiXYZ");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var items = await response.Content.ReadFromJsonAsync<List<Borrower>>(JsonOptions);
        Assert.That(items, Is.Not.Null);
        Assert.That(items!, Is.Empty,
            "GET /api/Borrower?search= should return an empty list when no borrower matches.");
    }

    // ==================== INT-06: BORROWER <-> BORROW RECORD <-> EQUIPMENT ====================

    [Test]
    public async Task INT06_CreateBorrowRecordAndDetails_LinksBorrowerAndMultipleEquipmentsConsistently()
    {
        // Seed category & 2 available equipments
        int eq1Id = 0, eq2Id = 0;
        _factory.ExecuteDb(db =>
        {
            var cat = new Category { CategoryName = "Lab Instruments", Description = "Test category" };
            db.Categories.Add(cat);
            db.SaveChanges();

            var eq1 = new Equipment { EquipmentCode = "EQ-INT06-1", EquipmentName = "Oscilloscope A", CategoryId = cat.CategoryId, Status = "Available" };
            var eq2 = new Equipment { EquipmentCode = "EQ-INT06-2", EquipmentName = "Multimeter B", CategoryId = cat.CategoryId, Status = "Available" };
            db.Equipment.AddRange(eq1, eq2);
            db.SaveChanges();

            eq1Id = eq1.EquipmentId;
            eq2Id = eq2.EquipmentId;
        });

        // Step 1: Create Borrower via API
        var borrowerResp = await _client.PostAsJsonAsync("/api/Borrower", new BorrowerDTO
        {
            FullName = "Nguyen Van Manh",
            Email = "manh@lab.edu.vn",
            Phone = "0912345678",
            Department = "Electronics"
        });
        Assert.That(borrowerResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var borrower = (await borrowerResp.Content.ReadFromJsonAsync<Borrower>(JsonOptions))!;

        // Step 2: Create BorrowRecord linked to BorrowerId
        var recordResp = await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = borrower.BorrowerId,
            BorrowDate = DateTime.Today,
            ExpectedReturnDate = DateTime.Today.AddDays(5),
            Notes = "INT-06 integration test"
        });
        Assert.That(recordResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var record = (await recordResp.Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions))!;
        Assert.That(record.BorrowerId, Is.EqualTo(borrower.BorrowerId));

        // Step 3: Attach 2 Equipments via BorrowDetail API
        foreach (var eqId in new[] { eq1Id, eq2Id })
        {
            var detailResp = await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
            {
                BorrowRecordId = record.BorrowRecordId,
                EquipmentId = eqId,
                ActualReturnDate = null,
                ReturnCondition = "Borrowed"
            });
            Assert.That(detailResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        }

        // Step 4: Verify end-to-end linkage across API endpoints
        var fetchedRecord = await _client.GetFromJsonAsync<BorrowRecord>($"/api/BorrowRecords/{record.BorrowRecordId}", JsonOptions);
        var fetchedBorrower = await _client.GetFromJsonAsync<Borrower>($"/api/Borrower/{fetchedRecord!.BorrowerId}", JsonOptions);
        var allDetails = await _client.GetFromJsonAsync<List<BorrowDetail>>("/api/BorrowDetail", JsonOptions);
        var eq1Fetched = await _client.GetFromJsonAsync<Equipment>($"/api/Equipment/{eq1Id}", JsonOptions);
        var eq2Fetched = await _client.GetFromJsonAsync<Equipment>($"/api/Equipment/{eq2Id}", JsonOptions);

        Assert.That(fetchedBorrower!.FullName, Is.EqualTo("Nguyen Van Manh"));
        var linkedDetails = allDetails!.Where(d => d.BorrowRecordId == record.BorrowRecordId).ToList();
        Assert.That(linkedDetails, Has.Count.EqualTo(2));
        Assert.That(linkedDetails.Select(d => d.EquipmentId), Is.EquivalentTo(new[] { eq1Id, eq2Id }));
        Assert.That(eq1Fetched!.Status, Is.EqualTo("Borrowed"));
        Assert.That(eq2Fetched!.Status, Is.EqualTo("Borrowed"));
    }

    [Test]
    public async Task INT06_CreateBorrowRecord_NonExistentBorrowerId_Rejected()
    {
        var response = await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = 9999,
            BorrowDate = DateTime.Today,
            ExpectedReturnDate = DateTime.Today.AddDays(3),
            Notes = "Invalid borrower link"
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(body, Does.Contain("Borrower does not exist").IgnoreCase);

        var count = _factory.ExecuteDb(db => db.BorrowRecords.Count());
        Assert.That(count, Is.EqualTo(0));
    }

    [Test]
    public async Task INT06_EditBorrowRecord_NonExistentBorrowerId_RejectedAndPreserved()
    {
        int borrowerId = 0, recordId = 0;
        _factory.ExecuteDb(db =>
        {
            var b = new Borrower { FullName = "Valid Borrower", Email = "v@lab.edu.vn", Phone = "0901111111", Department = "IT" };
            db.Borrowers.Add(b);
            db.SaveChanges();
            borrowerId = b.BorrowerId;

            var r = new BorrowRecord
            {
                BorrowerId = borrowerId,
                BorrowDate = DateTime.Today,
                ExpectedReturnDate = DateTime.Today.AddDays(5),
                Notes = "Original"
            };
            db.BorrowRecords.Add(r);
            db.SaveChanges();
            recordId = r.BorrowRecordId;
        });

        var putResp = await _client.PutAsJsonAsync($"/api/BorrowRecords/{recordId}", new BorrowRecordDTO
        {
            BorrowerId = 9999,
            BorrowDate = DateTime.Today,
            ExpectedReturnDate = DateTime.Today.AddDays(5),
            Notes = "Reassign invalid"
        });

        Assert.That(putResp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var storedBorrowerId = _factory.ExecuteDb(db => db.BorrowRecords.Find(recordId)!.BorrowerId);
        Assert.That(storedBorrowerId, Is.EqualTo(borrowerId));
    }

    [Test]
    public async Task INT06_UpdateBorrowerInfo_PreservesBorrowRecordLinkAndReturnsLatestData()
    {
        int borrowerId = 0, recordId = 0;
        _factory.ExecuteDb(db =>
        {
            var b = new Borrower { FullName = "Old Name", Email = "old@lab.edu.vn", Phone = "0901111111", Department = "Lab A" };
            db.Borrowers.Add(b);
            db.SaveChanges();
            borrowerId = b.BorrowerId;

            var r = new BorrowRecord
            {
                BorrowerId = borrowerId,
                BorrowDate = DateTime.Today,
                ExpectedReturnDate = DateTime.Today.AddDays(4)
            };
            db.BorrowRecords.Add(r);
            db.SaveChanges();
            recordId = r.BorrowRecordId;
        });

        var putResp = await _client.PutAsJsonAsync($"/api/Borrower/{borrowerId}", new BorrowerDTO
        {
            FullName = "Updated Name",
            Email = "updated@lab.edu.vn",
            Phone = "0909999999",
            Department = "Lab B"
        });
        Assert.That(putResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var record = await _client.GetFromJsonAsync<BorrowRecord>($"/api/BorrowRecords/{recordId}", JsonOptions);
        Assert.That(record!.BorrowerId, Is.EqualTo(borrowerId));

        var linkedBorrower = await _client.GetFromJsonAsync<Borrower>($"/api/Borrower/{record.BorrowerId}", JsonOptions);
        Assert.That(linkedBorrower!.FullName, Is.EqualTo("Updated Name"));
        Assert.That(linkedBorrower.Department, Is.EqualTo("Lab B"));
    }

    [Test]
    public async Task INT06_DeleteBorrowerWithBorrowRecord_ViaHttp_BlockedAndDataPreserved()
    {
        int borrowerId = 0, recordId = 0, eqId = 0;
        _factory.ExecuteDb(db =>
        {
            var cat = new Category { CategoryName = "Electronics" };
            db.Categories.Add(cat);
            db.SaveChanges();

            var eq = new Equipment { EquipmentCode = "EQ-LOCK-1", EquipmentName = "Power Supply", CategoryId = cat.CategoryId, Status = "Borrowed" };
            var b = new Borrower { FullName = "Locked Borrower", Email = "lock@lab.edu.vn", Phone = "0901234567", Department = "Lab" };
            db.Equipment.Add(eq);
            db.Borrowers.Add(b);
            db.SaveChanges();

            var r = new BorrowRecord { BorrowerId = b.BorrowerId, BorrowDate = DateTime.Today, ExpectedReturnDate = DateTime.Today.AddDays(3) };
            db.BorrowRecords.Add(r);
            db.SaveChanges();

            db.BorrowDetails.Add(new BorrowDetail { BorrowRecordId = r.BorrowRecordId, EquipmentId = eq.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed" });
            db.SaveChanges();

            borrowerId = b.BorrowerId;
            recordId = r.BorrowRecordId;
            eqId = eq.EquipmentId;
        });

        using var deleteReq = new HttpRequestMessage(HttpMethod.Delete, "/api/Borrower")
        {
            Content = JsonContent.Create(new List<int> { borrowerId })
        };
        var deleteResp = await _client.SendAsync(deleteReq);

        Assert.That(deleteResp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var msg = await deleteResp.Content.ReadAsStringAsync();
        Assert.That(msg, Does.Contain("borrow records").IgnoreCase);

        // Verify borrower, record, detail, and equipment status remain intact
        var borrowerResp = await _client.GetAsync($"/api/Borrower/{borrowerId}");
        var recordResp = await _client.GetAsync($"/api/BorrowRecords/{recordId}");
        var eqFetched = await _client.GetFromJsonAsync<Equipment>($"/api/Equipment/{eqId}", JsonOptions);
        Assert.That(borrowerResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(recordResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(eqFetched!.Status, Is.EqualTo("Borrowed"));
    }

    [Test]
    public async Task INT06_SingleBorrowerWithMultipleBorrowRecords_RetrievesAllLinkedRecords()
    {
        var borrowerResp = await _client.PostAsJsonAsync("/api/Borrower", new BorrowerDTO
        {
            FullName = "Multi Record Borrower",
            Email = "multi@lab.edu.vn",
            Phone = "0905556666",
            Department = "Physics"
        });
        var borrower = (await borrowerResp.Content.ReadFromJsonAsync<Borrower>(JsonOptions))!;

        var rec1Resp = await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = borrower.BorrowerId,
            BorrowDate = DateTime.Today,
            ExpectedReturnDate = DateTime.Today.AddDays(2),
            Notes = "Record 1"
        });
        var rec2Resp = await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = borrower.BorrowerId,
            BorrowDate = DateTime.Today,
            ExpectedReturnDate = DateTime.Today.AddDays(7),
            Notes = "Record 2"
        });
        Assert.That(rec1Resp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(rec2Resp.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var allRecords = await _client.GetFromJsonAsync<List<BorrowRecord>>("/api/BorrowRecords", JsonOptions);
        var borrowerRecords = allRecords!.Where(r => r.BorrowerId == borrower.BorrowerId).ToList();

        Assert.That(borrowerRecords, Has.Count.EqualTo(2));
        Assert.That(borrowerRecords.Select(r => r.Notes), Is.EquivalentTo(new[] { "Record 1", "Record 2" }));
    }
}
