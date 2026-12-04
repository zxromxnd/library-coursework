# Аналітичний запит

## Популярність видань за період

Бізнес-питання: які видання найчастіше брали читачі за обраний період і скільки різних людей їх читало?

Фактичний SQL із ReportService.PopularitySql:

```sql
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
```

{0}, {1}, {2} є позиціями параметрів EF SqlQueryRaw: початок періоду, кінець і мінімальна кількість видач. Значення передаються окремими аргументами та стають параметрами Npgsql; вони не склеюються з SQL.

Три JOIN з'єднують видачі, примірники, видання та читачів. CTE totals групує за виданням. COUNT(*) рахує видачі, COUNT(DISTINCT r.id) рахує різних читачів. HAVING відбирає видання за мінімумом. DENSE_RANK ставить однакові числа видач на одне місце без пропусків наступного рангу. Підсумкове сортування за рангом та id стабільне.

Період фільтрується за issued_on з включенням обох меж. Враховуються відкриті й повернуті видачі. Видання без видач у періоді не включаються.

## Контрольний результат

На чистих демо-даних, from=2026-11-01, to=2026-11-30, minimum=1:

| EditionId | Title | LoanCount | ReaderCount | Rank |
|---|---|---|---|---|
| 1 | Кобзар | 2 | 1 | 1 |
| 2 | Лісова пісня | 1 | 1 | 2 |

При minimum=2 залишається «Кобзар». За 2025 рік результат порожній. OperationsTests перевіряє ці значення на окремій тестовій базі.

## Прості вибірки

FindCopies використовує WHERE за назвою, зв'язок copies -> editions, NOT EXISTS для відкритої видачі, ORDER BY title та inventory_number, LIMIT/OFFSET через Take/Skip.

ReaderLoans використовує WHERE reader_id, необов'язково returned_on IS NULL, зв'язки з readers, copies та editions для читабельного результату, ORDER BY issued_on DESC та id DESC, LIMIT/OFFSET. Точний SQL цих LINQ-запитів генерує EF Core відповідно до параметрів.
