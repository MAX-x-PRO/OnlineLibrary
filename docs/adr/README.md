# Реєстр архітектурних рішень (ADR)

| № | Рішення | Статус |
|---|---|---|
| [0001](0001-backend-api-and-openapi.md) | ASP.NET Core Web API (Controllers) + OpenAPI на .NET 10 LTS | Accepted |
| [0002](0002-orm-ef-core.md) | Entity Framework Core + Npgsql як основний інструмент доступу до PostgreSQL | Accepted |
| [0003](0003-testing-mstest-and-postgres-test.md) | MSTest та окремий сервіс `postgres-test` у Docker Compose | Accepted |
| [0004](0004-ef-core-and-raw-sql-analytics.md) | EF Core + параметризований raw SQL для аналітики та блокування | Accepted |
| [0005](0005-database-migrations-runner.md) | Механізм міграцій БД — DbUp runner поверх `migrations/*.sql` | Accepted |
| [0006](0006-concurrency-locking-strategy.md) | Комбінована стратегія блокування (`version` + `FOR UPDATE`) | Accepted |
| [0007](0007-deletion-policy.md) | Гібридна політика видалення (soft + hard delete) | Accepted |
| [0008](0008-book-title-uniqueness-and-enums.md) | Унікальність `book.title` та нативні PostgreSQL ENUM | Accepted |
| [0009](0009-auth-and-access-model.md) | Спрощена ідентифікація (`userId` + перевірка ролі в БД) без JWT | Accepted |
| [0010](0010-openapi-ui-scalar.md) | Веб-інтерфейс для OpenAPI — Scalar | Accepted |
| [0011](0011-data-access-repositories.md) | Окремий шар `Repositories` | Accepted |
| [0012](0012-validation-errors-and-dto-mapping.md) | `DataAnnotations`, `ProblemDetails` та ручні мапери DTO | Accepted |
| [0013](0013-rate-moderation-and-uniqueness.md) | Правила для відгуків (`rate`) та унікальність рецензій | Accepted |
| [0014](0014-seeding-and-test-cleanup.md) | Ручний `migrations/seed.sql` та очищення `TRUNCATE ... CASCADE` | Accepted |
| [0015](0015-project-scope-full.md) | Повне покриття всіх 13 таблиць | Accepted |
| [0016](0016-ef-core-query-filters-dependents.md) | Глобальні фільтри EF Core для залежних таблиць при м'якому видаленні | Accepted |