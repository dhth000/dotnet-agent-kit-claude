# dotnet-agent-kit-claude

Bộ **Rules, Skills, Agents, Hooks** cho Claude Code (ưu tiên số 1), tương thích Codex, GitHub Copilot và Cursor qua chuẩn Agent Skills + `AGENTS.md`, dành cho dịch vụ .NET 10:

C# · ASP.NET Core · Clean Architecture (không CQRS) · EF Core (PostgreSQL, SQL Server) · Redis · MassTransit (Saga, Outbox, Inbox, Idempotency) · xUnit v3 · Testcontainers · Docker · Azure Pipelines · REST · JWT/OAuth2/Microsoft Entra ID · ABP (plugin tùy chọn).

## Sơ đồ
```text
Rules (10, nạp theo đường dẫn)   csharp-style · clean-architecture · efcore · messaging · api · security
                                 testing · package-management · brownfield-change · git-commit
Skills (12 core + 1 ABP)         Plan:   clean-architecture, dotnet-build-setup
                                 Build:  csharp, aspnetcore-webapi, aspnetcore-auth, efcore, redis-caching, masstransit
                                 Verify: dotnet-testing, integration-testing, code-review
                                 Ship:   dotnet-devops (+ PR/MR trong code-review)
                                 ABP:    abp-framework
Agents (7)                       code-reviewer, security-reviewer, efcore-reviewer, distributed-systems-reviewer,
                                 test-writer, test-quality-auditor, dotnet-concurrency-specialist
Hooks (7)                        protect-secrets, guard-migrations, guard-dangerous-commands, format-on-edit,
                                 build-check-on-stop, session-context, slopwatch (tắt mặc định)
```
Lý do chia như vậy: `docs/architecture.md`. Mọi code ví dụ trích từ `samples/ReferenceApp` (build + test trong CI).

