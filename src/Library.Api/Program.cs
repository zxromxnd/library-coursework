using Library.Api.Data;
using Library.Api.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("Library")
    ?? throw new InvalidOperationException("Вкажіть ConnectionStrings__Library.");
builder.Services.AddDbContext<LibraryContext>(o => o.UseNpgsql(connection));
builder.Services.AddScoped<LibraryService>();
builder.Services.AddScoped<ReportService>();
var app = builder.Build();

if (args.Contains("--migrate") || args.Contains("--seed"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<LibraryContext>();
    await db.Database.MigrateAsync();
    if (args.Contains("--seed")) await SeedData.Load(db);
    return;
}

app.Use(async (context, next) => {
    try { await next(context); }
    catch (DomainException e) { await Results.Problem(e.Message, statusCode: e.Status).ExecuteAsync(context); }
    catch (Exception e) when (e is DbUpdateException || e is PostgresException)
    {
        var pg = e as PostgresException ?? e.InnerException as PostgresException;
        var (status, message) = pg?.SqlState switch {
            "23505" => (409, "Запис з таким ключем уже існує або примірник уже видано."),
            "23503" => (409, "Пов'язані дані відсутні або використовуються в історії."),
            "23514" => (400, "Порушено обмеження даних."),
            "40P01" or "40001" => (409, "Конкурентна операція. Оновіть дані та повторіть запит."),
            _ => (500, "Помилка збереження даних.")
        };
        app.Logger.LogError(e, "Database operation failed");
        await Results.Problem(message, statusCode: status).ExecuteAsync(context);
    }
});
app.MapGet("/health", async (LibraryContext db) => await db.Database.CanConnectAsync() ? Results.Ok(new { status = "ok" }) : Results.StatusCode(503));
app.MapPost("/editions", async (NewEdition r, LibraryService s) => Results.Created("/copies", await s.CreateEdition(r)));
app.MapDelete("/editions/{id:int}", async (int id, LibraryService s) => { await s.DeleteEdition(id); return Results.NoContent(); });
app.MapPost("/readers", async (NewReader r, LibraryService s) => { var reader = await s.RegisterReader(r); return Results.Created($"/readers/{reader.Id}/loans", reader); });
app.MapPost("/loans", async (IssueRequest r, LibraryService s) => Results.Ok(await s.Issue(r)));
app.MapPut("/loans/{id:int}/return", async (int id, ReturnRequest r, LibraryService s) => Results.Ok(await s.Return(id, r.ReturnedOn)));
app.MapGet("/copies", async (LibraryService s, string? title = null, bool availableOnly = false, int page = 1, int size = 20) => await s.FindCopies(title, availableOnly, page, size));
app.MapGet("/readers/{id:int}/loans", async (int id, LibraryService s, bool activeOnly = false, int page = 1, int size = 20) => await s.ReaderLoans(id, activeOnly, page, size));
app.MapGet("/reports/popularity", async (DateOnly from, DateOnly to, ReportService s, int minimum = 1) => await s.Popularity(from, to, minimum));
await app.RunAsync();
public partial class Program;
