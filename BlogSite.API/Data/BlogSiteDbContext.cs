using BlogSite.API.Domain.Blogs;
using BlogSite.API.Domain.Users;
using BlogSite.API.Features.Blogs;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BlogSite.API.Data;

public sealed class BlogSiteDbContext(DbContextOptions<BlogSiteDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Blog> Blogs => Set<Blog>();

    public DbSet<BlogChangeEvent> BlogChangeEvents => Set<BlogChangeEvent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        var blog = builder.Entity<Blog>();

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
        builder.Entity<BlogChangeEvent>(eventEntity =>
        {
            eventEntity.ToTable("BlogChangeEvents");
            eventEntity.HasKey(item => item.Id);
            eventEntity.Property(item => item.EventType).HasMaxLength(40).IsRequired();
            eventEntity.Property(item => item.Payload).IsRequired();
            eventEntity.Property(item => item.ActorUserId).HasMaxLength(450).IsRequired();
            eventEntity.Property(item => item.OccurredAt).IsRequired();
            eventEntity.HasIndex(item => new { item.BlogId, item.OccurredAt });
        });
    }
}
