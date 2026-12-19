# OnlineLibrary Backend

Серверний застосунок (REST Web API) системи онлайн-бібліотеки на базі **.NET 10 LTS** і **PostgreSQL 17**.

Проєкт реалізує повний бекенд для каталогу електронних книг:
- реєстрацію користувачів із профілями, ролями (`user`, `mod`, `admin`) і тарифними підписками (`basic`, `premium`);
- керування книгами (статуси `draft`, `published`, `archived`, мови `uk`/`en`/`zh`, рівні доступу `guest`/`basic`/`premium`), підтримку співавторства та 3-рівневої ієрархії жанрів;
- системні (редакційні) та користувацькі книжкові полиці;
- коментарі й модеровані рецензії з частковим унікальним індексом на активну рецензію користувача;
- підписки на авторів і жанри з налаштуваннями сповіщень (`all`, `recommend`, `nothing`);
- аналітичну звітність на основі параметризованого raw SQL (CTE, рекурсія, віконні функції, `GROUP BY ... HAVING`, `CASE`).

**Автор:** Гавязь Максим, група ІМ-53

---

## Технологічний стек

| Компонент | Технологія / версія |
|---|---|
| Платформа та API | `.NET 10 LTS`, `C#`, ASP.NET Core Web API (Controllers) |
| СУБД | `PostgreSQL 17` (`postgres:17-alpine`), нативні `ENUM`, розширення `pg_trgm`, нормалізація **BCNF** (13 таблиць, 18 явних індексів) |
| ORM та SQL | `Entity Framework Core 10` (`Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4`, `EFCore.NamingConventions 10.0.1`) + параметризований raw SQL для рекурсивних CTE, `SELECT ... FOR UPDATE` і 4 аналітичних запитів |
| Міграції та демо-дані | `DbUp` (`dbup-postgresql 7.0.1`) поверх `migrations/001_initial_schema.sql`, `migrations/002_add_indexes.sql` та окремого ідемпотентного `migrations/seed.sql` |
| OpenAPI та UI | Вбудований `Microsoft.AspNetCore.OpenApi 10.0.16` + веб-інтерфейс `Scalar.AspNetCore 3.6.0` |
| Валідація та помилки | `DataAnnotations`, глобальний `IExceptionHandler` у форматі **RFC 7807 `ProblemDetails`**, ручні мапери `ToDto()` (без витоку `pass_hash` і `deleted_at`) |
| Хешування паролів | Вбудований PBKDF2-SHA256 (`100 000` ітерацій, випадкова 16-байтна сіль) |
| Тестування | `MSTest 4.5.2` (17 unit + 26 integration тестів на окремому контейнері `postgres-test` із `tmpfs`) |
| Контейнеризація | `Docker` (multi-stage `Dockerfile`) та `Docker Compose` |

---

## Налаштування та запуск

### Попередні вимоги
- **Docker Desktop** (із підтримкою Docker Compose v2);
- **.NET 10 SDK** (для локального запуску API поза Docker і запуску тестів `dotnet test`).

### Варіант 1: Повний запуск у Docker Compose (рекомендовано)

1. Клонуйте репозиторій та перейдіть у його каталог:
   ```bash
   git clone https://github.com/MAX-x-PRO/OnlineLibrary
   cd OnlineLibrary
   ```
2. Зберіть образ API та запустіть усі сервіси (`postgres`, `postgres-test`, `api`):
   ```bash
   docker compose up -d --build
   ```
3. Перевірте стан контейнерів і логи ініціалізації DbUp:
   ```bash
   docker compose ps
   docker logs onlinelibrary-api --tail 50
   ```
4. Після запуску доступні:
   - **Scalar UI (інтерактивна документація API):** `http://localhost:8080/scalar/v1`
   - **OpenAPI-специфікація (JSON):** `http://localhost:8080/openapi/v1.json`
   - **Перевірка стану API та БД (Healthcheck):** `http://localhost:8080/health`

Зупинка сервісів зі збереженням даних основної БД:
```bash
docker compose down
```

> **Примітка:** команда `docker compose down -v` видаляє volume `postgres_data` разом з усіма даними — використовуйте її лише якщо справді потрібно скинути базу даних до початкового стану.

