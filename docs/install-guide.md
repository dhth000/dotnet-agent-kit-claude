# Hướng dẫn cài đặt dotnet-agent-kit

Kit cài theo **2 lớp độc lập**. Muốn dùng đầy đủ thì cài cả hai:

| Lớp | Cài cái gì | Cài ở đâu |
|---|---|---|
| **1. Plugin** | 12 skills, 7 agents, 7 hooks, C# LSP | Trong Claude Code, cài **một lần cho mỗi máy hoặc user** |
| **2. Project installer** | 10 rules, block trong `CLAUDE.md`/`AGENTS.md`, config, overlays | Chạy **cho từng repo .NET** cần dùng kit |

Chi tiết chức năng từng thành phần: xem [`kit-components-summary.md`](kit-components-summary.md).

---

## 0. Yêu cầu trước khi cài

- **Claude Code** đã cài sẵn.
- **.NET SDK 10**. Hooks format/build và LSP (`dotnet dnx roslyn-language-server`) cần SDK này.
- **git**.
- **Git Bash trên Windows**, vì hooks gọi `bash`. Nếu không có Git Bash, xem [mục 4](#4-windows-không-có-git-bash).
- Không bắt buộc nhưng nên có: `jq` hoặc `node` (để parse JSON nhanh hơn), `rg`, và `az`/`gh`/`glab` nếu muốn kit tạo PR.

---

## 1. Cài plugin

Gõ trong Claude Code:

```text
/plugin marketplace add <đường-dẫn-tới>/dotnet-agent-kit-claude
/plugin install dotnet-agent-kit@dotnet-agent-kit-claude
/plugin install dotnet-agent-kit-abp@dotnet-agent-kit-claude      # chỉ khi repo dùng Volo.Abp.*
```

Bạn có thể thay đường dẫn local bằng URL git của repo kit.

Cách tương đương bằng CLI:

```bash
claude plugin marketplace add <path-hoặc-URL>
claude plugin install dotnet-agent-kit@dotnet-agent-kit-claude
```

Sau khi cài xong, chạy `/reload-plugins` (hoặc mở lại session). Có thể kiểm tra bằng `/plugin` (plugin đang enabled) và `/hooks` (có 7 hook của kit).

---

## 2. Chạy project installer cho repo .NET

Lưu ý: bản bash và bản PowerShell đặt **tên tham số khác nhau**.

| Ý nghĩa | `install.sh` | `install.ps1` |
|---|---|---|
| Repo đích | đối số vị trí `<repo-path>` | `-Target <repo-path>` |
| Agent đích | `--target claude\|codex\|copilot\|cursor\|all` | `-Agents claude\|codex\|copilot\|cursor\|all` |
| Cài thêm ABP | `--with-abp` | `-WithAbp` |
| Đề xuất build config | `--suggest-build-config` | `-SuggestBuildConfig` |
| Chạy thử, không ghi file | `--dry-run` | `-DryRun` |
| Gỡ | `--uninstall [--purge]` | `-Uninstall [-Purge]` |

**PowerShell (Windows):**

```powershell
cd <đường-dẫn-tới>\dotnet-agent-kit-claude
./install.ps1 -Target C:\src\my-service -DryRun          # xem trước
./install.ps1 -Target C:\src\my-service                   # Claude Code
./install.ps1 -Target C:\src\my-service -Agents all -WithAbp -SuggestBuildConfig
```

**Bash (Git Bash / Linux / macOS):**

```bash
./install.sh /path/to/repo --dry-run
./install.sh /path/to/repo
./install.sh /path/to/repo --target all --with-abp --suggest-build-config
```

### Installer làm gì trong repo

1. **Rules**: copy 10 rule (thêm `abp-overrides.md` nếu dùng ABP) vào `.claude/rules/dotnet-kit/`. Bản cũ được backup sang `.claude/rules/.backup-<timestamp>/`. Rule riêng của dự án không bị đụng tới.
2. **CLAUDE.md và AGENTS.md**: thêm hoặc cập nhật block nằm giữa marker `<!-- dotnet-agent-kit:begin/end -->`. Nội dung ngoài block được giữ nguyên.
3. **Config**: tạo `.dotnet-agent-kit/dotnet-agent-kit.yaml` nếu file chưa có. Installer tự phát hiện PostgreSQL/SQL Server và ABP từ PackageReference. Nếu file đã có thì **không ghi đè**.
4. **Overlays**: tạo `.dotnet-agent-kit/overlays/_example.md`.
5. **Agent khác** (tùy `--target` / `-Agents`):
   - `copilot`: skills vào `.github/skills/`
   - `codex`: skills vào `.agents/skills/`
   - `cursor`: rules vào `.cursor/rules/dotnet-kit/*.mdc`
6. **Build config**: installer **không sửa** `Directory.Build.props` hay `.editorconfig`. Nếu chạy với `--suggest-build-config`, nó chỉ tạo `Directory.Build.props.suggested` và `.editorconfig.suggested` để bạn tự merge.

---

## 3. Cấu hình sau khi cài

Sửa file `.dotnet-agent-kit/dotnet-agent-kit.yaml` trong repo:

```yaml
db_providers: [postgresql, sqlserver]
uses_abp: false
pr_host: auto                      # auto | azure-devops | github | gitlab
protected_branches: [main, master, develop, "release/*"]
secret_file_globs_extra: []        # vd ["*.jks"]
allow_read_appsettings_development: true
build_check_timeout_seconds: 180
slopwatch: false
test_command: ""
```

| Khóa | Ý nghĩa |
|---|---|
| `db_providers` | DB provider của repo, tự phát hiện, sửa được |
| `uses_abp` | Bật hướng dẫn ABP |
| `pr_host` | Host tạo PR/MR; `auto` nhận diện từ `git remote get-url origin` |
| `protected_branches` | Các nhánh mà hook `guard-dangerous-commands` cấm force-push |
| `secret_file_globs_extra` | Thêm mẫu tên file bí mật cho hook `protect-secrets` |
| `allow_read_appsettings_development` | Cho phép agent đọc `appsettings.Development.json` |
| `build_check_timeout_seconds` | Timeout build của hook `build-check-on-stop` |
| `slopwatch` | Bật hook Slopwatch (cần cài tool) |
| `test_command` | Lệnh test riêng (rỗng = tự phát hiện) |

Quy ước riêng của dự án thì viết vào `.dotnet-agent-kit/overlays/<tên-skill>.md`, ví dụ `efcore.md` hoặc `code-review.md`. Overlay chỉ được thêm hoặc siết chặt quy ước, **không được nới** `security.md`.

**Kiểm tra:** mở Claude Code trong repo. Hook `session-context` sẽ in ra khối `dotnet-agent-kit context:` gồm SDK, solution, test project, DB, PR host, overlays.

---

## 4. Windows không có Git Bash

Hook `protect-secrets` được thiết kế **fail-closed**: nếu không chạy được `bash`, nó sẽ **chặn mọi thao tác Read/Edit**. Có hai cách xử lý:

- Cài **Git for Windows** (cách khuyên dùng), hoặc
- Trong bản fork, sửa từng lệnh trong `plugins/dotnet-agent-kit/hooks/hooks.json` sang bản `.ps1` (chạy được trên PowerShell 5.1 và 7):

```json
{ "type": "command", "shell": "powershell",
  "command": "powershell -NoProfile -ExecutionPolicy Bypass -File \"${CLAUDE_PLUGIN_ROOT}/hooks/scripts/protect-secrets.ps1\"" }
```

Nếu chỉ muốn tắt riêng một hook nào đó, dùng `/hooks` trong Claude Code.

---

## 5. Cập nhật và gỡ

**Cập nhật:**
- Plugin: chạy `claude plugin marketplace update dotnet-agent-kit-claude` (hoặc dùng menu `/plugin`), sau đó `/reload-plugins`.
- Rules và block trong CLAUDE.md/AGENTS.md: **chạy lại installer**. Config và overlays của bạn được giữ nguyên.

**Gỡ:**

```bash
./install.sh /path/to/repo --uninstall            # giữ lại .dotnet-agent-kit/
./install.sh /path/to/repo --uninstall --purge    # xóa luôn config và overlays
```

```powershell
./install.ps1 -Target C:\src\my-service -Uninstall [-Purge]
```

Sau đó gỡ plugin bằng `/plugin uninstall dotnet-agent-kit` (và `dotnet-agent-kit-abp` nếu đã cài).

---

## 6. FAQ

- **Hook `protect-secrets` chặn hết thao tác đọc?** Không chạy được `bash`. Xem [mục 4](#4-windows-không-có-git-bash).
- **Thiếu `az` / `gh` / `glab`?** Kit không tự cài hay đăng nhập. Skill `code-review` (pr-hosts) sẽ in lệnh và nội dung PR để bạn tự tạo.
- **Không có `jq` / `rg`?** Hooks lần lượt thử `jq` → `node` → `python3` → `sed` để đọc JSON. Khi review, nếu thiếu `rg` thì dùng `git grep`.
- **Build-check chặn việc dừng mãi?** Hook chỉ block khi `dotnet build` lỗi thật. Nếu build bị timeout (`build_check_timeout_seconds`) thì hook không block. Hook cũng tôn trọng `stop_hook_active` nên không lặp vô hạn.
- **Muốn sửa migration đã commit?** Hook `guard-migrations` sẽ chặn. Thay vào đó, hãy tạo migration mới bằng `dotnet ef migrations add <Name>`.
