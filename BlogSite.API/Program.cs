using BlogSite.API.Api.Configuration;
using BlogSite.API.Api.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);
var serviceRole = ServiceRoleConfiguration.GetServiceRole(builder.Configuration);

builder.Services.AddBlogSiteServices(builder.Configuration, serviceRole);

var app = builder.Build();
await app.ApplyDatabaseMigrationsAsync();
app.UseBlogSitePipeline();
app.MapBlogSiteEndpoints(serviceRole);

app.Run();

public partial class Program { }
