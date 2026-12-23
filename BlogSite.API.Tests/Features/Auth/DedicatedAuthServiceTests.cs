using System.Net.Http.Json;
using BlogSite.Auth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NUnit.Framework;

namespace BlogSite.API.Tests.Features.Auth;

[TestFixture]
public sealed class DedicatedAuthServiceTests
{
    [Test]
    public void DedicatedAuthValidator_AcceptsValidRegistration()
    {
        var errors = RegistrationValidator.Validate(new RegisterRequest("reader", "reader@example.com", "Reader123"));
        Assert.That(errors, Is.Empty);
    }

    [TestCase("reader@example.com", true)]
    [TestCase("reader@example.org", false)]
    [TestCase("not-an-email", false)]
    public void DedicatedAuthValidator_ValidatesEmailDomain(string email, bool valid)
    {
        var errors = RegistrationValidator.Validate(new RegisterRequest("reader", email, "Reader123"));
        Assert.That(errors.ContainsKey("Email"), Is.EqualTo(!valid));
    }

    [Test]
    public async Task DedicatedAuthEndpoints_RegisterAndLogin()
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
        Environment.SetEnvironmentVariable("ConnectionStrings__Identity", "Server=localhost;Database=unused");
        Environment.SetEnvironmentVariable("Jwt__Key", "DedicatedAuthTestSigningKeyAtLeast32Bytes_Long");
        Environment.SetEnvironmentVariable("Jwt__Issuer", "BlogSite.API");
        Environment.SetEnvironmentVariable("Jwt__Audience", "BlogSite.Web");

        using var factory = new AuthTestFactory();
        using var client = factory.CreateClient();

        var registration = await client.PostAsJsonAsync("/api/v1.0/blogsite/user/register",
            new { userName = "reader", email = "reader@example.com", password = "Reader123" });
        Assert.That(registration.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.Created));

        var login = await client.PostAsJsonAsync("/api/v1.0/blogsite/user/login",
            new { email = "reader@example.com", password = "Reader123" });
        Assert.That(login.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));
    }

    private sealed class AuthTestFactory : WebApplicationFactory<AuthWebHost>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            var databaseName = $"AuthTests_{Guid.NewGuid():N}";
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<AuthDbContext>();
                services.RemoveAll<DbContextOptions<AuthDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AuthDbContext>>();
                services.AddDbContext<AuthDbContext>(options =>
                    options.UseInMemoryDatabase(databaseName));
            });
        }
    }
}
