using System.Net;
using Microsoft.AspNetCore.Mvc;

namespace CopilotDemo.API.Extensions;

/// <summary>
/// Catches exceptions thrown from services and maps them to RFC 7807 ProblemDetails JSON.
/// Services throw; controllers stay free of try/catch.
/// </summary>
public sealed class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    public async Task Invoke(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Client disconnected mid-request — not an error condition.
            logger.LogDebug("Request cancelled for {Method} {Path}", context.Request.Method, context.Request.Path);
            context.Response.StatusCode = 499; // Nginx convention for client closed request.
        }
        catch (Exception ex)
        {
            var (statusCode, title) = MapException(ex);

            if (statusCode == HttpStatusCode.InternalServerError)
            {
                logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            }
            else
            {
                logger.LogWarning(
                    "Handled {StatusCode} for {Method} {Path}: {Message}",
                    (int)statusCode,
                    context.Request.Method,
                    context.Request.Path,
                    ex.Message);
            }

            var problem = new ProblemDetails
            {
                Status = (int)statusCode,
                Title = title,
                Detail = statusCode == HttpStatusCode.InternalServerError ? null : ex.Message,
                Instance = context.Request.Path
            };
            problem.Extensions["traceId"] = context.TraceIdentifier;

            context.Response.StatusCode = (int)statusCode;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(problem);
        }
    }

    private static (HttpStatusCode StatusCode, string Title) MapException(Exception exception) =>
        exception switch
        {
            DirectoryException => (HttpStatusCode.BadGateway, "The directory provider is unavailable."),
            KeyNotFoundException => (HttpStatusCode.NotFound, "The requested resource was not found."),
            ArgumentException => (HttpStatusCode.BadRequest, "The request was invalid."),
            InvalidOperationException => (HttpStatusCode.BadRequest, "The request could not be processed."),
            _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred.")
        };
}
