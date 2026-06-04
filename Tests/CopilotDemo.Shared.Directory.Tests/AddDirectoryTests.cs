using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CopilotDemo.Shared.Directory.Tests;

/// <summary>
/// Tests that <see cref="ServiceCollectionExtensions.AddDirectory"/> selects the provider named by
/// <c>Directory:Provider</c>. The registered <see cref="ServiceDescriptor"/> is inspected directly
/// (implementation type + lifetime) rather than resolved, so the LDAP case never tries to open a
/// real connection.
/// </summary>
public sealed class AddDirectoryTests
{
    private static ServiceDescriptor RegisterAndGetDescriptor(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        var services = new ServiceCollection();
        services.AddDirectory(configuration);

        return services.Single(d => d.ServiceType == typeof(IDirectoryService));
    }

    [Fact]
    public void AddDirectory_DefaultConfig_RegistersInMemorySingleton()
    {
        var descriptor = RegisterAndGetDescriptor(new Dictionary<string, string?>());

        Assert.Equal(typeof(InMemoryDirectoryService), descriptor.ImplementationType);
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    [Fact]
    public void AddDirectory_InMemoryProvider_RegistersInMemorySingleton()
    {
        var descriptor = RegisterAndGetDescriptor(new Dictionary<string, string?>
        {
            ["Directory:Provider"] = "InMemory"
        });

        Assert.Equal(typeof(InMemoryDirectoryService), descriptor.ImplementationType);
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    [Fact]
    public void AddDirectory_LdapProvider_RegistersLdapScoped()
    {
        var descriptor = RegisterAndGetDescriptor(new Dictionary<string, string?>
        {
            ["Directory:Provider"] = "Ldap"
        });

        Assert.Equal(typeof(LdapDirectoryService), descriptor.ImplementationType);
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
    }

    [Fact]
    public void AddDirectory_RegistersExactlyOneDirectoryService()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Directory:Provider"] = "InMemory" })
            .Build();

        var services = new ServiceCollection();
        services.AddDirectory(configuration);

        Assert.Single(services, d => d.ServiceType == typeof(IDirectoryService));
    }

    [Fact]
    public void AddDirectory_BindsDirectoryOptionsFromConfig()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Directory:Provider"] = "Ldap",
                ["Directory:Ldap:Host"] = "dc01.contoso.com",
                ["Directory:Ldap:Port"] = "636",
                ["Directory:Ldap:UseSsl"] = "true",
                ["Directory:Ldap:BaseDn"] = "DC=contoso,DC=com"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddDirectory(configuration);

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<DirectoryOptions>>().Value;

        Assert.Equal(DirectoryProvider.Ldap, options.Provider);
        Assert.Equal("dc01.contoso.com", options.Ldap.Host);
        Assert.Equal(636, options.Ldap.Port);
        Assert.True(options.Ldap.UseSsl);
        Assert.Equal("DC=contoso,DC=com", options.Ldap.BaseDn);
    }
}
