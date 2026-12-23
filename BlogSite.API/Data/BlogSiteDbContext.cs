using BlogSite.API.Domain.Blogs;
using BlogSite.API.Domain.Users;
using BlogSite.API.Features.Blogs;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using BlogSite.API.Infrastructure.Persistence.Configurations;

namespace BlogSite.API.Data;

public sealed class BlogSiteDbContext(DbContextOptions<BlogSiteDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Blog> Blogs => Set<Blog>();

    public DbSet<BlogChangeEvent> BlogChangeEvents => Set<BlogChangeEvent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(BlogSiteDbContext).Assembly);
    }
}
