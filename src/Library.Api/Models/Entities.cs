namespace Library.Api.Models;

public class Author
{
    public int Id { get; set; }
    public string? GivenName { get; set; }
    public string? FamilyName { get; set; }
    public string? PenName { get; set; }
}

public class Edition
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Language { get; set; } = "uk";
    public int? PublicationYear { get; set; }
    public List<Authorship> Authorships { get; set; } = [];
    public List<Copy> Copies { get; set; } = [];
}

public class Authorship
{
    public int AuthorId { get; set; }
    public int EditionId { get; set; }
    public Author Author { get; set; } = null!;
    public Edition Edition { get; set; } = null!;
}

public class Copy
{
    public int InventoryNumber { get; set; }
    public int EditionId { get; set; }
    public Edition Edition { get; set; } = null!;
}

public class Reader
{
    public int Id { get; set; }
    public string GivenName { get; set; } = "";
    public string FamilyName { get; set; } = "";
    public string Phone { get; set; } = "";
}

public class Loan
{
    public int Id { get; set; }
    public int ReaderId { get; set; }
    public int InventoryNumber { get; set; }
    public DateOnly IssuedOn { get; set; }
    public DateOnly DueOn { get; set; }
    public DateOnly? ReturnedOn { get; set; }
    public Reader Reader { get; set; } = null!;
    public Copy Copy { get; set; } = null!;
}
