using BlogSite.API.Domain.Blogs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BlogSite.API.Infrastructure.Persistence.Configurations;

internal sealed class BlogConfiguration : IEntityTypeConfiguration<Blog>
{
    public void Configure(EntityTypeBuilder<Blog> builder)
    {
        builder.ToTable("Blogs");
        builder.HasKey(blog => blog.Id);
        builder.Property(blog => blog.Title).HasMaxLength(200).IsRequired();
        builder.Property(blog => blog.Category).HasMaxLength(100).IsRequired();
        builder.Property(blog => blog.Article).IsRequired();
        builder.Property(blog => blog.AuthorName).HasMaxLength(100).IsRequired();
        builder.Property(blog => blog.AuthorUserId).HasMaxLength(450);
        builder.Property(blog => blog.CreatedAt).IsRequired();
        builder.HasIndex(blog => new { blog.Category, blog.CreatedAt });
        builder.HasIndex(blog => blog.AuthorUserId);
    }
}
