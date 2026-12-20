using EquipmentManagement.API;
using EquipmentManagement.API.Controllers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EquipmentManagement.Tests.Infrastructure;

/// <summary>
/// Hosts the real ASP.NET Core pipeline with an isolated SQLite in-memory database
/// for HTTP-level integration testing (routing, model validation, JSON, status codes).
/// </summary>
public sealed class EquipmentApiFactory : WebApplicationFactory<EquipmentController>
{
    private readonly SqliteConnection _connection;

    public EquipmentApiFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = "PRAGMA foreign_keys = ON;";
        cmd.ExecuteNonQuery();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<EquipmentDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<IDbContextOptionsConfiguration<EquipmentDbContext>>();
            services.RemoveAll<EquipmentDbContext>();

            services.AddDbContext<EquipmentDbContext>(options =>
                options.UseSqlite(_connection));

            using var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<EquipmentDbContext>();
            db.Database.EnsureCreated();
        });
    }

    public T ExecuteDb<T>(Func<EquipmentDbContext, T> action)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EquipmentDbContext>();
        return action(db);
    }

    public void ExecuteDb(Action<EquipmentDbContext> action)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EquipmentDbContext>();
        action(db);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
