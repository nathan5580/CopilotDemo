using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CopilotDemo.Shared.Directory;

/// <summary>
/// Dependency-injection wiring for the directory abstraction.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Binds <see cref="DirectoryOptions"/> from the <c>Directory</c> config section and registers the
    /// provider selected by <c>Directory:Provider</c> as <see cref="IDirectoryService"/>.
    /// <see cref="DirectoryProvider.InMemory"/> (the default) is a stateless singleton over static seed
    /// data; <see cref="DirectoryProvider.Ldap"/> is scoped so each request gets a fresh connection.
    /// </summary>
    public static IServiceCollection AddDirectory(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(DirectoryOptions.SectionName);
        services.Configure<DirectoryOptions>(section);

        var options = section.Get<DirectoryOptions>() ?? new DirectoryOptions();

        switch (options.Provider)
        {
            case DirectoryProvider.Ldap:
                services.AddScoped<IDirectoryService, LdapDirectoryService>();
                break;

            case DirectoryProvider.InMemory:
            default:
                services.AddSingleton<IDirectoryService, InMemoryDirectoryService>();
                break;
        }

        return services;
    }
}
