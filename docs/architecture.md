# Архітектура системи OnlineLibrary Backend

Детальні архітектурні рішення та їхнє обґрунтування винесені в окремі файли у каталозі [`docs/adr/`](adr/README.md).

---

## Загальний стек

- **Платформа:** .NET 10 LTS, C#
- **Web API та UI:** ASP.NET Core Web API (Controllers) + вбудований OpenAPI + Scalar
- **База даних:** PostgreSQL із нативними `ENUM` та розширенням `pg_trgm`
- **Доступ до даних:** Entity Framework Core (Npgsql) для CRUD і параметризований raw SQL для аналітики та `FOR UPDATE`
- **Міграції та демо-дані:** DbUp runner поверх `migrations/*.sql`; окремий ручний `migrations/seed.sql`
- **Валідація, помилки та DTO:** `DataAnnotations`, RFC 7807 `ProblemDetails`, ручні методи-мапери
- **Тестування:** MSTest + окремий сервіс `postgres-test` у Docker Compose, очищення через `TRUNCATE ... CASCADE`
- **Контейнеризація:** Docker Compose

---

## Шарувата структура проєкту

```text
OnlineLibrary/
├── docker-compose.yml
├── Dockerfile
├── README.md
├── docs/
│   ├── schema.md
│   ├── architecture.md
│   ├── queries.md
│   ├── ERD.mmd
│   └── adr/
│       ├── README.md
│       └── 0001..0016-*.md
├── migrations/
│   ├── 001_initial_schema.sql
│   ├── 002_add_indexes.sql
│   └── seed.sql
├── src/
│   └── OnlineLibrary.Api/
│       ├── Controllers/      # HTTP-маршрути, коди відповідей, OpenAPI
│       ├── DTOs/             # Контракти запитів (DataAnnotations) і відповідей
│       ├── Mappers/          # Ручні статичні мапери Entity <-> DTO (ToDto)
│       ├── Services/         # Бізнес-логіка, перевірка ролей, транзакції, блокування
│       ├── Repositories/     # Шар доступу до даних (EF Core + raw SQL)
│       ├── Models/           # Сутності БД (13 таблиць) та enum-типи
│       ├── Data/             # AppDbContext, конфігурації, Global Query Filters, DbUp runner
│       └── Exceptions/       # Доменні винятки -> ProblemDetails через IExceptionHandler
└── tests/
    └── OnlineLibrary.Tests/
        ├── Unit/             # Валідатори, мапери та бізнес-правила без БД
        └── Integration/      # Реальні операції на postgres-test (TRUNCATE ... CASCADE)
```

Правило залежностей: `Controllers → Services → Repositories → Data (AppDbContext) → PostgreSQL`. Контролери не звертаються до `AppDbContext` напряму; усі вихідні моделі проходять через `Mappers/` у `DTOs/` (зокрема, `pass_hash` і `deleted_at` ніколи не повертаються назовні).

---

## Ідентифікація та модель доступу

Відповідно до `ADR-0009`, повноцінна JWT-автентифікація не реалізується:
- Операції, що потребують виконавця, приймають `actorUserId` або `moderatorUserId` у запиті.
- Сервісний шар перевіряє в БД, що користувач існує, не видалений і має потрібну роль для привілейованих дій.
- Паролі при реєстрації хешуються перед записом у `users.pass_hash`.

---

## Транзакції, блокування та видалення

