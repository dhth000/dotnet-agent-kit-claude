# HTTP/API snapshot tests with Verify (optional)

The ReferenceApp does not use snapshot testing; this is an optional technique.

## Idea
Serialize an HTTP response (status, selected headers, body) or the OpenAPI document and compare with an approved `*.verified.*` file committed to the repo. Any change shows up as a diff in review.

## Good fits
- OpenAPI document per version (detects accidental contract breaks).
- Large response bodies where field-by-field assertions are noisy.

## Workflow
1. Add `Verify.XunitV3` (version via CPM); first run creates `*.received.*`.
2. Review and accept → `*.verified.*` committed; `*.received.*` ignored by git.
3. Scrub dynamic values (ids, timestamps, trace ids) with Verify scrubbers.

## Recommendations
- [Opinion] Snapshot the OpenAPI document per version. Alternative: a contract-diff tool in CI (e.g. comparing generated documents) without a test framework dependency.
- [Convention] Scrub non-deterministic values; never accept snapshots containing secrets or personal data.
- [Convention] Keep behavioural assertions (status codes, invariants) as explicit asserts; snapshots complement them.

## Pitfalls
- [Convention] Accepting snapshot diffs without reading them turns the test into a rubber stamp.
- [Convention] Snapshots of whole responses with volatile data cause constant churn.

## Sources
- [Verify](https://github.com/VerifyTests/Verify) — 2026-11-23
- [Verify scrubbers](https://github.com/VerifyTests/Verify/blob/main/docs/scrubbers.md) — 2026-11-23
- [Generate OpenAPI documents at build time](https://learn.microsoft.com/aspnet/core/fundamentals/openapi/aspnetcore-openapi#generate-openapi-documents-at-build-time) — 2026-11-23
- Port: SRC_AARON/skills/snapshot-testing/SKILL.md (HTTP response and API approval parts only) (snapshot 2026-11-23)
