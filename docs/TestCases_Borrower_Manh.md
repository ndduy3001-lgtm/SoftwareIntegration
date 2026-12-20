# Tài Liệu Test Case – Quản Lý Người Mượn (Borrower Management) & Tích Hợp INT-06

**Hệ thống:** Laboratory Equipment Borrowing and Return Management System (WPF – ASP.NET Core Web API – SQL Server)  
**Người thực hiện:** Mạnh  
**Phạm vi phụ trách:** Quản lý người mượn (`BorrowerController`, `BorrowerDTO`, `Borrower`, `BorrowersView`) và phối hợp kiểm thử tích hợp **`INT-06`** (cùng Kiên & Hưng – liên kết Người mượn ↔ Phiếu mượn ↔ Thiết bị).  
**Ngày thực thi kiểm thử tự động:** 2026-12-20 (`12:37:51` – `12:38:07`, UTC+7)  
**Bằng chứng chạy tự động (TRX):** [test-results-borrower-manh.trx](file:///d:/VS%20Code/SoftwareIntegration/docs/test-results/test-results-borrower-manh.trx)  
**Mã nguồn kiểm thử tự động:** [BorrowerControllerTests.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.Tests/BorrowerControllerTests.cs) | [BorrowerIntegrationTests.cs](file:///d:/VS%20Code/SoftwareIntegration/EquipmentManagement.Tests/BorrowerIntegrationTests.cs)

---

## Quy ước & Tổng hợp trạng thái Test Case

- **Mẫu chuẩn 8 trường** theo mục 7 tài liệu phân công: `Test Case ID`, `Test Case Name`, `Preconditions`, `Test Steps`, `Test Data`, `Expected Result`, `Actual Result`, `Status`.
- **Trạng thái (`Status`):** `Pass` | `Fail` | `Blocked` | `Not Run`.
  - Theo mục 9 tài liệu phân công, **chỉ ghi `Pass`/`Fail` cho các Test Case đã thực thi thực tế** (thông qua NUnit trên API & SQLite in-memory).
  - Các Test Case tầng giao diện desktop WPF nằm ngoài phạm vi kiểm thử tự động API/DB (NUnit + SQLite in-memory), chưa triển khai framework UI desktop automation (FlaUI/WinAppDriver) và chờ thực thi kiểm thử E2E khi nhóm tích hợp môi trường WPF + SQL Server chung, nên được ghi nhận trung thực là **`Not Run`**.

| Nhóm Test Case | Tổng TC | Pass | Fail | Blocked | Not Run |
|---|---:|---:|---:|---:|---:|
| 1. Thêm người mượn (`TC_BRW_001` – `TC_BRW_005`) | 5 | 5 | 0 | 0 | 0 |
| 2. Trường bắt buộc & Dữ liệu không hợp lệ (`TC_BRW_006` – `TC_BRW_013`) | 8 | 2 | 6 | 0 | 0 |
| 3. Xem danh sách & Xử lý không tìm thấy (`TC_BRW_014` – `TC_BRW_018`) | 5 | 5 | 0 | 0 | 0 |
| 4. Tìm kiếm theo tên (`TC_BRW_019` – `TC_BRW_021`) | 3 | 0 | 3 | 0 | 0 |
| 5. Sửa thông tin người mượn (`TC_BRW_022` – `TC_BRW_027`) | 6 | 5 | 1 | 0 | 0 |
| 6. Xóa người mượn & Ràng buộc lịch sử (`TC_BRW_028` – `TC_BRW_035`) | 8 | 7 | 1 | 0 | 0 |
| 7. Kiểm thử tích hợp `INT-06` (`INT-06-01` – `INT-06-06`) | 6 | 6 | 0 | 0 | 0 |
| 8. Giao diện WPF thủ công (`TC_BRW_UI_01` – `TC_BRW_UI_02`) | 2 | 0 | 0 | 0 | 2 |
| **Tổng cộng** | **43** | **30** | **11** | **0** | **2** |

*(Lưu ý: 41 Test Case tự động ở nhóm 1–7 được mở rộng thành **59 ca chạy NUnit** qua `[TestCase]` tham số hóa, kết quả thực tế: **37 Pass / 22 Fail / 0 Skip**.)*

---

## 1. Thêm người mượn (Create Borrower)

| Test Case ID | Test Case Name | Preconditions | Test Steps | Test Data | Expected Result | Actual Result | Status |
|---|---|---|---|---|---|---|---|
| `TC_BRW_001` | Thêm người mượn mới hợp lệ với đầy đủ thông tin | DB trống bảng `Borrowers`, API sẵn sàng | 1. Gửi `POST /api/Borrower` với payload hợp lệ.<br>2. Kiểm tra response và truy vấn bảng `Borrowers`. | `FullName="Nguyen Van Manh"`, `Email="manh.nv@lab.edu.vn"`, `Phone="0912345678"`, `Department="Computer Science"` | HTTP `201 Created`, trả về `Borrower` có `BorrowerId > 0`; DB lưu đúng 1 bản ghi với đầy đủ thông tin. | HTTP `201 Created`, `BorrowerId > 0`, DB lưu chính xác toàn bộ 4 trường (`CreateBorrower_ValidPayload_ReturnsCreatedAndPersists`, `HttpRoundTrip_CreateReadUpdateDeleteBorrower_WorksEndToEnd`). | **Pass** |
| `TC_BRW_002` | Thêm người mượn có khoảng trắng đầu/cuối ở các trường | DB trống bảng `Borrowers` | 1. Gửi `POST /api/Borrower` với dữ liệu chứa khoảng trắng đầu/cuối.<br>2. Đọc lại từ DB. | `FullName="  Tran Quoc Bao  "`, `Email="  bao.tq@lab.edu.vn  "`, `Phone="  0988777666  "`, `Department="  Physics  "` | HTTP `201 Created`, dữ liệu được `Trim()` sạch khoảng trắng thừa trước khi lưu DB. | HTTP `201 Created`, toàn bộ 4 trường được `Trim()` đúng trong DB (`CreateBorrower_TrimsWhitespace_BeforePersisting`). | **Pass** |
| `TC_BRW_003` | Thêm người mượn có ký tự tiếng Việt Unicode | DB trống bảng `Borrowers` | 1. Gửi `POST /api/Borrower` với tên và khoa tiếng Việt có dấu.<br>2. Truy vấn lại DB. | `FullName="Nguyễn Văn Mạnh"`, `Email="manh.nguyen@lab.edu.vn"`, `Phone="0905123456"`, `Department="Khoa Công Nghệ Thông Tin"` | HTTP `201 Created`, dữ liệu Unicode được lưu và trả về nguyên vẹn không lỗi dấu. | HTTP `201 Created`, `FullName` và `Department` giữ nguyên dấu tiếng Việt (`CreateBorrower_VietnameseUnicode_PersistsIntact`). | **Pass** |
| `TC_BRW_004` | Thêm người mượn ở biên độ dài tối đa schema DB | DB trống bảng `Borrowers` | 1. Gửi `POST /api/Borrower` với độ dài đúng biên tối đa của DB.<br>2. Kiểm tra độ dài lưu trong DB. | `FullName`: 100 ký tự, `Email`: 150 ký tự, `Phone`: 20 ký tự, `Department`: 100 ký tự | HTTP `201 Created`, DB lưu đủ độ dài `100 / 150 / 20 / 100`. | HTTP `201 Created`, DB lưu đúng độ dài biên (`CreateBorrower_MaxSchemaFieldLengths_ReturnsCreated`). | **Pass** |
| `TC_BRW_005` | Chặn thêm người mượn trùng `FullName` (exact / khoảng trắng / khác hoa thường) | Đã có người mượn `"Nguyen Van A"` trong DB | 1. Gửi `POST /api/Borrower` với 3 biến thể trùng tên.<br>2. Kiểm tra số bản ghi trong DB. | `FullName` lần lượt là `"Nguyen Van A"`, `"  Nguyen Van A  "`, `"nguyen van a"` | HTTP `400 Bad Request` hoặc `409 Conflict`; DB vẫn chỉ có 1 bản ghi. | Cả 3/3 biến thể đều trả `400 Bad Request` (`"... is already existed!"`), DB giữ nguyên 1 bản ghi (`CreateBorrower_DuplicateFullName_ExactTrimCase_Rejected`). | **Pass** |

---

## 2. Kiểm tra trường bắt buộc & Dữ liệu đầu vào không hợp lệ (Validation)

| Test Case ID | Test Case Name | Preconditions | Test Steps | Test Data | Expected Result | Actual Result | Status |
|---|---|---|---|---|---|---|---|
| `TC_BRW_006` | Chặn thêm người mượn khi `FullName` rỗng hoặc chỉ khoảng trắng | DB trống bảng `Borrowers` | 1. Gửi `POST /api/Borrower` với `FullName=""` và `"   "`.<br>2. Kiểm tra DB. | `FullName=""` / `"   "`, các trường còn lại hợp lệ | HTTP `400 Bad Request` (`"Full name is required."`), DB có 0 bản ghi. | Cả 2/2 trường hợp trả `400 Bad Request`, không lưu DB (`CreateBorrower_BlankFullName_ReturnsBadRequest`). | **Pass** |
| `TC_BRW_007` | Chặn thêm người mượn khi `Email` rỗng hoặc chỉ khoảng trắng | DB trống bảng `Borrowers` | 1. Gửi `POST /api/Borrower` với `Email=""` và `"   "`.<br>2. Kiểm tra phản hồi. | `FullName="Le Minh Tam"`, `Email=""` / `"   "`, `Phone="0901234567"`, `Department="Electronics"` | HTTP `400 Bad Request` vì `Email` là trường bắt buộc trong `EquipmentDbContext` (`IsRequired()`) và WPF `BorrowersView`. | Trả về `201 Created` và lưu `Email=""` vào DB ở cả 2 trường hợp → **Lỗi `BUG-BRW-001`** (`CreateBorrower_BlankEmail_ShouldReturnBadRequest`). | **Fail** |
| `TC_BRW_008` | Chặn thêm người mượn khi `Phone` rỗng hoặc chỉ khoảng trắng | DB trống bảng `Borrowers` | 1. Gửi `POST /api/Borrower` với `Phone=""` và `"   "`.<br>2. Kiểm tra phản hồi. | `FullName="Pham Thu Ha"`, `Email="ha.pt@lab.edu.vn"`, `Phone=""` / `"   "`, `Department="Chemistry"` | HTTP `400 Bad Request` vì `Phone` có `[Required]` trên entity `Borrower` và bắt buộc ở WPF. | Trả về `201 Created` và lưu `Phone=""` vào DB ở cả 2 trường hợp → **Lỗi `BUG-BRW-001`** (`CreateBorrower_BlankPhone_ShouldReturnBadRequest`). | **Fail** |
| `TC_BRW_009` | Chặn thêm người mượn khi `Department` rỗng hoặc chỉ khoảng trắng | DB trống bảng `Borrowers` | 1. Gửi `POST /api/Borrower` với `Department=""` và `"   "`.<br>2. Kiểm tra phản hồi. | `FullName="Hoang Gia Huy"`, `Email="huy.hg@lab.edu.vn"`, `Phone="0903456789"`, `Department=""` / `"   "` | HTTP `400 Bad Request` vì `Department` là `IsRequired()` trong `EquipmentDbContext` và bắt buộc ở WPF. | Trả về `201 Created` và lưu `Department=""` vào DB ở cả 2 trường hợp → **Lỗi `BUG-BRW-001`** (`CreateBorrower_BlankDepartment_ShouldReturnBadRequest`). | **Fail** |
| `TC_BRW_010` | Chặn thêm người mượn khi `Email` sai định dạng | DB trống bảng `Borrowers` | 1. Gửi `POST /api/Borrower` với các chuỗi Email không hợp lệ.<br>2. Kiểm tra phản hồi. | `Email` lần lượt là `"not-an-email"`, `"abc@"`, `"@lab.edu.vn"` | HTTP `400 Bad Request`, từ chối lưu dữ liệu sai định dạng. | Cả 3/3 trường hợp đều trả `201 Created` và lưu chuỗi sai định dạng vào DB → **Lỗi `BUG-BRW-002`** (`CreateBorrower_InvalidEmailFormat_ShouldReturnBadRequest`). | **Fail** |
| `TC_BRW_011` | Chặn thêm người mượn khi `Phone` sai định dạng | DB trống bảng `Borrowers` | 1. Gửi `POST /api/Borrower` với số điện thoại chứa chữ cái hoặc quá ngắn.<br>2. Kiểm tra phản hồi. | `Phone` lần lượt là `"abc-invalid-phone"`, `"123"` | HTTP `400 Bad Request`, từ chối số điện thoại không hợp lệ. | Cả 2/2 trường hợp đều trả `201 Created` và lưu vào DB → **Lỗi `BUG-BRW-003`** (`CreateBorrower_InvalidPhoneFormat_ShouldReturnBadRequest`). | **Fail** |
| `TC_BRW_012` | Chặn thêm người mượn khi vượt độ dài tối đa schema DB qua HTTP | API chạy trên `EquipmentApiFactory` | 1. Gửi HTTP `POST /api/Borrower` vượt biên độ dài cho từng trường.<br>2. Kiểm tra HTTP status code. | `FullName` 101 ký tự; `Email` 151 ký tự; `Phone` 21 ký tự; `Department` 101 ký tự | HTTP `400 Bad Request` từ ModelState validation (`[StringLength]`), tránh lỗi truncation `500` trên SQL Server. | Cả 4/4 trường hợp trả `201 Created` do `BorrowerDTO` thiếu `[StringLength]` → **Lỗi `BUG-BRW-004`** (`HttpValidation_BorrowerExceedingMaxLengths_ShouldReturn400`). | **Fail** |
| `TC_BRW_013` | Chặn payload JSON có các trường bắt buộc mang giá trị `null` qua HTTP | API chạy trên `EquipmentApiFactory` | 1. Gửi HTTP `POST /api/Borrower` với JSON chứa `null` cho các trường non-nullable. | `{"fullName": null, "email": null, "phone": null, "department": null}` | HTTP `400 Bad Request` (ASP.NET Core `[ApiController]` model validation). | HTTP `400 Bad Request` (`HttpValidation_NullRequiredFieldPayload_Returns400`). | **Pass** |

---

## 3. Xem danh sách & Xử lý khi không tìm thấy người mượn (Read & Not Found)

| Test Case ID | Test Case Name | Preconditions | Test Steps | Test Data | Expected Result | Actual Result | Status |
|---|---|---|---|---|---|---|---|
| `TC_BRW_014` | Xem danh sách người mượn khi DB rỗng | Bảng `Borrowers` trống | 1. Gọi `GET /api/Borrower`. | Không có | HTTP `200 OK`, trả về mảng rỗng `[]`. | HTTP `200 OK`, danh sách rỗng `[]` (`GetBorrowers_WhenEmpty_ReturnsEmptyList`). | **Pass** |
| `TC_BRW_015` | Xem danh sách người mượn khi có nhiều bản ghi | Đã seed 3 người mượn trong DB | 1. Gọi `GET /api/Borrower`.<br>2. Đối chiếu số lượng và tên. | 3 bản ghi: `"Nguyen Van A"`, `"Tran Thi B"`, `"Le Van C"` | HTTP `200 OK`, trả về đủ 3 người mượn khớp dữ liệu. | HTTP `200 OK`, trả đủ 3 bản ghi khớp chính xác (`GetBorrowers_WithData_ReturnsAllBorrowers`). | **Pass** |
| `TC_BRW_016` | Xem chi tiết người mượn theo ID tồn tại | Đã có người mượn với `BorrowerId` hợp lệ | 1. Gọi `GET /api/Borrower/{id}`. | `id = seeded.BorrowerId` (`"Nguyen Van A"`) | HTTP `200 OK`, trả về đúng object `Borrower`. | HTTP `200 OK`, dữ liệu trả về khớp `BorrowerId`, `FullName`, `Email` (`GetBorrowerById_ExistingId_ReturnsOkWithBorrower`). | **Pass** |
| `TC_BRW_017` | Xử lý khi không tìm thấy người mượn theo ID không tồn tại | Không có bản ghi ID = `9999` | 1. Gọi `GET /api/Borrower/9999`. | `id = 9999` | HTTP `404 Not Found`. | HTTP `404 Not Found` (`GetBorrowerById_NonExistentId_ReturnsNotFound`). | **Pass** |
| `TC_BRW_018` | Xử lý khi truyền ID sai kiểu (không phải số nguyên) qua HTTP | API chạy trên `EquipmentApiFactory` | 1. Gọi HTTP `GET /api/Borrower/abc`. | `id = "abc"` | HTTP `404 Not Found` (khớp route constraint `{id:int}`). | HTTP `404 Not Found` (`HttpGetBorrower_NonNumericRouteId_ReturnsNotFound`). | **Pass** |

---

## 4. Tìm kiếm người mượn theo tên (Search by Name)

| Test Case ID | Test Case Name | Preconditions | Test Steps | Test Data | Expected Result | Actual Result | Status |
|---|---|---|---|---|---|---|---|
| `TC_BRW_019` | Tìm kiếm người mượn theo tên khớp chính xác qua API | Đã có 3 người mượn: `"Nguyen Van A"`, `"Tran Thi Bich"`, `"Tran Quoc Cuong"` | 1. Gửi `GET /api/Borrower?search=Nguyen%20Van%20A`.<br>2. Kiểm tra danh sách trả về. | `search = "Nguyen Van A"` | HTTP `200 OK`, chỉ trả về 1 bản ghi `"Nguyen Van A"`. | HTTP `200 OK` nhưng trả về **toàn bộ 3 bản ghi** (không lọc) → **Lỗi `BUG-BRW-005`** (`SearchBorrower_ExactName_ShouldReturnMatchingBorrower`). | **Fail** |
| `TC_BRW_020` | Tìm kiếm người mượn theo một phần tên, không phân biệt hoa/thường | Đã có 3 người mượn như `TC_BRW_019` | 1. Gửi `GET /api/Borrower?search=tran`.<br>2. Kiểm tra danh sách trả về. | `search = "tran"` | HTTP `200 OK`, chỉ trả về 2 bản ghi `"Tran Thi Bich"` và `"Tran Quoc Cuong"`. | HTTP `200 OK` nhưng trả về **toàn bộ 3 bản ghi** (gồm cả `"Nguyen Van A"`) → **Lỗi `BUG-BRW-005`** (`SearchBorrower_PartialNameCaseInsensitive_ShouldReturnMatches`). | **Fail** |
| `TC_BRW_021` | Tìm kiếm người mượn không có kết quả phù hợp | Đã có 3 người mượn như `TC_BRW_019` | 1. Gửi `GET /api/Borrower?search=KhongTonTaiXYZ`.<br>2. Kiểm tra danh sách trả về. | `search = "KhongTonTaiXYZ"` | HTTP `200 OK`, trả về mảng rỗng `[]`. | HTTP `200 OK` nhưng trả về **toàn bộ 3 bản ghi** thay vì mảng rỗng → **Lỗi `BUG-BRW-005`** (`SearchBorrower_NoMatches_ShouldReturnEmptyList`). | **Fail** |

---

## 5. Sửa thông tin người mượn (Update Borrower)

| Test Case ID | Test Case Name | Preconditions | Test Steps | Test Data | Expected Result | Actual Result | Status |
|---|---|---|---|---|---|---|---|
| `TC_BRW_022` | Sửa đầy đủ thông tin người mượn hợp lệ (kèm trim khoảng trắng) | Có người mượn `"Nguyen Van A"` trong DB | 1. Gọi `PUT /api/Borrower/{id}` với thông tin mới có khoảng trắng thừa.<br>2. Đọc lại từ DB. | `FullName="  Nguyen Van A Updated  "`, `Email="  new@lab.edu.vn  "`, `Phone="  0999888777  "`, `Department="  Robotics  "` | HTTP `200 OK`, DB lưu đầy đủ giá trị mới đã trim. | HTTP `200 OK`, DB cập nhật đúng 4 trường đã trim (`EditBorrower_AllFieldsValid_UpdatesDatabaseAndTrims`). | **Pass** |
| `TC_BRW_023` | Sửa thông tin liên hệ nhưng giữ nguyên `FullName` hiện tại | Có người mượn `"Nguyen Van A"` trong DB | 1. Gọi `PUT /api/Borrower/{id}` giữ nguyên `FullName`, đổi `Email`/`Phone`/`Department`.<br>2. Kiểm tra DB. | `FullName="Nguyen Van A"`, `Email="a.updated@lab.edu.vn"`, `Phone="0909999999"`, `Department="Automation"` | HTTP `200 OK`, cập nhật thành công (không tự báo trùng tên với chính nó). | HTTP `200 OK`, DB cập nhật đúng thông tin mới (`EditBorrower_KeepingSameFullName_Succeeds`). | **Pass** |
| `TC_BRW_024` | Chặn sửa `FullName` trùng với người mượn khác (exact / trim / case) | Có 2 người mượn: `"Nguyen Van A"` và `"Tran Thi B"` | 1. Gọi `PUT /api/Borrower/{idB}` đổi tên thành `"Nguyen Van A"` và `"  nguyen van a  "`.<br>2. Kiểm tra DB. | `FullName="Nguyen Van A"` / `"  nguyen van a  "` | HTTP `400 Bad Request` / `409 Conflict`; DB giữ nguyên `"Tran Thi B"`. | Cả 2/2 trường hợp trả `400 Bad Request`, DB giữ nguyên `"Tran Thi B"` (`EditBorrower_DuplicateFullNameOfAnother_Rejected`). | **Pass** |
| `TC_BRW_025` | Chặn sửa người mượn với `FullName` rỗng hoặc chỉ khoảng trắng | Có người mượn `"Nguyen Van A"` trong DB | 1. Gọi `PUT /api/Borrower/{id}` với `FullName=""` và `"   "`.<br>2. Kiểm tra DB. | `FullName=""` / `"   "` | HTTP `400 Bad Request`, DB giữ nguyên `"Nguyen Van A"`. | Cả 2/2 trường hợp trả `400 Bad Request`, DB giữ nguyên (`EditBorrower_BlankFullName_ReturnsBadRequest`). | **Pass** |
| `TC_BRW_026` | Chặn sửa người mượn khi `Email`, `Phone` hoặc `Department` rỗng / khoảng trắng | Có người mượn `"Nguyen Van A"` trong DB | 1. Gọi `PUT /api/Borrower/{id}` lần lượt với từng trường `Email=""`, `Phone="   "`, `Department=""`.<br>2. Kiểm tra phản hồi. | `Email=""`; `Phone="   "`; `Department=""` | HTTP `400 Bad Request`, DB giữ nguyên dữ liệu cũ. | Cả 3/3 trường hợp đều trả `200 OK` và ghi đè chuỗi rỗng vào DB → **Lỗi `BUG-BRW-001`** (`EditBorrower_BlankRequiredContactOrDepartment_ShouldReturnBadRequest`). | **Fail** |
| `TC_BRW_027` | Xử lý khi sửa người mượn không tồn tại | Không có ID = `9999` | 1. Gọi `PUT /api/Borrower/9999` với payload hợp lệ. | `id = 9999`, payload hợp lệ | HTTP `404 Not Found`. | HTTP `404 Not Found` (`EditBorrower_NonExistentId_ReturnsNotFound`). | **Pass** |

---

## 6. Xóa người mượn & Ràng buộc lịch sử mượn (Delete Borrower)

| Test Case ID | Test Case Name | Preconditions | Test Steps | Test Data | Expected Result | Actual Result | Status |
|---|---|---|---|---|---|---|---|
| `TC_BRW_028` | Xóa người mượn chưa có bản ghi mượn | Có 1 người mượn chưa có dòng nào trong `BorrowRecords` | 1. Gọi `DELETE /api/Borrower` với body `[id]`.<br>2. Kiểm tra DB. | `ids = [borrower.BorrowerId]` | HTTP `200 OK`, bản ghi bị xóa khỏi bảng `Borrowers`. | HTTP `200 OK`, bản ghi không còn trong DB (`DeleteBorrower_WithoutBorrowRecords_DeletesRecord`). | **Pass** |
| `TC_BRW_029` | Xóa hàng loạt nhiều người mượn chưa có bản ghi mượn | Có 3 người mượn `b1`, `b2`, `b3` đều chưa có bản ghi mượn | 1. Gọi `DELETE /api/Borrower` với `[b1, b2]`.<br>2. Kiểm tra các bản ghi còn lại. | `ids = [b1.BorrowerId, b2.BorrowerId]` | HTTP `200 OK`, xóa `b1` & `b2`, giữ nguyên `b3`. | HTTP `200 OK`, DB chỉ còn lại duy nhất `b3` (`DeleteBorrower_MultipleWithoutBorrowRecords_DeletesOnlySelected`). | **Pass** |
| `TC_BRW_030` | Từ chối xóa người mượn đang có phiếu mượn hoạt động | Người mượn có `BorrowRecord` & `BorrowDetail` đang `Borrowed` | 1. Gọi `DELETE /api/Borrower` với `[borrowerId]`.<br>2. Kiểm tra DB. | `ids = [borrower.BorrowerId]` | HTTP `400 Bad Request` (`"Cannot delete borrowers who have existing borrow records."`); người mượn và phiếu mượn được giữ nguyên. | HTTP `400 Bad Request` đúng thông báo, dữ liệu được bảo toàn (`DeleteBorrower_WithActiveBorrowRecord_BlockedAndPreserved`). | **Pass** |
| `TC_BRW_031` | Từ chối xóa người mượn đã có lịch sử mượn (dù đã trả hết thiết bị) | Người mượn có `BorrowRecord` & `BorrowDetail` đã có `ActualReturnDate` | 1. Gọi `DELETE /api/Borrower` với `[borrowerId]`.<br>2. Kiểm tra DB. | `ids = [borrower.BorrowerId]` | HTTP `400 Bad Request`, bảo toàn bản ghi người mượn cho lịch sử mượn. | HTTP `400 Bad Request`, bản ghi vẫn tồn tại trong DB (`DeleteBorrower_WithReturnedBorrowHistory_BlockedAndPreserved`). | **Pass** |
| `TC_BRW_032` | Xóa hàng loạt trộn lẫn (có và chưa có bản ghi mượn) phải từ chối nguyên tử | `b1` chưa có phiếu mượn; `b2` đã có phiếu mượn | 1. Gọi `DELETE /api/Borrower` với `[b1, b2]`.<br>2. Đếm lại số bản ghi trong DB. | `ids = [b1.BorrowerId, b2.BorrowerId]` | HTTP `400 Bad Request`, cả 2 người mượn đều không bị xóa. | HTTP `400 Bad Request`, DB vẫn còn đủ 2 người mượn (`DeleteBorrower_MixedBatchWithAndWithoutHistory_RejectsEntireBatchAtomically`). | **Pass** |
| `TC_BRW_033` | Chặn xóa khi danh sách ID rỗng hoặc `null` | DB sẵn sàng | 1. Gọi `DELETE /api/Borrower` với `[]` và `null`. | `ids = []` và `ids = null` | HTTP `400 Bad Request` (`"No borrower IDs provided."`). | Cả 2/2 trường hợp trả `400 Bad Request` (`DeleteBorrower_EmptyList_ReturnsBadRequest`, `DeleteBorrower_NullList_ReturnsBadRequest`). | **Pass** |
| `TC_BRW_034` | Xử lý khi xóa ID người mượn không tồn tại | Không có ID = `9999` trong DB | 1. Gọi `DELETE /api/Borrower` với `[9999]`.<br>2. Kiểm tra status code và response body. | `ids = [9999]` | HTTP `404 Not Found` hoặc `200 OK` kèm số bản ghi xóa = `0` (nhất quán với `CategoriesController`/`EquipmentController`). | Trả về `OkResult` (`200 OK` rỗng không kèm count `0` và không phải `404`) → **Lỗi `BUG-BRW-006`** (`DeleteBorrower_NonExistentId_ShouldReturnNotFoundOrZeroCount`). | **Fail** |
| `TC_BRW_035` | Kiểm tra ràng buộc khóa ngoại DB `ON DELETE RESTRICT` | Người mượn có `BorrowRecord` trong DB | 1. Gọi `context.Borrowers.Remove(entity)` và `SaveChanges()` trực tiếp ở tầng EF/DB. | `Borrower` đã liên kết với `BorrowRecord` | DB ném `DbUpdateException` vi phạm ràng buộc khóa ngoại. | Ném `DbUpdateException` đúng như thiết kế (`DbConstraint_DeleteBorrowerWithBorrowRecord_ThrowsForeignKeyException`). | **Pass** |

---

## 7. Kiểm thử tích hợp `INT-06` (Phối hợp Mạnh + Kiên + Hưng)

*Mục tiêu mục 5:* **Phiếu mượn liên kết đúng với người mượn và các thiết bị tương ứng** và truy xuất nhất quán dữ liệu người mượn qua chuỗi API–Database.

| Test Case ID | Test Case Name | Preconditions | Test Steps | Test Data | Expected Result | Actual Result | Status |
|---|---|---|---|---|---|---|---|
| `INT-06-01` | Tạo người mượn → tạo phiếu mượn → gán nhiều thiết bị & kiểm tra liên kết chéo | Có 1 danh mục và 2 thiết bị `Available` (`EQ-INT06-1`, `EQ-INT06-2`) | 1. `POST /api/Borrower`.<br>2. `POST /api/BorrowRecords` với `BorrowerId` vừa tạo.<br>3. `POST /api/BorrowDetail` cho cả 2 thiết bị.<br>4. Gọi `GET` kiểm tra `BorrowRecords`, `Borrower`, `BorrowDetail`, `Equipment`. | Người mượn `"Nguyen Van Manh"`, `BorrowDate=Today`, `ExpectedReturnDate=Today+5`, 2 thiết bị | Phiếu mượn gắn đúng `BorrowerId`; có 2 `BorrowDetail` gắn đúng 2 thiết bị; cả 2 thiết bị chuyển sang `Borrowed`; truy xuất ngược ra đúng tên người mượn. | Toàn bộ luồng `POST` và `GET` nhất quán 100%, 2 thiết bị chuyển sang `Borrowed` (`INT06_CreateBorrowRecordAndDetails_LinksBorrowerAndMultipleEquipmentsConsistently`). | **Pass** |
| `INT-06-02` | Từ chối tạo phiếu mượn với `BorrowerId` không tồn tại | Không có `BorrowerId = 9999` | 1. Gọi `POST /api/BorrowRecords` với `BorrowerId = 9999`.<br>2. Kiểm tra DB bảng `BorrowRecords`. | `BorrowerId = 9999`, `BorrowDate = Today`, `ExpectedReturnDate = Today+3` | HTTP `400 Bad Request` (`"Borrower does not exist."`), DB có 0 phiếu mượn. | HTTP `400 Bad Request`, thông báo `"Borrower does not exist."`, DB = 0 bản ghi (`INT06_CreateBorrowRecord_NonExistentBorrowerId_Rejected`). | **Pass** |
| `INT-06-03` | Từ chối sửa phiếu mượn gán sang `BorrowerId` không tồn tại | Có người mượn hợp lệ và 1 phiếu mượn liên kết | 1. Gọi `PUT /api/BorrowRecords/{recordId}` với `BorrowerId = 9999`.<br>2. Kiểm tra DB. | `BorrowerId = 9999` | HTTP `400 Bad Request`, `BorrowRecord.BorrowerId` giữ nguyên người mượn ban đầu. | HTTP `400 Bad Request`, giữ nguyên `BorrowerId` cũ (`INT06_EditBorrowRecord_NonExistentBorrowerId_RejectedAndPreserved`). | **Pass** |
| `INT-06-04` | Cập nhật thông tin người mượn vẫn giữ liên kết phiếu mượn và trả dữ liệu mới nhất | Người mượn `"Old Name"` đã có phiếu mượn | 1. Gọi `PUT /api/Borrower/{id}` đổi tên thành `"Updated Name"`, khoa `"Lab B"`.<br>2. Gọi `GET /api/BorrowRecords/{recordId}` rồi `GET /api/Borrower/{record.BorrowerId}`. | `FullName="Updated Name"`, `Department="Lab B"` | Liên kết `BorrowerId` không thay đổi; truy xuất người mượn từ phiếu mượn trả về `"Updated Name"` / `"Lab B"`. | HTTP `200 OK`, truy xuất từ phiếu mượn trả đúng thông tin mới nhất (`INT06_UpdateBorrowerInfo_PreservesBorrowRecordLinkAndReturnsLatestData`). | **Pass** |
| `INT-06-05` | Chặn xóa người mượn đã có phiếu mượn qua HTTP và bảo toàn toàn bộ chuỗi dữ liệu | Người mượn có phiếu mượn & thiết bị `EQ-LOCK-1` đang `Borrowed` | 1. Gửi HTTP `DELETE /api/Borrower` với `[borrowerId]`.<br>2. Gọi `GET` kiểm tra người mượn, phiếu mượn và trạng thái thiết bị. | `ids = [borrowerId]` | HTTP `400 Bad Request`; người mượn, phiếu mượn và trạng thái `Borrowed` của thiết bị giữ nguyên. | HTTP `400 Bad Request`, toàn bộ dữ liệu liên kết vẫn nguyên vẹn (`INT06_DeleteBorrowerWithBorrowRecord_ViaHttp_BlockedAndDataPreserved`). | **Pass** |
| `INT-06-06` | Truy xuất đủ nhiều phiếu mượn thuộc cùng một người mượn | 1 người mượn được tạo 2 phiếu mượn riêng biệt (`Record 1`, `Record 2`) | 1. Tạo người mượn và 2 phiếu mượn.<br>2. Gọi `GET /api/BorrowRecords` và lọc theo `BorrowerId`. | `Notes = "Record 1"`, `"Record 2"` | Trả về đúng 2 phiếu mượn khớp `BorrowerId` và ghi chú tương ứng. | Trả đủ 2 phiếu mượn khớp chính xác (`INT06_SingleBorrowerWithMultipleBorrowRecords_RetrievesAllLinkedRecords`). | **Pass** |

---

## 8. Kiểm thử giao diện WPF (Manual UI – Chưa thực thi tự động)

| Test Case ID | Test Case Name | Preconditions | Test Steps | Test Data | Expected Result | Actual Result | Status |
|---|---|---|---|---|---|---|---|
| `TC_BRW_UI_01` | Thêm, sửa, xóa, kiểm tra form và tìm kiếm client-side trên màn hình WPF `BorrowersView` | Backend API & SQL Server đang chạy; ứng dụng WPF mở tab `Borrowers` | 1. Để trống từng ô và nhấn `Add` kiểm tra `ValidateInputs()`.<br>2. Thêm người mượn hợp lệ, kiểm tra lưới `DgBorrowers`.<br>3. Nhập từ khóa vào `TxtSearch` kiểm tra lọc theo tên/email/SĐT/khoa.<br>4. Chọn dòng, sửa thông tin và nhấn `Update`.<br>5. Tích checkbox và nhấn `Delete` (cả trường hợp chưa có và đã có phiếu mượn). | Dữ liệu hợp lệ và dữ liệu rỗng | Hiển thị cảnh báo validation khi bỏ trống; lọc đúng theo từ khóa trên lưới; cập nhật/xóa và thông báo lỗi rõ ràng khi xóa người đã có phiếu mượn. | Ngoài phạm vi kiểm thử tự động API/DB (NUnit + SQLite in-memory); chưa tích hợp công cụ UI desktop automation (FlaUI/WinAppDriver) và chờ thực thi kiểm thử E2E khi nhóm ghép môi trường WPF + SQL Server chung. (Đã rà soát tĩnh `BorrowersView.xaml.cs`). | **Not Run** |
| `TC_BRW_UI_02` | Kiểm thử hiển thị liên kết Người mượn – Phiếu mượn trên WPF `BorrowingView` (`INT-06` UI) | Backend API & SQL Server đang chạy; đã có người mượn & thiết bị `Available` | 1. Mở tab `Borrowing`, kiểm tra `CboBorrower` hiển thị người mượn mới tạo.<br>2. Tạo phiếu mượn và gán thiết bị, kiểm tra cột `BorrowerName` và `BorrowedEquipments` trên `DgBorrowRecords`.<br>3. Sửa tên người mượn ở tab `Borrowers`, quay lại tab `Borrowing` xác nhận `BorrowerName` cập nhật theo. | Người mượn mới và 1 thiết bị `Available` | `CboBorrower` nạp đủ danh sách; `DgBorrowRecords` ánh xạ đúng `BorrowerName` từ `BorrowerId` và cập nhật khi sửa tên người mượn. | Ngoài phạm vi kiểm thử tự động API/DB; chưa tích hợp UI desktop automation (FlaUI/WinAppDriver) và chờ chạy E2E trên môi trường WPF + SQL Server chung của nhóm (tầng API–DB tương ứng đã đạt 6/6 Pass tại `INT-06-01`..`INT-06-06`). | **Not Run** |
