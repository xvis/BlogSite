namespace BlogSite.API.Api.Configuration;

public enum ServiceRole
{
    All,
    Auth,
    Blogs
}

public static class ServiceRoleConfiguration
{
    public static ServiceRole GetServiceRole(IConfiguration configuration)
    {
        var configuredRole = configuration["ServiceRole"];
        if (string.IsNullOrWhiteSpace(configuredRole))
        {
            return ServiceRole.All;
        }

        return Enum.TryParse<ServiceRole>(configuredRole, ignoreCase: true, out var serviceRole)
            ? serviceRole
            : throw new InvalidOperationException("ServiceRole must be 'Auth', 'Blogs', or 'All'.");
    }

    public static string GetConnectionStringName(this ServiceRole serviceRole) => serviceRole switch
    {
        ServiceRole.Auth => "Identity",
        ServiceRole.Blogs => "Blogs",
        ServiceRole.All => "BlogSite",
        _ => throw new ArgumentOutOfRangeException(nameof(serviceRole), serviceRole, null)
    };

    public static bool ServesAuth(this ServiceRole serviceRole) =>
        serviceRole is ServiceRole.Auth or ServiceRole.All;

    public static bool ServesBlogs(this ServiceRole serviceRole) =>
        serviceRole is ServiceRole.Blogs or ServiceRole.All;
}
