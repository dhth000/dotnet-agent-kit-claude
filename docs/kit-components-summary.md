# Tổng quan thành phần `dotnet-agent-kit-claude`

Repo này là một **Claude Code plugin marketplace** (`.claude-plugin/marketplace.json`) gồm 2 plugin:

| Plugin | Nội dung |
|---|---|
| `dotnet-agent-kit` (core) | 12 skills, 7 agents, 7 hooks, C# LSP, 10 rule template, config/overlay |
| `dotnet-agent-kit-abp` (tùy chọn) | 1 skill `abp-framework` và rule `abp-overrides.md`. Chỉ cài cho repo có dùng `Volo.Abp.*` |

Stack mục tiêu: .NET 10 / C# 14, ASP.NET Core, Clean Architecture (**không CQRS, không mediator**), EF Core (PostgreSQL và SQL Server), Redis, MassTransit 8, xUnit v3 trên MTP, Testcontainers, Docker, Azure Pipelines.

Nguyên tắc chia vai trò (theo `docs/architecture.md`):
- Điều bắt buộc và máy kiểm được thì giao cho **hook**.
- Điều luôn đúng nhưng cần phán đoán thì viết thành **rule** ngắn.
- Cách làm và thời điểm làm thì đưa vào **skill**, chi tiết nằm trong `references/`.
- Việc cần context riêng hoặc quyền chỉ đọc thì giao cho **agent**.

---

## 1. Rules (10 core + 1 ABP)

Nguồn ở `plugins/dotnet-agent-kit/templates/rules/`. Installer copy vào `.claude/rules/dotnet-kit/` và Claude **tự nạp theo `paths:` glob** khi chạm file khớp. Mỗi dòng có nhãn `[Official]/[Convention]/[Team choice]/[Opinion]` và có mục `## Sources`.

| Rule | Áp dụng cho (paths) | Nội dung chính |
|---|---|---|
| `csharp-style.md` | `**/*.cs` | Bật nullable (không dùng `!`), file-scoped namespace, `sealed` mặc định, `record` cho DTO/VO, tiền dùng `decimal`. Async từ đầu đến cuối (không `.Result/.Wait()`), truyền `CancellationToken`, không `async void`. Dùng `TimeProvider` thay `DateTime.Now`. Không có static mutable state. Đăng ký DI qua `Add<Layer>()`, không có captive dependency, Options + `ValidateOnStart`, không service locator |
| `clean-architecture.md` | `src/**/*.cs` | Phụ thuộc theo chiều Domain ← Application ← Infra/Api. Domain không tham chiếu EF/MassTransit/ASP.NET. Contracts nằm ở project riêng. Use case là method của application service thường (không CQRS). Mỗi lần gọi service là một `SaveChangesAsync`. **Không dùng generic `IRepository<T>`**. Endpoint mỏng, không trả entity ra ngoài |
| `api.md` | `**/Api/**`, `*Controller*`, `*Endpoints*` | Resource dùng danh từ số nhiều, status code đúng chuẩn, lỗi trả RFC 9457 ProblemDetails, validation trả 400. Có `Asp.Versioning` và OpenAPI. Request/response là DTO. `Idempotency-Key` cho POST có side-effect. Có health check, rate limit, và `IHttpClientFactory` kèm resilience |
| `efcore.md` | `Infrastructure/**`, `*DbContext*`, `Migrations/**` | Mỗi entity một `IEntityTypeConfiguration`. Không lazy loading. Concurrency token (`xmin`/`rowversion`). Đọc dữ liệu dùng `AsNoTracking` + projection, có phân trang. Không nối chuỗi SQL. Tránh N+1. Dùng execution strategy khi bật retry. Publish qua outbox. Migration: không sửa migration đã commit, rename không được thành drop+add, dùng expand/contract, áp dụng bằng bundle/script trong pipeline, tạo index online |
| `messaging.md` | `*Consumer*`, `*Saga*`, `*StateMachine*`, `Contracts/**` | Giả định at-least-once nên consumer phải idempotent. Dùng outbox/inbox EF, retry khai báo rõ ràng. Có quy trình replay từ `_error` queue. Contract là record bất biến và chỉ thay đổi theo kiểu cộng thêm. Saga có optimistic concurrency và `OnMissingInstance`. Dùng MassTransit v8 (v9 cần license thương mại) |
| `security.md` | `**/*` | Không hardcode secret, không mở file secret, không log secret hay PII. Validate input, tham số hóa SQL, không bind thẳng vào entity. Có fallback auth policy, validate JWT đầy đủ, kiểm tra quyền ở mức object (BOLA). Hash password bằng KDF thích ứng. Không tắt TLS validation. CORS dùng allow-list. Overlay **không được nới lỏng** file này |
| `testing.md` | `tests/**`, `*Tests*/**` | xUnit v3 MTP, Assert/Shouldly (cấm FluentAssertions v8+). TDD: test tái hiện bug trước, characterization test trước khi sửa code cũ. Đặt tên `Method_Scenario_Expected`, cấu trúc AAA. Không mock DbContext, dùng Testcontainers. Không `Thread.Sleep`. Không làm yếu assertion |
| `package-management.md` | `*.csproj`, `Directory.*.props/targets`, `global.json` | Central Package Management, version chính xác (không floating), dùng `dotnet add package`. Analyzer khai báo qua `GlobalPackageReference`. Pin SDK bằng `global.json`. Nâng major version thì làm PR riêng. Kiểm tra license và lỗ hổng. Local tools pin trong `dotnet-tools.json` |
| `brownfield-change.md` | `**/*` | Đọc code xung quanh trước khi sửa, theo pattern sẵn có của repo, diff tối thiểu. Không trộn refactor với feature. Default an toàn, giữ nguyên public contract. Nêu rõ giả định và những gì chưa làm |
| `git-commit.md` | `**/*` | Conventional Commits, scope là vùng code (không phải ticket id), work item đặt ở footer theo cú pháp của từng host. Không `--no-verify`, không force-push branch chung. **Không commit/push/tạo PR khi chưa được xác nhận.** Tự nhận diện host (az/gh/glab). PR template gồm What/Why/How tested/Risk/Work item |
| `abp-overrides.md` (ABP) | `**/*.cs` | Trong module ABP được phép dùng generic repo ABP, UoW theo convention, auto API controller, `RemoteServiceErrorResponse`, event bus ABP, Mapperly. Danh sách **không bao giờ nới lỏng**: security, async, migration safety, `SendExceptionsDetailsToClients=false` |

