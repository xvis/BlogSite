using BlogSite.Blogs.Domain;
using Microsoft.EntityFrameworkCore;

namespace BlogSite.Blogs;

public sealed class BlogsDbContext(DbContextOptions<BlogsDbContext> options) : DbContext(options)
{
    public DbSet<Blog> Blogs => Set<Blog>();
    public DbSet<BlogChangeEvent> BlogChangeEvents => Set<BlogChangeEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var blog = modelBuilder.Entity<Blog>();
        blog.ToTable("Blogs");
        blog.HasKey(item => item.Id);
        blog.Property(item => item.Title).HasMaxLength(200).IsRequired();
        blog.Property(item => item.Category).HasMaxLength(100).IsRequired();
        blog.Property(item => item.Article).IsRequired();
        blog.Property(item => item.AuthorName).HasMaxLength(100).IsRequired();
        blog.Property(item => item.AuthorUserId).HasMaxLength(450);
        blog.Property(item => item.CreatedAt).IsRequired();
        blog.HasIndex(item => new { item.Category, item.CreatedAt });
        blog.HasIndex(item => item.AuthorUserId);

        var changeEvent = modelBuilder.Entity<BlogChangeEvent>();
        changeEvent.ToTable("BlogChangeEvents");
        changeEvent.HasKey(item => item.Id);
        changeEvent.Property(item => item.EventType).HasMaxLength(40).IsRequired();
        changeEvent.Property(item => item.Payload).IsRequired();
        changeEvent.Property(item => item.ActorUserId).HasMaxLength(450).IsRequired();
        changeEvent.Property(item => item.OccurredAt).IsRequired();
        changeEvent.Property(item => item.PublishedAt);
        changeEvent.HasIndex(item => new { item.BlogId, item.OccurredAt });
        changeEvent.HasIndex(item => new { item.PublishedAt, item.Id });
    }
}
