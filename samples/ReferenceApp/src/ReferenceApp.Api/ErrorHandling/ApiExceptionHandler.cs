using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using ReferenceApp.Application.Orders;
using ReferenceApp.Domain.Common;

namespace ReferenceApp.Api.ErrorHandling;

// <snippet:api-exception-handler>
/// <summary>Maps known exceptions to RFC 9457 problem details. Unknown exceptions fall through to a generic 500.</summary>
internal sealed class ApiExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            DomainException e => (StatusCodes.Status409Conflict, "Business rule violated", e.Message),
            OrderNotFoundException => (StatusCodes.Status404NotFound, "Resource not found", null),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "The resource was modified by another request", null),
            _ => (0, null, null),
        };

        if (status == 0)
        {
            return false;
        }

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = { Status = status, Title = title, Detail = detail },
        });
    }
}
// </snippet:api-exception-handler>
