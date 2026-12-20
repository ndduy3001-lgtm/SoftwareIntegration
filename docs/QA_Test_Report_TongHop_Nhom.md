# Báo Cáo Kiểm Thử Tổng Hợp Toàn Nhóm (Master QA Test Report)
## Laboratory Equipment Borrowing and Return Management System

**Biên tập & Tổng hợp:** Hưng (Phụ trách Thống kê, Kiểm thử tích hợp & Tổng hợp báo cáo chung)  
**Cập nhật lần cuối:** 2026-12-20 (`21:34:25`, UTC+7)  
**Kiến trúc hệ thống:** WPF (`EquipmentManagement.WPF`) – ASP.NET Core Web API (`EquipmentManagement.API`) – SQL Server (`EquipmentDbContext`)  
**Bằng chứng chạy toàn bộ bộ test tự động (Full Suite TRX):** [test-results-full.trx](file:///d:/se/SoftwareIntegration/docs/test-results/test-results-full.trx)

---

## 1. Mục tiêu & Phạm vi tổng hợp

Báo cáo tổng hợp toàn bộ kết quả kiểm thử chức năng (**Functional Testing**), kiểm thử tích hợp (**Integration Testing**) và kiểm thử toàn hệ thống (**System Testing**) của nhóm 5 thành viên theo tài liệu phân công [Phan_chia_Test_cho_cac_thanh_vien.docx](file:///d:/se/Phan_chia_Test_cho_cac_thanh_vien.docx).

### Danh mục tài liệu thành phần đã tổng hợp
| Thành viên | Phạm vi phụ trách | Tài liệu Test Case | Báo cáo thành phần | Mã nguồn Test tự động |
|---|---|---|---|---|
| **Duy** | Quản lý danh mục & thiết bị | [TestCases_EquipmentManagement.md](file:///d:/se/SoftwareIntegration/docs/TestCases_EquipmentManagement.md) | [QA_Test_Report_v2.md](file:///d:/se/SoftwareIntegration/docs/QA_Test_Report_v2.md) | `CategoriesControllerTests.cs`, `EquipmentControllerTests.cs`, `EquipmentSearchAndFilterTests.cs` |
| **Mạnh** | Quản lý người mượn & `INT-06` | [TestCases_Borrower_Manh.md](file:///d:/se/SoftwareIntegration/docs/TestCases_Borrower_Manh.md) | [QA_Test_Report_Borrower_Manh.md](file:///d:/se/SoftwareIntegration/docs/QA_Test_Report_Borrower_Manh.md) | `BorrowerControllerTests.cs`, `BorrowerIntegrationTests.cs` |
| **Hưng** | Dashboard, `INT-01`–`INT-08`, BR #10 & Tổng hợp | [TestCases_Dashboard_Integration_Hung.md](file:///d:/se/SoftwareIntegration/docs/TestCases_Dashboard_Integration_Hung.md) | [QA_Test_Report_Dashboard_Integration_Hung.md](file:///d:/se/SoftwareIntegration/docs/QA_Test_Report_Dashboard_Integration_Hung.md) | `DashboardStatisticsTests.cs`, `SystemIntegrationTests.cs` |
| **Kiên** | Quản lý mượn thiết bị | *(Đang chờ nộp riêng; phần lõi đã được phủ qua `BorrowWorkflowSyncTests.cs` & `INT-04`)* | *(Chưa có báo cáo riêng trong `docs/`)* | `BorrowWorkflowSyncTests.cs` (một phần) |
| **Minh** | Quản lý trả thiết bị | *(Đang chờ nộp riêng; phần lõi đã được phủ qua `BorrowWorkflowSyncTests.cs` & `INT-05`)* | *(Chưa có báo cáo riêng trong `docs/`)* | `BorrowWorkflowSyncTests.cs` (một phần) |

---

## 2. Tổng hợp kết quả kiểm thử toàn hệ thống

### 2.1. Kết quả chạy toàn bộ bộ kiểm thử tự động NUnit (`test-results-full.trx`)
**Lệnh thực thi:**
```powershell
dotnet test EquipmentManagement.Tests/EquipmentManagement.Tests.csproj --logger "trx;LogFileName=test-results-full.trx" --results-directory "docs/test-results" --verbosity minimal
```

| Nhóm Test Suite | Số file test | Tổng ca NUnit | Pass | Fail | Skip | Tỷ lệ Pass | Trạng thái |
|---|---:|---:|---:|---:|---:|---:|---|
| **Baseline / Duy** (`Categories`, `Equipment`, `Search/Filter`, `BorrowWorkflowSync`) | 4 | 75 | 75 | 0 | 0 | **100.00%** | Đã vá 9/9 lỗi v1 → Đạt |
| **Mạnh** (`BorrowerController`, `BorrowerIntegration` + `INT-06`) | 2 | 59 | 37 | 22 | 0 | 62.71% | Còn **6 lỗi mở** (`BUG-BRW-001`–`006`) |
| **Hưng** (`DashboardStatistics`, `SystemIntegration` `INT-01`–`INT-08`) | 2 | 23 | 19 | 4 | 0 | 82.61% | Còn **3 lỗi mở** (`BUG-INT-001`–`003`) |
| **TỔNG CỘNG TOÀN BỘ SUITE** | **8** | **157** | **131** | **26** | **0** | **83.44%** | **26 ca Fail / 9 lỗi API mở** |

### 2.2. Tổng hợp số lượng Test Case theo tài liệu đã nộp trong `docs/`
| Bộ Test Case | Tổng TC | Pass | Fail | Blocked | Not Run |
|---|---:|---:|---:|---:|---:|
| Danh mục, Thiết bị, Tìm kiếm & Đồng bộ cơ bản (`TestCases_EquipmentManagement.md`) | 48 | 48 | 0 | 0 | 0 |
| Quản lý Người mượn & `INT-06` (`TestCases_Borrower_Manh.md`) | 43 | 30 | 11 | 0 | 2 |
| Dashboard & Kiểm thử tích hợp `INT-01`–`INT-08` (`TestCases_Dashboard_Integration_Hung.md`) | 22 | 15 | 4 | 0 | 3 |
| **Tổng cộng đã lập & đối chiếu** | **113** | **93** | **15** | **0** | **5** |

*(5 Test Case `Not Run` đều là các ca kiểm thử thủ công giao diện desktop WPF và smoke test trực tiếp SQL Server LocalDB — được ghi nhận trung thực theo mục 9 tài liệu phân công.)*

---

## 3. Ma trận kiểm thử tích hợp (`INT-01` – `INT-08`) & 10 Business Rules

### 3.1. Trạng thái 8 hạng mục kiểm thử tích hợp trọng tâm
| ID | Nội dung | Phối hợp | Kết quả tự động (API + DB) | Kết quả WPF / SQL Server | Đánh giá |
|---|---|---|---|---|---|
| **INT-01** | WPF gửi HTTP request đến API và nhận JSON đúng định dạng | Hưng | **Pass** (6/6 ca) | Not Run (UI) | Hợp đồng JSON/HTTP đạt chuẩn |
| **INT-02** | Backend API đọc/ghi Database và trả kết quả phù hợp | Hưng | **Pass** (1/1 ca) | Not Run (SQL Server) | Đọc/ghi 5 bảng nhất quán trên SQLite |
| **INT-03** | Tạo danh mục/thiết bị & kiểm tra quan hệ lưu đúng | Duy + Hưng | **Pass** | — | Đạt 100% |
| **INT-04** | Tạo phiếu mượn; `Available → Borrowed`; dữ liệu nhất quán | Kiên + Hưng | **Pass** | — | Luồng chuẩn đạt; ghi nhận thiếu transaction (`ARCH-INT-001`) |
| **INT-05** | Ghi nhận trả; chuyển `Available`/`Maintenance`; đồng bộ dữ liệu | Minh + Hưng | **Pass** | — | Luồng trả chuẩn đạt 100% |
| **INT-06** | Phiếu mượn liên kết đúng người mượn & thiết bị | Mạnh + Kiên + Hưng | **Pass** (7/7 ca) | — | Đạt 100% |
| **INT-07** | Dashboard phản ánh đúng số liệu sau thêm, mượn, trả | Hưng + Duy + Kiên + Minh | **Pass** (7/7 ca) | Not Run (UI) | API nguồn đúng; ghi nhận chênh lệch đếm item vs phiếu trên WPF (`BUG-DASH-001`) |
| **INT-08** | Đối chiếu nhất quán `BorrowRecords`, `BorrowDetails`, `Equipment` | Hưng + Kiên + Minh | **Fail** (1 Pass / 4 Fail) | — | Phát hiện **3 lỗi API mở** (`BUG-INT-001`, `002`, `003`) |

---

## 4. Danh sách tổng hợp toàn bộ lỗi mở (Open Defects)

*(Lưu ý: 9 lỗi ở vòng Baseline v1 `BUG-001` – `BUG-009` đã được dev vá và xác nhận **FIXED/PASS 100%** ở báo cáo `QA_Test_Report_v2.md`.)*

### 4.1. 9 lỗi Backend API mở (xác nhận bằng 26 ca NUnit Fail)
| Mã lỗi | Mức độ | Module / Tệp nguồn | Mô tả tóm tắt | Số ca NUnit Fail | Người phát hiện |
|---|---|---|---|---:|---|
| **BUG-INT-001** | **Critical** | `BorrowDetailController.cs` (`EditBorrowDetail`) | Mở lại `BorrowDetail` đã trả (`ActualReturnDate = null`) ghi đè `Maintenance → Borrowed` hoặc gây **HTTP 500** (`DbUpdateException` unique index) khi thiết bị đang bị phiếu khác mượn | 2 | Hưng |
| **BUG-BRW-001** | **High** | `BorrowerController.cs` (`Create/Edit`) | Cho phép lưu `Email`, `Phone`, `Department` rỗng/khoảng trắng dù DB & WPF bắt buộc | 9 | Mạnh |
| **BUG-BRW-004** | **High** | `BorrowerDTO.cs` | Thiếu `[StringLength]` khớp schema DB (`100/150/20/100`), gây nguy cơ lỗi `500` truncation trên SQL Server | 4 | Mạnh |
| **BUG-BRW-005** | **High** | `BorrowerController.cs` (`GetBorrowers`) | Chưa hỗ trợ tham số tìm kiếm server-side `?search=` | 3 | Mạnh |
| **BUG-INT-002** | **High** | `BorrowRecordsController.cs` (`EditBorrowRecord`) | Cho phép sửa `BorrowDate` lớn hơn `ActualReturnDate` của `BorrowDetail` đã trả | 1 | Hưng |
| **BUG-BRW-002** | **Medium** | `BorrowerDTO.cs` / `BorrowerController.cs` | Chưa kiểm tra định dạng Email hợp lệ | 3 | Mạnh |
| **BUG-BRW-003** | **Medium** | `BorrowerDTO.cs` / `BorrowerController.cs` | Chưa kiểm tra định dạng số điện thoại hợp lệ | 2 | Mạnh |
| **BUG-INT-003** | **Medium** | `BorrowDetailController.cs` (`CreateBorrowDetail`) | Chưa kiểm tra `ActualReturnDate >= BorrowRecord.BorrowDate` khi tạo mới `BorrowDetail` | 1 | Hưng |
| **BUG-BRW-006** | **Low** | `BorrowerController.cs` (`DeleteBorrower`) | Trả `Ok()` không kèm số bản ghi đã xóa khi xóa ID không tồn tại (thiếu nhất quán với các controller khác) | 1 | Mạnh |

### 4.2. Phát hiện giao diện, kiến trúc & nợ kỹ thuật
1. **`BUG-DASH-001` (Medium – WPF `DashboardView.xaml.cs`):** Đếm số thiết bị quá hạn (`overdue item(s)`) thay vì số phiếu mượn quá hạn theo Business Rule #9.
2. **`ARCH-INT-001` (Medium – API Architecture):** Tạo phiếu mượn và chi tiết mượn tách 2 request không có transaction, có thể để lại `BorrowRecord` rỗng (0 thiết bị) khi tạo `BorrowDetail` thất bại.
3. **Cảnh báo build / bảo mật:** `NU1902`/`NU1903` từ `System.Security.Cryptography.Pkcs 9.0.11`, cảnh báo `CS8618` ở `CategoryDTO.cs`, và gói `NUnit 5.0.0` còn tham chiếu thừa trong `EquipmentManagement.API.csproj`.

---

## 5. Kết luận & Đánh giá mức độ sẵn sàng (Release Readiness)

> **ĐÁNH GIÁ CHUNG: CHƯA SẴN SÀNG PHÁT HÀNH (NO-GO — CẦN VÁ 1 LỖI CRITICAL & 4 LỖI HIGH).**

1. **Những phần đã ổn định:** Quản lý Danh mục & Thiết bị (`75/75 Pass`), Dashboard API aggregation (`6/6 Pass`), và các luồng tích hợp chính `INT-01` – `INT-07` (`100% Pass`).
2. **Điều kiện để đạt GO:**
   - Vá dứt điểm **1 lỗi Critical** (`BUG-INT-001`) và **4 lỗi High** (`BUG-BRW-001`, `BUG-BRW-004`, `BUG-BRW-005`, `BUG-INT-002`).
   - Bổ sung bộ Test Case & báo cáo thành phần của **Kiên** (Quản lý mượn) và **Minh** (Quản lý trả) để khép kín toàn bộ 5/5 thành viên.
   - Thực thi nốt **5 Test Case thủ công (`Not Run`)** trên môi trường tích hợp thực tế **WPF + ASP.NET Core API (`https://localhost:7010`) + SQL Server LocalDB** trước khi bàn giao cuối cùng.
