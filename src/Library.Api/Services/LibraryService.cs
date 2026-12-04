using Library.Api.Data;
using Library.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Library.Api.Services;

public class LibraryService(LibraryContext db)
{
    public async Task<EditionView> CreateEdition(NewEdition r)
    {
        var title = Validation.Text(r.Title, "назва", 300);
        var language = Validation.Text(r.Language, "мова", 10);
        if (language.Length < 2 || r.PublicationYear is < 1450 or > 2100)
            throw new DomainException("Перевірте мову та рік видання (1450..2100).");
        var existingIds = r.AuthorIds ?? [];
        if (r.Authors is null || r.Authors.Length + existingIds.Length is < 1 or > 20 || r.Authors.Any(x => x is null) || existingIds.Any(x => x <= 0) || existingIds.Distinct().Count() != existingIds.Length)
            throw new DomainException("Вкажіть 1..20 авторів.");
        if (r.InventoryNumbers is null || r.InventoryNumbers.Length is < 1 or > 100 || r.InventoryNumbers.Any(x => x <= 0) || r.InventoryNumbers.Distinct().Count() != r.InventoryNumbers.Length)
            throw new DomainException("Вкажіть 1..100 різних додатних інвентарних номерів.");
        var authors = r.Authors.Select(a => {
            string? Clean(string? s, int n) => string.IsNullOrWhiteSpace(s) ? null : Validation.Text(s, "автор", n);
            var author = new Author { GivenName = Clean(a.GivenName, 100), FamilyName = Clean(a.FamilyName, 100), PenName = Clean(a.PenName, 150) };
            if (author.GivenName is null && author.FamilyName is null && author.PenName is null)
                throw new DomainException("Для автора потрібне хоча б одне поле імені.");
            return author;
        }).ToArray();
        await using var tx = await db.Database.BeginTransactionAsync();
        var existingAuthors = await db.Authors.Where(x => existingIds.Contains(x.Id)).ToArrayAsync();
        if (existingAuthors.Length != existingIds.Length) throw new DomainException("Автора не знайдено.", 404);
        authors = authors.Concat(existingAuthors).ToArray();
        var edition = new Edition { Title = title, Language = language, PublicationYear = r.PublicationYear };
        db.Editions.Add(edition);
        await db.SaveChangesAsync();
        foreach (var author in authors)
            edition.Authorships.Add(new Authorship { Author = author, Edition = edition });
        edition.Copies = r.InventoryNumbers.Select(n => new Copy { InventoryNumber = n, Edition = edition }).ToList();
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(edition.Id, title, language, r.PublicationYear,
            authors.Select(a => string.Join(" ", new[] { a.GivenName, a.FamilyName, a.PenName }.Where(x => x != null))).ToArray(), r.InventoryNumbers, authors.Select(a => a.Id).ToArray());
    }

    public async Task<Reader> RegisterReader(NewReader r)
    {
        var reader = new Reader {
            GivenName = Validation.Text(r.GivenName, "ім'я", 100),
            FamilyName = Validation.Text(r.FamilyName, "прізвище", 100),
            Phone = Validation.Text(r.Phone, "телефон", 13)
        };
        if (!System.Text.RegularExpressions.Regex.IsMatch(reader.Phone, @"^\+380[0-9]{9}$"))
            throw new DomainException("Телефон: +380 та 9 цифр.");
        db.Readers.Add(reader);
        await db.SaveChangesAsync();
        return reader;
    }

