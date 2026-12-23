using BlogSite.API.Features.Blogs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BlogSite.API.Infrastructure.Persistence.Configurations;

internal sealed class BlogChangeEventConfiguration : IEntityTypeConfiguration<BlogChangeEvent>
{
    public void Configure(EntityTypeBuilder<BlogChangeEvent> builder)
    {
        builder.ToTable("BlogChangeEvents");
        builder.HasKey(blogChangeEvent => blogChangeEvent.Id);
        builder.Property(blogChangeEvent => blogChangeEvent.EventType).HasMaxLength(40).IsRequired();
        builder.Property(blogChangeEvent => blogChangeEvent.Payload).IsRequired();
        builder.Property(blogChangeEvent => blogChangeEvent.ActorUserId).HasMaxLength(450).IsRequired();
        builder.Property(blogChangeEvent => blogChangeEvent.OccurredAt).IsRequired();
        builder.HasIndex(blogChangeEvent => new { blogChangeEvent.BlogId, blogChangeEvent.OccurredAt });
    }
}
