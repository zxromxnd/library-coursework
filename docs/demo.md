# Демонстрація роботи

Запустіть `docker compose up --build -d`. Команди нижче виконуйте в PowerShell. Ідентифікатори беруться з відповідей API. Для повтору сценарію змініть інвентарні номери 3001 і 3002.

```powershell
$api = 'http://localhost:5080'
Invoke-RestMethod "$api/health"

$edition = Invoke-RestMethod "$api/editions" -Method Post -ContentType 'application/json' -Body (@{
    title='Нові оповідання'; language='uk'; publicationYear=2024
    authors=@(@{givenName='Олена'; familyName='Мельник'; penName=$null})
    inventoryNumbers=@(3001,3002)
} | ConvertTo-Json -Depth 5)

$reader = Invoke-RestMethod "$api/readers" -Method Post -ContentType 'application/json' -Body (@{
    givenName='Іван'; familyName='Петренко'; phone='+380671234567'
} | ConvertTo-Json)

$loans = Invoke-RestMethod "$api/loans" -Method Post -ContentType 'application/json' -Body (@{
    readerId=$reader.id; inventoryNumbers=@(3001,3002)
    issuedOn='2026-12-04'; dueOn='2026-12-18'
} | ConvertTo-Json)

Invoke-RestMethod "$api/readers/$($reader.id)/loans?activeOnly=true"
Invoke-RestMethod "$api/loans/$($loans[0].id)/return" -Method Put -ContentType 'application/json' -Body '{"returnedOn":"2026-12-10"}'
Invoke-RestMethod "$api/readers/$($reader.id)/loans?activeOnly=true"
Invoke-RestMethod "$api/copies?availableOnly=true"
Invoke-RestMethod "$api/reports/popularity?from=2026-12-01&to=2026-12-31"
```

Результат: створено одне видання, одного автора, два примірники, одного читача та дві видачі. Після повернення першого примірника друга видача залишається відкритою. У звіті нове видання має 2 видачі й 1 читача.

Для перевірки помилки повторіть видачу 3002: очікується 409. Видалення `$edition.id` також поверне 409 через історію.

Для успішного DELETE створіть інше видання з новим номером 4001, не видавайте його й виконайте:

```powershell
$unused = Invoke-RestMethod "$api/editions" -Method Post -ContentType 'application/json' -Body (@{
    title='Навчальний каталог'; language='uk'; publicationYear=2025
    authors=@(@{penName='Навчальний автор'})
    inventoryNumbers=@(4001)
} | ConvertTo-Json -Depth 5)
Invoke-RestMethod "$api/editions/$($unused.id)" -Method Delete
```

Очікується 204. Видання, примірник і авторство видалені, автор збережений. Перевірки гонок та відкату виконуються автоматично в OperationsTests.
