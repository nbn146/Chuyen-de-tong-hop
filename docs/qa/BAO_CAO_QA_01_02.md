# Báo cáo kiểm thử QA-01 và QA-02

- Người thực hiện: Trần An Bình (Test CI/CD)
- Ngày cập nhật: 31/12/2026
- Baseline: nhánh `main`, commit `be84db1`
- Nhánh sửa CI: `feature/QA-02-ci-report`, PR #8

## 1. Tóm tắt

- Backend: 98/98 test đạt trên GitHub Actions.
- Frontend: 67/67 test đạt, build thành công, lint 0 lỗi và 26 cảnh báo.
- CI trên `main` không khởi động được. Đã sửa trong PR #8, cả hai job `backend` và `frontend` đều đạt.
- Đã ghi 4 lỗi thành issue #9 đến #12. Lỗi nặng nhất là khóa ký JWT bị commit lên repo công khai.
- `main` và `develop` chưa có branch protection hoặc ruleset.
- Bộ 200 ca kiểm thử thủ công có 15 ca Fail. Đối chiếu với code hiện tại, 1 ca đã được sửa, 2 ca mới sửa một phần, 3 ca nằm ngoài phạm vi và 9 ca vẫn còn.

## 2. Kết quả chạy baseline (QA-01)

### Môi trường

| Nơi chạy | Hệ điều hành | Phiên bản |
|---|---|---|
| GitHub Actions | `windows-latest` | .NET SDK 10.0.x, Node.js 24.x |
| Máy chạy riêng | Linux | Node.js 22.24.0, npm 10.9.9, không có .NET SDK |

### Backend

Chạy trên GitHub Actions: https://github.com/nbn146/Chuyen-de-tong-hop/actions/runs/52919771808

| Lệnh | Kết quả |
|---|---|
| `dotnet restore backend/ECommerce.slnx` | Đạt |
| `dotnet build backend/ECommerce.slnx --configuration Release --no-restore` | Đạt |
| `dotnet test backend/ECommerce.slnx --configuration Release --no-build --no-restore` | Đạt 98/98, 0 lỗi, 0 bỏ qua |

### Frontend

Số liệu dưới đây lấy từ máy chạy riêng. Các bước tương ứng cũng đạt trên GitHub Actions với Node.js 24.

| Lệnh (trong thư mục `frontend`) | Kết quả |
|---|---|
| `npm ci` | Đạt |
| `npm test` | Đạt 67/67 test, 27/27 file |
| `npm run build` | Đạt |
| `npm run lint` | 0 lỗi, 26 cảnh báo |

## 3. CI và ruleset (QA-02)

### Thay đổi trong `ci.yml`

| Vấn đề ở baseline | Cách sửa |
|---|---|
| Workflow lỗi ngay khi khởi động, không tạo job nào | Bỏ điều kiện `if: hashFiles(...)` ở cấp job `frontend` |
| Không kiểm tra lint | Thêm bước `npm run lint` |
| Không lưu báo cáo test | Lưu artifact `backend-test-report` (TRX) và `frontend-test-report` (JUnit), kể cả khi test lỗi |

### Branch protection và ruleset

Kiểm tra ngày 31/12/2026 qua GitHub API: repo không có ruleset nào, `main` và `develop` đều ở trạng thái không được bảo vệ. Vì vậy hiện vẫn có thể push thẳng hoặc merge khi CI lỗi.

Chủ repo cần cấu hình trong Settings, theo mục 4 của `docs/git-workflow.md`:

- Bắt buộc có Pull Request và ít nhất 1 người duyệt.
- Bắt buộc hai check `backend` và `frontend` đạt.
- Bắt buộc xử lý hết các trao đổi trong PR.
- Chặn force push và xóa nhánh.

### Còn thiếu

- Chưa có job deploy, thuộc QA-03.
- GitHub cảnh báo các action `@v4` đang dùng Node.js 20 đã ngừng hỗ trợ. Chưa gây lỗi, nên nâng phiên bản trong lần sửa CI tiếp theo.

## 4. Danh sách lỗi

Bước tái hiện, expected và actual đầy đủ nằm trong từng issue.

| Mã | Issue | Mức độ | Mô tả | Phụ trách | Trạng thái |
|---|---|---|---|---|---|
| BUG-01 | #9 | Cao | Khóa ký JWT được commit trong `appsettings.json` và `appsettings.Development.json` | Backend | Chưa sửa |
| BUG-02 | #11 | Thấp | `AllowedHosts` là `*`, cần giới hạn trước khi deploy | Backend | Chưa sửa |
| BUG-03 | #10 | Thấp | Frontend có 26 cảnh báo lint | Frontend | Chưa sửa |
| BUG-04 | #12 | Trung bình | CI không khởi động được, thiếu lint và báo cáo test | Test CI/CD | Đã sửa, chờ merge PR #8 |

## 5. Phát hiện thêm khi đọc code

Các mục này được phát hiện bằng cách đọc code, chưa chạy tái hiện. Cần Backend xác nhận trước khi tạo issue.

