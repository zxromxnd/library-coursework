using Library.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Library.Api.Services;

public class PopularityRow
{
    public int EditionId { get; set; }
    public string Title { get; set; } = "";
    public long LoanCount { get; set; }
    public long ReaderCount { get; set; }
    public long Rank { get; set; }
}

public class ReportService(LibraryContext db)
{
    public const string PopularitySql = """
        WITH totals AS (
            SELECT e.id AS "EditionId", e.title AS "Title",
                   COUNT(*) AS "LoanCount", COUNT(DISTINCT r.id) AS "ReaderCount"
            FROM loans l
            JOIN copies c ON c.inventory_number = l.inventory_number
            JOIN editions e ON e.id = c.edition_id
            JOIN readers r ON r.id = l.reader_id
            WHERE l.issued_on BETWEEN {0} AND {1}
            GROUP BY e.id, e.title
            HAVING COUNT(*) >= {2}
        )
        SELECT *, DENSE_RANK() OVER (ORDER BY "LoanCount" DESC) AS "Rank"
        FROM totals
        ORDER BY "Rank", "EditionId"
        """;

    public async Task<PopularityRow[]> Popularity(DateOnly from, DateOnly to, int minimum)
    {
        if (from > to || minimum < 1) throw new DomainException("Перевірте період і мінімальну кількість видач.");
        return await db.Database.SqlQueryRaw<PopularityRow>(PopularitySql, from, to, minimum).ToArrayAsync();
    }
}
