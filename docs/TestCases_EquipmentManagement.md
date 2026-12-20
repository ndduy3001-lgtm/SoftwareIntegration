# Tài Liệu Test Case – Laboratory Equipment Borrowing and Return Management System

**Phạm vi:** Quản lý Thiết bị (`Equipment`), Danh mục (`Categories`), Người mượn (`Borrowers`), Tính duy nhất dữ liệu, Tìm kiếm & Lọc, và Đồng bộ trạng thái với Mượn/Trả (`BorrowRecords`, `BorrowDetails`).

**Quy ước:**
- **Mức ưu tiên:** `Critical` | `High` | `Medium` | `Low`
- **Loại:** `Positive` | `Negative` | `Boundary`
- **Cột Automation:** Tên hàm NUnit tương ứng trong `EquipmentManagement.Tests` (nếu có).

---

## 1. Quản lý Thiết bị – CRUD (`Equipment`)

| ID | Mục tiêu | Tiền đề | Dữ liệu đầu vào | Các bước thực hiện | Kết quả mong đợi | Mức ưu tiên | Loại | Automation |
|---|---|---|---|---|---|---|---|---|
| TC-EQ-001 | Thêm thiết bị mới hợp lệ với đầy đủ thông tin | Có Category ID=1 trong DB | `EquipmentCode="EQ-100"`, `EquipmentName="Oscilloscope Tektronix"`, `CategoryId=1`, `Status="Available"`, `Note="Lab A"` | 1. Gọi `POST /api/Equipment` với payload.<br>2. Truy vấn DB bảng `Equipment`. | HTTP `201 Created`, trả về object có `EquipmentId > 0`, các trường khớp dữ liệu đã trim. DB lưu đúng 1 bản ghi. | Critical | Positive | `CreateEquipment_ValidPayload_ReturnsCreatedAndPersists` |
| TC-EQ-002 | Thêm thiết bị với `Status` bỏ trống (null/empty) | Có Category ID=1 | `EquipmentCode="EQ-101"`, `EquipmentName="Power Supply"`, `CategoryId=1`, `Status=""` | 1. Gọi `POST /api/Equipment`.<br>2. Kiểm tra DB. | HTTP `201 Created`, `Status` mặc định là `"Available"`. | High | Boundary | `CreateEquipment_EmptyStatus_DefaultsToAvailable` |
| TC-EQ-003 | Thêm thiết bị có khoảng trắng đầu/cuối ở mã, tên, ghi chú | Có Category ID=1 | `Code="  EQ-102  "`, `Name="  Multimeter  "`, `Note="  New unit  "` | 1. Gọi `POST /api/Equipment`.<br>2. Kiểm tra DB. | HTTP `201 Created`, giá trị lưu DB đã được trim (`"EQ-102"`, `"Multimeter"`, `"New unit"`). | Medium | Boundary | `CreateEquipment_TrimsWhitespace_BeforePersisting` |
| TC-EQ-004 | Thêm thiết bị ở biên độ dài tối đa (`Code=20`, `Name=150`, `Note=255`) | Có Category ID=1 | `Code` dài 20 ký tự, `Name` dài 150 ký tự, `Note` dài 255 ký tự | 1. Gọi `POST /api/Equipment`. | HTTP `201 Created`, DB lưu đầy đủ độ dài. | Medium | Boundary | `CreateEquipment_MaxFieldLengths_ReturnsCreated` |
| TC-EQ-005 | Chặn thêm thiết bị khi mã hoặc tên rỗng / chỉ chứa khoảng trắng | Có Category ID=1 | `Code=""` hoặc `"   "`, `Name="Valid"` (và ngược lại) | 1. Gọi `POST /api/Equipment`. | HTTP `400 Bad Request`, không tạo bản ghi trong DB. | High | Negative | `CreateEquipment_MissingCodeOrName_ReturnsBadRequest` |
| TC-EQ-006 | Chặn thêm thiết bị với `CategoryId` không tồn tại | Không có Category ID=9999 | `Code="EQ-103"`, `Name="Signal Gen"`, `CategoryId=9999` | 1. Gọi `POST /api/Equipment`. | HTTP `400 Bad Request` (`"Category not found."`), DB không thay đổi. | High | Negative | `CreateEquipment_NonExistentCategory_ReturnsBadRequest` |
| TC-EQ-007 | Sửa đầy đủ thông tin thiết bị (tên mới, danh mục mới, ghi chú, trạng thái hợp lệ) | Có 2 Category (1, 2) và Equipment ID=1 (`EQ-001`, `Available`) | `Code="EQ-001-U"`, `Name="Updated Scope"`, `CategoryId=2`, `Status="Maintenance"`, `Note="Calibrating"` | 1. Gọi `PUT /api/Equipment/1`.<br>2. Đọc lại từ DB. | HTTP `200 OK`, trả về entity đã cập nhật; DB phản ánh toàn bộ giá trị mới. | Critical | Positive | `EditEquipment_AllFieldsValid_UpdatesDatabase` |
| TC-EQ-008 | Sửa ghi chú/trạng thái thiết bị nhưng **giữ nguyên tên thiết bị** | Có Equipment ID=1 (`Name="Digital Oscilloscope"`) | `Code="EQ-001"`, `Name="Digital Oscilloscope"`, `CategoryId=1`, `Status="Maintenance"`, `Note="Check probe"` | 1. Gọi `PUT /api/Equipment/1`.<br>2. Đọc lại từ DB. | HTTP `200 OK`, DB cập nhật `Status="Maintenance"` và `Note="Check probe"` (không báo trùng tên với chính nó). | Critical | Positive | `EditEquipment_KeepingSameName_ShouldSucceed` |
| TC-EQ-009 | Sửa thiết bị không tồn tại | Không có Equipment ID=9999 | Payload hợp lệ | 1. Gọi `PUT /api/Equipment/9999`. | HTTP `404 Not Found`. | High | Negative | `EditEquipment_NonExistentId_ReturnsNotFound` |
| TC-EQ-010 | Chặn sửa thiết bị khi mã hoặc tên rỗng / chỉ chứa khoảng trắng | Có Equipment ID=1 | `Code="   "`, `Name="Updated"` hoặc `Code="EQ-001"`, `Name=""` | 1. Gọi `PUT /api/Equipment/1`.<br>2. Kiểm tra DB. | HTTP `400 Bad Request`, DB giữ nguyên giá trị cũ. | High | Negative | `EditEquipment_BlankCodeOrName_ShouldReturnBadRequest` |
| TC-EQ-011 | Xem danh sách thiết bị khi DB rỗng | Bảng `Equipment` trống | Không có | 1. Gọi `GET /api/Equipment`. | HTTP `200 OK`, mảng JSON rỗng `[]`. | Medium | Boundary | `GetEquipment_WhenEmpty_ReturnsEmptyList` |
| TC-EQ-012 | Xem danh sách thiết bị khi có dữ liệu (và kiểm tra phân trang nếu có) | Có 3 thiết bị trong DB | `GET /api/Equipment` (và thử `?page=1&pageSize=2`) | 1. Gọi `GET /api/Equipment`. | HTTP `200 OK`, trả đủ 3 thiết bị. (Ghi chú: API chưa hỗ trợ phân trang server-side). | High | Positive | `GetEquipment_WithData_ReturnsAllItems` |
| TC-EQ-013 | Xem chi tiết thiết bị theo ID tồn tại / không tồn tại | Có Equipment ID=1 | `id=1` và `id=9999` | 1. Gọi `GET /api/Equipment/{id}`. | ID=1 → `200 OK` đúng thiết bị; ID=9999 → `404 Not Found`. | Medium | Positive/Negative | `GetEquipmentById_Existing_ReturnsOk` / `GetEquipmentById_NotFound_ReturnsNotFound` |
| TC-EQ-014 | Xóa thiết bị chưa từng có lịch sử mượn | Có Equipment ID=1, không có dòng nào trong `BorrowDetails` tham chiếu | `ids=[1]` | 1. Gọi `DELETE /api/Equipment` với body `[1]`.<br>2. Kiểm tra DB. | HTTP `200 OK`, trả về `1`; bản ghi đã bị xóa khỏi DB. | Critical | Positive | `DeleteEquipment_WithoutBorrowHistory_DeletesRecord` |
| TC-EQ-015 | Xóa hàng loạt nhiều thiết bị chưa có lịch sử mượn | Có Equipment ID=1, 2, 3 (chưa có `BorrowDetails`) | `ids=[1, 2]` | 1. Gọi `DELETE /api/Equipment` với `[1, 2]`. | HTTP `200 OK`, trả về `2`; chỉ còn lại ID=3 trong DB. | Medium | Positive | `DeleteEquipment_MultipleWithoutHistory_DeletesOnlySelected` |
| TC-EQ-016 | Chặn xóa thiết bị đã có lịch sử mượn (đang mượn hoặc đã trả) | Equipment ID=1 có bản ghi trong `BorrowDetails` | `ids=[1]` | 1. Gọi `DELETE /api/Equipment` với `[1]`.<br>2. Kiểm tra DB. | HTTP `400 Bad Request` (`"Cannot remove equipments that are in borrow record."`); thiết bị vẫn tồn tại trong DB. | Critical | Negative | `DeleteEquipment_WithBorrowHistory_BlockedAndPreserved` |
| TC-EQ-017 | Chặn xóa khi danh sách ID rỗng hoặc null | DB có dữ liệu | `ids=[]` | 1. Gọi `DELETE /api/Equipment`. | HTTP `400 Bad Request`. | Medium | Boundary | `DeleteEquipment_EmptyList_ReturnsBadRequest` |
| TC-EQ-018 | Xóa ID thiết bị không tồn tại | Không có Equipment ID=9999 | `ids=[9999]` | 1. Gọi `DELETE /api/Equipment`. | HTTP `200 OK` với count `0` (hành vi hiện tại; khuyến nghị cân nhắc `404`). | Low | Negative | `DeleteEquipment_NonExistentId_ReturnsZeroDeleted` |

