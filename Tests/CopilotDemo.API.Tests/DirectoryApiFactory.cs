using CopilotDemo.API;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace CopilotDemo.API.Tests;

/// <summary>
/// Boots the co-hosted API + WASM host in-process for integration tests. Runs in the Development
/// environment so the Blazor static web assets (including the client <c>index.html</c>) are served,
/// which the co-host fallback test depends on. Pins the directory provider to the deterministic
/// in-memory seed data so assertions never depend on appsettings load order or an external server.
/// </summary>
public sealed class DirectoryApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseStaticWebAssets();

        builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Directory:Provider"] = "InMemory"
            }));
    }
}