## Cài đặt (2 lớp)
**1. Plugin** (skills, agents, hooks, C# LSP) — trong Claude Code:
```text
/plugin marketplace add D:\path\to\dotnet-agent-kit-claude      (hoặc URL git của repo)
/plugin install dotnet-agent-kit@dotnet-agent-kit-claude
/plugin install dotnet-agent-kit-abp@dotnet-agent-kit-claude     (chỉ khi dự án dùng Volo.Abp.*)
```
CLI tương đương: `claude plugin marketplace add <path>` / `claude plugin install dotnet-agent-kit@dotnet-agent-kit-claude`.

**2. Project installer** (rules, CLAUDE.md, AGENTS.md, config, overlays) — idempotent:
```bash
./install.sh /path/to/repo                       # Claude Code
./install.sh /path/to/repo --target all --with-abp
./install.sh /path/to/repo --suggest-build-config  # thêm Directory.Build.props.suggested, .editorconfig.suggested
./install.sh /path/to/repo --dry-run
```
```powershell
./install.ps1 -Target C:\src\my-service
./install.ps1 -Target C:\src\my-service -Agents all -WithAbp -SuggestBuildConfig
```
Installer: chép 10 rules vào `.claude/rules/dotnet-kit/` (sao lưu bản cũ vào `.claude/rules/.backup-<timestamp>/`, không đụng rule của dự án), thêm block có marker vào `CLAUDE.md` và `AGENTS.md`, tạo `.dotnet-agent-kit/dotnet-agent-kit.yaml` (tự phát hiện DB provider, ABP) nếu chưa có, tạo `overlays/_example.md`. **Không** sửa `Directory.Build.props`/`.editorconfig`.
`--target copilot` chép skills vào `.github/skills/`; `codex` vào `.agents/skills/`; `cursor` chuyển rules sang `.cursor/rules/dotnet-kit/*.mdc`.

## Cập nhật
- Plugin: `claude plugin marketplace update dotnet-agent-kit-claude` (hoặc menu `/plugin`), rồi `/reload-plugins`.
- Rules/AGENTS.md: chạy lại installer (config và overlays của bạn được giữ nguyên).

## Gỡ
```bash
./install.sh /path/to/repo --uninstall [--purge]     # --purge xóa cả .dotnet-agent-kit/
```
Rồi `/plugin uninstall dotnet-agent-kit`.

## Cấu hình (`.dotnet-agent-kit/dotnet-agent-kit.yaml`)
| Khóa | Ý nghĩa |
|---|---|
| `db_providers` | `[postgresql, sqlserver]` — tự phát hiện, sửa được |
| `uses_abp` | bật hướng dẫn ABP |
| `pr_host` | `auto` \| `azure-devops` \| `github` \| `gitlab` |
| `protected_branches` | nhánh cấm force-push |
| `secret_file_globs_extra` | thêm mẫu file bí mật cho hook protect-secrets |
| `allow_read_appsettings_development` | cho phép đọc `appsettings.Development.json` |
| `build_check_timeout_seconds` | timeout build của hook Stop |
| `slopwatch` | bật hook Slopwatch (cần cài tool) |
| `test_command` | lệnh test riêng (rỗng = tự phát hiện) |

## Overlay
Tạo `.dotnet-agent-kit/overlays/<tên-skill>.md` (vd `efcore.md`, `code-review.md`) để mở rộng/ghi đè quy ước cho dự án; skill tương ứng tự đọc. Overlay **không được nới** `security.md`. Mẫu: `overlays/_example.md`.

## Tắt từng hook
Dùng `/hooks` trong Claude Code, hoặc sửa `plugins/dotnet-agent-kit/hooks/hooks.json` trong bản fork. Slopwatch tắt mặc định (`slopwatch: false`).

## FAQ
- **Windows không có Git Bash?** Hooks gọi `bash`. Cài Git for Windows, hoặc đổi từng lệnh trong `hooks.json` sang `powershell -NoProfile -ExecutionPolicy Bypass -File "${CLAUDE_PLUGIN_ROOT}/hooks/scripts/<hook>.ps1"` kèm `"shell": "powershell"`. Bản `.ps1` chạy trên PowerShell 5.1 và 7.
- **Hook protect-secrets chặn hết thao tác đọc?** Hook này fail-closed: nếu không chạy được `bash`, nó chặn. Xem câu trên.
- **Thiếu `az` / `gh` / `glab`?** Kit không tự cài hay đăng nhập; skill `code-review` (pr-hosts) in lệnh cài và nội dung PR để bạn tự tạo.
- **Không có `jq`/`rg`?** Hooks dùng `jq` → `node` → `python3` → `sed` để đọc JSON; review dùng `git grep` khi thiếu `rg`.
- **Vì sao không có CQRS/MediatR, FluentAssertions, MassTransit 9?** Xem `docs/decision-log.md` và `docs/open-decisions.md`.

## Kiểm định (CI: `.github/workflows/validate.yml`, `azure-pipelines.yml`)
```bash
node scripts/validate-kit.mjs [--check-urls]      # cấu trúc, frontmatter, nhãn bằng chứng, Sources, banned terms, snippets
node scripts/check-snippets.mjs [--fix]           # code trong skill khớp ReferenceApp
node tests/hooks/run-hook-tests.mjs               # hooks bash + PowerShell
node tests/installer/run-installer-tests.mjs
node scripts/eval-triggers.mjs [--headless]       # skill có được kích hoạt đúng không
node evals/run-ab.mjs --skills efcore --runs 3    # A/B baseline vs with-kit
node scripts/check-upstream.mjs                   # nguồn port có thay đổi không
node scripts/gen-docs.mjs                         # sinh lại source-register và bảng snippet
```
Tài liệu: `docs/verification-notes.md`, `docs/source-register.md`, `docs/eval-results.md`, `docs/upstream-mapping.md`, `docs/decision-log.md`, `docs/open-decisions.md`, `docs/build-report.md`.

## Giấy phép
MIT. Ghi công nội dung port: `NOTICE` (dotnet/skills — Microsoft; Aaronontheweb/dotnet-skills).