---

## 2. Kiểm tra tính duy nhất (`Uniqueness`: Code & Name)

| ID | Mục tiêu | Tiền đề | Dữ liệu đầu vào | Các bước thực hiện | Kết quả mong đợi | Mức ưu tiên | Loại | Automation |
|---|---|---|---|---|---|---|---|---|
| TC-UNQ-001 | Thêm thiết bị trùng mã (exact match) | Đã có `EquipmentCode="EQ-001"` | `Code="EQ-001"`, `Name="Other Device"` | 1. Gọi `POST /api/Equipment`. | HTTP `400 Bad Request` hoặc `409 Conflict`, không tạo bản ghi mới. | Critical | Negative | `CreateEquipment_DuplicateCode_ExactOrTrimmed_Rejected` |
| TC-UNQ-002 | Thêm thiết bị trùng mã có khoảng trắng đầu/cuối | Đã có `EquipmentCode="EQ-001"` | `Code="  EQ-001  "`, `Name="Other Device"` | 1. Gọi `POST /api/Equipment`. | HTTP `400`/`409`, không tạo bản ghi mới. | High | Boundary | `CreateEquipment_DuplicateCode_ExactOrTrimmed_Rejected` |
| TC-UNQ-003 | Thêm thiết bị trùng mã khác hoa/thường | Đã có `EquipmentCode="EQ-001"` | `Code="eq-001"`, `Name="Other Device"` | 1. Gọi `POST /api/Equipment`. | HTTP `400`/`409` (chuẩn hóa không phân biệt hoa/thường trên mọi DB engine). | Critical | Negative | `CreateEquipment_DuplicateCode_DifferentCase_ShouldBeRejected` |
| TC-UNQ-004 | Sửa thiết bị đổi sang mã trùng thiết bị khác (exact / trim / case) | Có `EQ-001` (ID=1) và `EQ-002` (ID=2) | `PUT /api/Equipment/2` với `Code="EQ-001"`, `"  EQ-001  "`, `"eq-001"` | 1. Gọi `PUT /api/Equipment/2`. | HTTP `400`/`409`, DB giữ nguyên `EQ-002`. | Critical | Negative | `EditEquipment_DuplicateCodeOfAnother_Rejected` / `EditEquipment_DuplicateCodeDifferentCase_ShouldBeRejected` |
| TC-UNQ-005 | Thêm thiết bị trùng tên (exact match / trim / khác hoa thường) | Đã có `EquipmentName="Digital Oscilloscope"` | `Code="EQ-002"`, `Name="Digital Oscilloscope"` / `"  digital oscilloscope  "` | 1. Gọi `POST /api/Equipment`. | HTTP `400`/`409`, DB không tăng bản ghi. | High | Negative | `CreateEquipment_DuplicateName_Rejected` |
| TC-UNQ-006 | Sửa thiết bị đổi sang tên trùng thiết bị khác (exact / trim / case) | Có `"Scope A"` (ID=1) và `"Scope B"` (ID=2) | `PUT /api/Equipment/2` với `Name="  scope a  "` | 1. Gọi `PUT /api/Equipment/2`. | HTTP `400`/`409`, DB giữ nguyên `"Scope B"`. | High | Negative | `EditEquipment_DuplicateNameOfAnother_Rejected` |
| TC-UNQ-007 | Thêm danh mục trùng tên (exact / trim / khác hoa thường) | Đã có `CategoryName="Sensors"` | `CategoryName="  sensors  "` | 1. Gọi `POST /api/Categories`. | HTTP `400`/`409`, không tạo bản ghi mới. | High | Negative | `CreateCategory_DuplicateName_Rejected` |
| TC-UNQ-008 | Sửa mô tả danh mục nhưng giữ nguyên tên danh mục | Có Category ID=1 (`"Sensors"`) | `PUT /api/Categories/1` với `CategoryName="Sensors"`, `Description="Updated"` | 1. Gọi `PUT /api/Categories/1`. | HTTP `204 No Content`, DB cập nhật mô tả mới (không tự xung đột với chính nó). | Critical | Positive | `EditCategory_KeepingSameName_ShouldSucceed` |
| TC-UNQ-009 | Sửa danh mục đổi tên trùng danh mục khác | Có `"Sensors"` (ID=1) và `"Optics"` (ID=2) | `PUT /api/Categories/2` với `CategoryName="  sensors  "` | 1. Gọi `PUT /api/Categories/2`. | HTTP `400`/`409`, DB giữ nguyên `"Optics"`. | High | Negative | `EditCategory_DuplicateNameOfAnother_Rejected` |
| TC-UNQ-010 | Thêm người mượn trùng tên (exact / trim / khác hoa thường) | Đã có `FullName="Nguyen Van A"` | `FullName="  nguyen van a  "` | 1. Gọi `POST /api/Borrower`. | HTTP `400`/`409`, không tạo bản ghi mới. | High | Negative | `CreateBorrower_DuplicateFullName_Rejected` |
| TC-UNQ-011 | Sửa người mượn đổi tên trùng người mượn khác | Có `"Nguyen Van A"` (ID=1) và `"Tran Thi B"` (ID=2) | `PUT /api/Borrower/2` với `FullName="  nguyen van a  "` | 1. Gọi `PUT /api/Borrower/2`. | HTTP `400`/`409`, DB giữ nguyên `"Tran Thi B"`. | High | Negative | `EditBorrower_DuplicateFullNameOfAnother_ShouldBeRejected` |
| TC-UNQ-012 | Sửa danh mục với tên chỉ chứa khoảng trắng | Có Category ID=1 | `PUT /api/Categories/1` với `CategoryName="   "` | 1. Gọi `PUT /api/Categories/1`. | HTTP `400 Bad Request`. | High | Boundary | `EditCategory_WhitespaceOnlyName_ShouldReturnBadRequest` |

