using Library.Api.Data;
using Library.Api.Models;
using Library.Api.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Library.Tests;

public class OperationsTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>, IAsyncLifetime
{
    private static readonly DateOnly Day = new(2026, 11, 1);
    private static NewEdition Edition(params int[] copies) => new("Кобзар", "uk", 1840, [new("Тарас", "Шевченко", null)], copies);
    public Task InitializeAsync() => fixture.Reset();
    public Task DisposeAsync() => Task.CompletedTask;
    private async Task<int> Prepare()
    {
        await using var db = fixture.Open();
        var s = new LibraryService(db);
        await s.CreateEdition(Edition(101, 102));
        return (await s.RegisterReader(new("Олена", "Коваль", "+380501234567"))).Id;
    }

    [Fact] public async Task Create_returns_complete_graph()
    {
        await using var db = fixture.Open();
        var result = await new LibraryService(db).CreateEdition(Edition(101, 102));
        Assert.Equal(2, result.InventoryNumbers.Length);
        Assert.Equal("Тарас Шевченко", Assert.Single(result.Authors));
        Assert.Equal(1, await db.Authorships.CountAsync());
        Assert.Equal(2, await db.Copies.CountAsync());
    }
    [Fact] public async Task Duplicate_inventory_rolls_back_already_inserted_edition_and_authors()
    {
        await Prepare();
        await using (var db = fixture.Open())
            await Assert.ThrowsAsync<DbUpdateException>(() => new LibraryService(db).CreateEdition(Edition(101, 103)));
        await using var verify = fixture.Open();
        Assert.Equal(1, await verify.Editions.CountAsync());
        Assert.Equal(1, await verify.Authors.CountAsync());
        Assert.False(await verify.Copies.AnyAsync(x => x.InventoryNumber == 103));
    }
    [Fact] public async Task Issue_multiple_then_return_only_one()
    {
        var reader = await Prepare();
        await using var db = fixture.Open();
        var s = new LibraryService(db);
        var loans = await s.Issue(new(reader, [101, 102], Day, Day.AddDays(14)));
        Assert.Equal(2, loans.Length);
        await s.Return(loans[0].Id, Day.AddDays(4));
        Assert.Single(await s.ReaderLoans(reader, true, 1, 20));
        Assert.Single(await s.FindCopies("Коб", true, 1, 20));
        var history = await s.ReaderLoans(reader, false, 1, 1);
        Assert.Single(history);
        Assert.Equal(loans[1].Id, history[0].Id);
    }
    [Fact] public async Task Busy_copy_aborts_entire_batch()
    {
        var reader = await Prepare();
        await using (var db = fixture.Open()) await new LibraryService(db).Issue(new(reader, [102], Day, Day.AddDays(14)));
        await using (var db = fixture.Open())
            Assert.Equal(409, (await Assert.ThrowsAsync<DomainException>(() => new LibraryService(db).Issue(new(reader, [101, 102], Day, Day.AddDays(14))))).Status);
        await using var check = fixture.Open();
        Assert.Equal(1, await check.Loans.CountAsync());
    }
    [Fact] public async Task Concurrent_issue_has_exactly_one_winner()
    {
        var reader = await Prepare();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<bool> TryIssue()
        {
            await using var db = fixture.Open();
            await gate.Task;
            try { await new LibraryService(db).Issue(new(reader, [101], Day, Day.AddDays(14))); return true; }
            catch (DomainException e) when (e.Status == 409) { return false; }
        }
        var a = TryIssue(); var b = TryIssue(); gate.SetResult();
        Assert.Single(await Task.WhenAll(a, b), x => x);
        await using var check = fixture.Open();
        Assert.Equal(1, await check.Loans.CountAsync());
    }
    [Fact] public async Task Concurrent_return_has_exactly_one_winner()
    {
        var reader = await Prepare();
        int id;
        await using (var db = fixture.Open()) id = (await new LibraryService(db).Issue(new(reader, [101], Day, Day.AddDays(14))))[0].Id;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<bool> TryReturn()
        {
            await using var db = fixture.Open(); await gate.Task;
            try { await new LibraryService(db).Return(id, Day.AddDays(2)); return true; }
            catch (DomainException e) when (e.Status == 409) { return false; }
        }
        var a = TryReturn(); var b = TryReturn(); gate.SetResult();
        Assert.Single(await Task.WhenAll(a, b), x => x);
    }
    [Fact] public async Task Delete_cascades_catalog_but_preserves_author()
    {
        await Prepare();
        await using var db = fixture.Open();
        await new LibraryService(db).DeleteEdition(1);
        Assert.Empty(await db.Copies.ToArrayAsync());
        Assert.Empty(await db.Authorships.ToArrayAsync());
        Assert.Single(await db.Authors.ToArrayAsync());
    }
    [Fact] public async Task Delete_used_edition_preserves_history()
    {
        var reader = await Prepare();
        await using var db = fixture.Open();
        var s = new LibraryService(db);
        var loan = (await s.Issue(new(reader, [101], Day, Day.AddDays(14))))[0];
        await s.Return(loan.Id, Day.AddDays(2));
        Assert.Equal(409, (await Assert.ThrowsAsync<DomainException>(() => s.DeleteEdition(1))).Status);
        Assert.Equal(1, await db.Loans.CountAsync());
        Assert.Equal(2, await db.Copies.CountAsync());
    }
    [Fact] public async Task Missing_entities_are_reported()
    {
        var reader = await Prepare();
        await using var db = fixture.Open();
        var s = new LibraryService(db);
        Assert.Equal(404, (await Assert.ThrowsAsync<DomainException>(() => s.Issue(new(999, [101], Day, Day)))).Status);
        Assert.Equal(404, (await Assert.ThrowsAsync<DomainException>(() => s.Issue(new(reader, [999], Day, Day)))).Status);
        Assert.Equal(404, (await Assert.ThrowsAsync<DomainException>(() => s.Return(999, Day))).Status);
        Assert.Equal(404, (await Assert.ThrowsAsync<DomainException>(() => s.DeleteEdition(999))).Status);
    }
    [Fact] public async Task Return_validates_date_and_closed_state()
    {
        var reader = await Prepare();
        int id;
        await using (var db = fixture.Open()) id = (await new LibraryService(db).Issue(new(reader, [101], Day, Day.AddDays(14))))[0].Id;
        await using (var db = fixture.Open()) await Assert.ThrowsAsync<DomainException>(() => new LibraryService(db).Return(id, Day.AddDays(-1)));
        await using (var db = fixture.Open()) await new LibraryService(db).Return(id, Day.AddDays(2));
        await using (var db = fixture.Open()) await Assert.ThrowsAsync<DomainException>(() => new LibraryService(db).Return(id, Day.AddDays(3)));
    }
    [Fact] public async Task Historical_overlap_is_rejected_but_reissue_on_return_day_is_allowed()
    {
        var reader = await Prepare();
        await using var db = fixture.Open(); var s = new LibraryService(db);
        var id = (await s.Issue(new(reader, [101], Day, Day.AddDays(10))))[0].Id;
        await s.Return(id, Day.AddDays(2));
        await Assert.ThrowsAsync<DomainException>(() => s.Issue(new(reader, [101], Day.AddDays(1), Day.AddDays(12))));
        Assert.Single(await s.Issue(new(reader, [101], Day.AddDays(2), Day.AddDays(12))));
    }
    [Fact] public async Task Report_counts_distinct_readers_and_ranks_editions()
    {
        await using var db = fixture.Open(); await SeedData.Load(db);
        var report = new ReportService(db);
        var rows = await report.Popularity(new(2026,11,1), new(2026,11,30), 1);
        Assert.Equal(2, rows.Length);
        Assert.Equal("Кобзар", rows[0].Title);
        Assert.Equal(2, rows[0].LoanCount); Assert.Equal(1, rows[0].ReaderCount); Assert.Equal(1, rows[0].Rank);
        Assert.Equal(1, rows[1].LoanCount); Assert.Equal(2, rows[1].Rank);
        Assert.Single(await report.Popularity(new(2026,11,1), new(2026,11,30), 2));
        Assert.Empty(await report.Popularity(new(2025,1,1), new(2025,12,31), 1));
        await Assert.ThrowsAsync<DomainException>(() => report.Popularity(Day, Day.AddDays(-1), 1));
    }
    [Fact] public async Task Paging_search_and_seed_repeat_are_stable()
    {
        await using var db = fixture.Open(); await SeedData.Load(db); await SeedData.Load(db);
        var s = new LibraryService(db);
        Assert.Equal(3, await db.Loans.CountAsync());
        Assert.Single(await s.FindCopies(null, false, 2, 2));
        Assert.Empty(await s.FindCopies("' OR 1=1 --", false, 1, 20));
        Assert.Empty(await s.ReaderLoans(999, false, 1, 20));
    }
    [Fact] public async Task Database_enforces_foreign_keys_checks_and_active_uniqueness()
    {
        var reader = await Prepare();
        await using var db = fixture.Open();
        await Assert.ThrowsAsync<Npgsql.PostgresException>(() => db.Database.ExecuteSqlRawAsync("INSERT INTO copies VALUES (-1,1)"));
        await Assert.ThrowsAsync<Npgsql.PostgresException>(() => db.Database.ExecuteSqlRawAsync("INSERT INTO copies VALUES (999,999)"));
        await new LibraryService(db).Issue(new(reader, [101], Day, Day.AddDays(14)));
        await Assert.ThrowsAsync<Npgsql.PostgresException>(() => db.Database.ExecuteSqlRawAsync("INSERT INTO loans(reader_id,inventory_number,issued_on,due_on) VALUES (1,101,'2026-11-01','2026-11-15')"));
    }
    [Fact] public async Task Existing_author_can_have_multiple_editions()
    {
        await Prepare();
        await using var db = fixture.Open();
        var s = new LibraryService(db);
        await s.CreateEdition(new("Інше видання", "uk", 2001, [], [201], [1]));
        Assert.Equal(1, await db.Authors.CountAsync());
        Assert.Equal(2, await db.Authorships.CountAsync());
        await Assert.ThrowsAsync<DomainException>(() => s.CreateEdition(new("Тест", "uk", 2001, [], [202], [999])));
    }
    [Fact] public async Task Creation_rejects_incomplete_input_before_writes()
    {
        await using var db = fixture.Open(); var s = new LibraryService(db);
        var valid = Edition(101);
        foreach (var request in new[] {valid with {Language="u"}, valid with {PublicationYear=1200}, valid with {Authors=[]}, valid with {InventoryNumbers=[1,1]}, valid with {Authors=[new(null,null,null)]}})
            await Assert.ThrowsAsync<DomainException>(() => s.CreateEdition(request));
        await Assert.ThrowsAsync<DomainException>(() => s.RegisterReader(new("Олена","Коваль","invalid")));
        Assert.Empty(await db.Editions.ToArrayAsync());
    }
}
