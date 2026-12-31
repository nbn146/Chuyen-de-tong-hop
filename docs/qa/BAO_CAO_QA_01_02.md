# Báo cáo kiểm thử baseline và CI — QA-01, QA-02

Người thực hiện: Trần An Bình (Test CI/CD)
Repo: nbn146/Chuyen-de-tong-hop, nhánh `main`, commit `be84db1`
Phạm vi: QA-01 (chạy baseline, test plan, bug list) và QA-02 (kiểm tra workflow CI kế thừa). QA-03 phụ thuộc FE-02, FE-03, BE-03, AI-02 nên chưa thực hiện.

## 1. Môi trường chạy

| Thành phần | Yêu cầu dự án | Môi trường thực tế |
|---|---|---|
| Node.js | 24.x (`engines`, CI) | 22.24.0 (không có Node 24 trên máy chạy) |
| npm | — | 10.9.9 |
| .NET SDK | 10.0.x (CI) | Không cài được (không tải được từ dot.net, apt không có gói) |

## 2. Kết quả chạy baseline

### Frontend (`frontend/`)

| Lệnh | Kết quả |
|---|---|
| `npm ci` | Thành công |
| `npm test` | Đạt: 27/27 file, 67/67 test |
| `npm run build` (tsc -b + vite build) | Đạt, không lỗi |
| `npm run lint` (oxlint) | Exit 0, 0 lỗi, 26 cảnh báo (chủ yếu `react-hooks/exhaustive-deps` và `set-state-in-effect`) |

Lưu ý: workflow CI không chạy lint, nên 26 cảnh báo không làm PR bị đỏ.

### Backend (`backend/`)

Chưa chạy được `dotnet restore/build/test` trên máy này. Đây là việc cần làm trên máy có .NET 10 SDK hoặc trên GitHub Actions. Dự án có 24 file test `.cs` trong `backend/tests/ECommerce.Api.Tests/`, bao gồm auth, cart, checkout, order, admin, profile, address, product search, và các test kiểm tra ranh giới module.

## 3. Đánh giá workflow CI (QA-02)

File: `.github/workflows/ci.yml`

Đã có:
- Trigger: PR vào `main`, `develop`, `Dquang_backend`; push vào `develop`, `Dquang_backend`.
- Job `backend` (windows-latest, .NET 10): restore → build → test trên `backend/ECommerce.slnx`.
- Job `frontend` (windows-latest, Node 24): `npm ci` → `npm test` → `npm run build`.

Còn thiếu hoặc cần xử lý:
- (Đã sửa trong nhánh này) Thêm bước lint cho frontend.
- Chưa có job deploy/CD (thuộc QA-03).
- (Đã sửa trong nhánh này) Thêm upload test report: `backend-test-report` (.trx) và `frontend-test-report` (JUnit XML).
- (Đã sửa trong nhánh này) Xóa điều kiện `if: hashFiles(...)` ở cấp job frontend: điều kiện này làm workflow không khởi động được job nào.
- Ruleset/branch protection: không xác minh được từ đây. Cần kiểm tra trong Settings → Rules của repo; không coi là đã bật chỉ vì có workflow.
- Workflow chạy trên `windows-latest`, nên các lệnh shell phải tương thích Windows (repo đã làm vậy).

Thay đổi trong nhánh `feature/QA-02-ci-report`: thêm bước `npm run lint`, xuất JUnit cho Vitest, xuất TRX cho `dotnet test`, upload cả hai báo cáo dưới dạng artifact (chạy cả khi test lỗi), và bỏ điều kiện `hashFiles` ở job frontend. Đã kiểm tra: file YAML hợp lệ; lệnh Vitest với JUnit chạy được (67/67 test đạt).

## 4. Test plan tóm tắt

