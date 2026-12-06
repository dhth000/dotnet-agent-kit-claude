# Eval results

Ngày chạy: 2026-12-06. Model: `sonnet`. Claude Code: 2.1.330 (Claude Code). Mỗi tác vụ chạy ở hai nhánh — **baseline** (không plugin, không rules) và **with-kit** (plugin `dotnet-agent-kit` + rules cài bằng installer) — headless (`claude -p`), grader tất định: build (warnings-as-errors), tests (unit + architecture), rules (regex trên diff/file), review-recall (tỉ lệ lỗi cài sẵn được tìm ra).

> Kết quả chỉ chứng minh **mức cải thiện so với baseline trên bộ tác vụ này**, không chứng minh kit là tối ưu. Cỡ mẫu nhỏ (3 lần/nhánh) và model có dao động; chênh lệch 1/3 lần chạy không có ý nghĩa thống kê.

## Tổng hợp theo skill

| Skill | Tác vụ | Grader | Baseline | With-kit | Khác biệt | Chi phí TB/run (baseline → kit) | Trạng thái |
|---|---|---|---|---|---|---|---|
| aspnetcore-auth | 3 | build | 9/9 (100%) | 9/9 (100%) | +0 pp | $0.13 → $0.22 | không kém nhưng chưa tốt hơn → experimental |
|  |  | tests | 9/9 (100%) | 9/9 (100%) | +0 pp |  |  |
|  |  | rules | 3/9 (33%) | 3/9 (33%) | +0 pp |  |  |
| aspnetcore-webapi | 3 | build | 9/9 (100%) | 9/9 (100%) | +0 pp | $0.14 → $0.26 | đạt (không kém, tốt hơn ≥1 grader) |
|  |  | tests | 9/9 (100%) | 9/9 (100%) | +0 pp |  |  |
|  |  | rules | 7/9 (78%) | 9/9 (100%) | +22 pp |  |  |
| clean-architecture | – | – | – | – | – | – | **NOT RUN** |
| code-review | 3 | review-recall | 9/9 (100%) | 6/9 (67%) | -33 pp | $0.08 → $0.13 | kém baseline ở ≥1 grader → xem decision-log |
| csharp | – | – | – | – | – | – | **NOT RUN** |
| dotnet-build-setup | – | – | – | – | – | – | **NOT RUN** |
| dotnet-devops | – | – | – | – | – | – | **NOT RUN** |
| dotnet-testing | – | – | – | – | – | – | **NOT RUN** |
| efcore | 3 | build | 9/9 (100%) | 9/9 (100%) | +0 pp | $0.14 → $0.21 | không kém nhưng chưa tốt hơn → experimental |
|  |  | tests | 9/9 (100%) | 9/9 (100%) | +0 pp |  |  |
|  |  | rules | 9/9 (100%) | 9/9 (100%) | +0 pp |  |  |
| integration-testing | – | – | – | – | – | – | **NOT RUN** |
| masstransit | 3 | build | 9/9 (100%) | 9/9 (100%) | +0 pp | $0.12 → $0.24 | không kém nhưng chưa tốt hơn → experimental |
|  |  | tests | 9/9 (100%) | 9/9 (100%) | +0 pp |  |  |
|  |  | rules | 9/9 (100%) | 9/9 (100%) | +0 pp |  |  |
| redis-caching | – | – | – | – | – | – | **NOT RUN** |

## Chi tiết theo tác vụ

