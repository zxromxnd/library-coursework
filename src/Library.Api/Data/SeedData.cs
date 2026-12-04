using Library.Api.Models;
using Microsoft.EntityFrameworkCore;
namespace Library.Api.Data;

public static class SeedData
{
    public static async Task Load(LibraryContext db)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(70412026)");
        if (await db.Editions.AnyAsync() || await db.Readers.AnyAsync()) return;
        var first = new Edition { Title = "Кобзар", Language = "uk", PublicationYear = 1840 };
        var second = new Edition { Title = "Лісова пісня", Language = "uk", PublicationYear = 1911 };
        first.Authorships.Add(new() { Author = new() { GivenName = "Тарас", FamilyName = "Шевченко" }, Edition = first });
        second.Authorships.Add(new() { Author = new() { PenName = "Леся Українка" }, Edition = second });
        var a = new Copy { InventoryNumber = 1001, Edition = first };
        var b = new Copy { InventoryNumber = 1002, Edition = first };
        var c = new Copy { InventoryNumber = 2001, Edition = second };
        first.Copies.AddRange([a,b]); second.Copies.Add(c);
        var reader = new Reader { GivenName = "Олена", FamilyName = "Коваль", Phone = "+380501234567" };
        db.Editions.AddRange(first, second);
        db.Readers.Add(reader);
        db.Loans.AddRange(
            new Loan { Reader = reader, Copy = a, IssuedOn = new(2026,11,1), DueOn = new(2026,11,15), ReturnedOn = new(2026,11,10) },
            new Loan { Reader = reader, Copy = c, IssuedOn = new(2026,11,1), DueOn = new(2026,11,15), ReturnedOn = new(2026,11,12) },
            new Loan { Reader = reader, Copy = b, IssuedOn = new(2026,11,20), DueOn = new(2026,12,4) });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}