| Nhóm | Nội dung | Cách chạy | Trạng thái |
|---|---|---|---|
| Unit/integration backend | Auth, cart, checkout, order, admin, profile, address, product search | `dotnet test backend/ECommerce.slnx` | Chưa chạy được ở máy này |
| Unit frontend | 27 file test | `npm test` | Đạt 67/67 |
| Build | TypeScript + Vite | `npm run build` | Đạt |
| Lint | oxlint | `npm run lint` | Đạt (0 lỗi, 26 cảnh báo) |
| Bảo mật | Khóa JWT, phân quyền, IDOR | Rà soát cấu hình và code | Phát hiện BUG-01 |
| E2E (sau M2/M3) | Đăng nhập → mua COD → lịch sử → hủy → admin cập nhật đơn | Thủ công hoặc Playwright | Chưa làm (QA-03) |

## 5. Bug list

### BUG-01 — Khóa ký JWT nằm trong file cấu hình được commit (Mức: Cao)
- Vị trí: `backend/src/ECommerce.Api/appsettings.json` và `appsettings.Development.json`, mục `Jwt:Key`.
- Mô tả: Khóa ký JWT được ghi cứng trong repo công khai. Bất kỳ ai đọc repo đều có thể tự ký token hợp lệ với quyền tùy ý, kể cả quyền Admin nếu claim `role` được tin cậy.
- Mong đợi: Khóa chỉ lấy từ biến môi trường hoặc User Secrets; file trong repo chỉ có giá trị giữ chỗ hoặc để trống.
- Thực tế: Giá trị thật có trong cả hai file (không ghi lại giá trị trong báo cáo này).
- Cách tái hiện: Mở `appsettings.json` trên GitHub, mục `Jwt`.
- Đề xuất: Xoay khóa mới, chuyển sang User Secrets/biến môi trường, thêm `appsettings.Local.json` vào `.gitignore` (đã có), và kiểm tra lịch sử git vì khóa cũ vẫn còn trong commit cũ.
- Gán cho: Backend (Đăng Quang), theo quy định "lỗi gán lại cho chủ phần mã nguồn".

### BUG-02 — Cấu hình CORS và host mở rộng (Mức: Thấp)
- Vị trí: `appsettings.json`, `"AllowedHosts": "*"`.
- Mô tả: Chấp nhận mọi Host header. Không nghiêm trọng trong môi trường demo nhưng nên giới hạn khi deploy.
- Gán cho: Backend.

### BUG-03 — 26 cảnh báo lint trên frontend (Mức: Thấp)
- Vị trí: `CartContext.tsx`, các trang Admin (`ProductManagementPage`, `OrderManagementPage`, `InventoryManagementPage`, `CategoryManagementPage`, `AdminDashboardPage`, `UserManagementPage`), `ProductListPage.tsx`.
- Mô tả: Nhiều `useEffect` thiếu dependency và gọi `setState` đồng bộ trong effect, có thể gây render thừa hoặc dữ liệu cũ.
- Mong đợi: Lint sạch hoặc có lý do rõ cho từng cảnh báo.
- Gán cho: Frontend (Anh Quang).

### BUG-04 — CI chưa chạy lint và chưa lưu test report (Mức: Thấp, thuộc QA-02)
- Vị trí: `.github/workflows/ci.yml`.
- Mô tả: Không có bước lint; không có artifact test report.
- Gán cho: Test CI/CD (Bình) — đã xử lý trong PR QA-02.

### Chưa xác minh
- Kết quả 67 test frontend đạt nhưng backend chưa chạy được ở môi trường này, nên chưa có kết luận về chất lượng backend.
- Ruleset GitHub chưa kiểm tra.

## 6. Việc tiếp theo
1. Chạy `dotnet test` trên máy có .NET 10 SDK (hoặc để GitHub Actions chạy khi mở PR), lưu kết quả vào mục 2.
2. Tạo issue cho BUG-01 đến BUG-04 trên GitHub và gán người theo bảng trên.
3. Kiểm tra Ruleset trên GitHub (Settings → Rules) và ghi kết quả vào báo cáo tuần `docs/tien-do/`.
