using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace MedTax.Infrastructure.Persistence;

public static partial class SqlDatabaseMigrator
{
    private const string HistoryTableSql = """
        IF OBJECT_ID(N'dbo.__MedTaxMigrations', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.__MedTaxMigrations (
                ScriptName NVARCHAR(260) NOT NULL CONSTRAINT PK___MedTaxMigrations PRIMARY KEY,
                AppliedAtUtc DATETIME2 NOT NULL CONSTRAINT DF___MedTaxMigrations_AppliedAtUtc DEFAULT SYSUTCDATETIME()
            );
        END
        """;

    public static async Task ApplyPendingAsync(
        string connectionString,
        string migrationsDirectory,
        DatabaseMigrationOptions options,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        if (!options.ApplyOnStartup)
        {
            logger.LogInformation("Database migrations on startup are disabled (Database:Migrations:ApplyOnStartup=false).");
            return;
        }

        if (!Directory.Exists(migrationsDirectory))
        {
            logger.LogWarning(
                "Migrations folder not found at {Path}. Skipping automatic SQL migrations.",
                migrationsDirectory);
            return;
        }

        await EnsureDatabaseExistsAsync(connectionString, logger, cancellationToken);

        var scripts = Directory
            .GetFiles(migrationsDirectory, "*.sql", SearchOption.TopDirectoryOnly)
            .Select(path => Path.GetFileName(path))
            .Where(name => !string.IsNullOrEmpty(name))
            .Cast<string>()
            .OrderBy(name => name, StringComparer.Ordinal)
            .Where(name => options.IncludeOptionalSeeds
                || !DatabaseMigrationOptions.OptionalScriptNames.Contains(name, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (scripts.Count == 0)
        {
            logger.LogInformation("No SQL migration scripts to apply.");
            return;
        }

        await using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync(cancellationToken);

        await using (var ensure = conn.CreateCommand())
        {
            ensure.CommandText = HistoryTableSql;
            await ensure.ExecuteNonQueryAsync(cancellationToken);
        }

        await AcquireMigrationLockAsync(conn, cancellationToken);

        var applied = await LoadAppliedScriptsAsync(conn, cancellationToken);

        foreach (var scriptName in scripts)
        {
            if (applied.Contains(scriptName))
            {
                logger.LogDebug("Migration {Script} already applied — skipped.", scriptName);
                continue;
            }

            if (await MigrationBaselineProbe.IsAlreadyAppliedAsync(conn, scriptName, cancellationToken))
            {
                logger.LogInformation(
                    "Migration {Script} matches existing schema — recording history without re-applying.",
                    scriptName);
                await RecordAppliedAsync(conn, scriptName, cancellationToken);
                applied.Add(scriptName);
                continue;
            }

            var path = Path.Combine(migrationsDirectory, scriptName);
            logger.LogInformation("Applying migration {Script}…", scriptName);

            var sql = await File.ReadAllTextAsync(path, cancellationToken);
            foreach (var batch in SplitSqlBatches(sql))
            {
                if (string.IsNullOrWhiteSpace(batch))
                    continue;
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = batch;
                cmd.CommandTimeout = 120;
                await cmd.ExecuteNonQueryAsync(cancellationToken);
            }

            await RecordAppliedAsync(conn, scriptName, cancellationToken);
            logger.LogInformation("Applied migration {Script}.", scriptName);
        }
    }

    private static async Task AcquireMigrationLockAsync(SqlConnection conn, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            DECLARE @r INT;
            EXEC @r = sp_getapplock
                @Resource = N'MedTaxSchemaMigration',
                @LockMode = N'Exclusive',
                @LockOwner = N'Session',
                @LockTimeout = 120000;
            IF @r < 0
                THROW 50000, N'Could not acquire MedTax schema migration lock.', 1;
            """;
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task EnsureDatabaseExistsAsync(
        string connectionString,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        var database = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(database))
            throw new InvalidOperationException("Connection string must specify Initial Catalog (Database).");

        builder.InitialCatalog = "master";
        await using var master = new SqlConnection(builder.ConnectionString);
        await master.OpenAsync(cancellationToken);
        await using var cmd = master.CreateCommand();
        cmd.CommandText = """
            IF DB_ID(@name) IS NULL
            BEGIN
                DECLARE @sql NVARCHAR(300) = N'CREATE DATABASE ' + QUOTENAME(@name);
                EXEC (@sql);
            END
            """;
        cmd.Parameters.AddWithValue("@name", database);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
        logger.LogDebug("Ensured database {Database} exists.", database);
    }

    private static async Task<HashSet<string>> LoadAppliedScriptsAsync(SqlConnection conn, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT ScriptName FROM dbo.__MedTaxMigrations";
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            set.Add(reader.GetString(0));
        return set;
    }

    private static async Task RecordAppliedAsync(SqlConnection conn, string scriptName, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            IF NOT EXISTS (SELECT 1 FROM dbo.__MedTaxMigrations WHERE ScriptName = @name)
                INSERT INTO dbo.__MedTaxMigrations (ScriptName) VALUES (@name);
            """;
        cmd.Parameters.AddWithValue("@name", scriptName);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    internal static IEnumerable<string> SplitSqlBatches(string script)
    {
        return GoBatchRegex().Split(script)
            .Select(s => s.Trim())
            .Where(s => s.Length > 0);
    }

    [GeneratedRegex(@"(?im)^\s*GO\s*(?:--.*)?\s*$", RegexOptions.Multiline)]
    private static partial Regex GoBatchRegex();
}