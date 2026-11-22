# Kiến trúc của kit: vì sao chia Rules / Skills / Agents / Hooks

| Thành phần | Nạp khi nào | Dùng cho | Chi phí context |
|---|---|---|---|
| **Rules** (`.claude/rules/dotnet-kit/*.md`, `paths:`) | Tự động khi Claude đọc/sửa file khớp glob | Ràng buộc "luôn đúng", ngắn (≤ 100 dòng), dạng mệnh lệnh có nhãn bằng chứng | Thấp, chỉ khi chạm file liên quan |
| **Skills** (`skills/<name>/SKILL.md` + `references/`) | Model tự chọn theo description (hoặc `/skill`) | Quy trình, cây quyết định, pitfalls, ví dụ — kiến thức sâu theo nhu cầu | Chỉ description luôn có mặt; thân skill/references nạp khi cần |
| **Agents** (`agents/*.md`) | Khi được giao việc (review, viết test, chẩn đoán) | Việc tách biệt cần context riêng, quyền hạn chặt (review = read-only) | Context riêng, không làm bẩn hội thoại chính |
| **Hooks** (`hooks/hooks.json`) | Sự kiện tất định (trước/sau tool, Stop, SessionStart) | Kiểm soát cứng mà prompt không đảm bảo được: chặn secret, migration, lệnh nguy hiểm, build trước khi dừng | Gần như 0 (script ngoài model) |

## Nguyên tắc phân công
- Điều **phải luôn đúng** và kiểm được bằng máy → **hook** (chặn) hoặc **analyzer** (build), không chỉ dựa vào rule.
- Điều **luôn đúng nhưng cần phán đoán** → **rule** ngắn.
- **Cách làm** và **khi nào** → **skill**, chi tiết đẩy xuống `references/` (một cấp).
- Việc cần **quyền khác** (chỉ đọc) hoặc **context riêng** → **agent**, dùng lại skill `code-review` làm chuẩn chung.

## Bằng chứng
- Mọi khuyến nghị có nhãn `[Official]/[Convention]/[Team choice]/[Opinion]`; mọi rule/reference có `## Sources` (333 URL, `docs/source-register.md`).
- Mọi code ví dụ là snippet từ `samples/ReferenceApp` (build + test trong CI); `check-snippets` chặn lệch.
- Trigger skill kiểm bằng `eval-triggers` (static + headless); hiệu quả kiểm bằng A/B (`evals/run-ab.mjs`).

## Tương thích agent khác
- `AGENTS.md` (managed block) tóm tắt 10 rules + bảng "việc → skill" cho Codex/Copilot/Cursor.
- Skills theo chuẩn Agent Skills: Copilot `.github/skills/`, Codex `.agents/skills/`; Cursor nhận rules dạng `.mdc`.
- Claude Code chỉ đọc `AGENTS.md` khi không có `CLAUDE.md`, nên installer ghi cả hai.