### Варіант 2: Локальний запуск API через .NET CLI

1. Підніміть контейнери PostgreSQL (основна БД на порту `5432` і тестова на `5433`):
   ```bash
   docker compose up -d postgres postgres-test
   ```
2. Запустіть API:
   ```bash
   dotnet run --project src/OnlineLibrary.Api
   ```
   У середовищі `Development` DbUp автоматично застосовує міграції схеми й ідемпотентний `migrations/seed.sql` (не записуючи його в журнал `schemaversions`).

### Змінні середовища

| Змінна | Значення за замовчуванням | Призначення |
|---|---|---|
| `POSTGRES_DB` | `online_library` | Назва основної бази даних |
| `POSTGRES_USER` | `postgres` | Користувач основної БД |
| `POSTGRES_PASSWORD` | `postgres` | Пароль основної БД |
| `POSTGRES_TEST_DB` | `online_library_test` | Назва тестової БД (`tmpfs`, порт `5433`) |
| `DATABASE_RUN_SEED` | `true` (у Compose) / `false` (базовий `appsettings.json`) | Чи застосовувати `migrations/seed.sql` на старті |
| `ASPNETCORE_ENVIRONMENT` | `Development` (у Compose) | Середовище ASP.NET Core (впливає на деталізацію `500`-відповідей) |
| `ConnectionStrings__DefaultConnection` | `Host=postgres;Port=5432;...` (у Compose) | Рядок підключення API до PostgreSQL |
| `ONLINE_LIBRARY_TEST_DB` | `Host=localhost;Port=5433;Database=online_library_test;Username=postgres;Password=postgres` | Рядок підключення інтеграційних тестів (вимагає `"test"` у назві БД) |

---

## Запуск тестів

Інтеграційні тести працюють виключно проти ізольованої тестової БД `online_library_test` (порт `5433`, `tmpfs`). Перед прогоном переконайтеся, що контейнер запущено:

```bash
docker compose up -d postgres-test
```

Між тестами всі 13 доменних таблиць автоматично очищаються через `TRUNCATE ... RESTART IDENTITY CASCADE` (таблиця журналу DbUp `schemaversions` зберігається), а основна БД `online_library` (`5432`) ніколи не змінюється.

```bash
# Усі 43 тести (17 unit + 26 integration)
dotnet test

# Лише модульні тести (не потребують БД)
dotnet test --filter "FullyQualifiedName~OnlineLibrary.Tests.Unit"

# Лише інтеграційні тести
dotnet test --filter "FullyQualifiedName~OnlineLibrary.Tests.Integration"

# Конкретний тестовий клас
dotnet test --filter "FullyQualifiedName~BooksCatalogIntegrationTests"
dotnet test --filter "FullyQualifiedName~AnalyticsIntegrationTests"
```

---

## Структура проєкту

```text
OnlineLibrary/
├── Dockerfile                  # Multi-stage образ .NET 10 для API
├── .dockerignore               # Виключення зайвих файлів із контексту збірки
├── docker-compose.yml          # Сервіси postgres (5432), postgres-test (5433), api (8080)
├── OnlineLibrary.slnx          # Рішення .NET
├── README.md                   # Основна документація проєкту
├── docs/
│   ├── schema.md               # ER-діаграма, опис 13 таблиць (BCNF), обмежень та індексів
│   ├── architecture.md         # Архітектура, шари, транзакції, блокування й матриця сценаріїв
│   ├── queries.md              # 4 складні аналітичні SQL-запити з поясненнями та реальним виводом
│   ├── ERD.mmd                 # Джерело Mermaid ER-діаграми
│   └── adr/
│       ├── README.md           # Реєстр прийнятих архітектурних рішень (ADR)
│       └── 0001..0016-*.md     # Окремі ADR
├── migrations/
│   ├── 001_initial_schema.sql  # 8 нативних ENUM, 13 таблиць, PK/FK/UNIQUE/CHECK
│   ├── 002_add_indexes.sql     # pg_trgm та 18 явних індексів (B-tree, GIN, partial UNIQUE)
│   └── seed.sql                # Ідемпотентні демо-дані (6 місяців, 3 рівні жанрів, uk/en/zh)
├── src/
│   └── OnlineLibrary.Api/
│       ├── Controllers/        # HTTP-маршрути, коди відповідей, OpenAPI
│       ├── DTOs/               # Контракти запитів (DataAnnotations) і відповідей
│       ├── Mappers/            # Ручні статичні мапери Entity <-> DTO (ToDto)
│       ├── Services/           # Бізнес-логіка, перевірка ролей, транзакції, блокування
│       ├── Repositories/       # Доступ до даних (EF Core + параметризований raw SQL)
│       ├── Models/             # 13 сутностей і 8 enum-типів із [PgName]
│       ├── Data/               # AppDbContext, конфігурації, Global Query Filters, DbUp
│       └── Exceptions/         # Доменні винятки й GlobalExceptionHandler (ProblemDetails)
└── tests/
    └── OnlineLibrary.Tests/
        ├── Unit/               # 17 unit-тестів (PasswordHasher, мапери, безпека DTO, валідація, помилки)
        └── Integration/        # 26 integration-тестів проти postgres-test (5433)
```

