using Scalar.AspNetCore;
using Serilog;

namespace CopilotDemo.API.Extensions;

public static class MiddlewareExtensions
{
    public static WebApplication UseAppMiddleware(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseWebAssemblyDebugging();
        }

        app.MapOpenApi();
        app.MapScalarApiReference("/docs", options => options.WithTitle("CopilotDemo API"));

        app.UseSerilogRequestLogging();
        app.UseMiddleware<ExceptionMiddleware>();

        // Minimal security headers.
        app.Use(async (context, next) =>
        {
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            await next();
        });

        // Co-host order: serve the WASM framework files and static assets, then the API,
        // then fall back to index.html so client-side routes survive a refresh.
        app.UseBlazorFrameworkFiles();
        app.UseStaticFiles();

        app.MapControllers();
        app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
        app.MapFallbackToFile("index.html");

        return app;
    }
}
