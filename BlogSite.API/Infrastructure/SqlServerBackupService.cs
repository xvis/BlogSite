using System.Data;
using BlogSite.API.Data;
using Microsoft.EntityFrameworkCore;

namespace BlogSite.API.Infrastructure;

public sealed class SqlServerBackupService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<SqlServerBackupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var backupDirectory = configuration["DatabaseBackup:Directory"];
        var connectionString = configuration.GetConnectionString("Blogs")
            ?? configuration.GetConnectionString("BlogSite");
        if (string.IsNullOrWhiteSpace(backupDirectory) || string.IsNullOrWhiteSpace(connectionString))
        {
            BlogSiteLog.BackupDisabled(logger);
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        do
        {
            try
            {
                await BackupIfRequiredAsync(connectionString, backupDirectory, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                BlogSiteLog.BackupFailed(logger, exception);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task BackupIfRequiredAsync(
        string connectionString,
        string backupDirectory,
        CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BlogSiteDbContext>();
        var count = await dbContext.Blogs.LongCountAsync(cancellationToken);
        if (count < DatabaseBackupPolicy.BlogThreshold)
        {
            return;
        }

        var connection = dbContext.Database.GetDbConnection();
        await connection.OpenAsync(cancellationToken);
        try
        {
            await using var lastBackupCommand = connection.CreateCommand();
            lastBackupCommand.CommandText = "SELECT MAX(backup_finish_date) FROM msdb.dbo.backupset WHERE database_name = @databaseName AND type = 'D'";
            var databaseNameParameter = lastBackupCommand.CreateParameter();
            databaseNameParameter.ParameterName = "@databaseName";
            databaseNameParameter.Value = connection.Database;
            lastBackupCommand.Parameters.Add(databaseNameParameter);
            var lastBackup = await lastBackupCommand.ExecuteScalarAsync(cancellationToken);
            var lastBackupAt = lastBackup is DateTime lastBackupDate ? lastBackupDate : (DateTime?)null;
            if (!DatabaseBackupPolicy.ShouldCreateBackup(count, lastBackupAt, DateTime.UtcNow))
            {
                return;
            }

            var safeDatabaseName = $"[{connection.Database.Replace("]", "]]", StringComparison.Ordinal)}]";
            var backupPath = Path.Combine(backupDirectory, $"BlogSite-{DateTime.UtcNow:yyyyMMdd-HHmmss}.bak");
            await using var backupCommand = connection.CreateCommand();
            backupCommand.CommandText = $"BACKUP DATABASE {safeDatabaseName} TO DISK = @backupPath WITH COPY_ONLY, INIT, CHECKSUM";
            var pathParameter = backupCommand.CreateParameter();
            pathParameter.ParameterName = "@backupPath";
            pathParameter.DbType = DbType.String;
            pathParameter.Value = backupPath;
            backupCommand.Parameters.Add(pathParameter);
            await backupCommand.ExecuteNonQueryAsync(cancellationToken);
            BlogSiteLog.BackupCreated(logger, connection.Database, count, backupPath);
        }
        finally
        {
            await connection.CloseAsync();
        }
    }
}
