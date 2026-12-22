using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace CodeCampus.API.Middleware
{
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;
        private readonly IHostEnvironment _env;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public GlobalExceptionMiddleware(
            RequestDelegate next,
            ILogger<GlobalExceptionMiddleware> logger,
            IHostEnvironment env)
        {
            _next = next;
            _logger = logger;
            _env = env;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                _logger.LogInformation(
                    "Request was canceled by the client. TraceId: {TraceId}",
                    context.TraceIdentifier);

                if (!context.Response.HasStarted)
                {
                    context.Response.StatusCode = 499;
                }
            }
            catch (Exception ex)
            {
                if (context.Response.HasStarted)
                {
                    _logger.LogError(
                        ex,
                        "An unhandled exception occurred after the response started. TraceId: {TraceId}",
                        context.TraceIdentifier);
                    throw;
                }

                await HandleExceptionAsync(context, ex);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception ex)
        {
            var (statusCode, title, message) = MapException(context, ex);

            if (statusCode >= StatusCodes.Status500InternalServerError)
            {
                _logger.LogError(
                    ex,
                    "Unhandled server error ({StatusCode}) on {Method} {Path}. TraceId: {TraceId}",
                    statusCode, context.Request.Method, context.Request.Path, context.TraceIdentifier);
            }
            else
            {
                _logger.LogWarning(
                    "Handled exception ({StatusCode}) on {Method} {Path}: {Message}. TraceId: {TraceId}",
                    statusCode, context.Request.Method, context.Request.Path, ex.Message, context.TraceIdentifier);
            }

            if (ex is CodeCampus.API.Models.OtpBlockedException blocked)
            {
                context.Response.Headers.RetryAfter = blocked.Seconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
                context.Response.Headers["X-OTP-Blocked"] = "1";
            }
            if (ex.Data["OtpRemaining"] is int attempts)
                context.Response.Headers["X-OTP-Remaining"] = attempts.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (ex.Data["OtpExpired"] is true)
                context.Response.Headers["X-OTP-Expired"] = "1";
            if (ex.Data["OtpWait"] is int wait)
                context.Response.Headers["X-OTP-Wait"] = wait.ToString(System.Globalization.CultureInfo.InvariantCulture);
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json";

            var response = new ErrorResponse
            {
                Status = statusCode,
                Title = title,
                Message = message,
                TraceId = context.TraceIdentifier,
                Code=(context.Request.Path.StartsWithSegments("/api/Auth")?"auth":context.Request.Path.StartsWithSegments("/api/coursework")?"coursework":"request")+"."+statusCode
            };

            string json = JsonSerializer.Serialize(response, JsonOptions);
            await context.Response.WriteAsync(json);
        }

        private (int StatusCode, string Title, string Message) MapException(HttpContext context, Exception ex)
        {
            bool isAuthPath = context.Request.Path.StartsWithSegments("/api/Auth", StringComparison.OrdinalIgnoreCase);

            return ex switch
            {
                CodeCampus.API.Models.OtpBlockedException =>
                    (429, "Too Many Requests", "Verification temporarily paused."),
                ArgumentException argEx => (
                    StatusCodes.Status400BadRequest,
                    "Bad Request",
                    argEx.Message),

                UnauthorizedAccessException unauthEx when
                    context.User.Identity?.IsAuthenticated == true && !isAuthPath => (
                    StatusCodes.Status403Forbidden,
                    "Forbidden",
                    unauthEx.Message),

                UnauthorizedAccessException unauthEx => (
                    StatusCodes.Status401Unauthorized,
                    "Unauthorized",
                    unauthEx.Message),

                KeyNotFoundException notFoundEx => (
                    StatusCodes.Status404NotFound,
                    "Not Found",
                    notFoundEx.Message),

                InvalidOperationException conflictEx => (
                    StatusCodes.Status409Conflict,
                    "Conflict",
                    conflictEx.Message),

                DbUpdateConcurrencyException => (
                    StatusCodes.Status409Conflict,
                    "Conflict",
                    "The record was modified by another request. Please refresh and try again."),

                DbUpdateException => (
                    StatusCodes.Status409Conflict,
                    "Database Conflict",
                    "A database conflict occurred. The record may already exist or violate a constraint."),

                _ => (
                    StatusCodes.Status500InternalServerError,
                    "Internal Server Error",
                    _env.IsDevelopment()
                        ? ex.Message
                        : "An unexpected error occurred. Please try again later.")
            };
        }

        private sealed class ErrorResponse
        {
            public int Status { get; init; }
            public string Title { get; init; } = string.Empty;
            public string Message { get; init; } = string.Empty;
            public string TraceId { get; init; } = string.Empty;
            public string? Code { get; init; }
        }
    }
}