---

## 3. Tìm kiếm & Lọc thiết bị (`Search & Filter`)

| ID | Mục tiêu | Tiền đề | Dữ liệu đầu vào | Các bước thực hiện | Kết quả mong đợi | Mức ưu tiên | Loại | Automation |
|---|---|---|---|---|---|---|---|---|
| TC-SRCH-001 | Tìm kiếm theo mã thiết bị (khớp một phần, không phân biệt hoa/thường) | Có `EQ-OPT-01`, `EQ-OPT-02`, `EQ-ELC-01` | Keyword `"opt"` | 1. Gọi `GET /api/Equipment?search=opt` | Trả về đúng 2 thiết bị `EQ-OPT-01`, `EQ-OPT-02`. *(API hiện chưa hỗ trợ query param server-side; WPF lọc client-side)*. | High | Positive | `SearchEquipment_ByPartialCodeCaseInsensitive_ReturnsMatches` |
| TC-SRCH-002 | Tìm kiếm theo tên thiết bị (khớp một phần, không phân biệt hoa/thường) | Có `"Digital Oscilloscope"`, `"Analog Multimeter"` | Keyword `"oscillo"` | 1. Gọi `GET /api/Equipment?search=oscillo` | Trả về đúng 1 thiết bị `"Digital Oscilloscope"`. | High | Positive | `SearchEquipment_ByPartialNameCaseInsensitive_ReturnsMatches` |
| TC-SRCH-003 | Tìm kiếm không có kết quả phù hợp | Có dữ liệu thiết bị | Keyword `"XYZ-NOT-FOUND"` | 1. Gọi `GET /api/Equipment?search=XYZ-NOT-FOUND` | Trả về mảng rỗng `[]`. | Medium | Negative | `SearchEquipment_NoMatches_ReturnsEmptyList` |
| TC-SRCH-004 | Lọc thiết bị theo danh mục (`CategoryId`) | Có 2 danh mục (cat1: 2 TB, cat2: 1 TB) | `categoryId={cat1}` | 1. Gọi `GET /api/Equipment?categoryId={cat1}` | Trả về đúng 2 thiết bị thuộc `cat1`. | High | Positive | `FilterEquipment_ByCategoryId_ReturnsOnlyMatchingCategory` |
| TC-SRCH-005 | Lọc thiết bị theo trạng thái (`Status`) | Có TB `Available`, `Borrowed`, `Maintenance` | `status=Maintenance` | 1. Gọi `GET /api/Equipment?status=Maintenance` | Trả về đúng các thiết bị đang `Maintenance`. | High | Positive | `FilterEquipment_ByStatus_ReturnsOnlyMatchingStatus` |
| TC-SRCH-006 | Kết hợp tìm kiếm + lọc danh mục + lọc trạng thái | Có nhiều thiết bị thuộc các danh mục & trạng thái khác nhau | `search=scope&categoryId={cat1}&status=Available` | 1. Gọi API kết hợp cả 3 tiêu chí. | Chỉ trả về các thiết bị thỏa đồng thời cả 3 điều kiện. | High | Positive | `SearchAndFilterEquipment_Combined_ReturnsExactMatches` |

