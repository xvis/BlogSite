namespace BlogSite.Blogs.Infrastructure;

public static class DatabaseBackupPolicy
{
    public const int BlogThreshold = 10_000;
    public static readonly TimeSpan MinimumInterval = TimeSpan.FromHours(24);

    public static bool ShouldCreateBackup(long blogCount, DateTime? lastBackupUtc, DateTime nowUtc) =>
        blogCount >= BlogThreshold
        && (!lastBackupUtc.HasValue || nowUtc - lastBackupUtc.Value >= MinimumInterval);
}