---

## 2. Skills (12 core + 1 ABP)

Mỗi skill có `SKILL.md` (gồm When to use, Workflow, Decision tree, Recommendations, Pitfalls, Evidence, Project overlay), thư mục `references/` và `evals/triggers.yaml`. Phần lớn skill đặt `user-invocable: false`, nghĩa là model tự chọn skill theo description, trong đó có mục USE FOR / DO NOT USE FOR rõ ràng để định tuyến.

| Phase | Skill | Chức năng | references |
|---|---|---|---|
| Plan | **clean-architecture** | Quyết định type thuộc layer nào, chiều reference, application service và ranh giới transaction, ports/adapters, khi nào cần DDD, layout solution, architecture tests | layers-and-dependencies, use-case-services, ddd-tactical, solution-layout, architecture-tests |
| Plan | **dotnet-build-setup** | `Directory.Build.props`, CPM (kể cả chuyển đổi sang CPM), lỗi NU1008/NU1010, `global.json`, `.slnx`, analyzers + warnings-as-errors, local tools, `dotnet format` | central-package-management, directory-build-props, analyzers-pack, sdk-pinning-slnx, local-tools, dotnet-format |
| Build | **csharp** | Nullable, record/struct/sealed, async + cancellation, chọn công cụ concurrency (Channel/`Parallel.ForEachAsync`/SemaphoreSlim), refactor giữ nguyên hành vi | coding-standards, nullable, concurrency, type-design-performance, refactoring |
| Build | **aspnetcore-webapi** | Thêm/sửa endpoint, cây quyết định status code, validation, ProblemDetails, versioning, OpenAPI, rate limit, health check, Options/DI, Idempotency-Key, resilient HttpClient | endpoints-openapi, idempotency-key, options-and-di, problem-details, rate-limiting-health-checks, resilient-httpclient, validation, versioning |
| Build | **aspnetcore-auth** | JWT bearer, Entra ID (Microsoft.Identity.Web), app role và scope, policy, fallback policy, kiểm tra quyền ở mức object, client credentials giữa các service, fake auth khi test | jwt-bearer, entra-id, authorization-policies, oauth2-service-to-service, testing-auth |
| Build | **efcore** | Cấu hình model, review hiệu năng có bằng chứng (bắt SQL, đếm số query), quy trình migration, concurrency token, transaction + retry, đặc thù PostgreSQL/SQL Server | patterns, query-optimization, migrations-workflow, concurrency-and-transactions, postgresql, sqlserver |
| Build | **redis-caching** | HybridCache (L1+L2, chống stampede), IDistributedCache/multiplexer, key có version, TTL + jitter, invalidate sau commit, dùng SCAN thay KEYS, distributed lock (SET NX PX + token) và giới hạn của lock | hybridcache, distributed-cache-and-multiplexer, keys-ttl-invalidation, distributed-lock, testing-redis |
| Build | **masstransit** | Setup bus/topology RabbitMQ, consumer + retry/redelivery, outbox/inbox EF, consumer idempotent, saga state machine, thay đổi contract, observability, licensing v8/v9 | setup-and-topology, consumers-retry-redelivery, outbox-inbox, idempotent-consumers, saga-state-machine, message-contracts, observability |
| Verify | **dotnet-testing** | Vòng TDD, xUnit v3, chạy/lọc test theo cú pháp MTP, scaffold test project, coverage + CRAP, migrate xUnit v2 → v3 | tdd-loop, xunit-v3-authoring, run-and-filter, scaffold-test-project, coverage-crap, migrate-xunit-v2-to-v3 |
| Verify | **integration-testing** | Testcontainers 4.x (PG/SQL/Redis/RabbitMQ, pin image), WebApplicationFactory thay thế các boundary, Respawn, MassTransit harness, snapshot API | testcontainers, webapplicationfactory, respawn-db-reset, masstransit-test-harness, api-snapshots |
| Verify/Ship | **code-review** (user-invocable) | 3 mode: `diff` (mặc định, gồm cả file uncommitted/untracked), `repo`, `focus:efcore/security/messaging/tests/architecture`. Workflow: chạy analyzer trước, rồi đối chiếu **catalog ~63 rule id** (COR, SEC, ARC, TST, PRF, CMP, OBS, DEP, MNT, ASY, EFC, MSG) và production-risk checklist, report theo format cố định `Severity \| file:line \| Rule \| Problem \| Fix \| Source \| Confidence`. Không kết luận PASS/FAIL. Tạo PR/MR cho ADO/GitHub/GitLab sau khi được xác nhận | review-rules, production-risk-checklist, analyzers-first, report-templates, pr-hosts, self-review-workflow, repo-audit-workflow, test-quality |
| Ship | **dotnet-devops** | Dockerfile multi-stage (chiseled, non-root), publish container bằng SDK, compose cho môi trường local, Azure Pipelines multi-stage (cache, format gate, coverage, Testcontainers trên agent Linux), migration bundle làm artifact | dockerfile-compose, sdk-container-publishing, azure-pipelines, migration-bundle-ci |
| (ABP) | **abp-framework** | Module/layer ABP, app service + permission, repo/UoW của ABP, Mapperly, event bus ABP so với MassTransit, BusinessException. Trạng thái: *experimental*, snippet **không được compile** trong ReferenceApp | modules-and-layers, application-services, repositories-and-uow, object-mapping, distributed-events-vs-masstransit, abp-vs-kit-rules |

