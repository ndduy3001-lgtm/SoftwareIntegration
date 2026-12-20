using EquipmentManagement.API;
using EquipmentManagement.API.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EquipmentManagement.Tests.Infrastructure;

/// <summary>
/// Provides an isolated SQLite in-memory database per test instance.
/// Unlike EF Core InMemory, SQLite supports ExecuteDeleteAsync(), foreign key
/// Restrict constraints, CHECK constraints, and filtered unique indexes.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    public DbContextOptions<EquipmentDbContext> Options { get; }

    public SqliteTestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        using (var cmd = _connection.CreateCommand())
        {
            cmd.CommandText = "PRAGMA foreign_keys = ON;";
            cmd.ExecuteNonQuery();
        }

        Options = new DbContextOptionsBuilder<EquipmentDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public EquipmentDbContext CreateContext() => new(Options);

    public Category SeedCategory(string name = "Measurement Instruments", string? description = "Lab measurement devices")
    {
        using var context = CreateContext();
        var category = new Category { CategoryName = name, Description = description };
        context.Categories.Add(category);
        context.SaveChanges();
        return category;
    }

    public Equipment SeedEquipment(
        int categoryId,
        string code = "EQ-001",
        string name = "Digital Oscilloscope",
        string status = "Available",
        string? note = "Initial lab unit")
    {
        using var context = CreateContext();
        var eq = new Equipment
        {
            CategoryId = categoryId,
            EquipmentCode = code,
            EquipmentName = name,
            Status = status,
            Note = note
        };
        context.Equipment.Add(eq);
        context.SaveChanges();
        return eq;
    }

    public Borrower SeedBorrower(
        string fullName = "Nguyen Van A",
        string email = "a.nguyen@lab.edu.vn",
        string phone = "0901234567",
        string department = "Electronics")
    {
        using var context = CreateContext();
        var borrower = new Borrower
        {
            FullName = fullName,
            Email = email,
            Phone = phone,
            Department = department
        };
        context.Borrowers.Add(borrower);
        context.SaveChanges();
        return borrower;
    }

    public BorrowRecord SeedBorrowRecord(int borrowerId, DateTime? borrowDate = null, DateTime? expectedReturnDate = null, string? notes = null)
    {
        var bDate = (borrowDate ?? DateTime.Today).Date;
        var eDate = (expectedReturnDate ?? bDate.AddDays(7)).Date;
        using var context = CreateContext();
        var record = new BorrowRecord
        {
            BorrowerId = borrowerId,
            BorrowDate = bDate,
            ExpectedReturnDate = eDate,
            Notes = notes
        };
        context.BorrowRecords.Add(record);
        context.SaveChanges();
        return record;
    }

    public BorrowDetail SeedBorrowDetail(int borrowRecordId, int equipmentId, DateTime? actualReturnDate = null, string returnCondition = "")
    {
        using var context = CreateContext();
        var detail = new BorrowDetail
        {
            BorrowRecordId = borrowRecordId,
            EquipmentId = equipmentId,
            ActualReturnDate = actualReturnDate?.Date,
            ReturnCondition = returnCondition
        };
        context.BorrowDetails.Add(detail);
        context.SaveChanges();
        return detail;
    }

    public void Dispose()
    {
        _connection.Dispose();
    }
}

