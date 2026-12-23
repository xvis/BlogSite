using BlogSite.Blogs.Infrastructure;
using NUnit.Framework;

namespace BlogSite.API.Tests.Infrastructure;

[TestFixture]
public sealed class DatabaseBackupPolicyTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);

    [TestCase(9_999, false)]
    [TestCase(10_000, true)]
    [TestCase(10_001, true)]
    public void ShouldCreateBackup_WithoutPriorBackup_UsesTenThousandRowThreshold(long count, bool expected)
    {
        Assert.That(DatabaseBackupPolicy.ShouldCreateBackup(count, null, NowUtc), Is.EqualTo(expected));
    }

    [TestCase(23, false)]
    [TestCase(24, true)]
    [TestCase(25, true)]
    public void ShouldCreateBackup_WithPriorBackup_EnforcesDailyInterval(int hoursAgo, bool expected)
    {
        var lastBackup = NowUtc.AddHours(-hoursAgo);

        Assert.That(DatabaseBackupPolicy.ShouldCreateBackup(10_000, lastBackup, NowUtc), Is.EqualTo(expected));
    }
}