### Code-review: focus → rule groups

| Focus | Rule groups | Tài liệu đọc thêm |
|---|---|---|
| `efcore` | EFC, CMP, PRF | skill `efcore` |
| `security` | SEC, OBS (PII) | skill `aspnetcore-auth`, rule `security.md` |
| `messaging` | MSG, COR (idempotency), ASY | skills `masstransit`, `redis-caching` |
| `tests` | TST | `references/test-quality.md` |
| `architecture` | ARC, MNT | skill `clean-architecture` |

---

## 3. Agents (7)

Tất cả dùng `model: inherit`. 6 agent **read-only**, Bash chỉ được chạy một whitelist lệnh. Các agent dùng lại skill `code-review` làm chuẩn report chung.

| Agent | Quyền | Vai trò |
|---|---|---|
| **code-reviewer** | Read/Grep/Glob/Bash/Skill | Review tổng quát cho diff hoặc audit cả repo: chạy build + format, đi qua toàn bộ 12 nhóm rule và production-risk checklist, tôn trọng overlay. Report ghi ra `.review/` |
| **security-reviewer** | read-only | Lập bản đồ attack surface, kiểm tra BOLA (API1) và function-level auth (API5), mass assignment, cấu hình JWT, CORS, TLS, password hashing, PII trong log, package có lỗ hổng. Có hướng dẫn hiệu chỉnh severity (CORS `*` không credentials là Low, có credentials là Critical) |
| **efcore-reviewer** | read-only | Query (N+1, tracking, projection, index), migration nguy hiểm (rename, cột required, sửa migration đã commit, index online), transaction + retry, concurrency token. Tách riêng lỗi đã chứng minh được với gợi ý tối ưu cần thêm bằng chứng |
| **distributed-systems-reviewer** | read-only | Outbox (MSG01), consumer idempotent, retry, saga (correlation, OnMissingInstance), contract chỉ thay đổi kiểu cộng thêm (CMP04), cache TTL/invalidation/lock. Mỗi finding phải kèm kịch bản lỗi cụ thể |
| **dotnet-concurrency-specialist** | read-only | Chẩn đoán deadlock, starvation, race (TOCTOU, read-modify-write), DbContext dùng song song, captive dependency, timer overlap, test flaky. Mô tả interleaving gây lỗi và đề xuất fix nhỏ nhất kèm test deterministic |
| **test-quality-auditor** | read-only | Tìm test không bao giờ fail, test flaky, mock quá mức, mock DbContext, hotspot coverage/CRAP, vấn đề testability (`DateTime.Now`, `new HttpClient`). Ghi evidence ledger cho từng test |
| **test-writer** | **có Edit/Write, chỉ trong `tests/`** | Viết test theo TDD (RED trước, xác nhận fail đúng lý do). Viết unit và integration test (Testcontainers/WAF/harness). Không sửa production code nếu không được yêu cầu, không làm yếu assertion, không commit/push/thêm package khi chưa xác nhận |

