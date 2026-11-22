# Build report (2026-11-23) — trạng thái khi dừng do hết hạn mức sử dụng

## Đã xong
- Phase 0: `docs/verification-notes.md` (Claude Code plugin/hook/skill spec, phiên bản .NET 10 LTS, license MassTransit/FluentAssertions/AutoMapper, xUnit v3 MTP, Testcontainers 4.17).
- Phase 1/1b: khung repo + `samples/ReferenceApp` — build sạch với warnings-as-errors, `dotnet format` sạch; Unit 12/12, Architecture 11/11, Integration 26/26 (PostgreSQL) và 26/26 (SQL Server); docker build (final + migrations) OK; migration bundle áp dụng lên PostgreSQL OK; SDK container publish OK.
- Phase 2: 10 rules (có nhãn bằng chứng + Sources).
- Phase 3: 12 skill core + 1 skill ABP, 80 snippet trích từ ReferenceApp, `check-snippets` OK.
- Phase 4: 7 agents. Phase 5: 7 hooks (bash + PowerShell), 84/84 test hook pass.
- Phase 6: `install.sh` / `install.ps1` (claude/codex/copilot/cursor, ABP, uninstall, dry-run) — test pass trên bash và PowerShell.
- Phase 7: `validate-kit` 0 lỗi; 333 URL nguồn truy cập được; static trigger 98/108; headless trigger (Claude Code + plugin, haiku) 102/108 — `evals/results/2026-11-23/triggers-headless-haiku.*`.
- Phase 7b: runner `evals/run-ab.mjs` + 36 tác vụ (3/skill); chạy thử OK.

## Chưa xong / NOT RUN
- A/B ưu tiên (code-review, efcore, masstransit, aspnetcore-auth, aspnetcore-webapi; 15 tác vụ × 2 nhánh × 3 lần) đang chạy nền khi dừng; kết quả ghi vào `evals/results/2026-11-23/<skill>/<task>/*.json` và `summary-*.json`. Chưa tổng hợp vào `docs/eval-results.md`.
- A/B 7 skill còn lại: NOT RUN. Lệnh: `node evals/run-ab.mjs --skills csharp,clean-architecture,dotnet-build-setup,redis-caching,dotnet-testing,integration-testing,dotnet-devops --runs 3`.
- Chưa viết: `docs/eval-results.md`, `docs/upstream-mapping.md` đầy đủ (nguồn port đã ghi trong `metadata.sources` + mục Sources từng reference), `docs/architecture.md`, README tiếng Việt đầy đủ.
- 6 prompt trigger headless trượt (xem log) — cần chỉnh description.

## Quyết định đã tự đưa ra (cần duyệt) — xem `docs/decision-log.md`
