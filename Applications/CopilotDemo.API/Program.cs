using CopilotDemo.API.Extensions;
using Serilog;

namespace CopilotDemo.API;

public partial class Program
{
    public static void Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console()
            .WriteTo.File("logs/copilotdemo-startup-.log",
                rollingInterval: RollingInterval.Day,
                fileSizeLimitBytes: 10_000_000,
                retainedFileCountLimit: 3)
            .CreateBootstrapLogger();

        try
        {
            Log.Information("Starting CopilotDemo API");

            var builder = WebApplication.CreateBuilder(args);

            builder.Host.UseSerilog((context, services, loggerConfiguration) =>
                loggerConfiguration
                    .ReadFrom.Configuration(context.Configuration)
                    .ReadFrom.Services(services)
                    .Enrich.FromLogContext()
                    .Enrich.WithMachineName()
                    .Enrich.WithEnvironmentName()
                    .Enrich.WithThreadId()
                    .WriteTo.Console()
                    .WriteTo.File("logs/copilotdemo-.log",
                        rollingInterval: RollingInterval.Day,
                        fileSizeLimitBytes: 100_000_000,
                        retainedFileCountLimit: 31));

            builder.Services.AddAppServices(builder.Configuration);

            var app = builder.Build();

            app.UseAppMiddleware();

            app.Run();
        }
        // The "StopTheHostException" filter lets HostFactoryResolver capture the built host for
        // WebApplicationFactory and design-time tools: that sentinel is thrown out of app.Run() on
        // purpose and must propagate rather than be treated as a fatal crash.
        catch (Exception ex) when (ex.GetType().Name is not "StopTheHostException")
        {
            Log.Fatal(ex, "Application terminated unexpectedly");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}

// Exposed so WebApplicationFactory<Program> can bootstrap the host in integration tests.
public partial class Program;