    public async Task<LoanView[]> Issue(IssueRequest r)
    {
        Validation.Issue(r);
        await using var tx = await db.Database.BeginTransactionAsync();
        var reader = await db.Readers.SingleOrDefaultAsync(x => x.Id == r.ReaderId)
            ?? throw new DomainException("Читача не знайдено.", 404);
        var copies = new List<Copy>();
        foreach (var number in r.InventoryNumbers.Order())
        {
            var copy = (await db.Copies.FromSqlInterpolated($"SELECT * FROM copies WHERE inventory_number = {number} FOR UPDATE").ToListAsync()).SingleOrDefault()
                ?? throw new DomainException($"Примірник {number} не знайдено.", 404);
            if (await db.Loans.AnyAsync(x => x.InventoryNumber == number && (x.ReturnedOn == null || x.ReturnedOn > r.IssuedOn)))
                throw new DomainException($"Примірник {number} зайнятий або дата перетинається з історією.", 409);
            await db.Entry(copy).Reference(x => x.Edition).LoadAsync();
            copies.Add(copy);
        }
        var loans = copies.Select(c => new Loan { ReaderId = reader.Id, Reader = reader, Copy = c,
            InventoryNumber = c.InventoryNumber, IssuedOn = r.IssuedOn, DueOn = r.DueOn }).ToArray();
        db.Loans.AddRange(loans);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return loans.Select(View).ToArray();
    }

    public async Task<LoanView> Return(int id, DateOnly date)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var number = await db.Loans.Where(x => x.Id == id).Select(x => (int?)x.InventoryNumber).SingleOrDefaultAsync()
            ?? throw new DomainException("Видачу не знайдено.", 404);
        await db.Copies.FromSqlInterpolated($"SELECT * FROM copies WHERE inventory_number = {number} FOR UPDATE").ToListAsync();
        var loan = await db.Loans.Include(x => x.Reader).Include(x => x.Copy).ThenInclude(x => x.Edition).SingleAsync(x => x.Id == id);
        if (loan.ReturnedOn != null) throw new DomainException("Цю видачу вже закрито.", 409);
        if (date < loan.IssuedOn) throw new DomainException("Повернення передує видачі.");
        loan.ReturnedOn = date;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return View(loan);
    }

    public async Task DeleteEdition(int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var edition = (await db.Editions.FromSqlInterpolated($"SELECT * FROM editions WHERE id = {id} FOR UPDATE").ToListAsync()).SingleOrDefault()
            ?? throw new DomainException("Видання не знайдено.", 404);
        if (await db.Loans.AnyAsync(x => x.Copy.EditionId == id))
            throw new DomainException("Видання має історію видач і зберігається в каталозі.", 409);
        db.Editions.Remove(edition);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task<CopyView[]> FindCopies(string? title, bool availableOnly, int page, int size)
    {
        Validation.Page(page, size);
        var q = db.Copies.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(title)) q = q.Where(x => x.Edition.Title.Contains(title));
        if (availableOnly) q = q.Where(x => !db.Loans.Any(l => l.InventoryNumber == x.InventoryNumber && l.ReturnedOn == null));
        return await q.OrderBy(x => x.Edition.Title).ThenBy(x => x.InventoryNumber).Skip((page - 1) * size).Take(size)
            .Select(x => new CopyView(x.InventoryNumber, x.Edition.Title, x.Edition.Language,
                !db.Loans.Any(l => l.InventoryNumber == x.InventoryNumber && l.ReturnedOn == null))).ToArrayAsync();
    }

    public async Task<LoanView[]> ReaderLoans(int readerId, bool activeOnly, int page, int size)
    {
        Validation.Page(page, size);
        var q = db.Loans.AsNoTracking().Where(x => x.ReaderId == readerId);
        if (activeOnly) q = q.Where(x => x.ReturnedOn == null);
        return await q.OrderByDescending(x => x.IssuedOn).ThenByDescending(x => x.Id).Skip((page - 1) * size).Take(size)
            .Select(x => new LoanView(x.Id, x.ReaderId, x.Reader.GivenName + " " + x.Reader.FamilyName,
                x.InventoryNumber, x.Copy.Edition.Title, x.IssuedOn, x.DueOn, x.ReturnedOn)).ToArrayAsync();
    }
    private static LoanView View(Loan x) => new(x.Id, x.ReaderId, x.Reader.GivenName + " " + x.Reader.FamilyName,
        x.InventoryNumber, x.Copy.Edition.Title, x.IssuedOn, x.DueOn, x.ReturnedOn);
}
