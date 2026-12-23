namespace BlogSite.API.Infrastructure;

public static class DatabaseBackupPolicy
{
    public const long BlogThreshold = 10_000;
    public static readonly TimeSpan MinimumInterval = TimeSpan.FromHours(24);

    public static bool ShouldCreateBackup(long blogCount, DateTime? lastBackupUtc, DateTime nowUtc)
    {
        if (blogCount < BlogThreshold)
        {
            return false;
        }

        return lastBackupUtc is null || lastBackupUtc.Value <= nowUtc.Subtract(MinimumInterval);
    }
}
