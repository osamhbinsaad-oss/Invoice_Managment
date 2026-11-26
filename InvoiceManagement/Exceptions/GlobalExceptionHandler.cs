using Invoice.Business.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceManagement.Exceptions
{
    public sealed class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(
            ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            _logger.LogError(
                exception,
                "An unhandled exception occurred.");

            var problemDetails = new ProblemDetails();

            switch (exception)
            {
                case ArgumentException:
                    problemDetails.Status = StatusCodes.Status400BadRequest;
                    problemDetails.Title = "Invalid request";
                    problemDetails.Detail = exception.Message;
                    break;
                case ConflictException:
                    problemDetails.Status = StatusCodes.Status409Conflict;
                    problemDetails.Title = "Conflict";
                    problemDetails.Detail = exception.Message;
                    break;
                case ResourceNotFoundException:
                    problemDetails.Status = StatusCodes.Status404NotFound;
                    problemDetails.Title = "Resource not found";
                    problemDetails.Detail = exception.Message;
                    break;
                case ServiceUnavailableException:
                    problemDetails.Status = StatusCodes.Status503ServiceUnavailable;
                    problemDetails.Title = "Service temporarily unavailable";
                    problemDetails.Detail = exception.Message;
                    break;

                default:
                    problemDetails.Status =
                        StatusCodes.Status500InternalServerError;

                    problemDetails.Title = "Internal server error";

                    problemDetails.Detail =
                        "An unexpected error occurred. Please try again later.";

                    break;
            }

            httpContext.Response.StatusCode =
                problemDetails.Status.Value;

            httpContext.Response.ContentType =
                "application/problem+json";

            await httpContext.Response.WriteAsJsonAsync(
                problemDetails,
                cancellationToken);

            return true;
        }
    }
}
