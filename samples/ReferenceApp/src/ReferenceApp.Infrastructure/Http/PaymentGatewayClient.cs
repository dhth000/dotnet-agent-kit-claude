using System.ComponentModel.DataAnnotations;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using ReferenceApp.Application.Abstractions;
using ReferenceApp.Domain.Orders;

namespace ReferenceApp.Infrastructure.Http;

public sealed class PaymentGatewayOptions
{
    public const string SectionName = "PaymentGateway";

    [Required]
    [Url]
    public string BaseAddress { get; set; } = string.Empty;

    // Must stay above the standard handler's 10 s attempt timeout.
    [Range(15, 120)]
    public int TotalTimeoutSeconds { get; set; } = 30;
}

// <snippet:http-typed-client>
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
// </snippet:http-typed-client>

public static class PaymentGatewayExtensions
{
    // <snippet:http-client-registration>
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
    // </snippet:http-client-registration>
}
