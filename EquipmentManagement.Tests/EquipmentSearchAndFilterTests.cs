using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipmentManagement.API.DTOs;
using EquipmentManagement.API.Models;
using EquipmentManagement.Tests.Infrastructure;
using NUnit.Framework;

namespace EquipmentManagement.Tests;

[TestFixture]
public class EquipmentSearchAndFilterTests
{
    private EquipmentApiFactory _factory = null!;
    private HttpClient _client = null!;
    private int _catOpticsId;
    private int _catElectronicsId;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    [SetUp]
    public void SetUp()
    {
        _factory = new EquipmentApiFactory();
        _client = _factory.CreateClient();

        _factory.ExecuteDb(db =>
        {
            var optics = new Category { CategoryName = "Optics", Description = "Optical equipment" };
            var electronics = new Category { CategoryName = "Electronics", Description = "Electronic tools" };
            db.Categories.AddRange(optics, electronics);
            db.SaveChanges();

            _catOpticsId = optics.CategoryId;
            _catElectronicsId = electronics.CategoryId;

            db.Equipment.AddRange(
                new Equipment { EquipmentCode = "EQ-OPT-01", EquipmentName = "Laser Spectrometer", CategoryId = _catOpticsId, Status = "Available" },
                new Equipment { EquipmentCode = "EQ-OPT-02", EquipmentName = "Optical Microscope", CategoryId = _catOpticsId, Status = "Maintenance" },
                new Equipment { EquipmentCode = "EQ-ELC-01", EquipmentName = "Digital Oscilloscope", CategoryId = _catElectronicsId, Status = "Available" },
                new Equipment { EquipmentCode = "EQ-ELC-02", EquipmentName = "Analog Multimeter", CategoryId = _catElectronicsId, Status = "Borrowed" }
            );
            db.SaveChanges();
        });
    }

    [TearDown]
    public void TearDown()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }

    [Test]
    public async Task HttpRoundTrip_CreateGetDeleteEquipment_WorksEndToEnd()
    {
        var createResp = await _client.PostAsJsonAsync("/api/Equipment", new EquipmentDTO
        {
            EquipmentCode = "EQ-HTTP-01",
            EquipmentName = "HTTP Integration Unit",
            CategoryId = _catElectronicsId,
            Status = "Available",
            Note = "Created via HttpClient"
        });

        Assert.That(createResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var created = await createResp.Content.ReadFromJsonAsync<Equipment>(JsonOptions);
        Assert.That(created, Is.Not.Null);
        Assert.That(created!.EquipmentId, Is.GreaterThan(0));

        var getResp = await _client.GetAsync($"/api/Equipment/{created.EquipmentId}");
        Assert.That(getResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        using var deleteReq = new HttpRequestMessage(HttpMethod.Delete, "/api/Equipment")
        {
            Content = JsonContent.Create(new List<int> { created.EquipmentId })
        };
        var deleteResp = await _client.SendAsync(deleteReq);
        Assert.That(deleteResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task SearchEquipment_ByPartialCodeCaseInsensitive_ReturnsMatches()
    {
        var response = await _client.GetAsync("/api/Equipment?search=opt");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var items = await response.Content.ReadFromJsonAsync<List<Equipment>>(JsonOptions);
        Assert.That(items, Is.Not.Null);
        Assert.That(items!.Select(e => e.EquipmentCode), Is.EquivalentTo(new[] { "EQ-OPT-01", "EQ-OPT-02" }),
            "GET /api/Equipment does not support server-side ?search= filtering yet (returns all rows unfiltered).");
    }

    [Test]
    public async Task SearchEquipment_ByPartialNameCaseInsensitive_ReturnsMatches()
    {
        var response = await _client.GetAsync("/api/Equipment?search=oscillo");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var items = await response.Content.ReadFromJsonAsync<List<Equipment>>(JsonOptions);
        Assert.That(items, Is.Not.Null);
        Assert.That(items!.Select(e => e.EquipmentCode), Is.EquivalentTo(new[] { "EQ-ELC-01" }),
            "GET /api/Equipment does not support server-side ?search= by name yet.");
    }

    [Test]
    public async Task SearchEquipment_NoMatches_ReturnsEmptyList()
    {
        var response = await _client.GetAsync("/api/Equipment?search=XYZ-NOT-FOUND");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var items = await response.Content.ReadFromJsonAsync<List<Equipment>>(JsonOptions);
        Assert.That(items, Is.Not.Null);
        Assert.That(items!, Is.Empty,
            "GET /api/Equipment should return an empty list when no equipment matches ?search=.");
    }

    [Test]
    public async Task FilterEquipment_ByCategoryId_ReturnsOnlyMatchingCategory()
    {
        var response = await _client.GetAsync($"/api/Equipment?categoryId={_catOpticsId}");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var items = await response.Content.ReadFromJsonAsync<List<Equipment>>(JsonOptions);
        Assert.That(items, Is.Not.Null);
        Assert.That(items!.All(e => e.CategoryId == _catOpticsId), Is.True,
            "GET /api/Equipment does not support server-side ?categoryId= filtering yet.");
    }

    [TestCase("Available", new[] { "EQ-OPT-01", "EQ-ELC-01" })]
    [TestCase("Maintenance", new[] { "EQ-OPT-02" })]
    [TestCase("Borrowed", new[] { "EQ-ELC-02" })]
    public async Task FilterEquipment_ByStatus_ReturnsOnlyMatchingStatus(string status, string[] expectedCodes)
    {
        var response = await _client.GetAsync($"/api/Equipment?status={status}");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var items = await response.Content.ReadFromJsonAsync<List<Equipment>>(JsonOptions);
        Assert.That(items, Is.Not.Null);
        Assert.That(items!.Select(e => e.EquipmentCode), Is.EquivalentTo(expectedCodes),
            $"GET /api/Equipment does not support server-side ?status={status} filtering yet.");
    }

    [Test]
    public async Task SearchAndFilterEquipment_Combined_ReturnsExactMatches()
    {
        var response = await _client.GetAsync($"/api/Equipment?search=scope&categoryId={_catElectronicsId}&status=Available");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var items = await response.Content.ReadFromJsonAsync<List<Equipment>>(JsonOptions);
        Assert.That(items, Is.Not.Null);
        Assert.That(items!.Select(e => e.EquipmentCode), Is.EquivalentTo(new[] { "EQ-ELC-01" }),
            "GET /api/Equipment does not support combined server-side search/categoryId/status filtering yet.");
    }

    [Test]
    public async Task HttpValidation_CategoryExceedingMaxLength_Returns400ProblemDetails()
    {
        var response = await _client.PostAsJsonAsync("/api/Categories", new CategoryDTO
        {
            CategoryName = new string('A', 101),
            Description = "Too long"
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(body, Does.Contain("100"));
    }
}
