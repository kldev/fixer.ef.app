using K.Fixer.Api.Common.Auth;
using K.Fixer.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace K.Fixer.Api.Common.Errors;

/// <summary>Turns the exceptions the API expects into ProblemDetails; anything else stays a 500.</summary>
internal sealed class ApiExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<ApiExceptionHandler> logger
) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken ct
    )
    {
        (int Status, string Title, string Code)? problem = exception switch
        {
            DomainException e => (StatusCodes.Status409Conflict, e.Message, e.Code),
            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "The record was changed by someone else in the meantime. Reload it and try again.",
                "concurrency-conflict"
            ),
            DbUpdateException
            {
                InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            } => (
                StatusCodes.Status409Conflict,
                "A record with the same unique value already exists.",
                "duplicate"
            ),
            UnauthenticatedException e => (
                StatusCodes.Status401Unauthorized,
                e.Message,
                "unauthenticated"
            ),
            _ => null,
        };

        if (problem is not { } p)
            return false;

        logger.LogInformation(
            "Request refused with {StatusCode} {ErrorCode}: {Reason}",
            p.Status,
            p.Code,
            p.Title
        );

        context.Response.StatusCode = p.Status;
        return await problemDetails.TryWriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = context,
                Exception = exception,
                ProblemDetails = new ProblemDetails
                {
                    Status = p.Status,
                    Title = p.Title,
                    Extensions = { ["code"] = p.Code },
                },
            }
        );
    }
}
