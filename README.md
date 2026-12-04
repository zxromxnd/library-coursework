# Бібліотека паперових книг

Курсова робота з баз даних. Брюховецький Євген Вадимович, ІМ-51.

Для курсової обрав бібліотеку паперових книг. Програма веде каталог, реєструє читачів, оформлює видачі та повернення примірників. Одне видання має кілька фізичних примірників і кількох авторів. Історія видач зберігається, доступність обчислюється за відкритими видачами.

## Стек

C# / .NET 10, ASP.NET Core Minimal API, Entity Framework Core 10, Npgsql, PostgreSQL 17, Docker Compose v2, xUnit, Coverlet.

## Запуск у Docker

Потрібні Docker Engine або Docker Desktop з Linux-контейнерами та Compose v2.

```sh
git clone https://github.com/zxromxnd/library-coursework.git
cd library-coursework
docker compose up --build -d
```

Порядок виконується автоматично: PostgreSQL проходить healthcheck, сервіс `migrate` застосовує міграції та додає демо-дані, потім запускається `app`. API доступний за адресою http://localhost:5080. `GET /health` повертає `{"status":"ok"}`.

Для іншого порту або пароля скопіюйте `.env.example` у `.env` та змініть значення. Порт БД назовні не відкрито, API прив'язано до localhost.

```sh
docker compose ps -a
docker compose logs migrate app
docker compose down
```

Volume `library-data` зберігає дані після зупинки. Повторний запуск seed пропускає непорожній каталог. Демо заповнюється однією транзакцією. `docker compose down -v` видаляє дані проєкту; використовуйте лише для свідомого очищення демо.

## Тести

```sh
docker compose --profile test run --build --rm tests
```

Тести самі створюють окрему базу `library_coursework_test`, застосовують міграції й очищають тільки її між сценаріями. Основна база `library` залишається незмінною.

Локально з .NET 10 і PostgreSQL:

```powershell
$env:LIBRARY_TEST_CONNECTION = 'Host=localhost;Port=5432;Database=library_coursework_test;Username=postgres;Password=your_password'
dotnet test tests/Library.Tests --collect:'XPlat Code Coverage'
dotnet test tests/Library.Tests --filter FullyQualifiedName~OperationsTests
```

Звіт покриття: `tests/Library.Tests/TestResults/<run>/coverage.cobertura.xml`. Перевірка бізнес-логіки та конкурентного доступу описана в [docs/testing.md](docs/testing.md).

## Локальний запуск

Створіть окрему порожню БД `library`, надайте користувачу право створювати таблиці. З каталогу репозиторію:

```powershell
$env:ConnectionStrings__Library = 'Host=localhost;Port=5432;Database=library;Username=postgres;Password=your_password'
dotnet tool restore
dotnet run --project src/Library.Api -- --seed
dotnet run --project src/Library.Api -- --urls http://localhost:5080
```

`--seed` застосовує міграції та демо, `--migrate` застосовує тільки міграції. Звичайний запуск API не змінює схему. SQL міграції можна отримати командою `dotnet ef migrations script --project src/Library.Api`.

## Приклади використання

```powershell
Invoke-RestMethod 'http://localhost:5080/copies?availableOnly=true&page=1&size=20'
Invoke-RestMethod 'http://localhost:5080/readers/1/loans?activeOnly=true'
Invoke-RestMethod 'http://localhost:5080/reports/popularity?from=2026-11-01&to=2026-11-30'
```

На чистому демо доступні примірники 1001 і 2001. Примірник 1002 має відкриту видачу. Звіт за листопад: «Кобзар» має 2 видачі та ранг 1; «Лісова пісня» має 1 видачу та ранг 2. В обох випадках 1 унікальний читач.

Повний приклад створення, видачі, повернення та видалення: [docs/demo.md](docs/demo.md). Контракти запитів: [docs/api.md](docs/api.md).

## Структура

- `src/Library.Api/Models`: сутності.
- `src/Library.Api/Data`: EF-конфігурація, міграції та демо-дані.
- `src/Library.Api/Services`: правила операцій, валідація, запити та звіти.
- `src/Library.Api/Program.cs`: HTTP-маршрути та повідомлення про помилки.
- `tests/Library.Tests`: модульні, інтеграційні та HTTP-тести.
- `docs/schema.md`: таблиці, ERD, обмеження та 3НФ.
- `docs/queries.md`: фактичний аналітичний SQL і приклад результату.
- `docs/requirements.md`: можливості програми та відповідні тести.

## Запуск у Windows через WSL

Для цього способу потрібні WSL, Ubuntu та Docker Engine з Compose v2. Команда з PowerShell у каталозі проєкту:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/start-wsl.ps1
```

Залиште це вікно відкритим під час роботи: воно тримає WSL та Compose активними. API доступний у Windows за http://localhost:5080. Ctrl+C коректно зупиняє сервіси, дані залишаються у volume. Для звичайного Docker Desktop достатньо команд основного розділу.
