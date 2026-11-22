# Message contracts and wire compatibility

During rolling deployments old and new versions run side by side, so contracts must be both:
- **backward compatible**: new consumers read messages from old publishers;
- **forward compatible**: old consumers read messages from new publishers.

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Contracts/Orders/OrderMessages.cs#contracts-order-placed -->
```csharp
/// <summary>
/// Published after an order is committed. Wire contract: only add optional members,
/// never rename/remove/retype existing ones (consumers may run older versions).
/// </summary>
public sealed record OrderPlaced
{
    public required Guid OrderId { get; init; }

    public required Guid CustomerId { get; init; }

    public required decimal TotalAmount { get; init; }

    public required string Currency { get; init; }

    public required DateTimeOffset PlacedAt { get; init; }

    /// <summary>Added in v1.1: optional so older publishers stay compatible.</summary>
    public string? SalesChannel { get; init; }
}
```

## Change rules
| Change | Safe? | How |
|---|---|---|
| Add optional property | yes | nullable/default; consumers must tolerate absence |
| Add required property | no | add optional first; make required only after all publishers send it |
| Rename/remove property | no | add the new one, dual-populate, remove old after consumers migrate |
| Change property type | no | new property with new name |
| Rename type/namespace | no | MassTransit routes by message URN (namespace + type name) — create a new message type |
| Breaking semantics | no | new message type (`OrderPlacedV2`), publish both during migration |

## Recommendations
- [Convention] Contracts are `sealed record`s with `required` members in a dependency-free `*.Contracts` project.
- [Convention] Evolve additively; deploy consumers (readers) before publishers (writers) for new fields/types.
- [Official] Use System.Text.Json-friendly types (no polymorphic type names in payloads, no `object`).
- [Convention] Carry identifiers and facts (`OrderId`, `TotalAmount`, `Currency`), not entities.

## Pitfalls
- [Official] Moving a contract to another namespace silently changes its exchange/topic.
- [Convention] Sharing Domain types as messages couples services to each other's internal model.
- [Convention] Enums in contracts: adding a value breaks old consumers that switch exhaustively; document handling of unknown values.

## Sources
- [MassTransit messages (contracts, naming, URNs)](https://masstransit.io/documentation/concepts/messages) — 8.5 — 2026-11-23
- [Serialization (System.Text.Json)](https://masstransit.io/documentation/configuration/serialization) — 2026-11-23
- [Breaking changes guidance (.NET)](https://learn.microsoft.com/dotnet/standard/library-guidance/breaking-changes) — 2026-11-23
- Port: SRC_AARON/skills/csharp-api-design/SKILL.md (wire compatibility: backward/forward, phased rollout) (snapshot 2026-11-23)
