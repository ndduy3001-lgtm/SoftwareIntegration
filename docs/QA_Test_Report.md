# Báo Cáo Kiểm Thử Tự Động & Tích Hợp API
## Laboratory Equipment Borrowing and Return Management System

**Ngày thực thi:** 2026-12-19 (`21:28:27` – `21:28:30`, UTC+7)  
**Project kiểm thử:** [EquipmentManagement.Tests.csproj](file:///d:/Code/SoftwareIntegration/EquipmentManagement/EquipmentManagement.Tests/EquipmentManagement.Tests.csproj)  
**File kết quả thô (TRX):** [test-results.trx](file:///d:/Code/SoftwareIntegration/EquipmentManagement/docs/test-results/test-results.trx)  
**Tài liệu Test Case:** [TestCases_EquipmentManagement.md](file:///d:/Code/SoftwareIntegration/EquipmentManagement/docs/TestCases_EquipmentManagement.md) | [TestCases_EquipmentManagement.csv](file:///d:/Code/SoftwareIntegration/EquipmentManagement/docs/TestCases_EquipmentManagement.csv)

---

## 1. Phạm vi kiểm thử (Scope)

### 1.1. Module & Endpoint được bao phủ
| Controller / Layer | Route | Hành động kiểm thử |
|---|---|---|
| `CategoriesController` | `/api/Categories` | `GET`, `POST`, `PUT {id:int}`, `DELETE` (batch IDs), ràng buộc không xóa khi còn thiết bị, duy nhất tên, khoảng trắng |
| `EquipmentController` | `/api/Equipment` | `GET`, `GET {id:int}`, `POST`, `PUT {id}`, `DELETE` (batch IDs), tính duy nhất mã & tên, biên độ dài, 3 trạng thái `Available` / `Borrowed` / `Maintenance`, chặn xóa khi có lịch sử `BorrowDetails`, tìm kiếm & lọc qua HTTP query params |
| `BorrowerController` | `/api/Borrower` | Tính duy nhất `FullName` khi thêm/sửa (`POST`, `PUT {id:int}`) |
| `BorrowDetailController` | `/api/BorrowDetail` | Đồng bộ trạng thái khi mượn (`Available` → `Borrowed`), chặn mượn thiết bị không sẵn sàng (`Borrowed`/`Maintenance`), trả về `Available` / `Maintenance`, xóa detail active hoàn trả `Available` |
| Database Schema & Constraints | `EquipmentDbContext` | `CHECK` constraint `CK_Equipment_Status`, filtered unique index `IX_BorrowDetails_EquipmentId_Active`, FK `ON DELETE RESTRICT`, `ExecuteDeleteAsync()` |

### 1.2. Giới hạn kiểm thử
- **Chưa bao phủ WPF UI / E2E desktop automation** (`EquipmentManagement.WPF`, `EquipmentView.xaml.cs`, `BorrowingView.xaml.cs`).
- **Chưa chạy load/concurrency stress test trực tiếp trên SQL Server LocalDB** (`Database=EquipmentManagement` trong `appsettings.json`, lưu ý prompt ghi `EquipmentManagementDB`). Đã dùng **SQLite in-memory** cô lập để bảo vệ dữ liệu thật và không tạo rác trong DB dev.
- **Khác biệt collation**: SQLite mặc định so sánh `=` phân biệt hoa/thường (`BINARY`), trong khi SQL Server mặc định thường là `CI` (case-insensitive). Điều này giúp phát hiện lỗi thiếu chuẩn hóa hoa/thường ở tầng ứng dụng (xem `BUG-006`).
- Không bao phủ đầy đủ CRUD của `BorrowRecordsController` (chỉ tạo seed qua `SqliteTestDatabase` để phục vụ kiểm thử đồng bộ trạng thái).

### 1.3. Môi trường kiểm thử & Phiên bản gói
- **.NET SDK:** `11.0.101` (Runtime chạy test: `.NETCoreApp,Version=v10.0`)
- **Framework kiểm thử:** `NUnit 5.0.0` *(đã cài sẵn tương thích trực tiếp trên NuGet, không có xung đột!)*
- **Adapter & SDK:** `NUnit3TestAdapter 6.4.0`, `Microsoft.NET.Test.Sdk 18.13.0`, `NUnit.Analyzers 4.16.0`
- **Cô lập dữ liệu:**
  - Unit/Controller test: `SqliteTestDatabase` (`DataSource=:memory:`, `PRAGMA foreign_keys = ON`, `EnsureCreated()` mới cho từng test method). Chọn SQLite thay vì EF Core InMemory vì các controller sử dụng `ExecuteDeleteAsync()` (InMemory không hỗ trợ) và SQLite thực thi đầy đủ FK Restrict, `CHECK` constraint, filtered unique index.
  - HTTP Integration test: `EquipmentApiFactory` kế thừa `WebApplicationFactory<EquipmentController>` thay thế toàn bộ `DbContextOptions` và `IDbContextOptionsConfiguration<EquipmentDbContext>` sang SQLite in-memory cô lập cho từng test.

---

## 2. Danh sách Test Case (Ánh xạ với NUnit)

Chi tiết đầu vào/tiền đề/bước thực hiện xem tại [TestCases_EquipmentManagement.md](file:///d:/Code/SoftwareIntegration/EquipmentManagement/docs/TestCases_EquipmentManagement.md). Dưới đây là bảng ánh xạ chính:

| Mã TC | Mô tả ngắn | Loại | Class / Method NUnit | Trạng thái |
|---|---|---|---|---|
| TC-EQ-001 | Thêm thiết bị hợp lệ (`Available`, `Maintenance`) | Positive | `EquipmentControllerTests.CreateEquipment_ValidPayload_ReturnsCreatedAndPersists` (2 cases) | PASS |
| TC-EQ-002 | Thêm thiết bị với `Status` rỗng mặc định `Available` | Boundary | `EquipmentControllerTests.CreateEquipment_EmptyStatus_DefaultsToAvailable` | PASS |
| TC-EQ-003 | Trim khoảng trắng đầu/cuối khi thêm thiết bị | Boundary | `EquipmentControllerTests.CreateEquipment_TrimsWhitespace_BeforePersisting` | PASS |
| TC-EQ-004 | Biên độ dài tối đa `Code(20)/Name(150)/Note(255)` | Boundary | `EquipmentControllerTests.CreateEquipment_MaxFieldLengths_ReturnsCreated` | PASS |
| TC-EQ-005 | Chặn thêm thiết bị thiếu mã/tên hoặc chỉ khoảng trắng | Negative | `EquipmentControllerTests.CreateEquipment_MissingCodeOrName_ReturnsBadRequest` (4 cases) | PASS |
| TC-EQ-006 | Chặn thêm thiết bị với `CategoryId` không tồn tại | Negative | `EquipmentControllerTests.CreateEquipment_NonExistentCategory_ReturnsBadRequest` | PASS |
| TC-EQ-007 | Sửa đầy đủ thông tin thiết bị hợp lệ | Positive | `EquipmentControllerTests.EditEquipment_AllFieldsValid_UpdatesDatabase` | PASS |
| TC-EQ-008 | Sửa thiết bị nhưng giữ nguyên tên hiện tại | Positive | `EquipmentControllerTests.EditEquipment_KeepingSameName_ShouldSucceed` | **FAIL (BUG-001)** |
| TC-EQ-009 | Sửa thiết bị ID không tồn tại → 404 | Negative | `EquipmentControllerTests.EditEquipment_NonExistentId_ReturnsNotFound` | PASS |
| TC-EQ-010 | Chặn sửa thiết bị với mã/tên chỉ khoảng trắng | Negative | `EquipmentControllerTests.EditEquipment_BlankCodeOrName_ShouldReturnBadRequest` (2 cases) | **FAIL (BUG-008)** |
| TC-EQ-011 | Xem danh sách thiết bị khi rỗng | Boundary | `EquipmentControllerTests.GetEquipment_WhenEmpty_ReturnsEmptyList` | PASS |
| TC-EQ-012 | Xem danh sách thiết bị khi có dữ liệu | Positive | `EquipmentControllerTests.GetEquipment_WithData_ReturnsAllItems` | PASS |
| TC-EQ-013 | Xem chi tiết theo ID tồn tại / không tồn tại | Positive/Neg | `EquipmentControllerTests.GetEquipmentById_ExistingAndNotFound_ReturnsExpected` | PASS |
| TC-EQ-014 | Xóa thiết bị chưa có lịch sử mượn | Positive | `EquipmentControllerTests.DeleteEquipment_WithoutBorrowHistory_DeletesRecord` | PASS |
| TC-EQ-015 | Xóa hàng loạt thiết bị chưa có lịch sử mượn | Positive | `EquipmentControllerTests.DeleteEquipment_MultipleWithoutHistory_DeletesOnlySelected` | PASS |
| TC-EQ-016 | Chặn xóa thiết bị đã có lịch sử `BorrowDetails` | Negative | `EquipmentControllerTests.DeleteEquipment_WithBorrowHistory_BlockedAndPreserved` | PASS |
| TC-EQ-017 | Chặn xóa khi danh sách ID rỗng | Boundary | `EquipmentControllerTests.DeleteEquipment_EmptyList_ReturnsBadRequest` | PASS |
| TC-EQ-018 | Xóa ID không tồn tại trả về `0` | Negative | `EquipmentControllerTests.DeleteEquipment_NonExistentId_ReturnsZeroDeleted` | PASS |
| TC-UNQ-001/002 | Thêm trùng mã thiết bị (exact / trim) | Negative/Bnd | `EquipmentControllerTests.CreateEquipment_DuplicateCode_ExactOrTrimmed_Rejected` (2 cases) | PASS |
| TC-UNQ-003 | Thêm trùng mã thiết bị khác hoa/thường | Negative | `EquipmentControllerTests.CreateEquipment_DuplicateCode_DifferentCase_ShouldBeRejected` | **FAIL (BUG-006)** |
| TC-UNQ-004 | Sửa trùng mã thiết bị khác (exact / trim) | Negative | `EquipmentControllerTests.EditEquipment_DuplicateCodeOfAnother_Rejected` (2 cases) | PASS |
| TC-UNQ-004b | Sửa trùng mã thiết bị khác (khác hoa/thường) | Negative | `EquipmentControllerTests.EditEquipment_DuplicateCodeDifferentCase_ShouldBeRejected` | **FAIL (BUG-006)** |
| TC-UNQ-005 | Thêm trùng tên thiết bị (exact/case/trim) | Negative | `EquipmentControllerTests.CreateEquipment_DuplicateName_Rejected` (3 cases) | PASS |
| TC-UNQ-006 | Sửa trùng tên thiết bị khác | Negative | `EquipmentControllerTests.EditEquipment_DuplicateNameOfAnother_Rejected` | PASS |
| TC-UNQ-007 | Thêm danh mục trùng tên (exact/case/trim) | Negative | `CategoriesControllerTests.CreateCategory_DuplicateName_Rejected` (3 cases) | PASS |
| TC-UNQ-008 | Sửa danh mục giữ nguyên tên hiện tại | Positive | `CategoriesControllerTests.EditCategory_KeepingSameName_ShouldSucceed` | **FAIL (BUG-002)** |
| TC-UNQ-009 | Sửa danh mục trùng tên danh mục khác | Negative | `CategoriesControllerTests.EditCategory_DuplicateNameOfAnother_Rejected` (2 cases) | PASS |
| TC-UNQ-010 | Thêm người mượn trùng tên (case/trim) | Negative | `EquipmentControllerTests.CreateBorrower_DuplicateFullName_Rejected` | PASS |
| TC-UNQ-011 | Sửa người mượn trùng tên người khác | Negative | `EquipmentControllerTests.EditBorrower_DuplicateFullNameOfAnother_ShouldBeRejected` | **FAIL (BUG-007)** |
| TC-UNQ-012 | Sửa danh mục với tên chỉ khoảng trắng | Boundary | `CategoriesControllerTests.EditCategory_WhitespaceOnlyName_ShouldReturnBadRequest` | **FAIL (BUG-009)** |
| TC-SRCH-001 | Tìm theo mã một phần, không phân biệt hoa/thường | Positive | `EquipmentSearchAndFilterTests.SearchEquipment_ByPartialCodeCaseInsensitive_ReturnsMatches` | **FAIL (BUG-004)** |
| TC-SRCH-002 | Tìm theo tên một phần, không phân biệt hoa/thường | Positive | `EquipmentSearchAndFilterTests.SearchEquipment_ByPartialNameCaseInsensitive_ReturnsMatches` | **FAIL (BUG-004)** |
| TC-SRCH-003 | Tìm không có kết quả trả về mảng rỗng | Negative | `EquipmentSearchAndFilterTests.SearchEquipment_NoMatches_ReturnsEmptyList` | **FAIL (BUG-004)** |
| TC-SRCH-004 | Lọc theo `CategoryId` | Positive | `EquipmentSearchAndFilterTests.FilterEquipment_ByCategoryId_ReturnsOnlyMatchingCategory` | **FAIL (BUG-004)** |
| TC-SRCH-005 | Lọc theo `Status` (Available/Borrowed/Maintenance) | Positive | `EquipmentSearchAndFilterTests.FilterEquipment_ByStatus_ReturnsOnlyMatchingStatus` (3 cases) | **FAIL (BUG-004)** |
| TC-SRCH-006 | Kết hợp `search` + `categoryId` + `status` | Positive | `EquipmentSearchAndFilterTests.SearchAndFilterEquipment_Combined_ReturnsExactMatches` | **FAIL (BUG-004)** |
| TC-STS-002 | Chặn tạo thiết bị trực tiếp ở trạng thái `Borrowed` | Negative | `EquipmentControllerTests.CreateEquipment_DirectlyAsBorrowed_ShouldBeRejectedOrFlagged` | **FAIL (BUG-005)** |
| TC-STS-003 | Từ chối trạng thái không hợp lệ khi tạo/sửa | Negative | `CreateEquipment_InvalidStatus_ReturnsBadRequest` (4 cases) & `EditEquipment_InvalidStatus_ReturnsBadRequest` | PASS |
| TC-STS-004 | Mượn thiết bị `Available` → `Borrowed` | Positive | `BorrowWorkflowSyncTests.CreateBorrowDetail_AvailableEquipment_SetsStatusToBorrowed` | PASS |
| TC-STS-005 | Chặn mượn thiết bị `Borrowed` / `Maintenance` | Negative | `BorrowWorkflowSyncTests.CreateBorrowDetail_NonAvailableEquipment_ReturnsBadRequest` (2 cases) | PASS |
| TC-STS-006 | Trả thiết bị bình thường → `Available` | Positive | `BorrowWorkflowSyncTests.EditBorrowDetail_ReturnAsAvailable_SetsEquipmentAvailable` | PASS |
| TC-STS-007 | Trả thiết bị hư hỏng → `Maintenance` | Positive | `BorrowWorkflowSyncTests.EditBorrowDetail_ReturnAsMaintenance_ShouldSetEquipmentMaintenance` | **FAIL (BUG-003)** |
| TC-STS-008 | Xóa `BorrowDetail` active hoàn trả `Available` | Positive | `BorrowWorkflowSyncTests.DeleteBorrowDetail_ActiveDetail_RestoresEquipmentToAvailable` | PASS |
| TC-STS-009 | Chặn đổi trạng thái thủ công khi đang mượn | Negative | `BorrowWorkflowSyncTests.EditEquipment_ForceStatusChangeWhileBorrowed_ShouldBeRejected` | **FAIL (BUG-005)** |
| TC-STS-010 | DB `CHECK` constraint `CK_Equipment_Status` | Negative | `EquipmentControllerTests.DbConstraint_EquipmentInvalidStatus_ThrowsException` | PASS |
| TC-DB-001 | DB filtered unique index chặn 2 detail active | Negative | `BorrowWorkflowSyncTests.DbConstraint_DoubleActiveBorrowDetail_ThrowsException` | PASS |
| TC-CAT-001..007 | CRUD danh mục & chặn xóa danh mục có thiết bị | Pos/Neg/Bnd | `CategoriesControllerTests.*` (7 test methods / 9 cases) | PASS |
| TC-HTTP-001/002 | Round-trip HTTP CRUD & ModelState validation | Positive/Neg | `EquipmentSearchAndFilterTests.HttpRoundTrip_*` & `HttpValidation_*` | PASS |

---

## 3. Kết quả kiểm thử tự động

**Lệnh thực thi:**
```powershell
dotnet test EquipmentManagement.Tests/EquipmentManagement.Tests.csproj --logger "trx;LogFileName=test-results.trx" --results-directory "docs/test-results" --verbosity minimal
```

| Chỉ số | Giá trị thực tế |
|---|---|
| **Tổng số test (`total`)** | **75** |
| **Đã thực thi (`executed`)** | **75** |
| **Pass** | **56** (74.67%) |
| **Fail** | **19** (25.33%) — tương ứng **9 lỗi gốc** của API (không sửa assertion để che bug) |
| **Skip (`notExecuted`)** | **0** |
| **Thời gian chạy** | **2.53s** (`21:28:27.938` → `21:28:30.469`, TRX summary hiển thị `Duration: 2 s`) |
| **Build Errors** | 0 |
| **Build Warnings** | 9 cảnh báo (`NU1902`/`NU1903` trên `System.Security.Cryptography.Pkcs 9.0.11`, `CS8618` tại `CategoryDTO.cs:9`) |

---

## 4. Lỗi phát hiện (Defects / Bugs)

Tất cả 19 test fail đều xuất phát từ lỗi/thiếu sót thật trong API code, được giữ nguyên để báo cáo trung thực:

| Mã lỗi | Mức độ | Endpoint / Vị trí | Bước tái hiện | Kỳ vọng vs Thực tế | Nguyên nhân gốc rễ |
|---|---|---|---|---|---|
| **BUG-001** | **Critical** | `PUT /api/Equipment/{id}`<br>[EquipmentController.cs](file:///d:/Code/SoftwareIntegration/EquipmentManagement/EquipmentManagement.API/Controllers/EquipmentController.cs#L86-L89) | Tạo thiết bị `EQ-001` tên `"Digital Oscilloscope"`. Gọi `PUT` chỉ đổi `Status`/`Note`, giữ nguyên `EquipmentName`. | **Kỳ vọng:** `200 OK`, cập nhật thành công.<br>**Thực tế:** `400 Bad Request` (`"Digital Oscilloscope is already existed."`). | Câu kiểm tra trùng tên `AnyAsync(e => e.EquipmentName.Trim().ToLower() == ...)` **thiếu điều kiện `e.EquipmentId != id`**. |
| **BUG-002** | **Critical** | `PUT /api/Categories/{id}`<br>[CategoriesController.cs](file:///d:/Code/SoftwareIntegration/EquipmentManagement/EquipmentManagement.API/Controllers/CategoriesController.cs#L67-L74) | Tạo danh mục `"Sensors"`. Gọi `PUT` chỉ đổi `Description`, giữ nguyên `CategoryName`. | **Kỳ vọng:** `204 No Content`.<br>**Thực tế:** `400 Bad Request` (`"Sensors is already existed."`). | Câu kiểm tra trùng tên **thiếu điều kiện `c.CategoryId != id`**. Ngoài ra, kiểm tra trùng chạy trước `FindAsync(id)` nên ID không tồn tại vẫn có thể trả `400` thay vì `404`. |
| **BUG-003** | **High** | `PUT /api/BorrowDetail/{id}`<br>[BorrowDetailController.cs](file:///d:/Code/SoftwareIntegration/EquipmentManagement/EquipmentManagement.API/Controllers/BorrowDetailController.cs#L86-L89) | Tạo `BorrowDetail` active cho thiết bị đang `Borrowed`. Gọi `PUT` trả thiết bị với `ActualReturnDate=today`, `ReturnCondition="Maintenance"`. | **Kỳ vọng:** `Equipment.Status = "Maintenance"`.<br>**Thực tế:** `Equipment.Status = "Available"`. | Code hard-code `equipment.Status = borrowDetail.ActualReturnDate.HasValue ? "Available" : "Borrowed"`, bỏ qua trường `ReturnCondition`. |
| **BUG-004** | **High** | `GET /api/Equipment`<br>[EquipmentController.cs](file:///d:/Code/SoftwareIntegration/EquipmentManagement/EquipmentManagement.API/Controllers/EquipmentController.cs#L17-L21) | Gọi `GET /api/Equipment?search=opt`, `?categoryId=...`, `?status=Maintenance`, hoặc kết hợp cả 3. | **Kỳ vọng:** Trả về tập thiết bị đã lọc.<br>**Thực tế:** Trả về **toàn bộ 4 thiết bị** không lọc (8 test fail). | API chưa khai báo query parameter (`search`, `categoryId`, `status`, `page`, `pageSize`); hiện chỉ WPF client tự lọc `TxtSearch` ở phía client (và cũng chưa có bộ lọc `CategoryId`/`Status`). |
| **BUG-005** | **High** | `POST /api/Equipment` & `PUT /api/Equipment/{id}`<br>[EquipmentController.cs](file:///d:/Code/SoftwareIntegration/EquipmentManagement/EquipmentManagement.API/Controllers/EquipmentController.cs#L49-L102) | 1. Tạo mới thiết bị với `Status="Borrowed"` không có `BorrowDetail`.<br>2. Đổi `Status` của thiết bị đang có `BorrowDetail` active sang `"Available"`. | **Kỳ vọng:** `400`/`409` để bảo toàn đồng bộ trạng thái.<br>**Thực tế:** Trả `201 Created` / `200 OK` (2 test fail). | Controller không kiểm tra ràng buộc nghiệp vụ giữa `Equipment.Status` và sự tồn tại của bản ghi active trong `BorrowDetails`. |
| **BUG-006** | **High** | `POST` & `PUT /api/Equipment`<br>[EquipmentController.cs](file:///d:/Code/SoftwareIntegration/EquipmentManagement/EquipmentManagement.API/Controllers/EquipmentController.cs#L37-L40) | Tạo thiết bị mã `"EQ-001"`, sau đó tạo/sửa thiết bị khác sang `"eq-001"`. | **Kỳ vọng:** `400`/`409` do trùng mã.<br>**Thực tế:** `201 Created` / `200 OK` trên SQLite (2 test fail). | So sánh `e.EquipmentCode == code` không chuẩn hóa hoa/thường (khác với `EquipmentName`/`CategoryName`/`FullName` vốn có `.ToLower()`), khiến hành vi phụ thuộc vào collation DB. |
| **BUG-007** | **High** | `PUT /api/Borrower/{id}`<br>[BorrowerController.cs](file:///d:/Code/SoftwareIntegration/EquipmentManagement/EquipmentManagement.API/Controllers/BorrowerController.cs#L56-L65) | Tạo 2 borrower `"Nguyen Van A"` và `"Tran Thi B"`. Gọi `PUT` đổi tên `"Tran Thi B"` thành `"  nguyen van a  "`. | **Kỳ vọng:** `400`/`409`.<br>**Thực tế:** `200 OK`, ghi đè tên trùng. | `EditBorrower` thiếu kiểm tra trùng `FullName` (và cũng thiếu kiểm tra `IsNullOrWhiteSpace(FullName)`), không nhất quán với `CreateBorrower`. |
| **BUG-008** | **Medium** | `PUT /api/Equipment/{id}`<br>[EquipmentController.cs](file:///d:/Code/SoftwareIntegration/EquipmentManagement/EquipmentManagement.API/Controllers/EquipmentController.cs#L72-L95) | Gọi `PUT` cập nhật `EquipmentCode="   "` hoặc `EquipmentName="   "`. | **Kỳ vọng:** `400 Bad Request`.<br>**Thực tế:** `200 OK`, lưu chuỗi rỗng `""` vào DB (2 test fail). | `EditEquipment` thiếu kiểm tra `string.IsNullOrWhiteSpace()` trước khi gọi `.Trim()`. |
| **BUG-009** | **Medium** | `PUT /api/Categories/{id}`<br>[CategoriesController.cs](file:///d:/Code/SoftwareIntegration/EquipmentManagement/EquipmentManagement.API/Controllers/CategoriesController.cs#L63-L66) | Gọi `PUT` cập nhật `CategoryName="   "`. | **Kỳ vọng:** `400 Bad Request`.<br>**Thực tế:** `204 No Content`, lưu `""` vào DB. | Dùng `categoryDTO.CategoryName.IsNullOrEmpty()` thay vì `string.IsNullOrWhiteSpace()`. |

### Ghi nhận kỹ thuật bổ sung (Observability / Code Quality)
1. **Package `NUnit 5.0.0` đặt nhầm trong `EquipmentManagement.API.csproj`**: nên gỡ khỏi project production API, chỉ giữ ở `EquipmentManagement.Tests.csproj`.
2. **Bảo mật dependency**: cảnh báo `NU1902` / `NU1903` trên gói transitive `System.Security.Cryptography.Pkcs 9.0.11`.
3. **REST convention chưa nhất quán**: lỗi trùng dữ liệu đang trả `400 BadRequest` thay vì `409 Conflict`; `DELETE` trả `200 OK` với count `0` cho ID không tồn tại; `DeleteBorrower` trả body rỗng; `PUT /api/Equipment/{id}` thiếu constraint `:int`; route lẫn lộn `"api/[controller]"` và `"/api/[controller]"`.
4. **Kiểm tra ngày trả**: `BorrowDetailController.CreateBorrowDetail` bỏ qua kiểm tra `Maintenance` nếu `ActualReturnDate != null`, và chưa kiểm tra `ActualReturnDate >= BorrowRecord.BorrowDate`.
5. **Tên DB không khớp đặc tả**: `appsettings.json` cấu hình `Database=EquipmentManagement` thay vì `EquipmentManagementDB`.

---

## 5. Đánh giá & Khuyến nghị

### 5.1. Mức độ sẵn sàng phát hành (Release Readiness)
> **CHƯA SẴN SÀNG RELEASE (NO-GO).**  
> Tồn tại **2 lỗi Critical** (`BUG-001`, `BUG-002`) khiến người dùng **không thể sửa ghi chú/trạng thái/mô tả của bất kỳ thiết bị hoặc danh mục nào nếu giữ nguyên tên cũ**, cùng **1 lỗi High** (`BUG-003`) làm sai lệch quy tắc trả thiết bị về `Maintenance` và thiếu hoàn toàn server-side Search/Filter (`BUG-004`).

### 5.2. Rủi ro còn tồn đọng
- **Concurrency khi mượn/trả**: Hiện tại luồng kiểm tra trạng thái → cập nhật `Equipment.Status` → thêm `BorrowDetail` **không bọc transaction** và **không có optimistic concurrency token (`[Timestamp]` / `RowVersion`)**. Hai request đồng thời mượn cùng 1 thiết bị:
  - Trên SQL Server, filtered unique index `IX_BorrowDetails_EquipmentId_Active` sẽ chặn trùng bản ghi active nhưng gây lỗi `500 Internal Server Error` thô thay vì `409 Conflict`.
  - Race condition giữa luồng **Mượn** và luồng **chuyển sang `Maintenance`** vẫn có thể xảy ra vì không có locking/concurrency token trên bảng `Equipment`.
- **Mất đồng bộ `Equipment` – `BorrowRecords` – `BorrowDetails`**:
  - Do `BUG-003` và `BUG-005`, trạng thái thiết bị có thể bị sai lệch với lịch sử mượn/trả mà DB không phát hiện.
  - Không có ràng buộc nghiệp vụ chặn xóa `BorrowDetail` đã trả (có thể làm mất lịch sử kiểm toán).
- **Thiếu kiểm thử trên SQL Server thật**: Cần chạy một suite smoke integration test riêng trên LocalDB/SQL Server container để xác minh collation, `date` column type, và lỗi unique violation trả mã HTTP đúng.

### 5.3. Lộ trình khắc phục đề xuất
1. **Ưu tiên 1 (Sửa ngay trước Release):**
   - Vá `BUG-001`, `BUG-002`: thêm `e.EquipmentId != id` / `c.CategoryId != id`, kiểm tra `FindAsync(id)` trước khi check trùng, đổi `IsNullOrEmpty` → `string.IsNullOrWhiteSpace`.
   - Vá `BUG-003`: khi `ActualReturnDate.HasValue`, ánh xạ `ReturnCondition` hợp lệ sang `"Available"` hoặc `"Maintenance"` (từ chối giá trị không hợp lệ).
   - Vá `BUG-005`: cấm tạo `Equipment` ở trạng thái `"Borrowed"` trực tiếp và cấm sửa `Status` khi còn `BorrowDetail` active.
   - Vá `BUG-006`, `BUG-007`, `BUG-008`, `BUG-009`: chuẩn hóa `.Trim().ToLower()` cho `EquipmentCode`, thêm validate trùng/rỗng ở `EditEquipment` & `EditBorrower`.
2. **Ưu tiên 2 (Hoàn thiện API & Concurrency):**
   - Bổ sung query parameters `?search=&categoryId=&status=&page=&pageSize=` cho `GET /api/Equipment`.
   - Thêm `RowVersion` (`byte[]`) + transaction (`BeginTransactionAsync`) cho `BorrowDetailController`, bắt `DbUpdateConcurrencyException` và unique index violation trả `409 Conflict`.
   - Chuẩn hóa mã trả về `409 Conflict` cho các lỗi duplicate resource.
3. **Ưu tiên 3 (Vệ sinh & CI):**
   - Gỡ `NUnit 5.0.0` khỏi `EquipmentManagement.API.csproj`, nâng cấp transitive `System.Security.Cryptography.Pkcs` để xử lý `NU1902`/`NU1903`, sửa cảnh báo `CS8618` ở `CategoryDTO`.
   - Đưa `dotnet test` vào pipeline CI; mở rộng kiểm thử cho `BorrowRecordsController` và integration test trên SQL Server test database riêng.

