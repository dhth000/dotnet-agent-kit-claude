# Upstream mapping

Nguồn (đọc trên máy local, không phải git repo → ghi snapshot; hash từng file trong `scripts/upstream-lock.json`, kiểm thay đổi bằng `node scripts/check-upstream.mjs`):

| Biến | Đường dẫn | Repo | Commit |
|---|---|---|---|
| `SRC_AARON` | `..\Aaronontheweb-dotnet-skills` | Aaronontheweb/dotnet-skills (MIT) | snapshot 2026-11-23 |
| `SRC_MS` | `..\dotnet-skills-master` | dotnet/skills — Microsoft (MIT) | snapshot 2026-11-23 |

Ghi chú: prompt nói tên 2 thư mục bị đảo; thực tế không đảo (xem `verification-notes.md` §0). Mọi đoạn code của nguồn đều được **thay** bằng snippet tương đương từ `samples/ReferenceApp` (không chép code nguồn).

| Kit file | Source file | Source commit | Thay đổi chính |
|---|---|---|---|
| `plugins/dotnet-agent-kit/.lsp.json` | `SRC_MS/plugins/dotnet/.lsp.json` | snapshot | Bỏ mapping `.razor`/`.cshtml` (ngoài stack) |
| `skills/csharp/references/coding-standards.md` | `SRC_AARON/skills/csharp-coding-standards/**` | snapshot | Result type → [Opinion] có phương án thay thế; "value object luôn là record struct" → [Opinion]; bỏ reflection/UnsafeAccessor sâu; cảnh báo license AutoMapper |
| `skills/csharp/references/nullable.md` | `SRC_AARON/skills/csharp-nullable-reference-types/**` | snapshot | Rút gọn catalog attribute; thêm ví dụ `[Required]` + nullable từ ReferenceApp |
| `skills/csharp/references/type-design-performance.md` | `SRC_AARON/skills/csharp-type-design-performance/SKILL.md`, `.../performance-and-api-design.md` | snapshot | Bảng quyết định; bỏ ví dụ thư viện |
| `skills/csharp/references/concurrency.md` | `SRC_AARON/skills/csharp-concurrency-patterns/SKILL.md` | snapshot | Xóa toàn bộ Level 4+ (actor/stream/Rx); thêm chẩn đoán starvation, BackgroundService |
| `skills/csharp/references/refactoring.md` | `SRC_MS/plugins/dotnet/skills/csharp-refactoring/**` | snapshot | Giữ "rename theo binding, verify theo rủi ro"; bỏ handoff tới skill không có trong kit |
| `skills/clean-architecture/references/solution-layout.md` | `SRC_AARON/skills/project-structure/SKILL.md` | snapshot | Chỉ phần slnx/layout; bỏ RELEASE_NOTES/versioning/SourceLink |
| `skills/dotnet-build-setup/references/*` | `SRC_AARON/skills/project-structure`, `package-management`, `local-tools`; `SRC_MS/plugins/dotnet-nuget/skills/convert-to-cpm/**`; `SRC_MS/plugins/dotnet-msbuild/skills/directory-build-organization/SKILL.md` | snapshot | Bỏ ví dụ framework ngoài stack; quy trình convert CPM rút gọn 6 bước; thêm analyzers-pack (mới) |
| `skills/aspnetcore-webapi/references/*` | `SRC_MS/plugins/dotnet-aspnetcore/skills/dotnet-webapi/SKILL.md`; `SRC_AARON/skills/microsoft-extensions-dependency-injection/**`, `microsoft-extensions-configuration/**`, `csharp-api-design/SKILL.md` | snapshot | RFC 7807 → RFC 9457; "interface cho mọi service" → [Opinion]; bỏ phần tích hợp host framework ngoài stack; thêm validation 400, idempotency-key, resilient HttpClient (mới) |
| `skills/efcore/references/*` | `SRC_AARON/skills/efcore-patterns/SKILL.md`, `database-performance/SKILL.md`; `SRC_MS/plugins/dotnet-data/skills/optimizing-ef-core-queries/SKILL.md` | snapshot | "Dedicated migration service" → migration bundle; "Read/Write Model Separation" → "read models via projection" (không khái niệm tách mô hình lệnh/truy vấn); Dapper chỉ là [Opinion]; thêm postgresql.md, sqlserver.md, migrations-workflow.md (mới) |
| `skills/masstransit/references/message-contracts.md` | `SRC_AARON/skills/csharp-api-design/SKILL.md` (wire compatibility) | snapshot | Áp dụng cho MassTransit URN; phần còn lại của skill viết mới |
| `skills/dotnet-testing/references/*` | `SRC_MS/plugins/dotnet-test/skills/run-tests`, `platform-detection`, `filter-syntax`, `scaffold-dotnet-test-project`, `coverage-analysis`, `crap-score`; `SRC_MS/plugins/dotnet-test-migration/skills/migrate-xunit-to-xunit-v3`; `SRC_AARON/skills/crap-analysis/SKILL.md` | snapshot | Chỉ nhánh xUnit + phát hiện VSTest/MTP; xóa authoring framework khác; **sửa công thức CRAP sai** của SRC_AARON; tdd-loop.md viết mới |
| `skills/integration-testing/references/*` | `SRC_AARON/skills/testcontainers/**`, `snapshot-testing/SKILL.md` | snapshot | Version wildcard → CPM; API 4.x (image qua constructor); Verify chỉ phần HTTP/API, đánh dấu tùy chọn |
| `skills/code-review/references/test-quality.md` | `SRC_MS/plugins/dotnet-test/skills/test-anti-patterns`, `detect-static-dependencies`, `generate-testability-wrappers` | snapshot | Chỉ dòng .NET/xUnit; viết lại thành catalog gọn |
| `skills/dotnet-devops/references/sdk-container-publishing.md` | `SRC_AARON/skills/sdk-container-publishing/**` | snapshot | Bỏ ví dụ registry riêng; thêm `-t:` thay `/t:` (Git Bash) |
| `agents/dotnet-concurrency-specialist.md` | `SRC_AARON/agents/dotnet-concurrency-specialist.md` | snapshot | Bỏ actor framework; thêm hazard ASP.NET Core/EF Core; read-only |
| `agents/test-quality-auditor.md` | ý tưởng từ `SRC_MS/plugins/dotnet-test/agents/test-quality-auditor.agent.md`, `testability-migration.agent.md` | snapshot | Viết lại theo định dạng agent Claude Code, tool Claude |
| `hooks/scripts/slopwatch.*` | `SRC_AARON/skills/slopwatch/SKILL.md` (Claude Code Hook Integration) | snapshot | Tắt mặc định; chỉ chạy khi config bật và tool đã cài |
| Còn lại (rules, aspnetcore-auth, redis-caching, masstransit, code-review catalog, các agent review, hooks khác, installer) | — | — | Viết mới |
