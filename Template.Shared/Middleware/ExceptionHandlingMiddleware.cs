using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Template.Core.Exceptions;

namespace Template.Shared.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;

    public ExceptionHandlingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        int statusCode = (int)HttpStatusCode.InternalServerError;
        var result = new { error = "An unexpected error occurred." };

        if (exception is NotFoundException)
        {
            statusCode = (int)HttpStatusCode.NotFound;
            result = new { error = exception.Message };
        }
        else if (exception is DomainException)
        {
            statusCode = (int)HttpStatusCode.BadRequest;
            result = new { error = exception.Message };
        }

        var payload = JsonSerializer.Serialize(result);
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;
        return context.Response.WriteAsync(payload);
    }
}
