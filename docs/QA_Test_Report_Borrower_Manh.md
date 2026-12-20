# Báo Cáo Kiểm Thử – Quản Lý Người Mượn (Borrower Management) & Tích Hợp INT-06
## Laboratory Equipment Borrowing and Return Management System

**Người thực hiện:** Mạnh  
**Phạm vi phụ trách:** Quản lý người mượn (`Borrower Management`) & phối hợp kiểm thử tích hợp **`INT-06`** (cùng Kiên và Hưng)  
**Ngày thực thi:** 2026-12-20 (`12:37:51` – `12:38:07`, UTC+7)  
**Nguyên tắc thực hiện:** Chỉ thực hiện kiểm thử, viết Test Case, lập hàm kiểm thử tự động và báo cáo kiểm thử — **không chỉnh sửa mã nguồn chương trình chính** (`EquipmentManagement.API` / `EquipmentManagement.WPF`) theo đúng quy định phân công.  
**Tài liệu liên quan:**
- Bộ Test Case (Markdown): [TestCases_Borrower_Manh.md](file:///d:/VS%20Code/SoftwareIntegration/docs/TestCases_Borrower_Manh.md)
- Bộ Test Case (CSV): [TestCases_Borrower_Manh.csv](file:///d:/VS%20Code/SoftwareIntegration/docs/TestCases_Borrower_Manh.csv)
- Mã nguồn test tự động: [BorrowerControllerTests.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.Tests/BorrowerControllerTests.cs) | [BorrowerIntegrationTests.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.Tests/BorrowerIntegrationTests.cs)
- Kết quả thực thi thô (TRX): [test-results-borrower-manh.trx](file:///d:/VS%20Code/SoftwareIntegration/docs/test-results/test-results-borrower-manh.trx)

---

## 1. Phạm vi kiểm thử (Scope)

### 1.1. Thành phần & Chức năng được kiểm thử
| Tầng / Thành phần | Tệp nguồn đối chiếu | Nội dung kiểm thử |
|---|---|---|
| `BorrowerController` | [BorrowerController.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowerController.cs) | `GET /api/Borrower` (danh sách & tìm kiếm `?search=`), `GET /api/Borrower/{id:int}`, `POST /api/Borrower`, `PUT /api/Borrower/{id:int}`, `DELETE /api/Borrower` (đơn lẻ & hàng loạt) |
| `BorrowerDTO` & `Borrower` | [BorrowerDTO.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.API/DTOs/BorrowerDTO.cs), [Borrower.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.API/Models/Borrower.cs) | Kiểm tra trường bắt buộc, định dạng dữ liệu đầu vào (Email, Phone), khoảng trắng, ký tự Unicode tiếng Việt, biên độ dài tối đa, tính duy nhất `FullName` |
| Database Schema & FK | [EquipmentDbContext.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.API/EquipmentDbContext.cs#L60-L99) | Ràng buộc `IsRequired()`, `MaxLength(100/150/20/100)`, khóa ngoại `ON DELETE RESTRICT` giữa `BorrowRecords.BorrowerId` và `Borrowers.BorrowerId` |
| Tích hợp **`INT-06`** | [BorrowRecordsController.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowRecordsController.cs), [BorrowDetailController.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowDetailController.cs) | Liên kết Người mượn ↔ Phiếu mượn ↔ Chi tiết mượn ↔ Thiết bị; chặn tạo/sửa phiếu mượn với `BorrowerId` không tồn tại; cập nhật thông tin người mượn giữ nguyên liên kết; chặn xóa người mượn đã có lịch sử mượn qua HTTP |
| Giao diện WPF (Rà soát tĩnh) | [BorrowersView.xaml.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.WPF/Views/BorrowersView.xaml.cs), [BorrowingView.xaml.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.WPF/Views/BorrowingView.xaml.cs) | Thiết kế Test Case thủ công (`TC_BRW_UI_01`, `TC_BRW_UI_02`) đối chiếu hành vi `ValidateInputs()`, `ApplyFilter()`, hiển thị `CboBorrower` và `BorrowerName` |

### 1.2. Môi trường kiểm thử
- **SDK / Runtime:** `.NET SDK 10.0.403`, Target Runtime `.NETCoreApp,Version=v10.0`
- **Framework kiểm thử:** `NUnit 5.0.0`, `NUnit3TestAdapter 6.4.0`, `Microsoft.NET.Test.Sdk 18.13.0`, `Microsoft.AspNetCore.Mvc.Testing 10.0.16`
- **Cơ sở dữ liệu cô lập:** SQLite in-memory (`SqliteTestDatabase` và `EquipmentApiFactory` kế thừa `WebApplicationFactory<EquipmentController>`), bật `PRAGMA foreign_keys = ON`, tạo schema sạch bằng `EnsureCreated()` cho từng test method.

### 1.3. Giới hạn kiểm thử
- Phạm vi thực thi tự động tập trung ở tầng **API & Database** (NUnit + SQLite in-memory); dự án chưa tích hợp framework UI desktop automation (như FlaUI/WinAppDriver) cho WPF và chờ thực thi kiểm thử E2E khi nhóm ghép môi trường WPF + SQL Server chung, do đó 2 case giao diện (`TC_BRW_UI_01`, `TC_BRW_UI_02`) được ghi nhận trung thực là **`Not Run`** theo mục 9 tài liệu phân công.
- Chưa chạy trực tiếp trên SQL Server LocalDB để đo lỗi truncation ở tầng SQL Server (nhưng đã phát hiện nguyên nhân gốc ở `BorrowerDTO` qua kiểm thử HTTP `TC_BRW_012`).

---

## 2. Tổng hợp kết quả kiểm thử

### 2.1. Thống kê theo Bộ Test Case (43 Test Cases)
| Hạng mục | Tổng số | Pass | Fail | Blocked | Not Run | Tỷ lệ Pass (trên số đã chạy) |
|---|---:|---:|---:|---:|---:|---:|
| Functional / Validation / DB (`TC_BRW_001` – `TC_BRW_035`) | 35 | 24 | 11 | 0 | 0 | 68.57% |
| Integration **`INT-06`** (`INT-06-01` – `INT-06-06`) | 6 | 6 | 0 | 0 | 0 | **100.00%** |
| WPF UI Manual (`TC_BRW_UI_01` – `TC_BRW_UI_02`) | 2 | 0 | 0 | 0 | 2 | — |
| **Tổng cộng** | **43** | **30** | **11** | **0** | **2** | **73.17%** |

### 2.2. Thống kê kết quả chạy kiểm thử tự động NUnit (59 ca thực thi)
**Lệnh thực thi:**
```powershell
dotnet test EquipmentManagement.Tests/EquipmentManagement.Tests.csproj --filter "FullyQualifiedName~BorrowerControllerTests|FullyQualifiedName~BorrowerIntegrationTests" --logger "trx;LogFileName=test-results-borrower-manh.trx" --results-directory "docs/test-results" --verbosity normal
```

| Chỉ số (từ `test-results-borrower-manh.trx`) | Giá trị |
|---|---|
| **Tổng số ca kiểm thử tự động (`total`)** | **59** (`BorrowerControllerTests`: 42; `BorrowerIntegrationTests`: 17) |
| **Đã thực thi (`executed`)** | **59** |
| **Pass (`passed`)** | **37** (62.71%) |
| **Fail (`failed`)** | **22** (37.29%) — tương ứng **6 lỗi thật** của API (không sửa assertion để che lỗi) |
| **Skip (`notExecuted`)** | **0** |
| **Thời gian thực thi** | `16.21s` (`12:37:51.15` → `12:38:07.44`, UTC+7) |
| **Build Errors** | `0` (cảnh báo build chỉ gồm 8 cảnh báo NuGet `NU1902`/`NU1903` có sẵn của giải pháp, 0 cảnh báo từ code test mới) |

---

## 3. Chi tiết kết quả theo nhóm chức năng

| Nhóm chức năng | Số ca NUnit | Pass | Fail | Đánh giá nhanh |
|---|---:|---:|---:|---|
| Thêm người mượn hợp lệ, trim, Unicode, biên độ dài, chống trùng tên (`TC_BRW_001`–`005`) | 7 | 7 | 0 | Hoạt động chính xác, bảo toàn tiếng Việt Unicode và chống trùng tên không phân biệt hoa/thường. |
| Kiểm tra `FullName` rỗng & JSON `null` (`TC_BRW_006`, `013`) | 3 | 3 | 0 | Đã chặn đúng `FullName` rỗng/khoảng trắng và payload `null`. |
| Kiểm tra `Email`, `Phone`, `Department` bắt buộc, định dạng & độ dài tối đa (`TC_BRW_007`–`012`, `026`) | 18 | 0 | **18** | **Yếu nhất:** API chỉ validate `FullName`, bỏ qua hoàn toàn validation cho `Email`, `Phone`, `Department` và giới hạn độ dài `BorrowerDTO`. |
| Xem danh sách & Xử lý không tìm thấy (`TC_BRW_014`–`018`, `027`) | 6 | 6 | 0 | Trả về `200 OK` / `404 Not Found` đúng chuẩn (kể cả route constraint `{id:int}`). |
| Tìm kiếm người mượn theo tên (`TC_BRW_019`–`021`) | 3 | 0 | **3** | API `GET /api/Borrower` chưa hỗ trợ tham số `?search=` phía server (chỉ có lọc client-side trên WPF). |
| Sửa thông tin hợp lệ, giữ nguyên tên & chặn trùng tên (`TC_BRW_022`–`025`) | 6 | 6 | 0 | Bản vá `BUG-007` trước đó hoạt động tốt; cập nhật không tự xung đột với chính ID đang sửa. |
| Xóa người mượn, chặn xóa khi có lịch sử, nguyên tử & FK DB (`TC_BRW_028`–`035`) | 10 | 9 | **1** | Ràng buộc chặn xóa khi có lịch sử mượn (đang mượn hoặc đã trả) và tính nguyên tử batch hoạt động rất tốt; chỉ thiếu nhất quán phản hồi khi xóa ID không tồn tại. |
| Tích hợp **`INT-06`** (Liên kết Người mượn ↔ Phiếu mượn ↔ Thiết bị) | 6 | 6 | 0 | **Đạt 100%:** Toàn bộ liên kết dữ liệu giữa `Borrower`, `BorrowRecords`, `BorrowDetails`, `Equipment` hoạt động nhất quán. |

---

## 4. Danh sách lỗi phát hiện (Defects / Bugs)

Tất cả **22 ca NUnit fail** tương ứng với **6 lỗi thực tế** trong mã nguồn Backend API (và thiếu sót đồng bộ với WPF):

| Mã lỗi | Mức độ | Vị trí mã nguồn | Test Case / Ca NUnit Fail | Bước tái hiện | Kỳ vọng vs Thực tế | Nguyên nhân gốc rễ |
|---|---|---|---|---|---|---|
| **BUG-BRW-001** | **High** | [BorrowerController.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowerController.cs#L32-L75) (`CreateBorrower`, `EditBorrower`) | `TC_BRW_007`, `TC_BRW_008`, `TC_BRW_009`, `TC_BRW_026` *(9 ca NUnit)* | Gửi `POST /api/Borrower` hoặc `PUT /api/Borrower/{id}` với `FullName` hợp lệ nhưng `Email=""` hoặc `Phone="   "` hoặc `Department=""`. | **Kỳ vọng:** `400 Bad Request`, không lưu/cập nhật.<br>**Thực tế:** Trả `201 Created` (POST) / `200 OK` (PUT) và lưu chuỗi rỗng `""` vào DB. | Controller chỉ kiểm tra `string.IsNullOrWhiteSpace(borrowerDTO.FullName)`, bỏ qua `Email`, `Phone`, `Department` dù cả 3 đều là `IsRequired()` trong `EquipmentDbContext` và bắt buộc trên WPF `BorrowersView.ValidateInputs()`. |
| **BUG-BRW-002** | **Medium** | [BorrowerDTO.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.API/DTOs/BorrowerDTO.cs#L1-L10) & [BorrowerController.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowerController.cs#L32-L75) | `TC_BRW_010` *(3 ca NUnit)* | Gửi `POST /api/Borrower` với `Email` là `"not-an-email"`, `"abc@"`, hoặc `"@lab.edu.vn"`. | **Kỳ vọng:** `400 Bad Request`.<br>**Thực tế:** Trả `201 Created` và lưu chuỗi sai định dạng vào DB. | Không có DataAnnotation `[EmailAddress]` trên `BorrowerDTO.Email` và cũng không có kiểm tra định dạng Email ở `BorrowerController` hay `BorrowersView.xaml.cs`. |
| **BUG-BRW-003** | **Medium** | [BorrowerDTO.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.API/DTOs/BorrowerDTO.cs#L1-L10) & [BorrowerController.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowerController.cs#L32-L75) | `TC_BRW_011` *(2 ca NUnit)* | Gửi `POST /api/Borrower` với `Phone` là `"abc-invalid-phone"` hoặc `"123"`. | **Kỳ vọng:** `400 Bad Request`.<br>**Thực tế:** Trả `201 Created` và lưu chuỗi không phải số điện thoại hợp lệ. | Thiếu validation định dạng số điện thoại (`[Phone]` / regex độ dài và chữ số hợp lệ) ở cả Backend và WPF. |
| **BUG-BRW-004** | **High** | [BorrowerDTO.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.API/DTOs/BorrowerDTO.cs#L1-L10) (đối chiếu [EquipmentDbContext.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.API/EquipmentDbContext.cs#L60-L78)) | `TC_BRW_012` *(4 ca NUnit)* | Gửi HTTP `POST /api/Borrower` với `FullName` dài 101 ký tự, `Email` 151 ký tự, `Phone` 21 ký tự, hoặc `Department` 101 ký tự. | **Kỳ vọng:** `400 Bad Request` (ModelState validation như `CategoryDTO`).<br>**Thực tế:** Trả `201 Created` trên SQLite; trên SQL Server sẽ phát sinh lỗi `500 Internal Server Error` (`SqlException: String or binary data would be truncated`). | `BorrowerDTO` thiếu hoàn toàn `[StringLength]` / `[MaxLength]` khớp schema DB (`FullName: 100`, `Email: 150`, `Phone: 20`, `Department: 100`). |
| **BUG-BRW-005** | **High** | [BorrowerController.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowerController.cs#L17-L21) (`GetBorrowers`) | `TC_BRW_019`, `TC_BRW_020`, `TC_BRW_021` *(3 ca NUnit)* | Seed 3 người mượn, gọi `GET /api/Borrower?search=Nguyen%20Van%20A`, `?search=tran`, và `?search=KhongTonTaiXYZ`. | **Kỳ vọng:** Trả đúng danh sách lọc khớp tên (hoặc `[]` khi không tìm thấy).<br>**Thực tế:** Cả 3 lần đều trả về **toàn bộ 3 người mượn** trong DB. | `GetBorrowers()` không khai báo `[FromQuery] string? search = null` để lọc phía server (chỉ WPF `BorrowersView.ApplyFilter()` tự lọc trên bộ nhớ client; chưa đồng bộ với `EquipmentController.GetEquipment`). |
| **BUG-BRW-006** | **Low** | [BorrowerController.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.API/Controllers/BorrowerController.cs#L77-L90) (`DeleteBorrower`) | `TC_BRW_034` *(1 ca NUnit)* | Gọi `DELETE /api/Borrower` với body `[9999]` (ID không tồn tại). | **Kỳ vọng:** `404 Not Found` hoặc `200 OK` kèm số bản ghi đã xóa = `0` (nhất quán với `CategoriesController`, `EquipmentController`, `BorrowRecordsController`).<br>**Thực tế:** Trả `OkResult` (`200 OK` body rỗng), client không biết xóa được bao nhiêu bản ghi hay ID có tồn tại không. | Code không lưu giá trị trả về của `await _context.Borrowers.Where(...).ExecuteDeleteAsync()` mà gọi `return Ok();`. |

### Ghi nhận kỹ thuật bổ sung từ rà soát mã nguồn
1. **Rủi ro `NullReferenceException` khi gọi trực tiếp Controller:** Tại `BorrowerController.cs` dòng 45–47 và 70–72, `.Trim()` được gọi trực tiếp trên `borrowerDTO.Email`, `Phone`, `Department` mà không kiểm tra `null` (qua HTTP thì `[ApiController]` chặn hộ bằng `400`, nhưng khi gọi trực tiếp ở tầng C# sẽ gây lỗi runtime nếu truyền `null`).
2. **Kiểm tra trùng `Email` / `Phone`:** Hiện hệ thống chỉ kiểm tra duy nhất trên `FullName` (hai người trùng tên thật ngoài đời sẽ không thêm được, trong khi hai người khác tên lại có thể trùng `Email` hoặc `Phone`). Nhóm nên cân nhắc xác nhận lại nghiệp vụ nếu cần duy nhất theo `Email` thay vì (hoặc song song với) `FullName`.
3. **Trạng thái giao diện WPF (`BorrowersView.xaml.cs`):** Đã có `ValidateInputs()` chặn bỏ trống 4 trường và `ApplyFilter()` tìm kiếm client-side theo Tên/Email/Phone/Department, nhưng **chưa có** kiểm tra định dạng Email/Phone và chưa giới hạn `MaxLength` trên các `TextBox` (`TxtFullName`, `TxtEmail`, `TxtPhone`, `TxtDepartment`).

---

## 5. Đánh giá & Khuyến nghị (Gửi nhóm & Hưng tổng hợp)

### 5.1. Đánh giá chất lượng module Quản lý người mượn & `INT-06`
- **Điểm mạnh:**
  - Luồng CRUD cơ bản (tạo, xem, sửa, xóa đơn lẻ/hàng loạt), xử lý `404 Not Found`, chống trùng `FullName` (cả tạo và sửa, không tự xung đột với chính mình), và đặc biệt là **ràng buộc bảo toàn lịch sử mượn** (từ chối xóa người mượn đang mượn hoặc đã có lịch sử mượn, từ chối nguyên tử batch trộn lẫn, ràng buộc FK `ON DELETE RESTRICT` ở DB) hoạt động **ổn định 100%**.
  - Kiểm thử tích hợp **`INT-06`** (phối hợp Kiên & Hưng) đạt **6/6 Pass (100%)**: phiếu mượn liên kết chính xác với `BorrowerId` và các thiết bị tương ứng, dữ liệu người mượn truy xuất nhất quán kể cả sau khi cập nhật thông tin.
- **Điểm cần khắc phục trước khi release:**
  - Mức sẵn sàng hiện tại của module `Borrower`: **CHƯA ĐẠT TIÊU CHUẨN RELEASE (Cần vá 3 lỗi High & 2 lỗi Medium)** do thiếu kiểm tra bắt buộc `Email`/`Phone`/`Department` ở tầng API (`BUG-BRW-001`), thiếu giới hạn độ dài `BorrowerDTO` có nguy cơ lỗi `500` trên SQL Server (`BUG-BRW-004`), thiếu tìm kiếm server-side `?search=` (`BUG-BRW-005`), và chưa kiểm tra định dạng `Email`/`Phone` (`BUG-BRW-002`, `BUG-BRW-003`).

### 5.2. Khuyến nghị khắc phục (Ưu tiên)
1. **Ưu tiên 1 (High):**
   - Bổ sung `[Required]`, `[StringLength(...)]` (100 / 150 / 20 / 100) vào `BorrowerDTO` và kiểm tra `string.IsNullOrWhiteSpace` cho đủ 4 trường ở cả `CreateBorrower` và `EditBorrower` (**vá `BUG-BRW-001`, `BUG-BRW-004`**).
   - Bổ sung `[FromQuery] string? search = null` cho `GET /api/Borrower` lọc không phân biệt hoa/thường theo `FullName` (tương tự `EquipmentController.GetEquipment`) (**vá `BUG-BRW-005`**).
2. **Ưu tiên 2 (Medium):**
   - Bổ sung kiểm tra định dạng `Email` (`[EmailAddress]`) và `Phone` (regex 9–15 ký tự số / dấu `+`) ở cả `BorrowerDTO` và WPF `BorrowersView` (**vá `BUG-BRW-002`, `BUG-BRW-003`**).
3. **Ưu tiên 3 (Low & UI):**
   - Cập nhật `DeleteBorrower` trả về `Ok(deletedCount)` (hoặc `404` khi `deletedCount == 0`) cho nhất quán toàn hệ thống (**vá `BUG-BRW-006`**).
   - Thiết lập `MaxLength` trên các `TextBox` của `BorrowersView.xaml` và thực thi bổ sung 2 Test Case thủ công `TC_BRW_UI_01`, `TC_BRW_UI_02` khi chạy toàn hệ thống WPF + API + SQL Server.
