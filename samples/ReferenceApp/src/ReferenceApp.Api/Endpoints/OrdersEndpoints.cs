using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using ReferenceApp.Api.Auth;
using ReferenceApp.Api.Idempotency;
using ReferenceApp.Api.RateLimiting;
using ReferenceApp.Application.Orders;

namespace ReferenceApp.Api.Endpoints;

// <snippet:api-request-validation>
/// <summary>API request model, validated at the boundary. Nullable + [Required] so a missing value is caught
/// ([Required] on a non-nullable value type never fails).</summary>
public sealed record PlaceOrderRequest : IIdempotentRequest
{
    [Required]
    public Guid? CustomerId { get; init; }

    [Required]
    [MinLength(1)]
    [MaxLength(50)]
    public List<PlaceOrderLineRequest>? Lines { get; init; }

    internal PlaceOrderInput ToInput() => new(
        CustomerId!.Value,
        Lines!.Select(l => new PlaceOrderLineInput(l.Sku!, l.Quantity, l.UnitPrice, l.Currency!)).ToList());
}

public sealed record PlaceOrderLineRequest
{
    [Required]
    [StringLength(64, MinimumLength = 1)]
    public string? Sku { get; init; }

    [Range(1, 1000)]
    public int Quantity { get; init; }

    [Range(typeof(decimal), "0.01", "1000000")]
    public decimal UnitPrice { get; init; }

    [Required]
    [StringLength(3, MinimumLength = 3)]
    public string? Currency { get; init; }
}
// </snippet:api-request-validation>

public static class OrdersEndpoints
{
    // <snippet:api-endpoint-group>
    public static IEndpointRouteBuilder MapOrdersEndpoints(this IEndpointRouteBuilder app)
    {
        var versions = app.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1, 0))
            .ReportApiVersions()
            .Build();

        var orders = app.MapGroup("/api/v{version:apiVersion}/orders")
            .WithApiVersionSet(versions)
            .WithTags("Orders")
            .RequireRateLimiting(RateLimitingSetup.PerCallerPolicy);

        orders.MapPost("/", PlaceOrderAsync)
            .WithName("PlaceOrder")
            .RequireAuthorization(Policies.OrdersWrite)
            .AddEndpointFilter<IdempotencyFilter>()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        orders.MapGet("/{id:guid}", GetOrderAsync)
            .WithName("GetOrder")
            .RequireAuthorization(Policies.OrdersRead);

        orders.MapGet("/", ListOrdersAsync)
            .WithName("ListOrders")
            .RequireAuthorization(Policies.OrdersRead);

        // Non-CRUD state change modelled as a sub-resource action on POST.
        orders.MapPost("/{id:guid}/cancel", CancelOrderAsync)
            .WithName("CancelOrder")
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
    // </snippet:api-endpoint-group>

    // <snippet:api-thin-endpoint>
    internal static async Task<Created<OrderDto>> PlaceOrderAsync(
        PlaceOrderRequest request, OrderService orders, CancellationToken cancellationToken)
    {
        var order = await orders.PlaceOrderAsync(request.ToInput(), cancellationToken);
        return TypedResults.Created($"/api/v1/orders/{order.Id}", order);
    }

    internal static async Task<Results<Ok<OrderDto>, NotFound>> GetOrderAsync(
        Guid id, OrderService orders, CancellationToken cancellationToken)
    {
        var order = await orders.GetOrderAsync(id, cancellationToken);
        return order is null ? TypedResults.NotFound() : TypedResults.Ok(order);
    }
    // </snippet:api-thin-endpoint>

    internal static async Task<Ok<PagedResult<OrderSummaryDto>>> ListOrdersAsync(
        OrderService orders,
        CancellationToken cancellationToken,
        [Range(1, 10_000)] int page = 1,
        [Range(1, 100)] int pageSize = 20) =>
        TypedResults.Ok(await orders.ListOrdersAsync(page, pageSize, cancellationToken));

    // <snippet:api-resource-authz-endpoint>
    internal static async Task<Results<Ok<OrderDto>, NotFound, ForbidHttpResult>> CancelOrderAsync(
        Guid id,
        ClaimsPrincipal user,
        OrderService orders,
        IAuthorizationService authorization,
        CancellationToken cancellationToken)
    {
        var owner = await orders.GetOrderOwnerAsync(id, cancellationToken);
        if (owner is null)
        {
            return TypedResults.NotFound();
        }

        var decision = await authorization.AuthorizeAsync(user, new OrderResource(owner.Value), OrderOperations.Cancel);
        if (!decision.Succeeded)
        {
            return TypedResults.Forbid();
        }

        return TypedResults.Ok(await orders.CancelOrderAsync(id, cancellationToken));
    }
    // </snippet:api-resource-authz-endpoint>
}
