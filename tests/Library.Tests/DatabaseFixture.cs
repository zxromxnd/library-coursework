using Library.Api.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;
[assembly: CollectionBehavior(DisableTestParallelization = true)]
namespace Library.Tests;

public class DatabaseFixture : IAsyncLifetime
{
    public string Connection { get; } = Environment.GetEnvironmentVariable("LIBRARY_TEST_CONNECTION")
        ?? "Host=127.0.0.1;Port=55432;Database=library_coursework_test;Username=postgres";
    public LibraryContext Open() => new(new DbContextOptionsBuilder<LibraryContext>().UseNpgsql(Connection).Options);
    public async Task InitializeAsync()
    {
        var cs = new NpgsqlConnectionStringBuilder(Connection);
        if (cs.Database is null || !cs.Database.EndsWith("_test", StringComparison.Ordinal) ||
            !System.Text.RegularExpressions.Regex.IsMatch(cs.Database, "^[a-z0-9_]+$"))
            throw new InvalidOperationException("Tests require a separate database ending in _test.");
        var database = cs.Database;
        cs.Database = "postgres";
        await using var admin = new NpgsqlConnection(cs.ConnectionString);
        await admin.OpenAsync();
        await using var exists = new NpgsqlCommand("SELECT COUNT(*) FROM pg_database WHERE datname = @name", admin);
        exists.Parameters.AddWithValue("name", database);
        if ((long)(await exists.ExecuteScalarAsync())! == 0)
        {
            await using var create = new NpgsqlCommand($"CREATE DATABASE \"{database}\"", admin);
            await create.ExecuteNonQueryAsync();
        }
        await using var db = Open();
        await db.Database.MigrateAsync();
    }
    public async Task Reset()
    {
        await using var db = Open();
        await db.Database.ExecuteSqlRawAsync("TRUNCATE loans, copies, authorships, editions, authors, readers RESTART IDENTITY CASCADE");
    }
    public Task DisposeAsync() => Task.CompletedTask;
}