Архітектурне правило залежностей: **`Controllers → Services → Repositories → Data (AppDbContext) → PostgreSQL`**. Контролери не звертаються до `AppDbContext` чи репозиторіїв напряму, а поля `pass_hash` і `deleted_at` ніколи не потрапляють у вихідні DTO.

### Додаткова документація
- [`docs/schema.md`](docs/schema.md) — повний опис схеми БД (BCNF), ER-діаграма, індекси та компроміси дизайну.
- [`docs/architecture.md`](docs/architecture.md) — опис шарів, моделі доступу без JWT, стратегії блокувань і матриці помилок.
- [`docs/queries.md`](docs/queries.md) — бізнес-питання, точний SQL із `AnalyticsRepository.cs` та фактичний вивід на `seed.sql`.
- [`docs/adr/README.md`](docs/adr/README.md) — реєстр усіх 16 архітектурних рішень (`ADR-0001..0016`).

---

## Ключові сценарії роботи з БД

- **Комплексне створення в транзакції (з `ROLLBACK` при збоях):**
  - `POST /api/users/register` — атомарне створення `users` + `user_profile` + `user_subscription` із PBKDF2-хешуванням пароля.
  - `POST /api/books` — атомарне створення `book` + `book_metadata` + зв'язків `book_author` (1+) і `book_genre` (1+).
- **Оновлення з контролем конкурентності:**
  - *Оптимістичне блокування* за `version` для `book` і `rate` (`expectedVersion` → `409 Conflict` при розбіжності).
  - *Песимістичне блокування* `SELECT ... FOR UPDATE` усередині транзакції для `user_subscription` (`PUT /api/users/{id}/subscription`).
- **Гібридне видалення:**
  - *Hard delete (`DELETE`)* — для книжкових полиць (`shelf` із `ON DELETE CASCADE` на `book_on_shelf`) та чернеток книг (`status = 'draft'`).
  - *Soft delete (`deleted_at`)* — для користувачів (`users`), опублікованих/архівних книг (`book`) і відгуків (`rate`) із автоматичною фільтрацією через EF Core Global Query Filters та збереженням історичного співавторства (`ADR-0007`, `ADR-0016`).
- **Прості `SELECT`-запити:**
  - Пошук і фільтрація каталогу книг із `JOIN book_metadata`, триграмним пошуком `ILIKE` (`pg_trgm`), фільтрацією за піддеревом жанрів, сортуванням і пагінацією.
  - Публічна стрічка схвалених відгуків книги із сортуванням (`rating` з `NULLS LAST`) та пагінацією.
  - Списки підписок користувача на авторів і жанри та список підписників автора.
- **Складні аналітичні запити (параметризований raw SQL):**
  1. Топ-N книг у кожному кореневому жанрі (рекурсивний CTE + `ROW_NUMBER()`).
  2. Аналітика та рейтинг авторів (`DENSE_RANK()`, `GROUP BY ... HAVING`, сегментація через `CASE`).
  3. Помісячна динаміка платформи (`generate_series`, `LAG()`, накопичувальні суми `SUM(...) OVER`).
  4. Матриця каталогу за `subscription_level` і мовою книги (`LEFT JOIN`, `COALESCE`, `NULLIF`, частка каталогу у `%`).

