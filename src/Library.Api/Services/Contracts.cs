namespace Library.Api.Services;

public record NewAuthor(string? GivenName, string? FamilyName, string? PenName);
public record NewEdition(string Title, string Language, int? PublicationYear, NewAuthor[] Authors, int[] InventoryNumbers, int[]? AuthorIds = null);
public record NewReader(string GivenName, string FamilyName, string Phone);
public record IssueRequest(int ReaderId, int[] InventoryNumbers, DateOnly IssuedOn, DateOnly DueOn);
public record ReturnRequest(DateOnly ReturnedOn);
public record EditionView(int Id, string Title, string Language, int? PublicationYear, string[] Authors, int[] InventoryNumbers, int[] AuthorIds);
public record LoanView(int Id, int ReaderId, string ReaderName, int InventoryNumber, string Title, DateOnly IssuedOn, DateOnly DueOn, DateOnly? ReturnedOn);
public record CopyView(int InventoryNumber, string Title, string Language, bool Available);
public class DomainException(string message, int status = 400) : Exception(message)
{
    public int Status { get; } = status;
}

public static class Validation
{
    public static string Text(string? value, string field, int max)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > max)
            throw new DomainException($"Поле {field}: від 1 до {max} символів.");
        return value.Trim();
    }
    public static void Page(int page, int size)
    {
        if (page < 1 || page > 1000000 || size < 1 || size > 100)
            throw new DomainException("Сторінка: 1..1000000, розмір: 1..100.");
    }
    public static void Issue(IssueRequest r)
    {
        if (r.ReaderId <= 0 || r.InventoryNumbers is null || r.InventoryNumbers.Length is < 1 or > 20 ||
            r.InventoryNumbers.Any(x => x <= 0) || r.InventoryNumbers.Distinct().Count() != r.InventoryNumbers.Length)
            throw new DomainException("Потрібен читач та 1..20 різних інвентарних номерів.");
        if (r.IssuedOn == default || r.DueOn == default)
            throw new DomainException("Вкажіть дату видачі та планову дату повернення.");
        if (r.DueOn < r.IssuedOn) throw new DomainException("Дата повернення за планом передує видачі.");
    }
}
