# Decision log

## Quyết định đã chốt (prompt)
1. ABP là plugin tùy chọn `dotnet-agent-kit-abp`.
2. Không CQRS/mediator; use case = application service.
3. Formatter: `dotnet format`.
4. PR/MR: Azure DevOps, GitHub, GitLab, nhận diện theo `git remote`.
5. 10 rules, 12 skill core + 1 ABP, 7 agents, 7 hooks.

## Quyết định tự đưa ra khi chạy
- D-01 Nguồn: tên thư mục nguồn KHÔNG bị đảo như prompt nói; dùng nội dung thật (Aaron = `Aaronontheweb-dotnet-skills`, MS = `dotnet-skills-master`).
- D-02 Target .NET 10 LTS (gói 10.0.x), không dùng EF Core 11 (.NET 11 STS).
- D-03 Integration test chạy một DB provider mỗi process (`REFERENCEAPP_TEST_PROVIDERS`), CI matrix — vì MassTransit EF outbox cache metadata tĩnh.
- D-04 MassTransit 8.5.12 (Apache-2.0) thay vì v9 thương mại.
- D-05 Bỏ `InvariantGlobalization` (SqlClient không hỗ trợ); runtime image `noble-chiseled-extra`.
- D-06 Architecture tests dùng ArchUnitNET (NetArchTest không còn phát hành).
- D-07 Hướng dẫn cập nhật plugin qua `claude plugin marketplace update` / `/plugin` (không thấy `/plugin update` trong docs).
- D-08 Giới hạn description skill 1024 ký tự (chuẩn Agent Skills), chặt hơn 1536 của Claude Code.
- D-09 hooks.json gọi bash (Git Bash trên Windows); bản `.ps1` tương đương cho máy không có Git Bash.
- D-10 protect-secrets cho phép `.env.example/.sample/.template`; fail-closed (`onFailure: block`).
- D-11 Script kit viết bằng Node.js (máy không có Python; Node đi kèm Claude Code) với wrapper `.sh/.ps1`.
- D-12 File task eval dạng JSON (hợp lệ YAML) để không cần thư viện YAML.
- D-13 Công thức CRAP của nguồn Aaron sai — dùng công thức gốc comp²×(1−cov)³+comp.
- D-14 A/B eval chạy trong bản sao tạm cách ly: cho phép công cụ Bash/PowerShell, chặn rõ lệnh phá hủy/ra ngoài (git push/reset/clean/checkout, rm/Remove-Item, curl/wget/Invoke-WebRequest, docker, az/gh/glab, npm/pip, dotnet nuget push). Lý do: allow-list theo từng lệnh làm agent bị chặn khi dùng pipe (`| tail`) và PowerShell trên Windows → kết quả lần chạy đầu (90 lần) bị loại.
