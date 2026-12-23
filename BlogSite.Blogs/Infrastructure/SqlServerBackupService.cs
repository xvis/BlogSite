using System.Data;
using Microsoft.EntityFrameworkCore;

namespace BlogSite.Blogs.Infrastructure;

public sealed class SqlServerBackupService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<SqlServerBackupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var directory = configuration["DatabaseBackup:Directory"];
        var connectionString = configuration.GetConnectionString("Blogs");
        if (string.IsNullOrWhiteSpace(directory) || string.IsNullOrWhiteSpace(connectionString))
            return;

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        do
        {
            try
            {
                await BackupIfRequiredAsync(connectionString, directory, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "SQL backup failed.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task BackupIfRequiredAsync(string connectionString, string backupDirectory, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BlogsDbContext>();
        var count = await db.Blogs.LongCountAsync(cancellationToken);
        if (count < DatabaseBackupPolicy.BlogThreshold) return;

        await using var connection = db.Database.GetDbConnection();
        await connection.OpenAsync(cancellationToken);
        try
        {
            await using var lastBackupCommand = connection.CreateCommand();
            lastBackupCommand.CommandText = "SELECT MAX(backup_finish_date) FROM msdb.dbo.backupset WHERE database_name = @databaseName AND type = 'D'";
            var parameter = lastBackupCommand.CreateParameter();
            parameter.ParameterName = "@databaseName";
            parameter.Value = connection.Database;
            lastBackupCommand.Parameters.Add(parameter);
            var result = await lastBackupCommand.ExecuteScalarAsync(cancellationToken);
            var lastBackup = result is DateTime date ? date : (DateTime?)null;
            if (!DatabaseBackupPolicy.ShouldCreateBackup(count, lastBackup, DateTime.UtcNow)) return;

            var databaseName = $"[{connection.Database.Replace("]", "]]")}]";
            var backupPath = Path.Combine(backupDirectory, $"BlogSite-{DateTime.UtcNow:yyyyMMdd-HHmmss}.bak");
            await using var backupCommand = connection.CreateCommand();
            backupCommand.CommandText = "BACKUP DATABASE " + databaseName + " TO DISK = @backupPath WITH COPY_ONLY, INIT, CHECKSUM";
            var pathParameter = backupCommand.CreateParameter();
            pathParameter.ParameterName = "@backupPath";
            pathParameter.DbType = DbType.String;
            pathParameter.Value = backupPath;
            backupCommand.Parameters.Add(pathParameter);
            await backupCommand.ExecuteNonQueryAsync(cancellationToken);
            logger.LogInformation("Created SQL backup {BackupPath} after reaching {BlogCount} blogs.", backupPath, count);
        }
        finally
        {
            await connection.CloseAsync();
        }
    }
}
