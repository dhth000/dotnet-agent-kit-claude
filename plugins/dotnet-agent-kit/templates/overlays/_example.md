# Example overlay (copy to `<skill>.md`, e.g. `efcore.md` or `code-review.md`)

Overlays add or tighten project conventions on top of a kit skill. The skill named by the file reads it automatically.
They may NOT relax `security.md` (secrets, authorization, SQL parameterization, TLS, CORS, password hashing).

## Example: efcore.md
- Schema: all tables live in schema `ordering` (`modelBuilder.HasDefaultSchema("ordering")`).
- Migrations need a DBA review: attach the idempotent script to the PR.

## Example: code-review.md
- MNT01 threshold: methods up to 80 lines are acceptable in `*Mapper.cs`.
- Disable ARC05 for `src/Legacy/**` (that module uses a mediator library on purpose; do not extend it).
- PR template: add a "Screenshots" section for UI-facing changes.

## Example: dotnet-testing.md
- Integration tests are tagged `[Trait("Category", "Integration")]`; CI runs them in a separate job.