| Mã | Mức độ | Phát hiện | Vị trí |
|---|---|---|---|
| PH-01 | Cao | Hai yêu cầu trừ kho cùng lúc có thể cùng đọc một số tồn và ghi đè nhau, dẫn đến bán vượt tồn. Ảnh hưởng cả xuất kho và đặt hàng | `ProductCatalog.AdjustStockAsync` |
| PH-02 | Trung bình | Khách vẫn hủy được đơn `CONFIRMED`, trong khi quy tắc BR-05 chỉ cho hủy đơn `PENDING` | `OrderService.CancelOrderAsync` |
| PH-03 | Trung bình | Admin có thể chuyển trạng thái đơn đi lùi, ví dụ từ `SHIPPING` về `PENDING` | `OrderAdministration.UpdateOrderStatusAsync` |
| PH-04 | Thấp | Khách hủy đơn nhưng lịch sử trạng thái không được ghi | `OrderService.CancelOrderAsync` |
| PH-05 | Trung bình | API hủy đơn đã có nhưng giao diện khách hàng chưa có nút hủy | `frontend/src/features/orders` |

## 6. Test plan

### Mức kiểm thử

| Mức | Phạm vi | Cách chạy | Khi nào chạy |
|---|---|---|---|
| Tự động, backend | Đăng nhập, phân quyền, sản phẩm, giỏ hàng, đặt hàng, hủy đơn, kho, ranh giới module | `dotnet test` | Mỗi PR |
| Tự động, frontend | Trang và thành phần giao diện | `npm test` | Mỗi PR |
| Thủ công | 200 ca trong `test_function_qlda.xlsx` | Theo từng bước trong file | Trước mỗi mốc |
| E2E | 8 kịch bản bên dưới | Thủ công trên bản demo | QA-03 |

### Kịch bản E2E cho QA-03

Tất cả đều chưa chạy.

| Mã | Kịch bản | Kết quả mong đợi |
|---|---|---|
| E2E-01 | Đăng ký, đăng nhập, đăng xuất | Tạo được tài khoản; sau khi đăng xuất không vào được trang cá nhân |
| E2E-02 | Tìm, lọc và xem chi tiết sản phẩm | Kết quả khớp điều kiện lọc |
| E2E-03 | Thêm vào giỏ, chọn địa chỉ, đặt hàng COD | Đơn ở trạng thái `PENDING`, kho giảm đúng số lượng, giỏ trống |
| E2E-04 | Đặt hàng QR và xác nhận ở trang ngân hàng thử | Thanh toán chuyển từ `PENDING` sang `PAID` |
| E2E-05 | Hủy đơn `PENDING`, sau đó hủy lại lần nữa | Đơn thành `CANCELLED`, kho chỉ hoàn một lần, lần hủy sau bị từ chối |
| E2E-06 | Admin chuyển đơn đến `COMPLETED` | Lịch sử được ghi, doanh thu trong báo cáo tăng đúng |
| E2E-07 | Khách mở trang Admin hoặc đơn của người khác | Bị từ chối, không lộ dữ liệu |
| E2E-08 | Hai người cùng đặt sản phẩm cuối cùng | Chỉ một đơn thành công, kho không âm |

### Tiêu chí đạt

- CI đạt cả hai job.
- 8 kịch bản E2E đạt.
- Không còn lỗi mức Cao chưa xử lý.

## 7. Rà soát bộ ca kiểm thử thủ công

File `test_function_qlda.xlsx` được cập nhật lần cuối ngày 08/10/2026: 185 ca Pass, 15 ca Fail. Tôi đối chiếu 15 ca Fail với code hiện tại, chưa chạy lại trên giao diện.

| Ca | Nội dung | Hiện trạng theo code |
|---|---|---|
| TK048 | Hai phiên xuất kho cùng lúc | Còn lỗi, xem PH-01 |
| DK073 | Đăng ký với số điện thoại có chữ | Còn lỗi |
| TT025 | Địa chỉ giao hàng có số điện thoại chứa chữ | Còn lỗi |
| TT054 | Thiếu phường/xã | Còn lỗi, cần Team leader chốt có bắt buộc hay không |
| SP201 | Trùng SKU nhưng không báo rõ trường sai | Còn lỗi |
| KH025 | Lọc giá thấp nhất lớn hơn giá cao nhất | Còn lỗi |
| KH048 | Tìm sản phẩm có khoảng trắng đầu/cuối | Còn lỗi khi nhập ở ô tìm trong trang sản phẩm |
| ND017 | Tìm người dùng có khoảng trắng đầu/cuối | Còn lỗi |
| ND029 | Khóa tài khoản | Còn thiếu chức năng |
| LS005 | Hủy đơn `PENDING` | Sửa một phần, xem PH-04 và PH-05 |
| LS007 | Không cho hủy đơn `SHIPPING`, `COMPLETED` | API đã chặn nhưng chưa có test tự động; xem thêm PH-02 |
| LS008 | Không hủy lại đơn đã hủy | Đã sửa, có test tự động |
| TTCK004, TTCK005, TTCK006 | Đối soát chuyển khoản | Ngoài phạm vi: nhóm chỉ dùng QR mô phỏng |

Lưu ý: 50 trong 185 ca Pass ghi "Kết quả mô phỏng" ở cột Actual Result. Các ca này cần chạy thật trước khi dùng làm bằng chứng nghiệm thu.

## 8. Việc tiếp theo

| Việc | Phụ trách |
|---|---|
| Review và merge PR #8 | Team leader hoặc Backend |
| Bật branch protection cho `main` và `develop` | Chủ repo |
| Thay khóa JWT (issue #9) | Backend |
| Xác nhận PH-01 đến PH-05 | Backend và Frontend |
| Chạy lại 15 ca Fail và 50 ca mô phỏng | Test CI/CD |
| QA-03: chạy E2E, deploy demo, hướng dẫn rollback | Test CI/CD, sau khi FE-02, FE-03, BE-03, AI-02 hoàn tất |
