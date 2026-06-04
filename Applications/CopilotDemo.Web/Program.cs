using CopilotDemo.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

namespace CopilotDemo.Web;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebAssemblyHostBuilder.CreateDefault(args);
        builder.RootComponents.Add<App>("#app");
        builder.RootComponents.Add<HeadOutlet>("head::after");

        var baseAddress = new Uri(builder.HostEnvironment.BaseAddress);

        // Typed HttpClient pointed at the co-hosting origin. Components and pages call DirectoryApiClient;
        // they never touch HttpClient directly.
        builder.Services.AddScoped(_ => new HttpClient { BaseAddress = baseAddress });
        builder.Services.AddScoped(sp => new DirectoryApiClient(sp.GetRequiredService<HttpClient>()));

        builder.Services.AddScoped<ThemeService>();

        await builder.Build().RunAsync();
    }
}