---

## 4. Trạng thái thiết bị & Đồng bộ mượn/trả (`Status & Workflow Sync`)

| ID | Mục tiêu | Tiền đề | Dữ liệu đầu vào | Các bước thực hiện | Kết quả mong đợi | Mức ưu tiên | Loại | Automation |
|---|---|---|---|---|---|---|---|---|
| TC-STS-001 | Tạo thiết bị với trạng thái hợp lệ `Available` / `Maintenance` | Có Category ID=1 | `Status="Available"`, `"Maintenance"` | 1. Gọi `POST /api/Equipment`. | HTTP `201 Created`, lưu đúng `Status`. | Critical | Positive | `CreateEquipment_ValidAllowedStatus_Succeeds` |
| TC-STS-002 | Kiểm tra tạo thiết bị trực tiếp với trạng thái `Borrowed` khi chưa có `BorrowDetail` | Có Category ID=1 | `Status="Borrowed"` | 1. Gọi `POST /api/Equipment`. | Theo spec, chỉ được chuyển `Borrowed` qua nghiệp vụ mượn — từ chối hoặc cảnh báo mất đồng bộ. | High | Negative | `CreateEquipment_DirectlyAsBorrowed_ShouldBeRejectedOrFlagged` |
| TC-STS-003 | Từ chối trạng thái ngoài danh sách (`Retired`, `Broken`, `available`) | Có Category ID=1 / Equipment ID=1 | `Status="Retired"`, `"Broken"`, `"Unknown"` | 1. Gọi `POST` / `PUT /api/Equipment`. | HTTP `400 Bad Request` (`"Invalid status (Available, Borrowed, Maintenance)."`). | Critical | Negative | `CreateEquipment_InvalidStatus_ReturnsBadRequest` / `EditEquipment_InvalidStatus_ReturnsBadRequest` |
| TC-STS-004 | Mượn thiết bị `Available` tự động chuyển sang `Borrowed` | Equipment ID=1 (`Available`), có `BorrowRecord` | `POST /api/BorrowDetail` với `ActualReturnDate=null` | 1. Gọi `POST /api/BorrowDetail`.<br>2. Kiểm tra `Equipment.Status`. | HTTP `201 Created`, `Equipment.Status` chuyển thành `"Borrowed"`. | Critical | Positive | `CreateBorrowDetail_AvailableEquipment_SetsStatusToBorrowed` |
| TC-STS-005 | Chặn mượn thiết bị đang `Borrowed` hoặc `Maintenance` | Equipment đang `Borrowed` hoặc `Maintenance` | `POST /api/BorrowDetail` với `ActualReturnDate=null` | 1. Gọi `POST /api/BorrowDetail`. | HTTP `400 Bad Request`, không tạo `BorrowDetail`. | Critical | Negative | `CreateBorrowDetail_NonAvailableEquipment_ReturnsBadRequest` |
| TC-STS-006 | Trả thiết bị bình thường chuyển về `Available` | `BorrowDetail` đang active, `Equipment.Status="Borrowed"` | `PUT /api/BorrowDetail/{id}` với `ActualReturnDate=today`, `ReturnCondition="Available"` | 1. Gọi `PUT /api/BorrowDetail/{id}`.<br>2. Kiểm tra `Equipment.Status`. | HTTP `204 No Content`, `Equipment.Status` = `"Available"`. | Critical | Positive | `EditBorrowDetail_ReturnAsAvailable_SetsEquipmentAvailable` |
| TC-STS-007 | Trả thiết bị hư hỏng chuyển về `Maintenance` | `BorrowDetail` đang active, `Equipment.Status="Borrowed"` | `PUT /api/BorrowDetail/{id}` với `ActualReturnDate=today`, `ReturnCondition="Maintenance"` | 1. Gọi `PUT /api/BorrowDetail/{id}`.<br>2. Kiểm tra `Equipment.Status`. | HTTP `204 No Content`, `Equipment.Status` = `"Maintenance"`. | Critical | Positive | `EditBorrowDetail_ReturnAsMaintenance_ShouldSetEquipmentMaintenance` |
| TC-STS-008 | Xóa `BorrowDetail` đang active hoàn trả trạng thái thiết bị về `Available` | `BorrowDetail` active, `Equipment.Status="Borrowed"` | `DELETE /api/BorrowDetail` với `[detailId]` | 1. Gọi `DELETE /api/BorrowDetail`.<br>2. Kiểm tra `Equipment.Status`. | HTTP `200 OK`, `BorrowDetail` bị xóa, `Equipment.Status` = `"Available"`. | High | Positive | `DeleteBorrowDetail_ActiveDetail_RestoresEquipmentToAvailable` |
| TC-STS-009 | Chặn đổi trạng thái thủ công của thiết bị đang `Borrowed` sang `Available`/`Maintenance` khi chưa trả | Có `BorrowDetail` active cho Equipment ID=1 | `PUT /api/Equipment/1` với `Status="Available"` | 1. Gọi `PUT /api/Equipment/1`. | HTTP `400 Bad Request` để giữ đồng bộ với `BorrowDetails`. | High | Negative | `EditEquipment_ForceStatusChangeWhileBorrowed_ShouldBeRejected` |
| TC-STS-010 | Ràng buộc DB `CHECK` constraint `CK_Equipment_Status` | Kết nối trực tiếp DB | Insert/Update `Status='Invalid'` qua SQL | 1. Chạy SQL thô vi phạm constraint. | DB ném ngoại lệ vi phạm `CHECK` constraint. | Medium | Negative | `DbConstraint_EquipmentInvalidStatus_ThrowsException` |

