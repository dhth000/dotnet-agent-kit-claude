using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using ReferenceApp.Infrastructure.Idempotency;

namespace ReferenceApp.Api.Idempotency;

/// <summary>Marks the request body whose content must match when an Idempotency-Key is replayed.</summary>
public interface IIdempotentRequest;

// <snippet:api-idempotency-filter>
internal sealed class IdempotencyFilter(IdempotencyStore store, IOptions<JsonOptions> json) : IEndpointFilter
{
    public const string HeaderName = "Idempotency-Key";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var header = http.Request.Headers[HeaderName].ToString();
        if (string.IsNullOrWhiteSpace(header) || header.Length > 100)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Missing or invalid Idempotency-Key header",
                detail: "Send a unique key (at most 100 characters) per logical create request.");
        }

        // Scope keys per caller so one client can never replay another client's response.
        var caller = http.User.FindFirst("oid")?.Value ?? http.User.FindFirst("sub")?.Value ?? "anonymous";
        var key = $"{caller}:{http.Request.Path}:{header}";
        var body = context.Arguments.OfType<IIdempotentRequest>().FirstOrDefault();
        var hash = Convert.ToHexString(SHA256.HashData(
            JsonSerializer.SerializeToUtf8Bytes(body, body?.GetType() ?? typeof(object), json.Value.SerializerOptions)));

        var begin = await store.TryBeginAsync(key, hash, http.RequestAborted);
        switch (begin.Outcome)
        {
            case IdempotencyOutcome.Replay:
                http.Response.Headers["Idempotent-Replayed"] = "true";
                if (begin.Existing!.Location is { } location)
                {
                    http.Response.Headers.Location = location;
                }

                return Results.Text(begin.Existing.ResponseBody ?? string.Empty, "application/json", Encoding.UTF8, begin.Existing.StatusCode);
            case IdempotencyOutcome.InProgress:
                return TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: "A request with this Idempotency-Key is still in progress");
            case IdempotencyOutcome.KeyReusedWithDifferentRequest:
                return TypedResults.Problem(statusCode: StatusCodes.Status422UnprocessableEntity, title: "Idempotency-Key was reused with a different request body");
        }

        try
        {
            var result = await next(context);
            if (result is IStatusCodeHttpResult { StatusCode: >= 200 and < 300 } success && result is IValueHttpResult value)
            {
                var location = result.GetType().GetProperty("Location")?.GetValue(result) as string;
                var responseJson = JsonSerializer.Serialize(value.Value, json.Value.SerializerOptions);
                await store.CompleteAsync(key, success.StatusCode!.Value, responseJson, location, CancellationToken.None);
            }
            else
            {
                await store.AbandonAsync(key, CancellationToken.None);
            }

            return result;
        }
        catch
        {
            // Release the key so the client can retry after a failure.
            await store.AbandonAsync(key, CancellationToken.None);
            throw;
        }
    }
}
// </snippet:api-idempotency-filter>
