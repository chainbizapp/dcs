using System.Text.Json;
using DCS.Application.Common.Exceptions;
using DCS.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace DCS.Api.Middleware;

/// <summary>
/// Catches unhandled exceptions and converts them to a consistent ProblemDetails-style JSON response.
/// </summary>
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _log;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> log)
    {
        _next = next;
        _log  = log;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (AppValidationException ex)
        {
            _log.LogWarning("App validation failed: {Message}", ex.Message);
            await WriteErrorAsync(context, StatusCodes.Status422UnprocessableEntity,
                "Validation Failed", [ex.Message]);
        }
        catch (ValidationException ex)
        {
            _log.LogWarning("Validation failed: {Errors}", ex.Message);
            await WriteErrorAsync(context, StatusCodes.Status422UnprocessableEntity,
                "Validation Failed",
                ex.Errors.Select(e => e.ErrorMessage).ToList());
        }
        catch (NotFoundException ex)
        {
            await WriteErrorAsync(context, StatusCodes.Status404NotFound, "Not Found", [ex.Message]);
        }
        catch (ConflictException ex)
        {
            await WriteErrorAsync(context, StatusCodes.Status409Conflict, "Conflict", [ex.Message]);
        }
        catch (DomainException ex)
        {
            _log.LogWarning("Domain rule violated: {Message}", ex.Message);
            await WriteErrorAsync(context, StatusCodes.Status400BadRequest,
                "Business Rule Violation", [ex.Message]);
        }
        catch (UnauthorizedAccessException ex)
        {
            _log.LogWarning("Unauthorized: {Message}", ex.Message);
            await WriteErrorAsync(context, StatusCodes.Status403Forbidden,
                "Forbidden", [ex.Message]);
        }
        catch (Exception ex)
        {
            var correlationId = context.Items["CorrelationId"]?.ToString() ?? "unknown";
            
            // Log full exception with stack trace
            _log.LogError(ex, "Unhandled exception [CorrelationId={CorrelationId}]: {Message}", 
                correlationId, ex.Message);

            var message = "An unexpected error occurred.";
            
            // In development, provide the exception message for easier troubleshooting
            var env = context.RequestServices.GetService<IWebHostEnvironment>();
            if (env?.IsDevelopment() == true)
            {
                message += $" Details: {ex.Message}";
            }

            await WriteErrorAsync(context, StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                [$"{message} CorrelationId: {correlationId}"]);
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, int status, string title, IEnumerable<string> errors)
    {
        context.Response.StatusCode  = status;
        context.Response.ContentType = "application/problem+json";

        var problem = new
        {
            type   = $"https://httpstatuses.com/{status}",
            title,
            status,
            errors,
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
