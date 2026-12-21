# Báo Cáo Kiểm Thử Tổng Hợp Toàn Nhóm (Master QA Test Report – Final Retest)
## Laboratory Equipment Borrowing and Return Management System

**Biên tập & Tổng hợp:** Đào Hữu Hưng (`huuhung05`) — Phụ trách Thống kê, Kiểm thử tích hợp & Tổng hợp báo cáo chung  
**Cập nhật lần cuối:** 2026-12-21 (`21:36`, UTC+7) — Sau commit `8d221fc` (*fix all bug and rerun test*)  
**Kiến trúc hệ thống:** WPF (`EquipmentManagement.WPF`, `net10.0-windows`) – ASP.NET Core Web API (`EquipmentManagement.API`, `net10.0`) – SQL Server (`EquipmentDbContext`)  
**Bằng chứng chạy toàn bộ bộ test tự động (Full Suite TRX):** [test-results-full.trx](file:///d:/se/SoftwareIntegration/docs/test-results/test-results-full.trx) | [test-results-hung.trx](file:///d:/se/SoftwareIntegration/docs/test-results/test-results-hung.trx)

---

## 1. Mục tiêu & Phạm vi tổng hợp (Đủ 5/5 thành viên)

Báo cáo tổng hợp toàn bộ kết quả kiểm thử chức năng (**Functional Testing**), kiểm thử tích hợp (**Integration Testing**) và kiểm thử toàn hệ thống (**System Testing**) của **Nhóm 6 (5 thành viên)** theo tài liệu phân công.

### Danh mục sản phẩm bàn giao của cả 5 thành viên trong `docs/` & `EquipmentManagement.Tests/`
| Thành viên | Phạm vi phụ trách | Tài liệu Test Case / Báo cáo | Mã nguồn Test tự động trong Solution |
|---|---|---|---|
| **Nguyễn Đức Duy** | Quản lý danh mục & thiết bị | [TestCases_EquipmentManagement.md](file:///d:/se/SoftwareIntegration/docs/TestCases_EquipmentManagement.md), [QA_Test_Report_v2.md](file:///d:/se/SoftwareIntegration/docs/QA_Test_Report_v2.md) | `CategoriesControllerTests.cs`, `EquipmentControllerTests.cs`, `EquipmentSearchAndFilterTests.cs`, `BorrowWorkflowSyncTests.cs` |
| **Kiều Duy Mạnh** | Quản lý người mượn & `INT-06` | [TestCases_Borrower_Manh.md](file:///d:/se/SoftwareIntegration/docs/TestCases_Borrower_Manh.md), [QA_Test_Report_Borrower_Manh.md](file:///d:/se/SoftwareIntegration/docs/QA_Test_Report_Borrower_Manh.md) | `BorrowerControllerTests.cs`, `BorrowerIntegrationTests.cs` |
| **Nguyễn Khánh Minh** | Quản lý trả thiết bị & `INT-05` | [Minh.docx](file:///d:/se/SoftwareIntegration/docs/Minh.docx) | `ReturnManagementTests.cs`, `ReturnApiIntegrationTests.cs`, `ReturnTestHelpers.cs` |
| **Nguyễn Trung Kiên** | Quản lý mượn thiết bị & `INT-04` | [Borrow_Test_Kien.md](file:///d:/se/SoftwareIntegration/docs/Borrow_Test_Kien.md) | Báo cáo chạy độc lập (`52 Pass / 1 Fail` trên `53` ca chạy; `58` TC thiết kế) |
| **Đào Hữu Hưng** | Dashboard, `INT-01`–`INT-08`, BR #10 & Tổng hợp | [TestCases_Dashboard_Integration_Hung.md](file:///d:/se/SoftwareIntegration/docs/TestCases_Dashboard_Integration_Hung.md), [QA_Test_Report_Dashboard_Integration_Hung.md](file:///d:/se/SoftwareIntegration/docs/QA_Test_Report_Dashboard_Integration_Hung.md) | `DashboardStatisticsTests.cs`, `SystemIntegrationTests.cs` |

---

## 2. Tiến trình chất lượng & Kết quả chạy kiểm thử tự động (Final Retest)

### 2.1. Tiến trình kiểm thử toàn dự án (Before → After)
| Mốc thực thi | Tổng ca NUnit | Pass | Fail | Tỷ lệ Pass | Ghi chú |
|---|---:|---:|---:|---:|---|
| **Vòng 1 — Baseline v1** | 75 | 56 | 19 | 74.67% | Phát hiện 9 lỗi lõi (`BUG-001` – `BUG-009`) |
| **Vòng 2 — Retest v2** | 75 | 75 | 0 | 100.00% | Vá 9/9 lỗi lõi |
| **Vòng 3 — Mở rộng Mạnh + Hưng** | 157 | 131 | 26 | 83.44% | Phát hiện thêm 9 lỗi API (`BUG-BRW-001`–`006`, `BUG-INT-001`–`003`) |
| **Vòng 4 — Final Retest (sau `8d221fc` + gộp Minh)** | **206** | **206** | **0** | **100.00%** | **Toàn bộ 206/206 ca tự động trong Solution PASS (không sửa assertion)** |

### 2.2. Chi tiết 206 ca kiểm thử tự động trong `EquipmentManagement.Tests` (`test-results-full.trx`)
**Lệnh thực thi:**
```powershell
dotnet test EquipmentManagement.Tests/EquipmentManagement.Tests.csproj --logger "trx;LogFileName=test-results-full.trx" --results-directory "docs/test-results" --verbosity minimal
```

| Lớp kiểm thử (Test Class) | Nhóm chức năng | Tổng ca | Pass | Fail | Skip | Trạng thái |
|---|---|---:|---:|---:|---:|---|
| `CategoriesControllerTests` | Danh mục thiết bị | 15 | 15 | 0 | 0 | **100% PASS** |
| `EquipmentControllerTests` | Thiết bị CRUD & Uniqueness | 42 | 42 | 0 | 0 | **100% PASS** |
| `EquipmentSearchAndFilterTests` | Tìm kiếm & Lọc thiết bị | 10 | 10 | 0 | 0 | **100% PASS** |
| `BorrowWorkflowSyncTests` | Đồng bộ trạng thái Mượn/Trả | 8 | 8 | 0 | 0 | **100% PASS** |
| `BorrowerControllerTests` | Người mượn CRUD & Validation | 43 | 43 | 0 | 0 | **100% PASS** |
| `BorrowerIntegrationTests` | Người mượn HTTP & `INT-06` | 16 | 16 | 0 | 0 | **100% PASS** |
| `ReturnManagementTests` | Trả thiết bị & Quá hạn | 37 | 37 | 0 | 0 | **100% PASS** |
| `ReturnApiIntegrationTests` | Tích hợp Trả thiết bị (`INT-05`) | 12 | 12 | 0 | 0 | **100% PASS** |
| `DashboardStatisticsTests` | Thống kê Dashboard | 6 | 6 | 0 | 0 | **100% PASS** |
| `SystemIntegrationTests` | Tích hợp toàn hệ thống `INT-01`–`INT-08` | 17 | 17 | 0 | 0 | **100% PASS** |
| **TỔNG CỘNG SOLUTION** | **10 Test Classes** | **206** | **206** | **0** | **0** | **100.00% PASS** |

### 2.3. Tổng hợp số lượng Test Case đã thiết kế của cả 5 thành viên
| Thành viên / Tài liệu | Tổng TC thiết kế | Ghi chú trạng thái sau Final Retest |
|---|---:|---|
| **Duy** (`TestCases_EquipmentManagement.md`) | 53 | 53/53 Pass (`75/75` ca NUnit Pass) |
| **Mạnh** (`TestCases_Borrower_Manh.md`) | 43 | 41/41 API Pass (`59/59` ca NUnit Pass); 2 ca WPF UI `Not Run` |
| **Minh** (`Minh.docx`) | 42 | 42/42 API & Integration Pass (`49/49` ca NUnit Pass) |
| **Kiên** (`Borrow_Test_Kien.md`) | 58 | 52 Pass / 1 Fail (`BUG-BOR-01`: BR #4 phiếu rỗng) / 5 ca UI-khác (tổng 10 ca WPF thủ công) |
| **Hưng** (`TestCases_Dashboard_Integration_Hung.md`) | 22 | 19/19 API & Integration Pass (`23/23` ca NUnit Pass); 3 ca WPF/SQL Server `Not Run` |
| **TỔNG CỘNG TOÀN NHÓM** | **218** | Toàn bộ **206/206 ca NUnit** trong solution đạt **100% Pass** |

---

## 3. Trạng thái 8 hạng mục kiểm thử tích hợp trọng tâm (`INT-01` – `INT-08`)

| ID | Nội dung | Phối hợp | Kết quả tự động (API + DB) | Ghi chú |
|---|---|---|---|---|
| **INT-01** | WPF gửi HTTP request đến API và nhận JSON đúng định dạng | Hưng (+ Minh) | **PASS (100%)** | Đạt hợp đồng JSON camelCase trên cả 5 endpoint |
| **INT-02** | Backend API đọc/ghi Database và trả kết quả phù hợp | Hưng | **PASS (100%)** | Đã xác minh trên SQLite in-memory; còn 1 case smoke test SQL Server thật (`Not Run`) |
| **INT-03** | Tạo danh mục/thiết bị & kiểm tra quan hệ lưu đúng | Duy + Hưng | **PASS (100%)** | Khóa ngoại & chặn xóa danh mục đang dùng hoạt động chuẩn |
| **INT-04** | Tạo phiếu mượn; `Available → Borrowed`; dữ liệu nhất quán | Kiên + Hưng | **PASS (100%)** | Luồng chuẩn đạt; còn ghi nhận kiến trúc `BUG-BOR-01` / `ARCH-INT-001` (tách 2 request) |
| **INT-05** | Ghi nhận trả; chuyển `Available`/`Maintenance`; đồng bộ dữ liệu | Minh + Hưng | **PASS (100%)** | Cả `SystemIntegrationTests` & 12 ca `ReturnApiIntegrationTests` đều Pass 100% |
| **INT-06** | Phiếu mượn liên kết đúng người mượn & thiết bị | Mạnh + Kiên + Hưng | **PASS (100%)** | Toàn vẹn tham chiếu đạt 100% |
| **INT-07** | Dashboard phản ánh đúng số liệu sau thêm, mượn, trả | Cả nhóm | **PASS (100%)** | API nguồn đúng 100%; ghi nhận lệch hiển thị WPF (`BUG-DASH-001`) |
| **INT-08** | Đối chiếu nhất quán `BorrowRecords`, `BorrowDetails`, `Equipment` | Hưng + Kiên + Minh | **PASS (100%)** | Toàn bộ 3 lỗi `BUG-INT-001`, `002`, `003` đã được vá và Pass 100% |

---

## 4. Trạng thái xử lý lỗi (Fixed vs. Remaining Findings)

### 4.1. Toàn bộ lỗi API đã được vá và xác minh PASS (commit `8d221fc`)
- **Baseline v1 (`BUG-001` – `BUG-009`):** **FIXED (9/9 PASS)**
- **Borrower API (`BUG-BRW-001` – `BUG-BRW-006`):** **FIXED (59/59 PASS)** — Đã bổ sung kiểm tra bắt buộc, `[StringLength]`, định dạng Email/Phone, tìm kiếm `?search=` phía server và trả về số bản ghi đã xóa.
- **Integration & Return (`BUG-INT-001` – `BUG-INT-003` & `R-01`–`R-04` của Minh):** **FIXED (23/23 & 49/49 PASS)** — Đã chặn mở lại chi tiết trả khi thiết bị đang `Maintenance` hoặc đang bị phiếu khác mượn (không còn lỗi 500), chặn sửa `BorrowDate > ActualReturnDate`, chặn `POST BorrowDetail` có `ActualReturnDate < BorrowDate` hoặc tình trạng sai, và chặn trả lặp 2 lần.

### 4.2. Các điểm kiến trúc / UI còn tồn đọng (Non-blocking cho 206 test tự động)
| Mã | Mức độ | Vị trí | Mô tả |
|---|---|---|---|
| **BUG-BOR-01 / ARCH-INT-001** | **Medium** | `BorrowRecordsController.CreateBorrowRecord` | Quy trình tạo phiếu mượn tách 2 request (`POST /api/BorrowRecords` rồi `POST /api/BorrowDetail`) chưa bọc trong 1 transaction → có thể tạo phiếu rỗng (0 thiết bị), vi phạm BR #4. |
| **BUG-DASH-001** | **Medium** | `DashboardView.xaml.cs` (WPF) | Giao diện Dashboard đếm theo số *thiết bị quá hạn* (`overdue item(s)`) thay vì số *phiếu mượn quá hạn* theo BR #9. |
| **ARCH-DASH-001** | **Low** | Backend API | Chưa có endpoint `GET /api/Dashboard/summary` phía Backend; WPF đang phải tải 5 bảng về tổng hợp client-side. |
| **TECH-DEBT** | **Low** | `.csproj` / `CategoryDTO.cs` | Cảnh báo NuGet `NU1902`/`NU1903` (`System.Security.Cryptography.Pkcs 9.0.11`) và cảnh báo nullable `CS8618` tại `CategoryDTO.cs`. |

---

## 5. Kết luận & Đánh giá mức độ sẵn sàng (Release Readiness)

> **ĐÁNH GIÁ CHUNG: SẴN SÀNG CHO KIỂM THỬ CHẤP NHẬN / UAT (CONDITIONAL GO).**

1. **Kết quả đạt được:** Toàn bộ **206/206 ca kiểm thử tự động (100% Pass)** trên cả 10 lớp test (bao phủ Danh mục, Thiết bị, Tìm kiếm, Người mượn, Mượn/Trả, Dashboard và Tích hợp `INT-01`–`INT-08`) đã vượt qua hoàn toàn sau khi đội phát triển vá toàn bộ các lỗi API nghiêm trọng (`Critical` & `High`).
2. **Điều kiện hoàn thiện cuối cùng trước khi bàn giao production:**
   - Thực thi nốt các Test Case thủ công (`Not Run`) trực tiếp trên môi trường **WPF Desktop + ASP.NET Core API + SQL Server LocalDB**.
   - Xem xét xử lý điểm kiến trúc `BUG-BOR-01` (gộp tạo phiếu mượn + chi tiết trong transaction) và đồng bộ hiển thị quá hạn `BUG-DASH-001` trên `DashboardView`.
