# Схема бази даних

[Окрема SVG-діаграма](schema.svg), [джерело Mermaid](schema.mmd).

```mermaid
erDiagram
    authors ||--o{ authorships : writes
    editions ||--|{ authorships : has
    editions ||--|{ copies : contains
    readers ||--o{ loans : borrows
    copies ||--o{ loans : history
    authors {
        int id PK
        varchar given_name
        varchar family_name
        varchar pen_name
    }
    editions {
        int id PK
        varchar title
        varchar language
        int publication_year
    }
    authorships {
        int author_id PK,FK
        int edition_id PK,FK
    }
    copies {
        int inventory_number PK
        int edition_id FK
    }
    readers {
        int id PK
        varchar given_name
        varchar family_name
        varchar phone
    }
    loans {
        int id PK
        int reader_id FK
        int inventory_number FK
        date issued_on
        date due_on
        date returned_on
    }
```

Мінімум один автор і примірник нового видання забезпечується API. Автор може залишатися в каталозі без видань. Фізична таблиця authorships реалізує M:N. Позначення nullable наведено нижче.

## authors

Автори, зокрема автори з псевдонімом.

| Поле | Тип PostgreSQL | Обмеження | Значення |
|---|---|---|---|
| id | integer | PK, identity | Ідентифікатор |
| given_name | varchar(100) | nullable | Ім'я |
| family_name | varchar(100) | nullable | Прізвище |
| pen_name | varchar(150) | nullable | Псевдонім |

CHECK ck_author_name вимагає хоча б одне непорожнє поле. Видалення автора, що має зв'язки authorships, обмежене FK RESTRICT.

## editions

Опис видання, спільний для його фізичних примірників.

| Поле | Тип | Обмеження | Значення |
|---|---|---|---|
| id | integer | PK, identity | Ідентифікатор |
| title | varchar(300) | NOT NULL, CHECK trim не порожній | Назва |
| language | varchar(10) | NOT NULL, CHECK 2..10 символів | Мова |
| publication_year | integer | nullable, CHECK 1450..2100 | Рік |

Індекс IX_editions_title допомагає впорядкуванню каталогу. Пошук довільного підрядка виконується через фільтр за назвою та може потребувати сканування таблиці.

## authorships

| Поле | Тип | Обмеження | Значення |
|---|---|---|---|
| author_id | integer | PK разом з edition_id, FK authors, RESTRICT | Автор |
| edition_id | integer | PK разом з author_id, FK editions, CASCADE | Видання |

Повторна пара заборонена PK. Індекс IX_authorships_edition_id використовується для зв'язків у зворотному напрямку.

## copies

| Поле | Тип | Обмеження | Значення |
|---|---|---|---|
| inventory_number | integer | PK, CHECK > 0, задається користувачем | Номер фізичного примірника |
| edition_id | integer | NOT NULL, FK editions, CASCADE | Видання |

Індекс IX_copies_edition_id. Доступність не зберігається: примірник доступний, якщо немає видачі з returned_on IS NULL.

## readers

| Поле | Тип | Обмеження | Значення |
|---|---|---|---|
| id | integer | PK, identity | Ідентифікатор |
| given_name | varchar(100) | NOT NULL, CHECK trim не порожній | Ім'я |
| family_name | varchar(100) | NOT NULL, CHECK trim не порожній | Прізвище |
| phone | varchar(13) | NOT NULL, CHECK +380 і 9 цифр | Телефон |

Індекс IX_readers_family_name_given_name. Ім'я та телефон не унікальні: тезки розрізняються за id.

## loans

| Поле | Тип | Обмеження | Значення |
|---|---|---|---|
| id | integer | PK, identity | Ідентифікатор видачі |
| reader_id | integer | NOT NULL, FK readers, RESTRICT | Читач |
| inventory_number | integer | NOT NULL, FK copies, RESTRICT | Примірник |
| issued_on | date | NOT NULL | Дата видачі |
| due_on | date | NOT NULL | План повернення |
| returned_on | date | nullable | Фактичне повернення |

CHECK ck_loan_dates: due_on >= issued_on; returned_on IS NULL або returned_on >= issued_on.

Частковий UNIQUE IX_loans_inventory_number на inventory_number WHERE returned_on IS NULL: одна відкрита видача на примірник. IX_loans_reader_id_issued_on підтримує історію читача. Частковий IX_loans_due_on підтримує вибірку неповернутих видач за строком.

## Нормалізація

У кожній таблиці значення атомарні. У authorships є лише складений ключ без неключових атрибутів. В інших таблицях неключові атрибути залежать від цілого простого ключа. Назва видання не дублюється у copies або loans, дані читача не копіюються у loans, ім'я автора не зберігається в editions. Транзитивні залежності між неключовими атрибутами не закладено. Схема відповідає 3НФ.

Список авторів винесено в authorships, фізичний примірник відділений від опису видання. Кожна видача має власний ключ і дати, оскільки один примірник багаторазово видається різним читачам. Телефон не вважається ідентифікатором людини.

## Міграції

Джерело схеми: LibraryContext і Data/Migrations. EF застосовує міграції через __EFMigrationsHistory. Міграція створює всі таблиці, FK, CHECK та індекси. `dotnet ef migrations has-pending-model-changes --project src/Library.Api` перевіряє відповідність конфігурації знімку.
