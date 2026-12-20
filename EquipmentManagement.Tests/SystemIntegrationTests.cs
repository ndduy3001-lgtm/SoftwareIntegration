using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipmentManagement.API.DTOs;
using EquipmentManagement.API.Models;
using EquipmentManagement.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace EquipmentManagement.Tests;

/// <summary>
/// System-wide Integration Tests (Hưng – Section 3.5, Section 5: INT-01 through INT-08, Business Rule #10).
/// Tests HTTP/JSON contract (WPF ApiClient compatibility), API-to-Database persistence,
/// cross-module linkages (Categories-Equipment, Borrower-BorrowRecord-BorrowDetail-Equipment),
/// Dashboard reflection after transactions, and strict consistency invariants.
/// </summary>
[TestFixture]
public class SystemIntegrationTests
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

    /// <summary>
    /// Business Rule #10 & INT-08 invariant checker:
    /// Verifies strict consistency between Equipment.Status, BorrowDetails, and BorrowRecords in DB.
    /// </summary>
    private void AssertDatabaseConsistencyInvariants()
    {
        _factory.ExecuteDb(db =>
        {
            var equipments = db.Equipment.AsNoTracking().ToList();
            var records = db.BorrowRecords.AsNoTracking().ToDictionary(r => r.BorrowRecordId);
            var details = db.BorrowDetails.AsNoTracking().ToList();

            foreach (var eq in equipments)
            {
                int activeCount = details.Count(d => d.EquipmentId == eq.EquipmentId && d.ActualReturnDate == null);
                if (eq.Status == "Borrowed")
                {
                    Assert.That(activeCount, Is.EqualTo(1),
                        $"Invariant violated: Equipment {eq.EquipmentCode} has Status='Borrowed' but active BorrowDetail count is {activeCount}.");
                }
                else
                {
                    Assert.That(activeCount, Is.EqualTo(0),
                        $"Invariant violated: Equipment {eq.EquipmentCode} has Status='{eq.Status}' but still has {activeCount} active BorrowDetail(s).");
                }
            }

            foreach (var det in details)
            {
                Assert.That(records.ContainsKey(det.BorrowRecordId), Is.True,
                    $"Orphan BorrowDetail #{det.BorrowDetailId} references missing BorrowRecord #{det.BorrowRecordId}.");
                var rec = records[det.BorrowRecordId];
                Assert.That(rec.ExpectedReturnDate.Date, Is.GreaterThanOrEqualTo(rec.BorrowDate.Date),
                    $"BorrowRecord #{rec.BorrowRecordId} has ExpectedReturnDate < BorrowDate.");

                if (det.ActualReturnDate.HasValue)
                {
                    Assert.That(det.ActualReturnDate.Value.Date, Is.GreaterThanOrEqualTo(rec.BorrowDate.Date),
                        $"BorrowDetail #{det.BorrowDetailId} has ActualReturnDate < BorrowDate.");
                }
            }
        });
    }

    // ==================== INT-01: WPF HTTP CLIENT ↔ BACKEND API JSON CONTRACT ====================

    [TestCase("/api/Categories")]
    [TestCase("/api/Equipment")]
    [TestCase("/api/Borrower")]
    [TestCase("/api/BorrowRecords")]
    [TestCase("/api/BorrowDetail")]
    public async Task INT01_AllWpfApiEndpoints_ReturnOkWithJsonContentType(string endpoint)
    {
        var response = await _client.GetAsync(endpoint);

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/json"));
        });

        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        Assert.That(doc.RootElement.ValueKind, Is.EqualTo(JsonValueKind.Array));
    }

    [Test]
    public async Task INT01_ApiJsonPayload_MatchesWpfDtoCamelCaseContractAndHandlesErrors()
    {
        var catResp = await _client.PostAsJsonAsync("/api/Categories", new CategoryDTO
        {
            CategoryName = "Contract Test Cat",
            Description = "JSON verification"
        });
        Assert.That(catResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var rawJson = await catResp.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(rawJson);
        Assert.Multiple(() =>
        {
            Assert.That(doc.RootElement.TryGetProperty("categoryId", out _), Is.True);
            Assert.That(doc.RootElement.TryGetProperty("categoryName", out _), Is.True);
            Assert.That(doc.RootElement.TryGetProperty("description", out _), Is.True);
        });

        // Verify 404 and 400 responses match ApiClient.EnsureSuccessAsync expectations
        var notFoundResp = await _client.GetAsync("/api/Equipment/999999");
        Assert.That(notFoundResp.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        var badReqResp = await _client.PostAsJsonAsync("/api/Categories", new CategoryDTO { CategoryName = "   " });
        Assert.That(badReqResp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var errorText = await badReqResp.Content.ReadAsStringAsync();
        Assert.That(errorText, Is.Not.Empty);
    }

    // ==================== INT-02: BACKEND API ↔ DATABASE PERSISTENCE ====================

    [Test]
    public async Task INT02_ApiToDatabase_FullCrudPersistenceAcrossAllFiveEntities()
    {
        // 1. Category Create + Verify in DB
        var catResp = await _client.PostAsJsonAsync("/api/Categories", new CategoryDTO { CategoryName = "DB Persist Cat", Description = "Desc" });
        Assert.That(catResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var cat = (await catResp.Content.ReadFromJsonAsync<Category>(JsonOptions))!;

        // 2. Equipment Create + Update + Verify in DB
        var eqResp = await _client.PostAsJsonAsync("/api/Equipment", new EquipmentDTO
        {
            CategoryId = cat.CategoryId,
            EquipmentCode = "INT02-EQ1",
            EquipmentName = "Precision Scale",
            Status = "Available",
            Note = "Lab 1"
        });
        Assert.That(eqResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var eq = (await eqResp.Content.ReadFromJsonAsync<Equipment>(JsonOptions))!;

        // 3. Borrower Create
        var brwResp = await _client.PostAsJsonAsync("/api/Borrower", new BorrowerDTO
        {
            FullName = "Nguyen Quang Hung",
            Email = "hung.nq@lab.edu.vn",
            Phone = "0909111222",
            Department = "SE"
        });
        Assert.That(brwResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var brw = (await brwResp.Content.ReadFromJsonAsync<Borrower>(JsonOptions))!;

        // 4. BorrowRecord Create
        var recResp = await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = brw.BorrowerId,
            BorrowDate = DateTime.Today,
            ExpectedReturnDate = DateTime.Today.AddDays(7),
            Notes = "INT-02 test"
        });
        Assert.That(recResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var rec = (await recResp.Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions))!;

        // 5. BorrowDetail Create
        var detResp = await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec.BorrowRecordId,
            EquipmentId = eq.EquipmentId,
            ActualReturnDate = null,
            ReturnCondition = "Borrowed"
        });
        Assert.That(detResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var det = (await detResp.Content.ReadFromJsonAsync<BorrowDetail>(JsonOptions))!;

        // Direct DB verification across all 5 tables
        _factory.ExecuteDb(db =>
        {
            Assert.That(db.Categories.Count(), Is.EqualTo(1));
            Assert.That(db.Equipment.Count(), Is.EqualTo(1));
            Assert.That(db.Borrowers.Count(), Is.EqualTo(1));
            Assert.That(db.BorrowRecords.Count(), Is.EqualTo(1));
            Assert.That(db.BorrowDetails.Count(), Is.EqualTo(1));

            var savedDetail = db.BorrowDetails
                .Include(d => d.Equipment).ThenInclude(e => e.Category)
                .Include(d => d.BorrowRecord).ThenInclude(r => r.Borrower)
                .Single(d => d.BorrowDetailId == det.BorrowDetailId);

            Assert.That(savedDetail.Equipment.Status, Is.EqualTo("Borrowed"));
            Assert.That(savedDetail.Equipment.Category.CategoryName, Is.EqualTo("DB Persist Cat"));
            Assert.That(savedDetail.BorrowRecord.Borrower.FullName, Is.EqualTo("Nguyen Quang Hung"));
        });

        AssertDatabaseConsistencyInvariants();
    }

    // ==================== INT-03: CATEGORY ↔ EQUIPMENT LINKAGE (DUY + HƯNG) ====================

    [Test]
    public async Task INT03_CategoryEquipmentLinkage_PersistsRelationAndBlocksDeleteWhileLinked()
    {
        var catResp = await _client.PostAsJsonAsync("/api/Categories", new CategoryDTO { CategoryName = "Sensors", Description = "Lab sensors" });
        var cat = (await catResp.Content.ReadFromJsonAsync<Category>(JsonOptions))!;

        // Invalid CategoryId must be rejected
        var invalidEqResp = await _client.PostAsJsonAsync("/api/Equipment", new EquipmentDTO
        {
            CategoryId = 99999,
            EquipmentCode = "BAD-CAT-01",
            EquipmentName = "Orphan Device",
            Status = "Available"
        });
        Assert.That(invalidEqResp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        // Valid Equipment linked to Category
        var eqResp = await _client.PostAsJsonAsync("/api/Equipment", new EquipmentDTO
        {
            CategoryId = cat.CategoryId,
            EquipmentCode = "SNS-01",
            EquipmentName = "Temp Sensor",
            Status = "Available"
        });
        Assert.That(eqResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var eq = (await eqResp.Content.ReadFromJsonAsync<Equipment>(JsonOptions))!;

        // Filter by categoryId returns linked equipment
        var filterResp = await _client.GetAsync($"/api/Equipment?categoryId={cat.CategoryId}");
        var filtered = await filterResp.Content.ReadFromJsonAsync<List<Equipment>>(JsonOptions);
        Assert.That(filtered!.Select(e => e.EquipmentCode), Is.EqualTo(new[] { "SNS-01" }));

        // Deleting category while equipment is linked must fail
        using var delCatBlocked = new HttpRequestMessage(HttpMethod.Delete, "/api/Categories")
        {
            Content = JsonContent.Create(new List<int> { cat.CategoryId })
        };
        var blockedResp = await _client.SendAsync(delCatBlocked);
        Assert.That(blockedResp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        // Delete equipment first, then delete category succeeds
        using var delEqReq = new HttpRequestMessage(HttpMethod.Delete, "/api/Equipment")
        {
            Content = JsonContent.Create(new List<int> { eq.EquipmentId })
        };
        Assert.That((await _client.SendAsync(delEqReq)).StatusCode, Is.EqualTo(HttpStatusCode.OK));

        using var delCatAllowed = new HttpRequestMessage(HttpMethod.Delete, "/api/Categories")
        {
            Content = JsonContent.Create(new List<int> { cat.CategoryId })
        };
        Assert.That((await _client.SendAsync(delCatAllowed)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    // ==================== INT-04: BORROW WORKFLOW & AVAILABLE → BORROWED (KIÊN + HƯNG) ====================

    [Test]
    public async Task INT04_CreateBorrowWithMultipleEquipment_TransitionsAllToBorrowedAndBlocksDoubleBorrow()
    {
        var cat = await (await _client.PostAsJsonAsync("/api/Categories", new CategoryDTO { CategoryName = "Power" }))
            .Content.ReadFromJsonAsync<Category>(JsonOptions);
        var eq1 = await (await _client.PostAsJsonAsync("/api/Equipment", new EquipmentDTO
        {
            CategoryId = cat!.CategoryId, EquipmentCode = "PW-01", EquipmentName = "DC Supply 1", Status = "Available"
        })).Content.ReadFromJsonAsync<Equipment>(JsonOptions);
        var eq2 = await (await _client.PostAsJsonAsync("/api/Equipment", new EquipmentDTO
        {
            CategoryId = cat.CategoryId, EquipmentCode = "PW-02", EquipmentName = "DC Supply 2", Status = "Available"
        })).Content.ReadFromJsonAsync<Equipment>(JsonOptions);
        var eqMaint = await (await _client.PostAsJsonAsync("/api/Equipment", new EquipmentDTO
        {
            CategoryId = cat.CategoryId, EquipmentCode = "PW-03", EquipmentName = "Broken PSU", Status = "Maintenance"
        })).Content.ReadFromJsonAsync<Equipment>(JsonOptions);

        var brw1 = await (await _client.PostAsJsonAsync("/api/Borrower", new BorrowerDTO
        {
            FullName = "Kien Nguyen", Email = "kien@lab.edu.vn", Phone = "0901112222", Department = "EE"
        })).Content.ReadFromJsonAsync<Borrower>(JsonOptions);
        var brw2 = await (await _client.PostAsJsonAsync("/api/Borrower", new BorrowerDTO
        {
            FullName = "Duy Tran", Email = "duy@lab.edu.vn", Phone = "0903334444", Department = "EE"
        })).Content.ReadFromJsonAsync<Borrower>(JsonOptions);

        // Invalid expected return date (< borrow date) rejected
        var badDateResp = await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = brw1!.BorrowerId,
            BorrowDate = DateTime.Today,
            ExpectedReturnDate = DateTime.Today.AddDays(-1)
        });
        Assert.That(badDateResp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        // Valid BorrowRecord + 2 BorrowDetails
        var recResp = await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = brw1.BorrowerId,
            BorrowDate = DateTime.Today,
            ExpectedReturnDate = DateTime.Today.AddDays(5),
            Notes = "Multi-item borrow"
        });
        Assert.That(recResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var rec = (await recResp.Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions))!;

        Assert.That((await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec.BorrowRecordId, EquipmentId = eq1!.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed"
        })).StatusCode, Is.EqualTo(HttpStatusCode.Created));

        Assert.That((await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec.BorrowRecordId, EquipmentId = eq2!.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed"
        })).StatusCode, Is.EqualTo(HttpStatusCode.Created));

        // Maintenance equipment cannot be borrowed
        Assert.That((await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec.BorrowRecordId, EquipmentId = eqMaint!.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed"
        })).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        // Another borrower cannot borrow already-borrowed eq1
        var rec2 = await (await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = brw2!.BorrowerId, BorrowDate = DateTime.Today, ExpectedReturnDate = DateTime.Today.AddDays(3)
        })).Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions);

        var doubleBorrowResp = await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec2!.BorrowRecordId, EquipmentId = eq1.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed"
        });
        Assert.That(doubleBorrowResp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        // Verify both eq1 and eq2 are Borrowed via API
        var eq1After = await (await _client.GetAsync($"/api/Equipment/{eq1.EquipmentId}")).Content.ReadFromJsonAsync<Equipment>(JsonOptions);
        var eq2After = await (await _client.GetAsync($"/api/Equipment/{eq2.EquipmentId}")).Content.ReadFromJsonAsync<Equipment>(JsonOptions);
        Assert.That(eq1After!.Status, Is.EqualTo("Borrowed"));
        Assert.That(eq2After!.Status, Is.EqualTo("Borrowed"));

        AssertDatabaseConsistencyInvariants();
    }

    // ==================== INT-05: RETURN WORKFLOW & BORROWED → AVAILABLE/MAINTENANCE (MINH + HƯNG) ====================

    [Test]
    public async Task INT05_ReturnWorkflow_UpdatesStatusByConditionAndValidatesDateAndCondition()
    {
        var cat = await (await _client.PostAsJsonAsync("/api/Categories", new CategoryDTO { CategoryName = "Microscopes" }))
            .Content.ReadFromJsonAsync<Category>(JsonOptions);
        var eqGood = await (await _client.PostAsJsonAsync("/api/Equipment", new EquipmentDTO
        {
            CategoryId = cat!.CategoryId, EquipmentCode = "MC-01", EquipmentName = "Scope Good", Status = "Available"
        })).Content.ReadFromJsonAsync<Equipment>(JsonOptions);
        var eqDmg = await (await _client.PostAsJsonAsync("/api/Equipment", new EquipmentDTO
        {
            CategoryId = cat.CategoryId, EquipmentCode = "MC-02", EquipmentName = "Scope Damaged", Status = "Available"
        })).Content.ReadFromJsonAsync<Equipment>(JsonOptions);
        var brw = await (await _client.PostAsJsonAsync("/api/Borrower", new BorrowerDTO
        {
            FullName = "Minh Pham", Email = "minh@lab.edu.vn", Phone = "0905556666", Department = "Bio"
        })).Content.ReadFromJsonAsync<Borrower>(JsonOptions);

        var rec = await (await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = brw!.BorrowerId, BorrowDate = DateTime.Today, ExpectedReturnDate = DateTime.Today.AddDays(4)
        })).Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions);

        var d1 = await (await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec!.BorrowRecordId, EquipmentId = eqGood!.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed"
        })).Content.ReadFromJsonAsync<BorrowDetail>(JsonOptions);
        var d2 = await (await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec.BorrowRecordId, EquipmentId = eqDmg!.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed"
        })).Content.ReadFromJsonAsync<BorrowDetail>(JsonOptions);

        // Return date earlier than BorrowDate -> 400
        var earlyReturn = await _client.PutAsJsonAsync($"/api/BorrowDetail/{d1!.BorrowDetailId}", new BorrowDetailDTO
        {
            BorrowRecordId = rec.BorrowRecordId, EquipmentId = eqGood.EquipmentId, ActualReturnDate = DateTime.Today.AddDays(-1), ReturnCondition = "Available"
        });
        Assert.That(earlyReturn.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        // Invalid ReturnCondition -> 400
        var badCond = await _client.PutAsJsonAsync($"/api/BorrowDetail/{d1.BorrowDetailId}", new BorrowDetailDTO
        {
            BorrowRecordId = rec.BorrowRecordId, EquipmentId = eqGood.EquipmentId, ActualReturnDate = DateTime.Today, ReturnCondition = "Destroyed"
        });
        Assert.That(badCond.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        // Return eqGood as Available -> Available
        var okGood = await _client.PutAsJsonAsync($"/api/BorrowDetail/{d1.BorrowDetailId}", new BorrowDetailDTO
        {
            BorrowRecordId = rec.BorrowRecordId, EquipmentId = eqGood.EquipmentId, ActualReturnDate = DateTime.Today, ReturnCondition = "Available"
        });
        Assert.That(okGood.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        // Return eqDmg as Maintenance -> Maintenance
        var okDmg = await _client.PutAsJsonAsync($"/api/BorrowDetail/{d2!.BorrowDetailId}", new BorrowDetailDTO
        {
            BorrowRecordId = rec.BorrowRecordId, EquipmentId = eqDmg.EquipmentId, ActualReturnDate = DateTime.Today, ReturnCondition = "Maintenance"
        });
        Assert.That(okDmg.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        var eqGoodAfter = await (await _client.GetAsync($"/api/Equipment/{eqGood.EquipmentId}")).Content.ReadFromJsonAsync<Equipment>(JsonOptions);
        var eqDmgAfter = await (await _client.GetAsync($"/api/Equipment/{eqDmg.EquipmentId}")).Content.ReadFromJsonAsync<Equipment>(JsonOptions);

        Assert.Multiple(() =>
        {
            Assert.That(eqGoodAfter!.Status, Is.EqualTo("Available"));
            Assert.That(eqDmgAfter!.Status, Is.EqualTo("Maintenance"));
        });

        AssertDatabaseConsistencyInvariants();
    }

    // ==================== INT-06: BORROWER ↔ BORROW RECORD ↔ EQUIPMENT LINKAGE (MẠNH + KIÊN + HƯNG) ====================

    [Test]
    public async Task INT06_BorrowerBorrowRecordEquipmentLinkage_MaintainsReferentialIntegrity()
    {
        var cat = await (await _client.PostAsJsonAsync("/api/Categories", new CategoryDTO { CategoryName = "Network" }))
            .Content.ReadFromJsonAsync<Category>(JsonOptions);
        var eq = await (await _client.PostAsJsonAsync("/api/Equipment", new EquipmentDTO
        {
            CategoryId = cat!.CategoryId, EquipmentCode = "NW-01", EquipmentName = "Switch 24P", Status = "Available"
        })).Content.ReadFromJsonAsync<Equipment>(JsonOptions);
        var brw = await (await _client.PostAsJsonAsync("/api/Borrower", new BorrowerDTO
        {
            FullName = "Manh Le", Email = "manh.le@lab.edu.vn", Phone = "0907778888", Department = "IT"
        })).Content.ReadFromJsonAsync<Borrower>(JsonOptions);

        // Non-existent borrower cannot create borrow record
        var badRec = await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = 99999, BorrowDate = DateTime.Today, ExpectedReturnDate = DateTime.Today.AddDays(3)
        });
        Assert.That(badRec.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        var rec = await (await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = brw!.BorrowerId, BorrowDate = DateTime.Today, ExpectedReturnDate = DateTime.Today.AddDays(3)
        })).Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions);

        await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec!.BorrowRecordId, EquipmentId = eq!.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed"
        });

        // Deleting borrower with active borrow record must be rejected
        using var delBrwReq = new HttpRequestMessage(HttpMethod.Delete, "/api/Borrower")
        {
            Content = JsonContent.Create(new List<int> { brw.BorrowerId })
        };
        Assert.That((await _client.SendAsync(delBrwReq)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        // Deleting BorrowRecord while BorrowDetails still exist must be rejected
        using var delRecReq = new HttpRequestMessage(HttpMethod.Delete, "/api/BorrowRecords")
        {
            Content = JsonContent.Create(new List<int> { rec.BorrowRecordId })
        };
        Assert.That((await _client.SendAsync(delRecReq)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        AssertDatabaseConsistencyInvariants();
    }

    // ==================== INT-07: FULL E2E LIFECYCLE & DASHBOARD REFLECTION ====================

    [Test]
    public async Task INT07_EndToEndLifecycle_ReborrowingReturnedEquipmentReflectsAccuratelyAcrossAllEndpoints()
    {
        var cat = await (await _client.PostAsJsonAsync("/api/Categories", new CategoryDTO { CategoryName = "Computing" }))
            .Content.ReadFromJsonAsync<Category>(JsonOptions);
        var eq = await (await _client.PostAsJsonAsync("/api/Equipment", new EquipmentDTO
        {
            CategoryId = cat!.CategoryId, EquipmentCode = "PC-01", EquipmentName = "Workstation", Status = "Available"
        })).Content.ReadFromJsonAsync<Equipment>(JsonOptions);
        var brw1 = await (await _client.PostAsJsonAsync("/api/Borrower", new BorrowerDTO
        {
            FullName = "Borrower One", Email = "b1@lab.edu.vn", Phone = "0901111111", Department = "CS"
        })).Content.ReadFromJsonAsync<Borrower>(JsonOptions);
        var brw2 = await (await _client.PostAsJsonAsync("/api/Borrower", new BorrowerDTO
        {
            FullName = "Borrower Two", Email = "b2@lab.edu.vn", Phone = "0902222222", Department = "CS"
        })).Content.ReadFromJsonAsync<Borrower>(JsonOptions);

        // Cycle 1: Borrower 1 borrows -> returns as Available
        var rec1 = await (await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = brw1!.BorrowerId, BorrowDate = DateTime.Today, ExpectedReturnDate = DateTime.Today.AddDays(2)
        })).Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions);
        var d1 = await (await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec1!.BorrowRecordId, EquipmentId = eq!.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed"
        })).Content.ReadFromJsonAsync<BorrowDetail>(JsonOptions);

        await _client.PutAsJsonAsync($"/api/BorrowDetail/{d1!.BorrowDetailId}", new BorrowDetailDTO
        {
            BorrowRecordId = rec1.BorrowRecordId, EquipmentId = eq.EquipmentId, ActualReturnDate = DateTime.Today, ReturnCondition = "Available"
        });

        // Cycle 2: Borrower 2 borrows the SAME equipment again
        var rec2 = await (await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = brw2!.BorrowerId, BorrowDate = DateTime.Today, ExpectedReturnDate = DateTime.Today.AddDays(5)
        })).Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions);
        var d2Resp = await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec2!.BorrowRecordId, EquipmentId = eq.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed"
        });
        Assert.That(d2Resp.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        // Verify Dashboard data sources
        var allEquipments = await (await _client.GetAsync("/api/Equipment")).Content.ReadFromJsonAsync<List<Equipment>>(JsonOptions);
        var allDetails = await (await _client.GetAsync("/api/BorrowDetail")).Content.ReadFromJsonAsync<List<BorrowDetail>>(JsonOptions);

        Assert.Multiple(() =>
        {
            Assert.That(allEquipments!.Count, Is.EqualTo(1));
            Assert.That(allEquipments[0].Status, Is.EqualTo("Borrowed"));
            Assert.That(allDetails!.Count, Is.EqualTo(2));
            Assert.That(allDetails.Count(d => d.ActualReturnDate == null), Is.EqualTo(1));
            Assert.That(allDetails.Count(d => d.ActualReturnDate != null), Is.EqualTo(1));
        });

        AssertDatabaseConsistencyInvariants();
    }

    // ==================== INT-08 & BR #10: DATA CONSISTENCY RECONCILIATION & DEFECT PROBES ====================

    [Test]
    public async Task INT08_ManualStatusTampering_BlockedByApiToPreserveConsistency()
    {
        var cat = await (await _client.PostAsJsonAsync("/api/Categories", new CategoryDTO { CategoryName = "Consistency" }))
            .Content.ReadFromJsonAsync<Category>(JsonOptions);
        var eq = await (await _client.PostAsJsonAsync("/api/Equipment", new EquipmentDTO
        {
            CategoryId = cat!.CategoryId, EquipmentCode = "CS-01", EquipmentName = "Analyzer", Status = "Available"
        })).Content.ReadFromJsonAsync<Equipment>(JsonOptions);
        var brw = await (await _client.PostAsJsonAsync("/api/Borrower", new BorrowerDTO
        {
            FullName = "Hung Test", Email = "hung@lab.edu.vn", Phone = "0908889999", Department = "QA"
        })).Content.ReadFromJsonAsync<Borrower>(JsonOptions);

        // Cannot manually set to Borrowed without active BorrowDetail
        var forceBorrowedResp = await _client.PutAsJsonAsync($"/api/Equipment/{eq!.EquipmentId}", new EquipmentDTO
        {
            CategoryId = cat.CategoryId, EquipmentCode = "CS-01", EquipmentName = "Analyzer", Status = "Borrowed"
        });
        Assert.That(forceBorrowedResp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        // Borrow legitimately
        var rec = await (await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = brw!.BorrowerId, BorrowDate = DateTime.Today, ExpectedReturnDate = DateTime.Today.AddDays(3)
        })).Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions);
        await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec!.BorrowRecordId, EquipmentId = eq.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed"
        });

        // Cannot manually force back to Available or Maintenance while active BorrowDetail exists
        var forceAvailResp = await _client.PutAsJsonAsync($"/api/Equipment/{eq.EquipmentId}", new EquipmentDTO
        {
            CategoryId = cat.CategoryId, EquipmentCode = "CS-01", EquipmentName = "Analyzer", Status = "Available"
        });
        Assert.That(forceAvailResp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        AssertDatabaseConsistencyInvariants();
    }

    [Test]
    public async Task INT08_ReopenReturnedDetailWhenEquipmentInMaintenance_ShouldReturnBadRequest()
    {
        // Defect candidate (BUG-INT-001): BorrowDetailController.EditBorrowDetail does not verify
        // equipment availability before setting ActualReturnDate = null and forcing Equipment.Status = "Borrowed".
        var cat = await (await _client.PostAsJsonAsync("/api/Categories", new CategoryDTO { CategoryName = "DefectCheck1" }))
            .Content.ReadFromJsonAsync<Category>(JsonOptions);
        var eq = await (await _client.PostAsJsonAsync("/api/Equipment", new EquipmentDTO
        {
            CategoryId = cat!.CategoryId, EquipmentCode = "DF-01", EquipmentName = "Fragile Unit", Status = "Available"
        })).Content.ReadFromJsonAsync<Equipment>(JsonOptions);
        var brw = await (await _client.PostAsJsonAsync("/api/Borrower", new BorrowerDTO
        {
            FullName = "Tester One", Email = "t1@lab.edu.vn", Phone = "0901231231", Department = "QA"
        })).Content.ReadFromJsonAsync<Borrower>(JsonOptions);
        var rec = await (await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = brw!.BorrowerId, BorrowDate = DateTime.Today, ExpectedReturnDate = DateTime.Today.AddDays(2)
        })).Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions);

        // Borrow and return as Maintenance
        var det = await (await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec!.BorrowRecordId, EquipmentId = eq!.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed"
        })).Content.ReadFromJsonAsync<BorrowDetail>(JsonOptions);

        await _client.PutAsJsonAsync($"/api/BorrowDetail/{det!.BorrowDetailId}", new BorrowDetailDTO
        {
            BorrowRecordId = rec.BorrowRecordId, EquipmentId = eq.EquipmentId, ActualReturnDate = DateTime.Today, ReturnCondition = "Maintenance"
        });

        // Attempt to reopen the returned detail while equipment is in Maintenance
        var reopenResp = await _client.PutAsJsonAsync($"/api/BorrowDetail/{det.BorrowDetailId}", new BorrowDetailDTO
        {
            BorrowRecordId = rec.BorrowRecordId, EquipmentId = eq.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed"
        });

        Assert.That(reopenResp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
            "Re-opening a returned BorrowDetail while equipment is under Maintenance must be rejected (400 BadRequest).");
    }

    [Test]
    public async Task INT08_ReopenReturnedDetailWhenEquipmentBorrowedByAnother_ShouldReturnBadRequestNot500()
    {
        // Defect candidate (BUG-INT-001b): Re-opening an old returned BorrowDetail when the same equipment
        // is already actively borrowed by another record hits unique filtered index and crashes with 500.
        var cat = await (await _client.PostAsJsonAsync("/api/Categories", new CategoryDTO { CategoryName = "DefectCheck2" }))
            .Content.ReadFromJsonAsync<Category>(JsonOptions);
        var eq = await (await _client.PostAsJsonAsync("/api/Equipment", new EquipmentDTO
        {
            CategoryId = cat!.CategoryId, EquipmentCode = "DF-02", EquipmentName = "Shared Unit", Status = "Available"
        })).Content.ReadFromJsonAsync<Equipment>(JsonOptions);
        var brw = await (await _client.PostAsJsonAsync("/api/Borrower", new BorrowerDTO
        {
            FullName = "Tester Two", Email = "t2@lab.edu.vn", Phone = "0901231232", Department = "QA"
        })).Content.ReadFromJsonAsync<Borrower>(JsonOptions);

        var rec1 = await (await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = brw!.BorrowerId, BorrowDate = DateTime.Today, ExpectedReturnDate = DateTime.Today.AddDays(2)
        })).Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions);
        var d1 = await (await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec1!.BorrowRecordId, EquipmentId = eq!.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed"
        })).Content.ReadFromJsonAsync<BorrowDetail>(JsonOptions);

        // Return d1 as Available
        await _client.PutAsJsonAsync($"/api/BorrowDetail/{d1!.BorrowDetailId}", new BorrowDetailDTO
        {
            BorrowRecordId = rec1.BorrowRecordId, EquipmentId = eq.EquipmentId, ActualReturnDate = DateTime.Today, ReturnCondition = "Available"
        });

        // Borrow again in rec2
        var rec2 = await (await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = brw.BorrowerId, BorrowDate = DateTime.Today, ExpectedReturnDate = DateTime.Today.AddDays(4)
        })).Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions);
        await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec2!.BorrowRecordId, EquipmentId = eq.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed"
        });

        // Attempt to reopen d1 -> must return 400 BadRequest/409 Conflict, NOT 500 InternalServerError
        var reopenResp = await _client.PutAsJsonAsync($"/api/BorrowDetail/{d1.BorrowDetailId}", new BorrowDetailDTO
        {
            BorrowRecordId = rec1.BorrowRecordId, EquipmentId = eq.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed"
        });

        Assert.That(reopenResp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest).Or.EqualTo(HttpStatusCode.Conflict),
            $"Expected 400/409 when re-opening BorrowDetail for already-borrowed equipment, but got {(int)reopenResp.StatusCode}.");
    }

    [Test]
    public async Task INT08_EditBorrowRecordBorrowDateAfterExistingActualReturnDate_ShouldReturnBadRequest()
    {
        // Defect candidate (BUG-INT-002): BorrowRecordsController.EditBorrowRecord allows moving BorrowDate
        // after an already-recorded BorrowDetail.ActualReturnDate, violating ActualReturnDate >= BorrowDate.
        var cat = await (await _client.PostAsJsonAsync("/api/Categories", new CategoryDTO { CategoryName = "DefectCheck3" }))
            .Content.ReadFromJsonAsync<Category>(JsonOptions);
        var eq = await (await _client.PostAsJsonAsync("/api/Equipment", new EquipmentDTO
        {
            CategoryId = cat!.CategoryId, EquipmentCode = "DF-03", EquipmentName = "Timer Unit", Status = "Available"
        })).Content.ReadFromJsonAsync<Equipment>(JsonOptions);
        var brw = await (await _client.PostAsJsonAsync("/api/Borrower", new BorrowerDTO
        {
            FullName = "Tester Three", Email = "t3@lab.edu.vn", Phone = "0901231233", Department = "QA"
        })).Content.ReadFromJsonAsync<Borrower>(JsonOptions);
        var rec = await (await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = brw!.BorrowerId, BorrowDate = DateTime.Today, ExpectedReturnDate = DateTime.Today.AddDays(5)
        })).Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions);
        var det = await (await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec!.BorrowRecordId, EquipmentId = eq!.EquipmentId, ActualReturnDate = null, ReturnCondition = "Borrowed"
        })).Content.ReadFromJsonAsync<BorrowDetail>(JsonOptions);

        // Return today
        await _client.PutAsJsonAsync($"/api/BorrowDetail/{det!.BorrowDetailId}", new BorrowDetailDTO
        {
            BorrowRecordId = rec.BorrowRecordId, EquipmentId = eq.EquipmentId, ActualReturnDate = DateTime.Today, ReturnCondition = "Available"
        });

        // Move BorrowRecord.BorrowDate to Today + 3 (which is > ActualReturnDate = Today)
        var editRecResp = await _client.PutAsJsonAsync($"/api/BorrowRecords/{rec.BorrowRecordId}", new BorrowRecordDTO
        {
            BorrowerId = brw.BorrowerId,
            BorrowDate = DateTime.Today.AddDays(3),
            ExpectedReturnDate = DateTime.Today.AddDays(7)
        });

        Assert.That(editRecResp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
            "Updating BorrowDate past an existing BorrowDetail.ActualReturnDate breaks temporal consistency.");
    }

    [Test]
    public async Task INT08_CreateBorrowDetailWithActualReturnDateBeforeBorrowDate_ShouldReturnBadRequest()
    {
        // Defect candidate (BUG-INT-003): BorrowDetailController.CreateBorrowDetail does not validate
        // ActualReturnDate >= BorrowRecord.BorrowDate when ActualReturnDate is provided on POST.
        var cat = await (await _client.PostAsJsonAsync("/api/Categories", new CategoryDTO { CategoryName = "DefectCheck4" }))
            .Content.ReadFromJsonAsync<Category>(JsonOptions);
        var eq = await (await _client.PostAsJsonAsync("/api/Equipment", new EquipmentDTO
        {
            CategoryId = cat!.CategoryId, EquipmentCode = "DF-04", EquipmentName = "Date Check Unit", Status = "Available"
        })).Content.ReadFromJsonAsync<Equipment>(JsonOptions);
        var brw = await (await _client.PostAsJsonAsync("/api/Borrower", new BorrowerDTO
        {
            FullName = "Tester Four", Email = "t4@lab.edu.vn", Phone = "0901231234", Department = "QA"
        })).Content.ReadFromJsonAsync<Borrower>(JsonOptions);
        var rec = await (await _client.PostAsJsonAsync("/api/BorrowRecords", new BorrowRecordDTO
        {
            BorrowerId = brw!.BorrowerId, BorrowDate = DateTime.Today, ExpectedReturnDate = DateTime.Today.AddDays(5)
        })).Content.ReadFromJsonAsync<BorrowRecord>(JsonOptions);

        var postDetResp = await _client.PostAsJsonAsync("/api/BorrowDetail", new BorrowDetailDTO
        {
            BorrowRecordId = rec!.BorrowRecordId,
            EquipmentId = eq!.EquipmentId,
            ActualReturnDate = DateTime.Today.AddDays(-2),
            ReturnCondition = "Available"
        });

        Assert.That(postDetResp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
            "Creating a BorrowDetail with ActualReturnDate earlier than BorrowRecord.BorrowDate must be rejected.");
    }
}