---

## 5. Quản lý Danh mục (`Categories`)

| ID | Mục tiêu | Tiền đề | Dữ liệu đầu vào | Các bước thực hiện | Kết quả mong đợi | Mức ưu tiên | Loại | Automation |
|---|---|---|---|---|---|---|---|---|
| TC-CAT-001 | Thêm danh mục hợp lệ | DB trống | `CategoryName="  Optics  "`, `Description="  Optical tools  "` | 1. Gọi `POST /api/Categories`. | HTTP `201 Created`, lưu giá trị đã trim vào DB. | Critical | Positive | `CreateCategory_ValidPayload_ReturnsCreatedAndPersists` |
| TC-CAT-002 | Chặn thêm danh mục tên rỗng / khoảng trắng | DB trống | `CategoryName=""` hoặc `"   "` | 1. Gọi `POST /api/Categories`. | HTTP `400 Bad Request`. | High | Negative | `CreateCategory_BlankName_ReturnsBadRequest` |
| TC-CAT-003 | Sửa danh mục (đổi tên + mô tả) | Có Category ID=1 | `CategoryName="New Name"`, `Description="New Desc"` | 1. Gọi `PUT /api/Categories/1`. | HTTP `204 No Content`, DB cập nhật đúng. | Critical | Positive | `EditCategory_ValidNewNameAndDescription_UpdatesDatabase` |
| TC-CAT-004 | Sửa danh mục không tồn tại | Không có ID=9999 | Payload hợp lệ | 1. Gọi `PUT /api/Categories/9999`. | HTTP `404 Not Found`. | High | Negative | `EditCategory_NonExistentId_ReturnsNotFound` |
| TC-CAT-005 | Xóa danh mục chưa gắn thiết bị nào | Category ID=1 không có Equipment | `ids=[1]` | 1. Gọi `DELETE /api/Categories`. | HTTP `200 OK`, count `1`; DB không còn ID=1. | Critical | Positive | `DeleteCategory_WithoutEquipment_DeletesRecord` |
| TC-CAT-006 | Chặn xóa danh mục đang có thiết bị gắn vào | Category ID=1 có Equipment tham chiếu | `ids=[1]` | 1. Gọi `DELETE /api/Categories`. | HTTP `400 Bad Request`, danh mục vẫn còn trong DB. | Critical | Negative | `DeleteCategory_WithAssignedEquipment_BlockedAndPreserved` |
| TC-CAT-007 | Chặn xóa danh mục với danh sách ID rỗng | DB có dữ liệu | `ids=[]` | 1. Gọi `DELETE /api/Categories`. | HTTP `400 Bad Request`. | Medium | Boundary | `DeleteCategory_EmptyList_ReturnsBadRequest` |

