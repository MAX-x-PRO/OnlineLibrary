using System.Text;
using DbUp;
using DbUp.Helpers;
using Microsoft.Extensions.Logging;

namespace OnlineLibrary.Api.Data;

public static class DatabaseInitializer
{
    private const string SeedFileName = "seed.sql";

    public static void Initialize(string connectionString, bool runSeed, ILogger? logger = null)
    {
        var migrationsPath = Path.Combine(AppContext.BaseDirectory, "migrations");
        Initialize(connectionString, migrationsPath, runSeed, logger);
    }

    public static void Initialize(string connectionString, string migrationsPath, bool runSeed, ILogger? logger = null)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Рядок підключення до бази даних (ConnectionStrings:DefaultConnection) не задано.");
        }

        if (!Directory.Exists(migrationsPath))
        {
            throw new InvalidOperationException($"Не знайдено каталог SQL-міграцій: {migrationsPath}");
        }

        logger?.LogInformation("Застосування SQL-міграцій схеми з каталогу {MigrationsPath}...", migrationsPath);

        var schemaBuilder = DeployChanges.To
            .PostgresqlDatabase(connectionString)
            .WithScriptsFromFileSystem(
                migrationsPath,
                filePath => !string.Equals(Path.GetFileName(filePath), SeedFileName, StringComparison.OrdinalIgnoreCase),
                Encoding.UTF8)
            .WithVariablesDisabled()
            .WithTransactionPerScript();

        var schemaUpgrader = (logger is not null ? schemaBuilder.LogTo(logger) : schemaBuilder.LogToConsole()).Build();

        var schemaResult = schemaUpgrader.PerformUpgrade();
        if (!schemaResult.Successful)
        {
            logger?.LogError(schemaResult.Error, "Помилка застосування SQL-міграцій схеми БД.");
            throw new InvalidOperationException("Помилка застосування SQL-міграцій схеми БД.", schemaResult.Error);
        }

        var appliedCount = schemaResult.Scripts.Count();
        logger?.LogInformation("Міграції схеми виконано успішно. Застосовано нових скриптів: {Count}.", appliedCount);

        if (!runSeed)
        {
            logger?.LogInformation("Заповнення демо-даними (seed.sql) вимкнено (Database:RunSeed = false).");
            return;
        }

        logger?.LogInformation("Застосування демо-даних ({SeedFileName}) без запису в журнал schemaversions...", SeedFileName);

        var seedBuilder = DeployChanges.To
            .PostgresqlDatabase(connectionString)
            .WithScriptsFromFileSystem(
                migrationsPath,
                filePath => string.Equals(Path.GetFileName(filePath), SeedFileName, StringComparison.OrdinalIgnoreCase),
                Encoding.UTF8)
            .JournalTo(new NullJournal())
            .WithVariablesDisabled()
            .WithTransaction();

        var seedUpgrader = (logger is not null ? seedBuilder.LogTo(logger) : seedBuilder.LogToConsole()).Build();

        var seedResult = seedUpgrader.PerformUpgrade();
        if (!seedResult.Successful)
        {
            logger?.LogError(seedResult.Error, "Помилка заповнення БД демо-даними ({SeedFileName}).", SeedFileName);
            throw new InvalidOperationException("Помилка заповнення БД демо-даними (seed.sql).", seedResult.Error);
        }

        logger?.LogInformation("Демо-дані ({SeedFileName}) успішно застосовано.", SeedFileName);
    }
}
