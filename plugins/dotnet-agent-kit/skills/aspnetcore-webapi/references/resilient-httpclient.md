# Resilient outbound HTTP

## Typed client + factory + resilience handler

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Http/PaymentGatewayClient.cs#http-client-registration -->
```csharp
public static IServiceCollection AddPaymentGateway(this IServiceCollection services)
{
    services.AddOptions<PaymentGatewayOptions>()
        .BindConfiguration(PaymentGatewayOptions.SectionName)
        .ValidateDataAnnotations()
        .ValidateOnStart();

    // IHttpClientFactory manages handler lifetime (DNS changes, socket reuse); never new HttpClient() per call.
    var resilience = services.AddHttpClient<IPaymentGateway, PaymentGatewayClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<PaymentGatewayOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseAddress);
        })
        .AddStandardResilienceHandler(); // retry + circuit breaker + per-attempt and total timeouts

    services.AddOptions<HttpStandardResilienceOptions>(resilience.PipelineName)
        .Configure<IOptions<PaymentGatewayOptions>>((pipeline, gateway) =>
            pipeline.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(gateway.Value.TotalTimeoutSeconds));
    return services;
}
```

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Http/PaymentGatewayClient.cs#http-typed-client -->
```csharp
internal sealed class PaymentGatewayClient(HttpClient http) : IPaymentGateway
{
    public async Task<PaymentResult> ChargeAsync(Guid orderId, Money amount, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(amount);
        using var request = new HttpRequestMessage(HttpMethod.Post, "charges")
        {
            Content = JsonContent.Create(new ChargeRequest(orderId, amount.Amount, amount.Currency)),
        };

        // Makes the POST safe to retry (resilience handler, message retry): the gateway dedups on it.
        request.Headers.Add("Idempotency-Key", orderId.ToString("N"));

        using var response = await http.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadFromJsonAsync<ChargeResponse>(cancellationToken);
            return new PaymentResult(true, body?.Reference, null);
        }

        if ((int)response.StatusCode is >= 400 and < 500)
        {
            return new PaymentResult(false, null, $"Declined with HTTP {(int)response.StatusCode}");
        }

        // 5xx after the resilience pipeline gave up: throw so the message is retried/redelivered.
        response.EnsureSuccessStatusCode();
        throw new InvalidOperationException("Unreachable");
    }

    private sealed record ChargeRequest(Guid OrderId, decimal Amount, string Currency);

    private sealed record ChargeResponse(string Reference);
}
```

`AddStandardResilienceHandler()` (Microsoft.Extensions.Http.Resilience) adds, in order: rate limiter, total request timeout (30 s), retry (exponential with jitter), circuit breaker, attempt timeout (10 s).

## Without IHttpClientFactory
If a long-lived `static`/singleton `HttpClient` is unavoidable, it **must** use `new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(2) }` so DNS changes are picked up; never create an `HttpClient` per call.

<!-- anti-pattern -->
```csharp
// DON'T: one HttpClient per call -> socket exhaustion under load; no timeout policy, no retries
using var client = new HttpClient();
var response = await client.PostAsJsonAsync("https://payments.example/charges", body);
```
Correct version: the typed client registration above.

## Recommendations
- [Official] Use `IHttpClientFactory` (typed or named clients) for every outbound HTTP dependency.
- [Official] Set both a per-attempt timeout and a total timeout; keep total > attempt.
- [Official] Retry only idempotent requests, or make the request idempotent with a key (the payment client sends `Idempotency-Key`). Use `DisableForUnsafeHttpMethods()` otherwise.
- [Convention] Map 4xx to domain results and let 5xx/timeouts throw so message retry or redelivery can take over.
- [Convention] Configure base address and timeouts through validated Options.

## Pitfalls
- [Official] `HttpClient.Timeout` (default 100 s) plus a resilience pipeline: the shorter one wins; set timeouts in the pipeline.
- [Official] Retrying non-idempotent POSTs without a key duplicates side effects.
- [Official] Capturing a typed client in a singleton freezes its handler and defeats handler rotation.

## Sources
- [Make HTTP requests using IHttpClientFactory](https://learn.microsoft.com/aspnet/core/fundamentals/http-requests) — ASP.NET Core 10 — 2026-11-23
- [HttpClient guidelines (PooledConnectionLifetime)](https://learn.microsoft.com/dotnet/fundamentals/networking/http/httpclient-guidelines) — 2026-11-23
- [Build resilient HTTP apps (standard resilience handler)](https://learn.microsoft.com/dotnet/core/resilience/http-resilience) — 2026-11-23
- [IHttpClientFactory with .NET (typed clients in singletons)](https://learn.microsoft.com/dotnet/core/extensions/httpclient-factory) — 2026-11-23
