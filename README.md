# dotnet-agent-kit-claude

Bộ Rules/Skills/Agents/Hooks cho Claude Code (tương thích Codex, Copilot, Cursor) dành cho dịch vụ .NET 10: ASP.NET Core, EF Core (PostgreSQL/SQL Server), Redis, MassTransit, xUnit v3, Testcontainers, Docker, Azure Pipelines.

## Cài đặt
1. Plugin: `/plugin marketplace add <đường dẫn hoặc URL repo này>` rồi `/plugin install dotnet-agent-kit@dotnet-agent-kit-claude` (+ `dotnet-agent-kit-abp` nếu dùng ABP).
2. Rules + config vào dự án: `./install.sh <repo> [--target claude|codex|copilot|cursor|all] [--with-abp] [--suggest-build-config]` hoặc `./install.ps1 -Target <repo> -Agents all`.
3. Gỡ: `--uninstall` (`-Uninstall`); thêm `--purge` để xóa cả `.dotnet-agent-kit/`.

## Tùy biến
- `.dotnet-agent-kit/dotnet-agent-kit.yaml`: providers, PR host, nhánh bảo vệ, hook options.
- Overlay: `.dotnet-agent-kit/overlays/<skill>.md` (không được nới `security.md`).
- Không có Git Bash trên Windows: đổi lệnh trong `hooks/hooks.json` sang file `.ps1` với `"shell": "powershell"`.

## Kiểm định
`node scripts/validate-kit.mjs`, `node scripts/check-snippets.mjs`, `node tests/hooks/run-hook-tests.mjs`, `node tests/installer/run-installer-tests.mjs`, `node scripts/eval-triggers.mjs [--headless]`, `node evals/run-ab.mjs --skills <...>`.

Trạng thái hiện tại: xem `docs/build-report.md`.
