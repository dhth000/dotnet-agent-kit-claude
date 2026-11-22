# Open decisions (cần bạn duyệt)

Mặc định đã chọn để không chặn tiến độ; đổi được mà không ảnh hưởng cấu trúc kit.

| # | Chủ đề | Mặc định đã chọn | Phương án khác | Khi nào nên đổi |
|---|---|---|---|---|
| OD-1 | MassTransit | v8.5.12 (Apache-2.0) | v9 (thương mại, cần license) | Trước khi v8 hết bảo trì ("after 2026") hoặc khi cần tính năng v9 |
| OD-2 | Validation | 400 + `ValidationProblemDetails` cho mọi lỗi input | 422 cho lỗi ngữ nghĩa | Nếu chuẩn API nội bộ yêu cầu 422 |
| OD-3 | Use case | Application service cụ thể (không interface) | Interface cho mọi service | Khi cần decorator/mock |
| OD-4 | Application dùng `DbSet` qua `IOrderingDbContext` | Có | Repository theo aggregate | Khi cần persistence ignorance tuyệt đối |
| OD-5 | Domain event → integration event | Dịch tường minh trong service | Dispatch trong `SaveChanges` interceptor | Nhiều aggregate/nhiều loại event |
| OD-6 | Idempotency-Key store | Bảng DB | Redis `SET NX` | API không có DB / cần độ trễ thấp |
| OD-7 | OpenAPI | Chỉ khi `OpenApi:Enabled` | Luôn bật JSON, tắt UI ở prod | Khi client cần tải spec từ prod |
| OD-8 | Coverage gate | CRAP ≤ 30 cho method thay đổi | Ngưỡng coverage toàn cục | Khi chưa có tooling per-diff |
| OD-9 | Ngưỡng MNT01/MNT02 | 60 dòng/method, 5 tham số, 500 dòng/class | Theo overlay dự án | Khi codebase có chuẩn riêng |
| OD-10 | Hook bash vs PowerShell | `hooks.json` gọi bash (Git Bash) | Mặc định `.ps1` với `"shell":"powershell"` | Nếu đa số máy Windows không có Git Bash |
| OD-11 | protect-secrets | Fail-closed (`onFailure: block`), cho đọc `appsettings.Development.json` | Fail-open; chặn cả Development | Theo chính sách bảo mật nội bộ |
| OD-12 | ABP | Trong module ABP theo quy ước ABP (repository, UoW, event bus) | Áp dụng nguyên quy ước core | Khi muốn đồng nhất toàn repo |
| OD-13 | Integration test | Một provider mỗi process (matrix) | Tách DbContext type theo provider | Nếu muốn chạy 2 provider trong một lần `dotnet test` |
| OD-14 | Model cho eval | sonnet (A/B), haiku (trigger) | opus cho A/B | Khi cần bằng chứng trên model mạnh nhất |
