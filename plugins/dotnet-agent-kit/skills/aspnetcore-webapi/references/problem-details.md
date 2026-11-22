# Problem Details (RFC 9457) and exception handling

RFC 9457 obsoletes RFC 7807; the JSON shape (`type`, `title`, `status`, `detail`, `instance`, extensions) is unchanged.

## Setup

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Api/Program.cs#api-problem-details-setup -->
```csharp
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
    ctx.ProblemDetails.Extensions.TryAdd("traceId", Activity.Current?.Id ?? ctx.HttpContext.TraceIdentifier));
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddValidation(); // .NET 10 built-in Minimal API validation -> 400 ValidationProblemDetails
```

- `UseExceptionHandler()` turns unhandled exceptions into a 500 ProblemDetails (no stack trace outside Development).
- `UseStatusCodePages()` turns empty 4xx/5xx responses (401, 404, 429) into ProblemDetails.
- `IExceptionHandler` maps known exceptions to specific statuses:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Api/ErrorHandling/ApiExceptionHandler.cs#api-exception-handler -->
```csharp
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
```

## Recommendations
- [Official] Register `AddProblemDetails()` and use `IProblemDetailsService` so every error has the same shape and content type `application/problem+json`.
- [Official] Add a `traceId` extension (from `Activity.Current`) to correlate client reports with logs.
- [Convention] Map business-rule exceptions to 409 with their (intentionally client-safe) message; map everything unknown to a generic 500.
- [Convention] Keep `type` URIs stable if clients branch on them; otherwise omit `type` (defaults to `about:blank`).

## Pitfalls
- [Official] Writing `exception.ToString()` or `ex.Message` of unexpected exceptions into `detail` leaks internals (SQL, paths, secrets).
- [Official] Returning `BadRequest("text")` produces a plain string body, not ProblemDetails.
- [Convention] Catch-all middleware that returns 200 with `{ success: false }` breaks HTTP semantics and client retries.

## Sources
- [RFC 9457 Problem Details for HTTP APIs](https://www.rfc-editor.org/rfc/rfc9457) — 2026-11-23
- [Handle errors in ASP.NET Core APIs](https://learn.microsoft.com/aspnet/core/fundamentals/error-handling-api) — ASP.NET Core 10 — 2026-11-23
- [IExceptionHandler](https://learn.microsoft.com/aspnet/core/fundamentals/error-handling#iexceptionhandler) — 2026-11-23
- [OWASP API8:2023 Security Misconfiguration (verbose errors)](https://owasp.org/API-Security/editions/2023/en/0xa8-security-misconfiguration/) — 2026-11-23
