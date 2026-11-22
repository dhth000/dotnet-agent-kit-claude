# Nullable reference types

## Model
`string` = never null (compiler warns on null assignment); `string?` = may be null (compiler requires a check before dereference). Flow analysis narrows state after `if (x is not null)`, `is { } x`, guard clauses and pattern matches. `x!` changes analysis only, not runtime behaviour.

## Workflow for warnings
1. Find where null enters (parameter, deserialization, `FirstOrDefault`, EF navigation).
2. Narrow once at that boundary (guard clause or pattern match) and keep the rest non-nullable.
3. If the contract is conditional, express it with attributes (`[NotNullWhen(true)]`, `[MemberNotNull]`, `[DoesNotReturn]`).
4. Use `!` only for an invariant the compiler cannot see, with a comment saying why.

Request DTOs make "required" detectable: a nullable property plus `[Required]` (a non-nullable value type always has a value, so `[Required]` on it never fails):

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

## Recommendations
- [Official] Keep `<Nullable>enable</Nullable>` for all projects (set once in `Directory.Build.props`).
- [Official] Public/boundary methods validate non-nullable reference parameters with `ArgumentNullException.ThrowIfNull`.
- [Official] Initialize non-nullable members via constructor, `required` properties, or `[MemberNotNull]` helpers; avoid `= null!`.
- [Official] Use `[NotNullWhen(true)]` on `TryGet...(out T? value)` patterns so callers get correct flow analysis.
- [Official] In legacy code, enable per file with `#nullable enable` and expand outward; treat new `CS86xx` warnings as errors in touched files.
- [Official] C# 14 `field` keyword: lazily initialized properties (`=> field ??= Create()`) are analysed as null-resilient.
- [Convention] EF Core materialization constructors may assign placeholder values (ReferenceApp `Order()` sets `Money.Zero("XXX")`) rather than `null!`.

## Pitfalls
- [Official] Changing a shipped public API from `T` to `T?` (or adding `[MaybeNull]`) is source-breaking for nullable-enabled consumers.
- [Official] Arrays of non-nullable references and `default(struct)` with reference fields are not tracked; values may still be null.
- [Convention] Blanket `#pragma warning disable CS8618` / `#nullable disable` to make a build pass hides bugs.

## Sources
- [Nullable reference types](https://learn.microsoft.com/dotnet/csharp/nullable-references) — C# 14 — 2026-11-23
- [Attributes for null-state static analysis](https://learn.microsoft.com/dotnet/csharp/language-reference/attributes/nullable-analysis) — 2026-11-23
- [Nullable migration strategies](https://learn.microsoft.com/dotnet/csharp/nullable-migration-strategies) — 2026-11-23
- [field keyword (C# 14)](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/field) — 2026-11-23
- [Minimal API validation: [Required] and value types](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/validation) — ASP.NET Core 10 — 2026-11-23
- Port: SRC_AARON/skills/csharp-nullable-reference-types (SKILL.md, nullable-attributes-reference.md, nrt-migration-playbook-reference.md), snapshot 2026-11-23