---

## 4. Hooks (7, mỗi hook có bản `.sh` và `.ps1`)

Cấu hình tại `hooks/hooks.json`, dùng helper chung `lib.sh`. Helper này parse JSON theo thứ tự jq → node → python → sed và đọc config từ `.dotnet-agent-kit/dotnet-agent-kit.yaml`.

| Event | Hook | Matcher | Hành vi | Khi lỗi nội bộ |
|---|---|---|---|---|
| SessionStart | **session-context** | (tất cả) | In tóm tắt ≤15 dòng: SDK/runner, solution, test project, DB provider, có MassTransit/Redis/ABP không, PR host, overlay. Nhắc chạy installer nếu thiếu config | fail-open |
| PreToolUse | **protect-secrets** | Read/Edit/Write/MultiEdit/NotebookEdit/Bash | **Deny** khi truy cập `.env*`, `secrets.json`, `*.pfx/pem/key/p12`, `*.publishsettings`, `appsettings.Production/Staging*.json` (`appsettings.Development` đọc được theo config), cộng thêm các glob trong `secret_file_globs_extra`. Với Bash chỉ kiểm tra các lệnh đọc file (cat/grep/sed/Get-Content…). Cho phép `.env.example/.sample/.template` | **fail-closed** (`onFailure: block`) |
| PreToolUse | **guard-migrations** | Edit/Write/MultiEdit/Bash | **Deny** sửa `Migrations/*.cs` đã được git track. **Ask** khi chạy `dotnet ef migrations remove`. **Deny** `database update/drop` hoặc efbundle nhắm vào host không phải local, hoặc khi environment không phải dev/local/test | fail-closed với các case nhận diện được |
| PreToolUse | **guard-dangerous-commands** | Bash | **Deny**: `--no-verify`/`commit -n`, force-push vào protected branch (lấy từ config), `docker system prune -a`, DROP DATABASE/TRUNCATE qua CLI, `dotnet nuget push`. **Ask**: `git reset --hard`, `git clean -fdx` | — |
| PostToolUse | **format-on-edit** | Edit/Write/MultiEdit | Chạy `dotnet format whitespace --folder --include <file>` cho file `.cs` vừa sửa | fail-open |
| PostToolUse | **slopwatch** | Edit/Write/MultiEdit | Tùy chọn (`slopwatch: true` và đã cài tool): phân tích file. Exit 2 thì trả finding về cho Claude | fail-open |
| Stop | **build-check-on-stop** | — | Nếu có file `.cs/.csproj/.props/.targets` thay đổi thì chạy `dotnet build --no-restore`. Build lỗi thì **block việc dừng** và đưa 20 dòng lỗi đầu cho Claude sửa. Tôn trọng `stop_hook_active` để không lặp vô hạn. Timeout (`build_check_timeout_seconds`, mặc định 180s) thì không block | fail-open |

