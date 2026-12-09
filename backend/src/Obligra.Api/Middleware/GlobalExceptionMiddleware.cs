using System.Net;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Obligra.Api.DTOs.Common;

namespace Obligra.Api.Middleware;

public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task Invoke(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception at {Path}", context.Request.Path);
            await WriteProblemResponseAsync(context, ex);
        }
    }

    private static async Task WriteProblemResponseAsync(HttpContext context, Exception exception)
    {
        // Translate known domain and validation failures into a consistent API response.
        var (statusCode, title, errors) = exception switch
        {
            ValidationException validationEx => (
                (int)HttpStatusCode.BadRequest,
                "Validation failed.",
                validationEx.Errors
                    .GroupBy(x => x.PropertyName)
                    .ToDictionary(k => k.Key, v => v.Select(x => x.ErrorMessage).ToArray())),
            UnauthorizedAccessException => (
                (int)HttpStatusCode.Unauthorized,
                "Unauthorized.",
                null),
            KeyNotFoundException => (
                (int)HttpStatusCode.NotFound,
                "Resource not found.",
                null),
            DbUpdateConcurrencyException => (
                (int)HttpStatusCode.Conflict,
                "Concurrency conflict.",
                null),
            InvalidOperationException invalidOp => (
                (int)HttpStatusCode.UnprocessableEntity,
                invalidOp.Message,
                null),
            _ => (
                (int)HttpStatusCode.InternalServerError,
                "An unexpected error occurred.",
                null)
        };

        var response = new ErrorResponse
        {
            Type = "https://httpstatuses.com/" + statusCode,
            Title = title,
            Status = statusCode,
            TraceId = context.TraceIdentifier,
            Errors = errors
        };

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(response);
    }
}
