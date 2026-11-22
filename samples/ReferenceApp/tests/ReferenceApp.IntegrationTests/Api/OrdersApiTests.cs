using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using ReferenceApp.Api.Auth;
using ReferenceApp.Application.Orders;
using ReferenceApp.Infrastructure.Persistence;
using ReferenceApp.IntegrationTests.Infrastructure;

namespace ReferenceApp.IntegrationTests.Api;

public sealed class OrdersApiTests(TestEnvironment environment) : IntegrationTest(environment)
{
    // <snippet:test-api-theory-per-provider>
    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task PlaceOrder_ValidRequest_Returns201WithLocationAndPersistsOrder(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        using var client = Writer(app);

        var response = await PostOrderAsync(client, ValidRequest());

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var order = await ReadAsync<OrderDto>(response);
        response.Headers.Location!.ToString().ShouldBe($"/api/v1/orders/{order.Id}");
        order.TotalAmount.ShouldBe(25.5m);
        (await WithDbAsync(app, db => db.Orders.CountAsync(Ct))).ShouldBe(1);
    }
    // </snippet:test-api-theory-per-provider>

    // <snippet:test-api-validation-400>
    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task PlaceOrder_InvalidLine_Returns400ValidationProblem(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        using var client = Writer(app);
        var request = ValidRequest() with
        {
            Lines = [new() { Sku = "SKU-1", Quantity = 0, UnitPrice = 10m, Currency = "EUR" }],
        };

        var response = await PostOrderAsync(client, request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        var problem = await ReadAsync<HttpValidationProblemDetails>(response);
        problem.Errors.ShouldNotBeEmpty();
    }
    // </snippet:test-api-validation-400>

    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task PlaceOrder_MissingCustomer_Returns400(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        using var client = Writer(app);

        var response = await PostOrderAsync(client, ValidRequest() with { CustomerId = null });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task PlaceOrder_Anonymous_Returns401(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        using var client = app.CreateClient();

        var response = await PostOrderAsync(client, ValidRequest());

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task PlaceOrder_ReadOnlyCaller_Returns403(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        using var client = app.CreateClientFor(Guid.NewGuid(), Permissions.OrdersRead);

        var response = await PostOrderAsync(client, ValidRequest());

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task PlaceOrder_WithoutIdempotencyKey_Returns400(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        using var client = Writer(app);

        var response = await PostOrderAsync(client, ValidRequest(), idempotencyKey: null);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    // <snippet:test-idempotency-replay>
    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task PlaceOrder_SameIdempotencyKeyTwice_ReplaysFirstResponseAndCreatesOneOrder(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        using var client = Writer(app);
        var request = ValidRequest();

        var first = await PostOrderAsync(client, request, "key-1");
        var second = await PostOrderAsync(client, request, "key-1");

        second.StatusCode.ShouldBe(HttpStatusCode.Created);
        second.Headers.GetValues("Idempotent-Replayed").ShouldBe(["true"]);
        (await ReadAsync<OrderDto>(second)).Id.ShouldBe((await ReadAsync<OrderDto>(first)).Id);
        (await WithDbAsync(app, db => db.Orders.CountAsync(Ct))).ShouldBe(1);
    }
    // </snippet:test-idempotency-replay>

    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task PlaceOrder_SameKeyDifferentBody_Returns422(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        using var client = Writer(app);

        await PostOrderAsync(client, ValidRequest(), "key-2");
        var response = await PostOrderAsync(client, ValidRequest(), "key-2");

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task PlaceOrder_KeyExpired_CreatesNewOrder(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        using var client = Writer(app);
        var request = ValidRequest();

        var first = await ReadAsync<OrderDto>(await PostOrderAsync(client, request, "key-3"));
        app.Clock.Advance(TimeSpan.FromHours(25)); // FakeTimeProvider: no sleeping in tests
        var second = await ReadAsync<OrderDto>(await PostOrderAsync(client, request, "key-3"));

        second.Id.ShouldNotBe(first.Id);
    }

    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task GetOrder_Unknown_Returns404ProblemDetails(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        using var client = app.CreateClientFor(Guid.NewGuid(), Permissions.OrdersRead);

        var response = await client.GetAsync($"/api/v1/orders/{Guid.NewGuid()}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
    }

    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task ListOrders_PageSize2_ReturnsOnePageAndTotal(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        using var client = Writer(app);
        for (var i = 0; i < 3; i++)
        {
            await PostOrderAsync(client, ValidRequest());
        }

        var page = await ReadAsync<PagedResult<OrderSummaryDto>>(await client.GetAsync("/api/v1/orders?page=1&pageSize=2", Ct));

        page.Items.Count.ShouldBe(2);
        page.TotalCount.ShouldBe(3);
    }

    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task ListOrders_PageSizeAboveLimit_Returns400(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        using var client = Writer(app);

        var response = await client.GetAsync("/api/v1/orders?pageSize=500", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task CancelOrder_ByOwner_ReturnsCancelled(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        var owner = Guid.NewGuid();
        using var writer = Writer(app);
        var order = await ReadAsync<OrderDto>(await PostOrderAsync(writer, ValidRequest(owner)));
        using var ownerClient = app.CreateClientFor(owner);

        var response = await ownerClient.PostAsync($"/api/v1/orders/{order.Id}/cancel", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadAsync<OrderDto>(response)).Status.ShouldBe(Domain.Orders.OrderStatus.Cancelled);
    }

    // <snippet:test-resource-authz-403>
    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task CancelOrder_ByAnotherUserWithoutRole_Returns403(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        using var writer = Writer(app);
        var order = await ReadAsync<OrderDto>(await PostOrderAsync(writer, ValidRequest(Guid.NewGuid())));
        using var stranger = app.CreateClientFor(Guid.NewGuid());

        var response = await stranger.PostAsync($"/api/v1/orders/{order.Id}/cancel", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
    // </snippet:test-resource-authz-403>

    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task CancelOrder_AlreadyPaid_Returns409(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        var owner = Guid.NewGuid();
        using var writer = Writer(app);
        var order = await ReadAsync<OrderDto>(await PostOrderAsync(writer, ValidRequest(owner)));
        await WithServiceAsync<OrderService>(app, s => s.MarkPaidAsync(order.Id, Ct));
        using var ownerClient = app.CreateClientFor(owner);

        var response = await ownerClient.PostAsync($"/api/v1/orders/{order.Id}/cancel", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    private static async Task WithServiceAsync<T>(ReferenceAppFactory app, Func<T, Task> action)
        where T : notnull
    {
        await using var scope = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.CreateAsyncScope(app.Services);
        await action(Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<T>(scope.ServiceProvider));
    }
}
