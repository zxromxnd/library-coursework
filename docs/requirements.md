# Реалізовані можливості

| Можливість | Реалізація | Перевірка |
|---|---|---|
| PostgreSQL | Npgsql, PostgreSQL 17 | Реальні інтеграційні тести |
| ORM | Entity Framework Core 10 | LibraryContext, LINQ, транзакції |
| 5-7 пов'язаних таблиць | 6 таблиць бібліотеки | docs/schema.md, міграція |
| 3НФ | Розділення авторів, видань, примірників, читачів та історії | Пояснення залежностей у schema.md |
| PK, FK, CHECK, індекси | Міграція InitialLibrary | Database_enforces_foreign_keys_checks_and_active_uniqueness |
| Комплексне створення | Видання, автори, авторство, примірники; пакет видач | Create_returns_complete_graph; Duplicate_inventory_rolls_back_already_inserted_edition_and_authors |
| Транзакції, валідація, ROLLBACK | BeginTransaction, SaveChanges, Commit; exception rollback | Busy_copy_aborts_entire_batch; перевірка дубля номера |
| Оновлення зі станом і блокуванням | Повернення видачі, SELECT FOR UPDATE | Return_validates_date_and_closed_state; Concurrent_return_has_exactly_one_winner |
| Race condition | Блокування примірників у стабільному порядку, UNIQUE | Concurrent_issue_has_exactly_one_winner |
| Видалення | Hard delete невикористаного видання, CASCADE та RESTRICT | Delete_cascades_catalog_but_preserves_author; Delete_used_edition_preserves_history |
| Мінімум два SELECT | Пошук примірників, історія читача | Paging_search_and_seed_repeat_are_stable; Issue_multiple_then_return_only_one |
| WHERE, JOIN, ORDER BY, LIMIT/OFFSET | LINQ із проєкціями та Skip/Take | LibraryService.FindCopies, ReaderLoans |
| Аналітика | CTE, три JOIN, COUNT, DISTINCT, HAVING, DENSE_RANK | Report_counts_distinct_readers_and_ranks_editions |
| Інтеграційні та модульні тести | xUnit, PostgreSQL, WebApplicationFactory | OperationsTests, ValidationTests, ApiTests |
| 70%+ бізнес-логіки | Покриття Services вимірює Coverlet | docs/testing.md, coverage.cobertura.xml |
| Docker Compose | db, migrate, app, tests, volume, environment, healthcheck | docker compose up; тестовий контейнер |
| Документація | README, schema, queries, api, demo, architecture, testing | docs/ |
| Демо-дані | SeedData, атомарне заповнення порожньої БД | Повторний seed і контрольний звіт |
