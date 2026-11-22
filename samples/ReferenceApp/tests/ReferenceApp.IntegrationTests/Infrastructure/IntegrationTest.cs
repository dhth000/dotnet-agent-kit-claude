using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using ReferenceApp.Api.Auth;
using ReferenceApp.Api.Endpoints;
using ReferenceApp.Infrastructure.Persistence;

namespace ReferenceApp.IntegrationTests.Infrastructure;

public abstract class IntegrationTest(TestEnvironment environment)
{
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    protected TestEnvironment Environment => environment;

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Resets data and test doubles, then returns the app for <paramref name="provider"/>.</summary>
    protected async Task<ReferenceAppFactory> StartAsync(DatabaseProvider provider)
    {
        await environment.ResetDatabaseAsync(provider);
        var app = environment.App(provider);
        app.PaymentGateway.Reset();
        return app;
    }

    protected static HttpClient Writer(ReferenceAppFactory app, Guid? userId = null) =>
        app.CreateClientFor(userId ?? Guid.NewGuid(), Permissions.OrdersWrite);

    protected static PlaceOrderRequest ValidRequest(Guid? customerId = null) => new()
    {
        CustomerId = customerId ?? Guid.NewGuid(),
        Lines =
        [
            new PlaceOrderLineRequest { Sku = "SKU-1", Quantity = 2, UnitPrice = 10m, Currency = "EUR" },
            new PlaceOrderLineRequest { Sku = "SKU-2", Quantity = 1, UnitPrice = 5.5m, Currency = "EUR" },
        ],
    };

    protected static async Task<HttpResponseMessage> PostOrderAsync(
        HttpClient client, PlaceOrderRequest request, string? idempotencyKey = "auto")
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "/api/v1/orders")
        {
            Content = JsonContent.Create(request, options: Json),
        };
        if (idempotencyKey is not null)
        {
            message.Headers.Add("Idempotency-Key", idempotencyKey == "auto" ? Guid.NewGuid().ToString() : idempotencyKey);
        }

        return await client.SendAsync(message, Ct);
    }

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json, Ct))!;

    protected static async Task<T> WithDbAsync<T>(ReferenceAppFactory app, Func<OrderingDbContext, Task<T>> action)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<OrderingDbContext>());
    }
}
