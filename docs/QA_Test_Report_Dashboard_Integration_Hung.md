# Báo Cáo Kiểm Thử – Thống Kê Dashboard & Kiểm Thử Tích Hợp (`INT-01` – `INT-08`)
## Laboratory Equipment Borrowing and Return Management System

**Người thực hiện:** Hưng  
**Phạm vi phụ trách:** Thống kê Dashboard, Kiểm thử tích hợp toàn hệ thống (**`INT-01` – `INT-08`**), Quy tắc nghiệp vụ #10 (nhất quán bản ghi mượn ↔ trạng thái thiết bị) và điều phối tổng hợp báo cáo chung.  
**Ngày thực thi:** 2026-12-20 (`21:34:18` – `21:34:21`, UTC+7)  
**Nguyên tắc thực hiện:** Chỉ thực hiện kiểm thử, viết Test Case, lập hàm kiểm thử tự động và viết báo cáo — **không chỉnh sửa mã nguồn chương trình chính** (`EquipmentManagement.API` / `EquipmentManagement.WPF`) theo đúng quy định phân công.  
**Tài liệu liên quan:**
- Bộ Test Case (Markdown): [TestCases_Dashboard_Integration_Hung.md](file:///d:/se/SoftwareIntegration/docs/TestCases_Dashboard_Integration_Hung.md)
- Bộ Test Case (CSV): [TestCases_Dashboard_Integration_Hung.csv](file:///d:/se/SoftwareIntegration/docs/TestCases_Dashboard_Integration_Hung.csv)
- Mã nguồn test tự động: [DashboardStatisticsTests.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.Tests/DashboardStatisticsTests.cs) | [SystemIntegrationTests.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.Tests/SystemIntegrationTests.cs)
- Kết quả thực thi thô (TRX): [test-results-hung.trx](file:///d:/se/SoftwareIntegration/docs/test-results/test-results-hung.trx)
- Báo cáo tổng hợp toàn nhóm: [QA_Test_Report_TongHop_Nhom.md](file:///d:/se/SoftwareIntegration/docs/QA_Test_Report_TongHop_Nhom.md)

---

## 1. Phạm vi kiểm thử (Scope)

### 1.1. Thành phần & Luồng tích hợp được kiểm thử
| Hạng mục / Tầng | Tệp nguồn đối chiếu | Nội dung kiểm thử |
|---|---|---|
| **Dashboard Statistics** | [DashboardView.xaml.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.WPF/Views/DashboardView.xaml.cs), [DashboardView.xaml](file:///d:/se/SoftwareIntegration/EquipmentManagement.WPF/Views/DashboardView.xaml) | Kiểm tra 5 nguồn API của Dashboard (`/api/Categories`, `/api/Equipment`, `/api/Borrower`, `/api/BorrowRecords`, `/api/BorrowDetail`), tổng thiết bị, phân bổ `Available`/`Borrowed`/`Maintenance`, đếm quá hạn (gồm trả một phần & nhiều thiết bị), cập nhật động sau thêm/mượn/trả/xóa và Category Summary |
| **`INT-01`** (WPF ↔ API) | [ApiClient.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.WPF/Services/ApiClient.cs), `Services/*APIService.cs` | Kiểm tra toàn bộ 5 route HTTP trả `200 OK`, `application/json`, định dạng camelCase tương thích `PropertyNameCaseInsensitive`, phản hồi lỗi `400`/`404` cho `ApiClient.EnsureSuccessAsync` |
| **`INT-02`** (API ↔ DB) | [EquipmentDbContext.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.API/EquipmentDbContext.cs), 5 Controllers | Kiểm tra đọc/ghi xuyên suốt 5 bảng (`Categories`, `Equipment`, `Borrowers`, `BorrowRecords`, `BorrowDetails`) và khóa ngoại trực tiếp trên DB |
| **`INT-03`** (Danh mục ↔ Thiết bị) | [CategoriesController.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.API/Controllers/CategoriesController.cs), [EquipmentController.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.API/Controllers/EquipmentController.cs) | Phối hợp Duy: tạo liên kết, chặn `CategoryId` không tồn tại, lọc `?categoryId=`, chặn xóa danh mục còn thiết bị |
| **`INT-04`** (Mượn thiết bị) | [BorrowRecordsController.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowRecordsController.cs), [BorrowDetailController.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowDetailController.cs) | Phối hợp Kiên: mượn nhiều thiết bị, chuyển `Available → Borrowed`, chặn ngày trả dự kiến sai, chặn mượn thiết bị `Borrowed`/`Maintenance` |
| **`INT-05`** (Trả thiết bị) | [BorrowDetailController.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowDetailController.cs) | Phối hợp Minh: trả tốt (`Available`), trả cần bảo trì (`Maintenance`), trả một phần, chặn ngày trả `< BorrowDate` và `ReturnCondition` sai |
| **`INT-06`** (Người mượn ↔ Phiếu mượn) | [BorrowerController.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowerController.cs), [BorrowRecordsController.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowRecordsController.cs) | Phối hợp Mạnh & Kiên: chặn `BorrowerId` không tồn tại, chặn xóa Borrower/BorrowRecord khi còn liên kết |
| **`INT-07`** (E2E + Dashboard) | Toàn bộ 5 Controllers | Luồng xuyên suốt nhiều chu kỳ: thêm → mượn → trả `Available` → người khác mượn lại → đối chiếu Dashboard |
| **`INT-08` & Business Rule #10** | [EquipmentController.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.API/Controllers/EquipmentController.cs), [BorrowRecordsController.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowRecordsController.cs), [BorrowDetailController.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowDetailController.cs) | Đối chiếu nhất quán `BorrowRecords` ↔ `BorrowDetails` ↔ `Equipment.Status`, chặn can thiệp thủ công, kiểm tra mở lại chi tiết đã trả và nhất quán mốc thời gian |

### 1.2. Môi trường kiểm thử
- **SDK / Runtime:** `.NET SDK 11.0.101`, Target Runtime `.NETCoreApp,Version=v10.0`
- **Framework kiểm thử:** `NUnit 5.0.0`, `NUnit3TestAdapter 6.4.0`, `Microsoft.NET.Test.Sdk 18.13.0`, `Microsoft.AspNetCore.Mvc.Testing 10.0.16`
- **Cơ sở dữ liệu cô lập:** `EquipmentApiFactory` (`WebApplicationFactory<EquipmentController>`) kết hợp SQLite in-memory bật `PRAGMA foreign_keys = ON`, tạo schema sạch bằng `EnsureCreated()` cho mỗi test method.

### 1.3. Giới hạn kiểm thử
- 2 Test Case giao diện WPF (`TC_DASH_UI_01`, `TC_DASH_UI_02`) và 1 Test Case chạy trực tiếp trên SQL Server LocalDB (`TC_INT_SQL_01`) được ghi nhận trung thực là **`Not Run`** vì môi trường kiểm thử tự động hiện tại chưa tích hợp UI desktop automation (FlaUI/WinAppDriver) và chưa chạy trên instance SQL Server chung của nhóm.

---

## 2. Tổng hợp kết quả kiểm thử (Phạm vi Hưng)

### 2.1. Thống kê theo Bộ Test Case (22 Test Cases)
| Nhóm Test Case | Tổng số | Pass | Fail | Blocked | Not Run | Tỷ lệ Pass (trên số đã chạy) |
|---|---:|---:|---:|---:|---:|---:|
| 1. Thống kê Dashboard (`TC_DASH_001` – `TC_DASH_006`) | 6 | 6 | 0 | 0 | 0 | **100.00%** |
| 2. Tích hợp `INT-01` – `INT-07` | 8 | 8 | 0 | 0 | 0 | **100.00%** |
| 3. Tích hợp `INT-08` & BR #10 | 5 | 1 | 4 | 0 | 0 | 20.00% |
| 4. WPF UI & SQL Server E2E thủ công | 3 | 0 | 0 | 0 | 3 | — |
| **Tổng cộng** | **22** | **15** | **4** | **0** | **3** | **78.95%** |

### 2.2. Thống kê chạy kiểm thử tự động NUnit (23 ca thực thi)
**Lệnh thực thi:**
```powershell
dotnet test EquipmentManagement.Tests/EquipmentManagement.Tests.csproj --filter "FullyQualifiedName~DashboardStatisticsTests|FullyQualifiedName~SystemIntegrationTests" --logger "trx;LogFileName=test-results-hung.trx" --results-directory "docs/test-results" --verbosity minimal
```

| Chỉ số (từ `test-results-hung.trx`) | Giá trị |
|---|---|
| **Tổng số ca kiểm thử tự động (`total`)** | **23** (`DashboardStatisticsTests`: 6; `SystemIntegrationTests`: 17) |
| **Đã thực thi (`executed`)** | **23** |
| **Pass (`passed`)** | **19** (**82.61%**) |
| **Fail (`failed`)** | **4** (**17.39%**) — tương ứng **3 lỗi thực tế** ở tầng Backend API (không sửa assertion để che lỗi) |
| **Skip (`notExecuted`)** | **0** |
| **Thời gian thực thi** | `3s` (`21:34:18` → `21:34:21`, UTC+7) |
| **Build Errors** | `0` |

---

## 3. Danh sách lỗi & Phát hiện kỹ thuật (Defects & Findings)

### 3.1. Lỗi phát hiện qua kiểm thử tự động (4 ca NUnit Fail → 3 lỗi API)

| Mã lỗi | Mức độ | Vị trí mã nguồn | Test Case Fail | Bước tái hiện | Kỳ vọng vs Thực tế | Nguyên nhân gốc rễ |
|---|---|---|---|---|---|---|
| **BUG-INT-001** | **Critical** | [BorrowDetailController.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowDetailController.cs#L76-L123) (`EditBorrowDetail`) | `INT-08-02`, `INT-08-03` *(2 ca NUnit)* | 1. Trả thiết bị (chuyển `Maintenance`, hoặc chuyển `Available` rồi cho phiếu khác mượn).<br>2. Gọi `PUT /api/BorrowDetail/{oldId}` với `ActualReturnDate = null`. | **Kỳ vọng:** `400 Bad Request` / `409 Conflict`.<br>**Thực tế:** (a) Nếu thiết bị đang `Maintenance`, trả `204 No Content` và **ghi đè** `Status` thành `Borrowed`; (b) Nếu thiết bị đang được phiếu khác mượn, ném unhandled `DbUpdateException` (`UNIQUE constraint failed` → **HTTP 500**). | Nhánh `else` khi `ActualReturnDate == null` gán thẳng `targetEquipmentStatus = "Borrowed"` mà không kiểm tra `equipment.Status == "Maintenance"` hay có `BorrowDetail` active nào khác cho cùng `EquipmentId`. |
| **BUG-INT-002** | **High** | [BorrowRecordsController.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowRecordsController.cs#L66-L85) (`EditBorrowRecord`) | `INT-08-04` *(1 ca NUnit)* | 1. Tạo phiếu mượn (`BorrowDate = Today`) và trả thiết bị (`ActualReturnDate = Today`).<br>2. Gọi `PUT /api/BorrowRecords/{id}` đổi `BorrowDate = Today + 3`, `ExpectedReturnDate = Today + 7`. | **Kỳ vọng:** `400 Bad Request`.<br>**Thực tế:** Trả `204 No Content` và lưu `BorrowDate > ActualReturnDate` vào DB, phá vỡ quy tắc thời gian (BR #6 & #10). | `EditBorrowRecord` chỉ kiểm tra `ExpectedReturnDate >= BorrowDate`, không đối chiếu với `ActualReturnDate` của các `BorrowDetails` thuộc phiếu mượn đó. |
| **BUG-INT-003** | **Medium** | [BorrowDetailController.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowDetailController.cs#L30-L74) (`CreateBorrowDetail`) | `INT-08-05` *(1 ca NUnit)* | Gọi `POST /api/BorrowDetail` với `ActualReturnDate = Today - 2` (trước `BorrowRecord.BorrowDate = Today`). | **Kỳ vọng:** `400 Bad Request`.<br>**Thực tế:** Trả `201 Created` và lưu bản ghi có `ActualReturnDate < BorrowDate`. | `CreateBorrowDetail` chưa kiểm tra `borrowDetailDTO.ActualReturnDate >= borrowRecord.BorrowDate` (mới chỉ kiểm tra ở `EditBorrowDetail`). |

### 3.2. Phát hiện kiến trúc & giao diện qua rà soát mã nguồn (Non-automated / Design Findings)

| Mã phát hiện | Mức độ | Vị trí mã nguồn | Mô tả & Tác động |
|---|---|---|---|
| **BUG-DASH-001** | **Medium** | [DashboardView.xaml.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.WPF/Views/DashboardView.xaml.cs#L79-L103) | **Sai khác cách đếm quá hạn trên Dashboard:** Theo đặc tả & Business Rule #9 (*"số bản ghi mượn quá hạn"*), một phiếu mượn (`BorrowRecord`) quá hạn có 2 thiết bị chưa trả phải tính là **1 phiếu quá hạn**. Hiện tại `DashboardView` lặp theo `BorrowDetails` chưa trả và tăng `overdueCount++` cho từng thiết bị (`"2 overdue item(s)"`), dẫn đến lệch giữa "số phiếu quá hạn" và "số thiết bị quá hạn". |
| **ARCH-INT-001** | **Medium** | [BorrowRecordsController.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowRecordsController.cs#L32-L64) & [BorrowDetailController.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowDetailController.cs#L30-L74) | **Thiếu giao dịch nguyên tử (Atomic Transaction) khi tạo phiếu mượn:** Quy trình tạo phiếu mượn tách thành 2 lời gọi HTTP riêng (`POST /api/BorrowRecords` rồi `POST /api/BorrowDetail`). Nếu bước tạo `BorrowDetail` thất bại (ví dụ thiết bị vừa bị người khác mượn), DB sẽ tồn tại một `BorrowRecord` rỗng (0 thiết bị), vi phạm Business Rule #4 (*"Phiếu mượn phải có ít nhất một thiết bị"*). |
| **ARCH-DASH-001** | **Low** | [DashboardView.xaml.cs](file:///d:/se/SoftwareIntegration/EquipmentManagement.WPF/Views/DashboardView.xaml.cs#L51-L57) | **Chưa có endpoint tổng hợp `/api/Dashboard` phía Backend:** WPF phải tải toàn bộ 5 bảng qua 5 HTTP GET song song rồi tổng hợp client-side. Khi dữ liệu lớn, cách này tăng băng thông và độ trễ; đồng thời nên bổ sung `GET /api/Dashboard/summary` phía API để thống nhất logic nghiệp vụ giữa Backend và WPF. |

---

## 4. Kết quả Retest sau bản vá (`8d221fc` – 2026-12-21)

Sau khi đội phát triển vá toàn bộ 3 lỗi `BUG-INT-001`, `BUG-INT-002` và `BUG-INT-003` trong `BorrowDetailController.cs` và `BorrowRecordsController.cs` (commit `8d221fc`), bộ test của Hưng đã được chạy lại **không sửa đổi assertion**:

- **Kết quả Retest (`test-results-hung.trx`):** **23 / 23 PASS (100.00%)** (`DashboardStatisticsTests`: **6/6 Pass**; `SystemIntegrationTests`: **17/17 Pass**; `0 Fail`, `0 Skip`, thời gian chạy `3s`).
- **Trạng thái 3 lỗi API:**
  - `BUG-INT-001` (Critical): **FIXED (PASS)**
  - `BUG-INT-002` (High): **FIXED (PASS)**
  - `BUG-INT-003` (Medium): **FIXED (PASS)**
- **Còn tồn đọng (UI / Kiến trúc & Thủ công):** `BUG-DASH-001` (WPF đếm item thay vì phiếu quá hạn), `ARCH-INT-001` (tách 2 request khi tạo phiếu mượn), và 3 Test Case thủ công (`TC_DASH_UI_01`, `TC_DASH_UI_02`, `TC_INT_SQL_01`) vẫn ở trạng thái **`Not Run`** chờ chạy thực tế trên WPF + SQL Server LocalDB.

---

## 5. Kết luận & Khuyến nghị (Phạm vi Dashboard & Integration)

- **Điểm mạnh:**
  - Toàn bộ 6/6 Test Case **Dashboard Statistics** (`100%`) và 8/8 Test Case **`INT-01` – `INT-07`** (`100%`) hoạt động chính xác: hợp đồng HTTP/JSON khớp với WPF `ApiClient`, dữ liệu lưu xuyên suốt 5 bảng, các liên kết Danh mục – Thiết bị, Người mượn – Phiếu mượn – Chi tiết mượn và quy trình mượn/trả cơ bản đồng bộ tốt.
- **Điểm cần khắc phục ưu tiên:**
  1. **Critical (`BUG-INT-001`):** Trong `BorrowDetailController.EditBorrowDetail`, khi `ActualReturnDate == null`, bắt buộc kiểm tra thiết bị không ở trạng thái `Maintenance` và không có `BorrowDetail` active nào khác (`d.BorrowDetailId != id && d.EquipmentId == borrowDetail.EquipmentId && d.ActualReturnDate == null`); trả `400 Bad Request` thay vì ghi đè hoặc crash `500`.
  2. **High (`BUG-INT-002`):** Trong `BorrowRecordsController.EditBorrowRecord`, kiểm tra không có `BorrowDetail` nào thuộc phiếu có `ActualReturnDate < borrowRecordDTO.BorrowDate.Date`.
  3. **Medium (`BUG-INT-003`, `BUG-DASH-001`, `ARCH-INT-001`):** Bổ sung kiểm tra `ActualReturnDate >= BorrowDate` ở `CreateBorrowDetail`; thống nhất hiển thị số phiếu quá hạn (hoặc hiển thị rõ cả hai chỉ số: phiếu quá hạn & thiết bị quá hạn) trên `DashboardView`; cân nhắc gom tạo phiếu mượn + chi tiết mượn vào một endpoint có transaction.
