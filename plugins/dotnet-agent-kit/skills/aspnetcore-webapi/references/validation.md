# Input validation

## Built-in (.NET 10 Minimal APIs)
`builder.Services.AddValidation()` registers source-generated validation for DataAnnotations on parameters, request bodies and nested objects/collections. Failures return **400** `HttpValidationProblemDetails` with an `errors` dictionary before the handler runs.

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Api/Endpoints/OrdersEndpoints.cs#api-request-validation -->
```csharp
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
```

Query parameters are validated too (`[Range(1, 100)] int pageSize = 20` → 400 for `pageSize=500`). Test that proves the contract:

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.IntegrationTests/Api/OrdersApiTests.cs#test-api-validation-400 -->
```csharp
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
```

## Layers of validation
1. **Shape** (types, required, ranges, lengths) → DataAnnotations at the API boundary.
2. **Business rules** (currency must match, paid order cannot be cancelled) → Domain; surfaced as 409/422 by the exception handler.
3. **Cross-field rules** → `IValidatableObject` on the DTO, or FluentValidation (optional).

## Recommendations
- [Team choice] All input validation errors return 400 `ValidationProblemDetails`. Reason: matches ASP.NET Core defaults for both Minimal APIs and `[ApiController]`.
- [Official] Use nullable properties + `[Required]` for required value types.
- [Official] Validate options at startup with `ValidateDataAnnotations().ValidateOnStart()` (see `options-and-di.md`).
- [Opinion] DataAnnotations by default. Alternative: FluentValidation (Apache-2.0) as an endpoint filter when rules are conditional or need DI; keep the 400 + `ValidationProblemDetails` shape.

## Pitfalls
- [Official] MVC controllers without `[ApiController]` do not return 400 automatically; check `ModelState`.
- [Official] Built-in Minimal API validation requires public types discoverable by the source generator (request types used as parameters).
- [Convention] Validating only in the client or only in the database lets invalid data reach business code.

## Sources
- [Minimal API validation](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/validation) — ASP.NET Core 10 — 2026-11-23
- [Model validation (MVC)](https://learn.microsoft.com/aspnet/core/mvc/models/validation) — 2026-11-23
- [What is new in ASP.NET Core 10: validation](https://learn.microsoft.com/aspnet/core/release-notes/aspnetcore-10.0) — 2026-11-23
- [FluentValidation documentation](https://docs.fluentvalidation.net/) — 2026-11-23