---

## Огляд HTTP-ендпоінтів

| Група | Метод і маршрут | Призначення |
|---|---|---|
| **Health** | `GET /health` | Перевірка стану API та підключення до PostgreSQL |
| **Users** | `POST /api/users/register` | Транзакційна реєстрація користувача з профілем і підпискою |
| | `GET /api/users`, `GET /api/users/{id}` | Пошук/список користувачів (пагінація) та деталі профілю |
| | `PUT /api/users/{id}/profile` | Оновлення профілю користувача |
| | `PUT /api/users/{id}/subscription` | Зміна або продовження тарифу (`SELECT ... FOR UPDATE`) |
| | `PATCH /api/users/{id}/role` | Зміна ролі (лише `admin`) |
| | `DELETE /api/users/{id}?actorUserId=...` | М'яке видалення користувача (`deleted_at`) |
| **Genres** | `GET /api/genres`, `GET /api/genres/tree`, `GET /api/genres/{id}` | Список жанрів, повне дерево й піддерево (`WITH RECURSIVE`) |
| | `POST /api/genres`, `PUT /api/genres/{id}`, `DELETE /api/genres/{id}` | Керування жанрами (`mod`/`admin`, захист від циклів, `ON DELETE SET NULL`) |
| **Books** | `GET /api/books`, `GET /api/books/{isbn}` | Пошук і фільтрація каталогу з пагінацією та деталі книги |
| | `POST /api/books` | Транзакційне створення книги з метаданими, авторами й жанрами |
| | `PUT /api/books/{isbn}`, `PATCH /api/books/{isbn}/status` | Оновлення даних і зміна статусу з оптимістичним блокуванням (`version`) |
| | `DELETE /api/books/{isbn}?actorUserId=...` | Гібридне видалення (hard для `draft`, soft для `published`/`archived`) |
| **Shelves** | `GET /api/shelves`, `GET /api/shelves/{id}` | Список системних і користувацьких полиць та книги на полиці |
| | `POST /api/shelves`, `PUT /api/shelves/{id}`, `DELETE /api/shelves/{id}` | Створення, редагування та hard delete полиці (`ON DELETE CASCADE`) |
| | `POST /api/shelves/{id}/books`, `DELETE /api/shelves/{id}/books/{isbn}` | Додавання та вилучення книги з полиці |
| **Rates** | `GET /api/books/{isbn}/rates`, `GET /api/users/{userId}/rates`, `GET /api/rates/{id}` | Стрічка схвалених відгуків книги, відгуки користувача, деталі |
| | `GET /api/rates/moderation` | Черга модерації (`mod`/`admin`) |
| | `POST /api/rates`, `PUT /api/rates/{id}` | Створення коментаря/рецензії (`uq_rate_active_review`) та редагування |
| | `PATCH /api/rates/{id}/moderate` | Модерація рецензії (`mod`/`admin`, перевірка `version`) |
| | `DELETE /api/rates/{id}?actorUserId=...` | М'яке видалення відгуку (звільняє частковий унікальний індекс) |
| **Subscriptions** | `GET /api/users/{userId}/subscriptions`, `GET /api/users/{authorId}/followers` | Підписки користувача на авторів/жанри та підписники автора |
| | `POST/PATCH/DELETE /api/subscriptions/authors...` | Підписка на автора, зміна сповіщень, відписка |
| | `POST/PATCH/DELETE /api/subscriptions/genres...` | Підписка на жанр, зміна сповіщень, відписка |
| **Analytics** | `GET /api/analytics/top-books-by-root-genre` | Топ-N книг за кожним кореневим жанром |
| | `GET /api/analytics/authors` | Аналітика й сегментація авторів |
| | `GET /api/analytics/monthly-dynamics` | Помісячна динаміка реєстрацій, книг і відгуків |
| | `GET /api/analytics/catalog-matrix` | Матриця каталогу за рівнем доступу та мовою книги |

