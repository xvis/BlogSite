using Microsoft.Extensions.Logging;

namespace BlogSite.API.Infrastructure;

internal static partial class BlogSiteLog
{
    [LoggerMessage(EventId = 1001, Level = LogLevel.Error, Message = "Request failed for {Method} {Path}; trace {TraceId}")]
    internal static partial void RequestFailed(ILogger logger, Exception exception, string method, string path, string traceId);

    [LoggerMessage(EventId = 1101, Level = LogLevel.Warning, Message = "SQL backup is disabled: DatabaseBackup:Directory or ConnectionStrings:BlogSite is not configured.")]
    internal static partial void BackupDisabled(ILogger logger);

    [LoggerMessage(EventId = 1102, Level = LogLevel.Error, Message = "Scheduled SQL Server backup check failed.")]
    internal static partial void BackupFailed(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 1103, Level = LogLevel.Information, Message = "Created a SQL Server backup for {DatabaseName} ({BlogCount} blogs) at {BackupPath}.")]
    internal static partial void BackupCreated(ILogger logger, string databaseName, long blogCount, string backupPath);
}
