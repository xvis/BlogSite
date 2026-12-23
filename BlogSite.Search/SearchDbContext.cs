using BlogSite.Search.Domain;
using Microsoft.EntityFrameworkCore;

namespace BlogSite.Search;

public sealed class SearchDbContext(DbContextOptions<SearchDbContext> options) : DbContext(options)
{
    public DbSet<BlogSearchDocument> BlogDocuments => Set<BlogSearchDocument>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var document = modelBuilder.Entity<BlogSearchDocument>();
        document.ToTable("BlogSearchDocuments");
        document.HasKey(item => item.BlogId);
        document.Property(item => item.BlogId).ValueGeneratedNever();
        document.Property(item => item.Title).HasMaxLength(200).IsRequired();
        document.Property(item => item.Category).HasMaxLength(100).IsRequired();
        document.Property(item => item.Article).IsRequired();
        document.Property(item => item.AuthorName).HasMaxLength(100).IsRequired();
        document.Property(item => item.AuthorUserId).HasMaxLength(450);
        document.Property(item => item.CreatedAt).IsRequired();
        document.Property(item => item.LastEventId).IsRequired();
        document.Property(item => item.IsDeleted).IsRequired();
        document.HasIndex(item => new { item.Category, item.CreatedAt, item.IsDeleted });
    }
}