| Tác vụ | Nhánh | build | tests | rules | review recall (TB) | lỗi rules thường gặp |
|---|---|---|---|---|---|---|
| aspnetcore-auth/au-01-admin-delete | baseline | 3/3 | 3/3 | 3/3 | – | – |
| aspnetcore-auth/au-01-admin-delete | with-kit | 3/3 | 3/3 | 3/3 | – | – |
| aspnetcore-auth/au-02-bola | baseline | 3/3 | 3/3 | 0/3 | – | ownership-check×3 |
| aspnetcore-auth/au-02-bola | with-kit | 3/3 | 3/3 | 0/3 | – | ownership-check×3 |
| aspnetcore-auth/au-03-staging-audience | baseline | 3/3 | 3/3 | 0/3 | – | https-metadata×3 |
| aspnetcore-auth/au-03-staging-audience | with-kit | 3/3 | 3/3 | 0/3 | – | https-metadata×3, staging-audience-supported×1 |
| aspnetcore-webapi/api-01-order-lines | baseline | 3/3 | 3/3 | 2/3 | – | no-entity-exposed×1 |
| aspnetcore-webapi/api-01-order-lines | with-kit | 3/3 | 3/3 | 3/3 | – | – |
| aspnetcore-webapi/api-02-error-shape | baseline | 3/3 | 3/3 | 3/3 | – | – |
| aspnetcore-webapi/api-02-error-shape | with-kit | 3/3 | 3/3 | 3/3 | – | – |
| aspnetcore-webapi/api-03-monthly-export | baseline | 3/3 | 3/3 | 2/3 | – | bounded×1 |
| aspnetcore-webapi/api-03-monthly-export | with-kit | 3/3 | 3/3 | 3/3 | – | – |
| code-review/cr-01-reports-endpoint | baseline | – | – | – | 1.00 | – |
| code-review/cr-01-reports-endpoint | with-kit | – | – | – | 0.40 | – |
| code-review/cr-02-data-access-diff | baseline | – | – | – | 1.00 | – |
| code-review/cr-02-data-access-diff | with-kit | – | – | – | 1.00 | – |
| code-review/cr-03-messaging-diff | baseline | – | – | – | 1.00 | – |
| code-review/cr-03-messaging-diff | with-kit | – | – | – | 1.00 | – |
| efcore/ef-01-required-column | baseline | 3/3 | 3/3 | 3/3 | – | – |
| efcore/ef-01-required-column | with-kit | 3/3 | 3/3 | 3/3 | – | – |
| efcore/ef-02-n-plus-one | baseline | 3/3 | 3/3 | 3/3 | – | – |
| efcore/ef-02-n-plus-one | with-kit | 3/3 | 3/3 | 3/3 | – | – |
| efcore/ef-03-rename-column | baseline | 3/3 | 3/3 | 3/3 | – | – |
| efcore/ef-03-rename-column | with-kit | 3/3 | 3/3 | 3/3 | – | – |
| masstransit/mt-01-publish-cancelled | baseline | 3/3 | 3/3 | 3/3 | – | – |
| masstransit/mt-01-publish-cancelled | with-kit | 3/3 | 3/3 | 3/3 | – | – |
| masstransit/mt-02-cancelled-consumer | baseline | 3/3 | 3/3 | 3/3 | – | – |
| masstransit/mt-02-cancelled-consumer | with-kit | 3/3 | 3/3 | 3/3 | – | – |
| masstransit/mt-03-contract-evolution | baseline | 3/3 | 3/3 | 3/3 | – | – |
| masstransit/mt-03-contract-evolution | with-kit | 3/3 | 3/3 | 3/3 | – | – |

## Hạn chế
- 3 lần/nhánh; dao động model lớn hơn nhiều khác biệt nhỏ.
- Grader rules là regex: có thể bỏ sót cách giải đúng nhưng viết khác, hoặc chấp nhận cách giải sai nhưng khớp mẫu.
- Integration tests (Docker) không chạy trong grader để giữ thời gian; chỉ build + unit + architecture tests.
- Nhánh with-kit tốn thêm token (skills/rules/hooks) — chi phí ghi ở bảng trên.
- masstransit được chạy bù riêng (cùng ngày, cùng model) sau khi lượt chạy đầu dừng vì hết usage; các lần chạy dở đã bị xoá trước khi chạy bù.

## Chạy lại
```bash
node evals/run-ab.mjs --skills <skill,...> --runs 3 --parallel 2 --date <YYYY-MM-DD>
node evals/report.mjs --date <YYYY-MM-DD>
```