- **Транзакції:** багатотабличні сценарії (створення книги з метаданими/авторами/жанрами, реєстрація користувача з профілем і підпискою) виконуються в межах явної транзакції з автоматичним `ROLLBACK` при помилках валідації або обмеженнях БД.
- **Оптимістичне блокування:** `book` та `rate` містять `version`; оновлення перевіряє `expectedVersion` і при розбіжності повертає `409 Conflict`.
- **Песимістичне блокування:** зміна або продовження `user_subscription` виконується всередині транзакції після `SELECT ... FOR UPDATE`, що серіалізує паралельні запити.
- **Видалення:**
  - *Soft delete (`deleted_at`)* — `users`, опубліковані/архівні `book` та `rate` (автоматично фільтруються через EF Core Global Query Filters).
  - *Hard delete (`ON DELETE CASCADE`)* — `shelf` (очищає зв'язки `book_on_shelf`) та чернетки `book` зі статусом `'draft'`.

---

## Матриця функціональних сценаріїв

| Категорія | Сценарії | Залучені таблиці |
|---|---|---|
| **Complex Create** (транзакція) | 1. Створення книги з метаданими, авторами і жанрами.<br>2. Реєстрація користувача з профілем і базовою підпискою. | `book`, `book_metadata`, `book_author`, `book_genre`; `users`, `user_profile`, `user_subscription` |
| **Update** (блокування) | 1. Редагування книги/метаданих і зміна статусу з `version`.<br>2. Модерація рецензії з `version` і перевіркою ролі `mod`/`admin`.<br>3. Зміна або продовження тарифу підписки з `SELECT ... FOR UPDATE`. | `book`, `book_metadata`, `rate`, `user_subscription`, `users` |
| **Delete** (гібрид) | 1. Hard delete полиці.<br>2. Hard delete чернетки книги.<br>3. Soft delete опублікованої/архівної книги, користувача та відгуку. | `shelf`, `book_on_shelf`, `book`, `users`, `rate` |
| **Доменні CRUD та зв'язки** | Керування ієрархією жанрів, профілями, полицями та книгами на них, коментарями/рецензіями, підписками на авторів і жанри. | `genre`, `user_profile`, `shelf`, `book_on_shelf`, `rate`, `on_user_subscription`, `on_genre_subscription` |
| **Simple SELECT** | 1. Пошук і фільтрація каталогу книг з `JOIN book_metadata`, сортуванням і пагінацією.<br>2. Стрічка схвалених відгуків книги із сортуванням і пагінацією.<br>3. Список підписок користувача на авторів і жанри. | `book`, `book_metadata`, `rate`, `users`, `on_user_subscription`, `on_genre_subscription`, `genre` |
| **Complex Analytics** (raw SQL) | 1. Топ-3 книги в кожному кореневому жанрі за середнім рейтингом.<br>2. Аналітика авторів: книги, середній рейтинг, сумарні підписники та сегментація через `CASE`.<br>3. Динаміка реєстрацій, нових книг і відгуків за місяцями.<br>4. Метрики каталогу в розрізі `subscription_level` і мови книги. | Усі основні, довідкові та асоціативні таблиці |

---

## Обробка помилок (`ProblemDetails`)

Глобальний `IExceptionHandler` перетворює помилки у стандартний формат RFC 7807:

| Ситуація / код PostgreSQL | HTTP-статус |
|---|---|
| Помилки `DataAnnotations` або бізнес-валідації | `400 Bad Request` |
| Порушення `CHECK`-обмеження (`SqlState 23514`) або некоректний FK (`23503`) | `400 Bad Request` |
| Недостатня роль користувача для дії (`mod` / `admin`) | `403 Forbidden` |
| Сутність не знайдена або має `deleted_at IS NOT NULL` | `404 Not Found` |
| Порушення `UNIQUE` (`SqlState 23505`, зокрема `uq_rate_active_review`), застарілий `version`, недійсний перехід стану | `409 Conflict` |
| Непередбачена серверна помилка (деталі ховаються в продакшені) | `500 Internal Server Error` |

---

## Тестування та ініціалізація БД

- На старті API виконується DbUp: застосовуються міграції `001_initial_schema.sql` та `002_add_indexes.sql`.
- За змінною середовища (увімкненою лише для основної БД) накатується `seed.sql` (129 записів у 13 таблицях).
- Інтеграційні тести працюють із контейнером `postgres-test`: перед прогонами на нього накатується чиста схема без `seed.sql`, а між тестами виконується `TRUNCATE ... CASCADE` по всіх 13 доменних таблицях (таблиця журналу міграцій DbUp не очищується).