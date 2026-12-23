using BlogSite.API.Api.Configuration;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;

namespace BlogSite.API.Tests.Api.Configuration;

[TestFixture]
public sealed class ServiceRoleConfigurationTests
{
    [TestCase("Auth", ServiceRole.Auth, "Identity")]
    [TestCase("Blogs", ServiceRole.Blogs, "Blogs")]
    [TestCase("All", ServiceRole.All, "BlogSite")]
    public void GetServiceRole_ParsesSupportedRolesAndConnectionNames(
        string configuredRole,
        ServiceRole expectedRole,
        string expectedConnectionName)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ServiceRole"] = configuredRole
            })
            .Build();

        var serviceRole = ServiceRoleConfiguration.GetServiceRole(configuration);

        Assert.That(serviceRole, Is.EqualTo(expectedRole));
        Assert.That(serviceRole.GetConnectionStringName(), Is.EqualTo(expectedConnectionName));
    }

    [Test]
    public void GetServiceRole_WhenNotConfigured_DefaultsToAllForLocalDevelopment()
    {
        var configuration = new ConfigurationBuilder().Build();

        Assert.That(ServiceRoleConfiguration.GetServiceRole(configuration), Is.EqualTo(ServiceRole.All));
    }

    [Test]
    public void GetServiceRole_WhenUnknownRoleIsConfigured_ThrowsClearConfigurationError()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ServiceRole"] = "Unknown"
            })
            .Build();

        var exception = Assert.Throws<InvalidOperationException>(
            () => ServiceRoleConfiguration.GetServiceRole(configuration));

        Assert.That(exception!.Message, Does.Contain("Auth").And.Contain("Blogs").And.Contain("All"));
    }
}
