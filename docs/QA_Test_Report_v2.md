# Báo Cáo Kiểm Thử Tự Động & Tích Hợp API (Retest v2)
## Laboratory Equipment Borrowing and Return Management System

**Ngày thực thi:** 2026-12-20 (`10:48:53` – `10:48:58`, UTC+7)  
**Bản trước (Baseline v1):** [QA_Test_Report.md](file:///d:/Code/SoftwareIntegration/EquipmentManagement/docs/QA_Test_Report.md) (`56 Pass / 19 Fail`)  
**Project kiểm thử:** [EquipmentManagement.Tests.csproj](file:///d:/Code/SoftwareIntegration/EquipmentManagement/EquipmentManagement.Tests/EquipmentManagement.Tests.csproj)  
**File kết quả thô (TRX):** [test-results-retest.trx](file:///d:/Code/SoftwareIntegration/EquipmentManagement/docs/test-results/test-results-retest.trx)  
**Tài liệu Test Case:** [TestCases_EquipmentManagement.md](file:///d:/Code/SoftwareIntegration/EquipmentManagement/docs/TestCases_EquipmentManagement.md) | [TestCases_EquipmentManagement.csv](file:///d:/Code/SoftwareIntegration/EquipmentManagement/docs/TestCases_EquipmentManagement.csv)

---

## 1. Phạm vi kiểm thử (Scope)

### 1.1. Module & Endpoint được kiểm thử lại
| Controller / Layer | Route | Nội dung xác minh |
|---|---|---|
| `CategoriesController` | `/api/Categories` | Sửa `BUG-002`, `BUG-009`: loại trừ chính ID đang sửa trong query, thứ tự `404` trước check trùng, chặn tên chỉ khoảng trắng, chặn xóa khi còn thiết bị |
| `EquipmentController` | `/api/Equipment` | Sửa `BUG-001`, `BUG-004`, `BUG-005`, `BUG-006`, `BUG-008`: tìm kiếm/lọc/phân trang server-side, chuẩn hóa hoa/thường khi check trùng (giữ nguyên casing gốc), chặn mã/tên khoảng trắng khi `PUT`, bảo toàn đồng bộ trạng thái `Available`/`Borrowed`/`Maintenance` |
| `BorrowerController` | `/api/Borrower` | Sửa `BUG-007`: chặn `FullName` rỗng/khoảng trắng và trùng tên khi `PUT` (loại trừ chính nó) |
| `BorrowDetailController` | `/api/BorrowDetail` | Sửa `BUG-003`: ánh xạ `ReturnCondition` sang `Available` hoặc `Maintenance` khi trả thiết bị, kiểm tra `ActualReturnDate >= BorrowDate`, từ chối `ReturnCondition` không hợp lệ khi trả |
| Database Schema & Constraints | `EquipmentDbContext` | `CHECK` constraint `CK_Equipment_Status`, filtered unique index `IX_BorrowDetails_EquipmentId_Active`, FK `ON DELETE RESTRICT`, `ExecuteDeleteAsync()` |

### 1.2. Môi trường & Nguyên tắc kiểm thử
- **.NET SDK:** `11.0.101` (Runtime: `.NETCoreApp,Version=v10.0`)
- **Framework kiểm thử:** `NUnit 5.0.0`, `NUnit3TestAdapter 6.4.0`, `Microsoft.NET.Test.Sdk 18.13.0`, `NUnit.Analyzers 4.16.0`
- **Cô lập dữ liệu:** SQLite in-memory (`SqliteTestDatabase` và `EquipmentApiFactory` kế thừa `WebApplicationFactory<EquipmentController>`), bật `PRAGMA foreign_keys = ON`.
- **Không sửa assertion test:** Toàn bộ 75 test case giữ nguyên assertion so với lần chạy v1 để đảm bảo kết quả phản ánh trung thực việc vá lỗi.

### 1.3. Giới hạn kiểm thử
- Chưa bao phủ WPF UI / E2E desktop automation (`EquipmentManagement.WPF`).
- Chưa chạy concurrency/load test trực tiếp trên SQL Server LocalDB (`Database=EquipmentManagement`).
- Chưa bao phủ toàn bộ CRUD của `BorrowRecordsController` (chỉ seed phục vụ test đồng bộ trạng thái).

---

## 2. Tổng hợp thay đổi & Trạng thái các lỗi (Before → After)

| Mã lỗi | Mức độ | Vị trí | Trạng thái trước retest (sau lần sửa đầu của dev) | Bản vá cuối cùng đã áp dụng | Kết quả v2 |
|---|---|---|---|---|---|
| **BUG-001** | **Critical** | `EquipmentController.EditEquipment` | **Còn lỗi logic:** `if (current.EquipmentId != id && ...)` luôn `false`, vô hiệu hóa check trùng tên. | Đưa điều kiện vào `AnyAsync`: `e.EquipmentId != id && e.EquipmentName.Trim().ToLower() == normalizedName`. | **FIXED (PASS)** |
| **BUG-002** | **Critical** | `CategoriesController.EditCategory` | **Sửa một phần:** Đã đưa `FindAsync(id)` lên trước (tốt), nhưng `currentCategory.CategoryId != id` luôn `false`. | Đưa điều kiện vào `AnyAsync`: `c.CategoryId != id && c.CategoryName.Trim().ToLower() == normalizedName`. | **FIXED (PASS)** |
| **BUG-003** | **High** | `BorrowDetailController.EditBorrowDetail` | Chưa vá. | Khi `ActualReturnDate.HasValue`: kiểm tra `ActualReturnDate >= BorrowDate`, ánh xạ `ReturnCondition` sang `"Available"` hoặc `"Maintenance"`, từ chối giá trị không hợp lệ. | **FIXED (PASS)** |
| **BUG-004** | **High** | `EquipmentController.GetEquipment` | Chưa vá. | Thêm `[FromQuery] string? search`, `int? categoryId`, `string? status`, `int? page`, `int? pageSize`; giữ nguyên tương thích ngược khi không truyền param. | **FIXED (PASS)** |
| **BUG-005** | **High** | `EquipmentController.CreateEquipment` & `EditEquipment` | Chưa vá. | Chặn tạo trực tiếp với `Status = "Borrowed"`; chặn đổi `Status` khi có `BorrowDetail` active hoặc gán `"Borrowed"` thủ công khi không có `BorrowDetail` active. | **FIXED (PASS)** |
| **BUG-006** | **High** | `EquipmentController.CreateEquipment` & `EditEquipment` | **Sửa một phần + lỗi phụ:** `Create` vẫn phân biệt hoa/thường; `Edit` gán `current.EquipmentCode = code` (đã `.ToLower()`) làm mất chữ hoa gốc. | So sánh trùng bằng `.Trim().ToLower()` ở cả `Create` & `Edit`, nhưng lưu `trimmedCode` để bảo toàn casing gốc. | **FIXED (PASS)** |
| **BUG-007** | **High** | `BorrowerController.EditBorrower` | Chưa vá. | Thêm kiểm tra `string.IsNullOrWhiteSpace(FullName)` và trùng tên loại trừ chính nó (`b.BorrowerId != id`). | **FIXED (PASS)** |
| **BUG-008** | **Medium** | `EquipmentController.EditEquipment` | Chưa vá. | Thêm kiểm tra `string.IsNullOrWhiteSpace` cho `EquipmentCode` và `EquipmentName`. | **FIXED (PASS)** |
| **BUG-009** | **Medium** | `CategoriesController.EditCategory` | Chưa vá (vẫn dùng `IsNullOrEmpty()`). | Đổi sang `string.IsNullOrWhiteSpace(categoryDTO.CategoryName)`. | **FIXED (PASS)** |

**Thống kê thay đổi code API (`git diff --stat -- EquipmentManagement.API`):**
- `4 files changed, 141 insertions(+), 33 deletions(-)`
  - [BorrowDetailController.cs](file:///d:/Code/SoftwareIntegration/EquipmentManagement/EquipmentManagement.API/Controllers/BorrowDetailController.cs) (`+35/-?`)
  - [BorrowerController.cs](file:///d:/Code/SoftwareIntegration/EquipmentManagement/EquipmentManagement.API/Controllers/BorrowerController.cs) (`+12/-?`)
  - [CategoriesController.cs](file:///d:/Code/SoftwareIntegration/EquipmentManagement/EquipmentManagement.API/Controllers/CategoriesController.cs) (`+21/-?`)
  - [EquipmentController.cs](file:///d:/Code/SoftwareIntegration/EquipmentManagement/EquipmentManagement.API/Controllers/EquipmentController.cs) (`+106/-?`)

---

## 3. Kết quả kiểm thử tự động (So sánh v1 vs v2)

**Lệnh thực thi:**
```powershell
dotnet test EquipmentManagement.Tests/EquipmentManagement.Tests.csproj --logger "trx;LogFileName=test-results-retest.trx" --results-directory "docs/test-results" --verbosity minimal
```

| Chỉ số | Lần chạy v1 (Baseline) | Lần chạy v2 (Retest) | Biến động |
|---|---|---|---|
| **Tổng số test (`total`)** | 75 | **75** | 0 |
| **Đã thực thi (`executed`)** | 75 | **75** | 0 |
| **Pass** | 56 (74.67%) | **75 (100.00%)** | **+19** |
| **Fail** | 19 (25.33%) | **0 (0.00%)** | **-19** |
| **Skip (`notExecuted`)** | 0 | **0** | 0 |
| **Thời gian chạy** | 2.53s (`2 s` TRX) | **4.82s** (`2 s` TRX execution) | — |
| **Build Errors** | 0 | **0** | 0 |
| **Build Warnings** | 9 | 9 | 0 |

Toàn bộ 19 test từng fail ở v1 nay đều **PASS**, bao gồm:
- `EditEquipment_KeepingSameName_ShouldSucceed` (**BUG-001**)
- `EditCategory_KeepingSameName_ShouldSucceed` (**BUG-002**)
- `EditBorrowDetail_ReturnAsMaintenance_ShouldSetEquipmentMaintenance` (**BUG-003**)
- 8 test Search & Filter trên `GET /api/Equipment` (**BUG-004**)
- `CreateEquipment_DirectlyAsBorrowed_ShouldBeRejectedOrFlagged`, `EditEquipment_ForceStatusChangeWhileBorrowed_ShouldBeRejected` (**BUG-005**)
- `CreateEquipment_DuplicateCode_DifferentCase_ShouldBeRejected`, `EditEquipment_DuplicateCodeDifferentCase_ShouldBeRejected` (**BUG-006**)
- `EditBorrower_DuplicateFullNameOfAnother_ShouldBeRejected` (**BUG-007**)
- `EditEquipment_BlankCodeOrName_ShouldReturnBadRequest` (2 cases) (**BUG-008**)
- `EditCategory_WhitespaceOnlyName_ShouldReturnBadRequest` (**BUG-009**)

---

## 4. Lỗi phát hiện còn lại (Open Defects / Warnings)

- **Functional Defects (trong phạm vi 75 test tự động):** **0 lỗi mở.**
- **Cảnh báo kỹ thuật / nợ kỹ thuật (non-blocking cho test suite hiện tại):**
  1. `NU1902` / `NU1903`: gói transitive `System.Security.Cryptography.Pkcs 9.0.11` có lỗ hổng bảo mật mức Moderate/High.
  2. `CS8618`: cảnh báo nullable trên `CategoryDTO.CategoryName` (`CategoryDTO.cs:9`).
  3. Gói `NUnit 5.0.0` vẫn đang nằm trong `EquipmentManagement.API.csproj` (nên gỡ khỏi project API).
  4. Mã HTTP cho lỗi trùng dữ liệu vẫn là `400 BadRequest` thay vì `409 Conflict` (chưa đổi để tránh phá tương thích client hiện tại).

---

## 5. Đánh giá & Khuyến nghị

### 5.1. Mức độ sẵn sàng phát hành (Release Readiness)
> **SẴN SÀNG CHO KIỂM THỬ TÍCH HỢP / UAT (CONDITIONAL GO).**  
> Toàn bộ **9/9 lỗi nghiệp vụ** (gồm 2 lỗi Critical, 5 lỗi High, 2 lỗi Medium) đã được khắc phục và xác minh bằng **75/75 test tự động PASS** mà không sửa đổi assertion.

### 5.2. Rủi ro còn tồn đọng & Bước tiếp theo
1. **Concurrency trên SQL Server:** Chưa có `RowVersion` (optimistic concurrency token) và transaction bọc luồng `Check → Update Equipment.Status → Insert BorrowDetail`. Nên bổ sung để xử lý `DbUpdateConcurrencyException` và unique index violation trả `409 Conflict` thay vì lỗi `500`.
2. **Smoke test trên SQL Server thật:** Chạy thử trên database test riêng (kiểm tra collation, kiểu `date`, và khớp tên DB `EquipmentManagement` vs `EquipmentManagementDB`).
3. **Hardening & CI:** Gỡ `NUnit 5.0.0` khỏi `EquipmentManagement.API.csproj`, nâng cấp transitive `System.Security.Cryptography.Pkcs`, xử lý `CS8618`, và đưa `dotnet test` vào pipeline CI.
4. **Mở rộng test coverage:** Bổ sung test đầy đủ cho `BorrowRecordsController` và tích hợp kiểm thử giao diện / E2E cho `EquipmentManagement.WPF` (đặc biệt nối UI lọc `CategoryId` / `Status` tới API mới).