---

## 5. Thành phần khác

- **LSP** (`.lsp.json`): chạy `roslyn-language-server` qua `dotnet dnx` cho file `.cs`, giúp Claude có diagnostics và điều hướng symbol.
- **Templates** (`plugins/dotnet-agent-kit/templates/`):
  - `dotnet-agent-kit.yaml`: config của project (`db_providers`, `uses_abp`, `pr_host`, `protected_branches`, `secret_file_globs_extra`, `allow_read_appsettings_development`, `build_check_timeout_seconds`, `slopwatch`, `test_command`).
  - `CLAUDE.md.snippet` và `AGENTS.md.tmpl`: managed block. `AGENTS.md` gồm 10 rule tóm tắt và bảng "việc → skill" cho Codex/Copilot/Cursor.
  - `overlays/_example.md`: convention riêng của từng project theo skill (`.dotnet-agent-kit/overlays/<skill>.md`), chỉ được thêm hoặc siết chặt, không được nới `security.md`.
  - `.editorconfig.dotnet`, `Directory.Build.props.analyzers`: chỉ đề xuất khi chạy với `--suggest-build-config`.
- **Installer** (`install.sh` / `install.ps1`): idempotent.
  - `--target claude|codex|copilot|cursor|all`, `--with-abp`, `--suggest-build-config`, `--uninstall`, `--purge`, `--dry-run`.
  - Ghi rules, skills cho agent khác (`.github/skills`, `.agents/skills`, `.mdc`), AGENTS.md/CLAUDE.md, config và overlay. Không ghi đè config đã có.
- **samples/ReferenceApp**: app Ordering đầy đủ (Domain/Application/Infrastructure/Api/Contracts, migration cho cả PostgreSQL và SQL Server, unit/architecture/integration test). **Mọi code ví dụ trong skill là snippet lấy từ app này** và được `check-snippets` kiểm tra không lệch.
- **Scripts chất lượng** (`scripts/`):
  - `validate-kit` kiểm tra cấu trúc, frontmatter, kích thước, link, nhãn, sources, nội dung bị cấm.
  - `check-snippets` đối chiếu snippet với source trong ReferenceApp.
  - `gen-docs` sinh `docs/source-register.md` (333 URL) và bảng snippet.
  - `check-upstream` phát hiện upstream (Aaron Stannard, Microsoft skills) thay đổi so với `upstream-lock.json`.
  - `eval-triggers` kiểm tra skill có được chọn đúng: chế độ static (keyword + độ trùng description), hoặc headless qua `claude -p`.
- **Evals** (`evals/`): `run-ab.mjs` chạy A/B giữa baseline (không có kit) và with-kit, gồm 36 task (3 task × 12 skill) chấm bằng grader deterministic. `report.mjs` tổng hợp kết quả vào `docs/eval-results.md`.
- **CI** (`.github/workflows/validate.yml`) gồm 2 job:
  - `kit`: validate kit, check snippets, static trigger check, hook tests và installer tests (bash + pwsh).
  - `reference-app`: format/build (warnings-as-errors)/test kèm coverage cho ReferenceApp theo matrix `PostgreSql` và `SqlServer`. Ngoài ra repo còn có `azure-pipelines.yml`.

---

## Tóm lại

Rules giữ những ràng buộc luôn đúng và được nạp theo path. Skills chứa kiến thức sâu, chia theo các giai đoạn **Plan → Build → Verify → Ship**. Agents lo review chỉ đọc và viết test trong phạm vi `tests/`. Hooks chặn cứng ở mức deterministic các việc nguy hiểm: lộ secret, sửa migration đã commit, lệnh phá hoại, và dừng khi build đang lỗi. Toàn bộ được kiểm chứng bằng một app tham chiếu chạy thật trong CI và bộ eval A/B.
