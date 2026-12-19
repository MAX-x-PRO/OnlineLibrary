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