> Значення enum у JSON серіалізуються в форматі `snake_case_lower` (наприклад: `admin`, `mod`, `basic`, `premium`, `draft`, `published`, `archived`, `uk`, `en`, `zh`, `recommend`). Ідентифікація виконавця реалізована за `ADR-0009` через `actorUserId` / `moderatorUserId` без JWT.

---

## Приклади використання API (`curl`)

Наведені приклади використовують детерміновані `UUID` та `ISBN` із `migrations/seed.sql` (базовий URL: `http://localhost:8080`).

### 1. Перевірка стану та дерева жанрів
```bash
curl http://localhost:8080/health
curl http://localhost:8080/api/genres/tree
```

### 2. Пошук у каталозі книг з фільтрами та пагінацією
```bash
curl "http://localhost:8080/api/books?search=PostgreSQL&includeSubgenres=true&sortBy=createdAt&sortDirection=desc&page=1&pageSize=10"
```

### 3. Реєстрація користувача (транзакція: `users` + `user_profile` + `user_subscription`)
```bash
curl -X POST http://localhost:8080/api/users/register \
  -H "Content-Type: application/json" \
  -d '{
    "nickname": "reader_demo",
    "email": "reader.demo@onlinelibrary.ua",
    "password": "StrongPassword123!",
    "name": "Олександр",
    "surname": "Петренко",
    "phone": "+380509998877",
    "plan": "premium",
    "durationMonths": 3
  }'
```

### 4. Продовження підписки (`SELECT ... FOR UPDATE`)
```bash
curl -X PUT http://localhost:8080/api/users/10000000-0000-0000-0000-000000000006/subscription \
  -H "Content-Type: application/json" \
  -d '{
    "actorUserId": "10000000-0000-0000-0000-000000000006",
    "plan": "premium",
    "durationMonths": 1
  }'
```

### 5. Створення книги зі співавторами й жанрами (транзакція)
```bash
curl -X POST http://localhost:8080/api/books \
  -H "Content-Type: application/json" \
  -d '{
    "actorUserId": "10000000-0000-0000-0000-000000000003",
    "isbn": "978-966-99-0001-1",
    "title": "Практична архітектура PostgreSQL",
    "status": "draft",
    "subscriptionLevel": "basic",
    "description": "Посібник із транзакцій та індексування.",
    "pages": 340,
    "language": "uk",
    "authorIds": [
      "10000000-0000-0000-0000-000000000003",
      "10000000-0000-0000-0000-000000000005"
    ],
    "genreIds": [
      "20000000-0000-0000-0000-000000000009"
    ]
  }'
```

### 6. Створення рецензії та перегляд аналітики
```bash
curl -X POST http://localhost:8080/api/rates \
  -H "Content-Type: application/json" \
  -d '{
    "actorUserId": "10000000-0000-0000-0000-000000000008",
    "bookIsbn": "978-966-01-0001-1",
    "type": "review",
    "text": "Захопливий сюжет та продумана технічна база.",
    "rating": 5
  }'

curl "http://localhost:8080/api/analytics/top-books-by-root-genre?topN=3&minRatings=1"
curl "http://localhost:8080/api/analytics/authors?minPublishedBooks=1"
curl "http://localhost:8080/api/analytics/monthly-dynamics?fromMonth=2026-07-01&toMonth=2026-12-01"
curl "http://localhost:8080/api/analytics/catalog-matrix?includeDrafts=false"
```

---

## Моделі обробки помилок (`ProblemDetails`)

| Ситуація / код PostgreSQL | HTTP-статус |
|---|---|
| Помилки `DataAnnotations`, бізнес-валідації, `FK` (`23503`) або `CHECK` (`23514`) | `400 Bad Request` |
| Недостатня роль користувача (`mod` / `admin`) або чужий ресурс | `403 Forbidden` |
| Сутність не знайдена або позначена `deleted_at IS NOT NULL` | `404 Not Found` |
| Дублікат `UNIQUE` (`23505`, зокрема `uq_rate_active_review`), конфлікт `version`, недійсний перехід стану | `409 Conflict` |
| Непередбачена помилка сервера (деталі приховуються поза `Development`) | `500 Internal Server Error` |
