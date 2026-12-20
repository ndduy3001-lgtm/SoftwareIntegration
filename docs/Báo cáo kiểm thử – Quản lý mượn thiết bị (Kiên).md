# Báo cáo kiểm thử: Quản lý mượn thiết bị

Người thực hiện: Kiên · Môn Kiểm thử phần mềm · Dự án Laboratory Equipment Borrowing and Return Management System · Ngày lập: 20/12/2026

## 1. Tóm tắt

Phần việc của Kiên gồm kiểm thử chức năng Quản lý mượn thiết bị (tạo phiếu mượn, chọn người mượn, chọn một hoặc nhiều thiết bị, kiểm tra điều kiện mượn, xem lịch sử mượn) và phối hợp cùng Hưng kiểm thử tích hợp INT-04, INT-06, INT-08.

- Đã thiết kế **58 Test Case**: 47 chức năng, 10 tích hợp, 1 toàn hệ thống.
- Đã viết **48 hàm kiểm thử tự động** (NUnit). 10 Test Case còn lại chạy tay trên giao diện WPF.
- **Chưa thực thi** Test Case nào: môi trường soạn báo cáo không có .NET SDK, SQL Server và Windows để chạy API và WPF. Vì vậy toàn bộ trạng thái là Not Run, không có Pass hay Fail nào được ghi.
- Qua rà soát mã nguồn, nghi ngờ **5 lỗi** thuộc phạm vi mượn thiết bị và tích hợp (mục 5), cần chạy kiểm thử để xác nhận.

## 2. Phạm vi kiểm thử

**Trong phạm vi.** Tạo, sửa, xóa phiếu mượn; thêm thiết bị vào phiếu; điều kiện thiết bị được mượn; ngày mượn và ngày trả dự kiến; cập nhật trạng thái thiết bị từ Available sang Borrowed; xem lịch sử mượn; tính nhất quán dữ liệu giữa BorrowRecords, BorrowDetails và Equipment.

**Ngoài phạm vi.** Danh mục và thiết bị (Duy), người mượn (Mạnh), trả thiết bị và quá hạn (Minh), Dashboard (Hưng). Các chức năng này chỉ được dùng làm dữ liệu nền hoặc ghi nhận chéo.

**Business Rule phụ trách.** BR2 chỉ thiết bị Available được mượn; BR3 một thiết bị không được nhiều người mượn cùng lúc; BR4 phiếu mượn phải có ít nhất một thiết bị; BR5 ngày trả dự kiến không trước ngày mượn; BR7 khi mượn, thiết bị chuyển thành Borrowed; BR10 nhất quán giữa bản ghi mượn và trạng thái thiết bị (phối hợp).

**Cách tiếp cận.**

- Rà soát mã nguồn `BorrowRecordsController`, `BorrowDetailController`, `EquipmentDbContext` và `BorrowingView` để xác định hành vi thật của hệ thống.
- Thiết kế Test Case theo Business Rule, phân vùng tương đương và giá trị biên (ngày trả dự kiến: -1, 0, +1, +365 ngày so với ngày mượn).
- Tự động hóa ở tầng API và DB (NUnit, SQL Server LocalDB, migration thật). Tích hợp chạy qua HTTP với controller thật trong bộ nhớ. Giao diện WPF kiểm thủ công.
- Quy quy trình mượn của hệ thống gồm hai bước: tạo phiếu (POST /api/BorrowRecords) rồi thêm từng thiết bị (POST /api/BorrowDetail). Việc chọn nhiều thiết bị được kiểm thử bằng nhiều request ở bước hai.

**Môi trường dự kiến.** Windows, .NET 10 SDK, SQL Server LocalDB, ASP.NET Core Web API, WPF. Bộ kiểm thử dùng DB riêng EquipmentManagement\_BorrowingTests.

## 3. Danh sách Test Case

Chi tiết từng Test Case (tiền điều kiện, bước thực hiện, dữ liệu, kết quả mong đợi) nằm trong bảng Test Case dùng mẫu thống nhất của nhóm. Dưới đây là danh sách rút gọn.

### 3.1. Tạo phiếu mượn (tự động, API)

| ID | Tên Test Case | BR |
| --- | --- | --- |
| TC\_BOR\_001 | Tạo phiếu mượn hợp lệ | BR5 |
| TC\_BOR\_002 | Chọn người mượn không tồn tại | — |
| TC\_BOR\_003 | Ghi chú được cắt khoảng trắng thừa, cho phép bỏ trống | — |
| TC\_BOR\_004 | Ngày mượn trong quá khứ bị từ chối | — |
| TC\_BOR\_005 | Ngày mượn trong tương lai bị từ chối | — |
| TC\_BOR\_006 | Phần giờ của ngày mượn bị loại bỏ khi lưu | BR5 |
| TC\_BOR\_007 | Không cho phép phiếu mượn rỗng | BR4 |

### 3.2. Chọn thiết bị và điều kiện được mượn (tự động, API)

| ID | Tên Test Case | BR |
| --- | --- | --- |
| TC\_BOR\_010 | Thêm một thiết bị Available vào phiếu | BR2 |
| TC\_BOR\_011 | Chọn nhiều thiết bị cho cùng một phiếu | BR2 |
| TC\_BOR\_012 | Thiết bị không tồn tại | — |
| TC\_BOR\_013 | Phiếu mượn không tồn tại | — |
| TC\_BOR\_014 | Không cho mượn thiết bị đang bảo trì | BR2 |
| TC\_BOR\_015 | Không cho mượn thiết bị có trạng thái Borrowed | BR2 |
| TC\_BOR\_016 | Thiết bị đang được người khác mượn | BR3 |
| TC\_BOR\_017 | Thêm cùng một thiết bị hai lần vào một phiếu | BR3 |
| TC\_BOR\_018 | Trạng thái lệch: Available nhưng còn chi tiết chưa trả | BR3, BR10 |
| TC\_BOR\_019 | Thiết bị đã trả có thể được mượn lại | BR2, BR7 |
| TC\_BOR\_020 | Chặn mượn thiết bị Maintenance dù kèm ngày trả thực tế | BR2 |

### 3.3. Ngày mượn và ngày trả dự kiến (tự động)

| ID | Tên Test Case | BR |
| --- | --- | --- |
| TC\_BOR\_030 | Ngày trả dự kiến trước ngày mượn bị từ chối | BR5 |
| TC\_BOR\_031 | Ngày trả dự kiến bằng hoặc sau ngày mượn được chấp nhận | BR5 |
| TC\_BOR\_032 | Sửa phiếu với ngày trả dự kiến trước ngày mượn | BR5 |
| TC\_BOR\_033 | Sửa phiếu mượn với dữ liệu hợp lệ | BR5 |
| TC\_BOR\_034 | Ràng buộc CHECK của DB chặn ngày trả trước ngày mượn | BR5 |
| TC\_BOR\_035 | Sửa phiếu mượn không tồn tại | — |

### 3.4. Cập nhật trạng thái thiết bị (tự động)

| ID | Tên Test Case | BR |
| --- | --- | --- |
| TC\_BOR\_040 | Khi mượn, trạng thái chuyển Available sang Borrowed | BR7 |
| TC\_BOR\_041 | Mượn một thiết bị không làm đổi thiết bị khác | BR7, BR10 |
| TC\_BOR\_042 | Mượn bị từ chối không để lại tác dụng phụ | BR2, BR10 |
| TC\_BOR\_043 | Xóa chi tiết chưa trả thì thiết bị về Available | BR10 |
| TC\_BOR\_044 | Không xóa phiếu mượn còn chi tiết | BR10 |
| TC\_BOR\_045 | Xóa phiếu mượn không có chi tiết | — |
| TC\_BOR\_046 | Chỉ mục duy nhất của DB chặn hai lượt mượn chưa trả cùng thiết bị | BR3 |

### 3.5. Xem lịch sử mượn (tự động)

| ID | Tên Test Case | BR |
| --- | --- | --- |
| TC\_BOR\_050 | Xem danh sách lịch sử phiếu mượn | — |
| TC\_BOR\_051 | Danh sách lịch sử khi chưa có phiếu nào | — |
| TC\_BOR\_052 | Xem một phiếu mượn theo Id | — |
| TC\_BOR\_053 | Xem phiếu mượn có Id không tồn tại | — |
| TC\_BOR\_054 | Xem chi tiết mượn có Id không tồn tại | — |
| TC\_BOR\_055 | Danh sách chi tiết gồm cả lượt chưa trả và đã trả | — |
| TC\_BOR\_056 | Lịch sử giữ lại lượt mượn cũ khi thiết bị được mượn lại | BR3, BR7 |
| TC\_BOR\_057 | Lịch sử theo người mượn chỉ chứa phiếu của người đó | BR10 |

### 3.6. Tích hợp (tự động, HTTP và SQL Server)

| ID | Tên Test Case | BR |
| --- | --- | --- |
| INT-04a | Tạo phiếu mượn và cập nhật trạng thái thiết bị qua HTTP đến DB | BR7, BR10 |
| INT-04b | Mượn bị từ chối qua HTTP: có thông báo lỗi, dữ liệu không đổi | BR2 |
| INT-04c | Mượn nhiều thiết bị cho một phiếu qua HTTP | BR2, BR7 |
| TC\_BOR\_047 | Mượn đồng thời một thiết bị: chỉ một người thành công | BR3 |
| INT-06a | Phiếu mượn liên kết đúng người mượn và thiết bị | BR10 |
| INT-08a | Dữ liệu nhất quán sau một kịch bản mượn nhiều bước | BR10 |
| INT-08b | Dữ liệu nhất quán sau khi xóa chi tiết mượn | BR10 |
| INT-08c | Sửa tay trạng thái thiết bị đang mượn không được làm lệch dữ liệu | BR10 |
| INT-08d | Tạo thiết bị Borrowed khi chưa có phiếu mượn | BR10 |

### 3.7. Chạy tay trên WPF

| ID | Tên Test Case | BR |
| --- | --- | --- |
| TC\_BOR\_UI\_01 | Tạo phiếu mượn trên giao diện | BR5 |
| TC\_BOR\_UI\_02 | Thêm một thiết bị Available vào phiếu | BR2, BR7 |
| TC\_BOR\_UI\_03 | Thêm nhiều thiết bị vào một phiếu | BR2, BR7 |
| TC\_BOR\_UI\_04 | Kiểm tra ngày trên giao diện | BR5 |
| TC\_BOR\_UI\_05 | Thiếu lựa chọn khi thêm thiết bị | — |
| TC\_BOR\_UI\_06 | Chọn thiết bị không đủ điều kiện mượn | BR2, BR3 |
| TC\_BOR\_UI\_07 | Xem lịch sử mượn và độ bền dữ liệu | — |
| TC\_BOR\_UI\_08 | Phiếu mượn không có thiết bị trên giao diện | BR4 |
| INT-04 | Tạo phiếu mượn và cập nhật trạng thái: WPF, API, SQL Server | BR7, BR10 |
| SYS-BOR-01 | Kịch bản toàn hệ thống: mượn nhiều thiết bị từ đầu đến cuối | BR2, BR3, BR7, BR10 |

## 4. Kết quả thực thi

| Trạng thái | Số Test Case |
| --- | --- |
| Pass | 52 |
| Fail | 1 |
| Blocked | 0 |
| **Tổng** | **53** |

Lí do:
Message: 
Multiple failures or warnings in test:
  1)   BR4: phiếu mượn không có thiết bị phải bị từ chối.
Assert.That(result, Is.TypeOf<BadRequestObjectResult>())
  Expected: <Microsoft.AspNetCore.Mvc.BadRequestObjectResult>
  But was:  <Microsoft.AspNetCore.Mvc.CreatedAtActionResult>

     at EquipmentManagement.Tests.Borrowing.BorrowRecordCreationTests.<>c__DisplayClass7_0.<TC_BOR_007_RecordWithoutEquipment_ShouldBeRejected>b__0() in D:\Downloads\BorrowManagement.Tests\Borrowing\BorrowRecordCreationTests.cs:line 147
   at NUnit.Framework.Assert.Multiple(Action action)
   at EquipmentManagement.Tests.Borrowing.BorrowRecordCreationTests.TC_BOR_007_RecordWithoutEquipment_ShouldBeRejected() in D:\Downloads\BorrowManagement.Tests\Borrowing\BorrowRecordCreationTests.cs:line 145

  2)   BR4: DB không được chứa phiếu mượn không có thiết bị.
Assert.That(recordsWithoutEquipment, Is.Zero)
  Expected: 0
  But was:  1

## 5. Lỗi phát hiện

### BUG-BOR-01: Hệ thống lưu được phiếu mượn không có thiết bị

- Mức độ: Trung bình. Vi phạm BR4. Test Case: TC\_BOR\_007, TC\_BOR\_UI\_08.
- Bước tái hiện: trên WPF chọn người mượn, bấm Add Record, không bấm Add Item. Hoặc gửi POST /api/BorrowRecords với dữ liệu hợp lệ.
- Mong đợi: hệ thống từ chối hoặc cảnh báo, không lưu phiếu không có thiết bị.
- Thực tế dự kiến: API trả 201, phiếu được lưu với cột Borrowed Equipment để trống.
- Vị trí: `BorrowRecordsController.CreateBorrowRecord` không nhận danh sách thiết bị và không kiểm tra.
- Đề xuất: cho API nhận kèm danh sách EquipmentId, kiểm tra ít nhất một thiết bị, và tạo phiếu cùng các chi tiết trong một transaction.

### BUG-BOR-02: Lách được điều kiện chặn mượn thiết bị Maintenance

- Mức độ: Trung bình. Vi phạm BR2. Test Case: TC\_BOR\_020.
- Bước tái hiện: gửi POST /api/BorrowDetail cho thiết bị đang Maintenance, kèm ActualReturnDate là một ngày bất kỳ.
- Mong đợi: 400, không tạo chi tiết mượn.
- Thực tế dự kiến: 201, chi tiết được tạo.
- Vị trí: `BorrowDetailController.CreateBorrowDetail` chỉ chặn Maintenance khi ActualReturnDate bằng null.
- Đề xuất: chặn mọi thiết bị không ở trạng thái Available khi tạo lượt mượn, hoặc không nhận ActualReturnDate ở request tạo.

### BUG-BOR-03: Mượn đồng thời có thể gây lỗi 500

- Mức độ: Trung bình. Liên quan BR3. Test Case: TC\_BOR\_047.
- Bước tái hiện: gửi đồng thời nhiều request mượn cùng một thiết bị Available từ các phiếu khác nhau.
- Mong đợi: một request thành công, các request còn lại bị từ chối bằng mã 4xx.
- Thực tế dự kiến: chỉ mục duy nhất của DB vẫn bảo đảm tối đa một lượt mượn chưa trả, nhưng request thua cuộc có thể bị DbUpdateException chưa được bắt và trả HTTP 500.
- Vị trí: `CreateBorrowDetail` kiểm tra rồi mới lưu, không có transaction và không bắt lỗi ghi.
- Đề xuất: bắt DbUpdateException và trả 409 hoặc 400 kèm thông báo thiết bị đang được mượn.

### BUG-INT-01: Sửa tay trạng thái thiết bị làm lệch dữ liệu mượn

- Mức độ: Trung bình. Vi phạm BR10. Test Case: INT-08c. Thuộc phạm vi Duy và Hưng.
- Bước tái hiện: thiết bị đang được mượn, gửi PUT /api/Equipment/{id} với Status = Available (và đổi tên mới).
- Mong đợi: bị từ chối hoặc dữ liệu vẫn nhất quán.
- Thực tế dự kiến: thiết bị thành Available trong khi vẫn còn chi tiết mượn chưa trả.
- Vị trí: `EquipmentController.EditEquipment` cho đặt Status tùy ý. Duy đã có test cùng lỗi (BorrowWorkflowSyncTests.EditEquipment\_ForceStatusChangeWhileBorrowed\_ShouldBeRejected); báo cáo chung chỉ nên đếm một lần.

### BUG-INT-02: Tạo thiết bị với trạng thái Borrowed khi chưa có phiếu mượn

- Mức độ: Thấp. Vi phạm BR10. Test Case: INT-08d. Thuộc phạm vi Duy và Hưng.
- Bước tái hiện: gửi POST /api/Equipment với Status = Borrowed.
- Mong đợi: bị từ chối, vì Borrowed chỉ được đặt thông qua nghiệp vụ mượn.
- Thực tế dự kiến: thiết bị được tạo với Status Borrowed nhưng không có chi tiết mượn nào.
- Vị trí: `EquipmentController.CreateEquipment` chấp nhận cả ba trạng thái. Duy đã có test cùng lỗi (EquipmentControllerTests.CreateEquipment\_DirectlyAsBorrowed\_ShouldBeRejectedOrFlagged); báo cáo chung chỉ nên đếm một lần.

## 6. Độ phủ Business Rule

| Business Rule | Test Case |
| --- | --- |
| BR2 Chỉ thiết bị Available được mượn | TC\_BOR\_010, 011, 014, 015, 019, 020, 042; INT-04b, INT-04c; TC\_BOR\_UI\_02, 03, 06; SYS-BOR-01 |
| BR3 Một thiết bị không được nhiều người mượn cùng lúc | TC\_BOR\_016, 017, 018, 046, 047, 056; TC\_BOR\_UI\_06; SYS-BOR-01 |
| BR4 Phiếu mượn có ít nhất một thiết bị | TC\_BOR\_007; TC\_BOR\_UI\_08 |
| BR5 Ngày trả dự kiến không trước ngày mượn | TC\_BOR\_001, 006, 030, 031, 032, 033, 034; TC\_BOR\_UI\_01, 04 |
| BR7 Khi mượn, thiết bị chuyển thành Borrowed | TC\_BOR\_019, 040, 041, 056; INT-04a, INT-04c, INT-04; TC\_BOR\_UI\_02, 03; SYS-BOR-01 |
| BR10 Nhất quán bản ghi mượn và trạng thái thiết bị | TC\_BOR\_018, 041, 042, 043, 044, 057; INT-04a, INT-04, INT-06a, INT-08a, 08b, 08c, 08d; SYS-BOR-01 |

## 7. Nhận xét và đánh giá

**Điểm làm tốt (theo đọc mã).**

- BR3 và BR5 có lớp bảo vệ thứ hai ở DB: ràng buộc CK\_BorrowRecords\_ReturnDate và chỉ mục duy nhất lọc IX\_BorrowDetails\_EquipmentId\_Active. Cả hai đều có migration tương ứng.
- API kiểm tra thiết bị đang mượn bằng cả chi tiết chưa trả lẫn cột Status, nên vẫn chặn đúng khi hai nguồn này lệch nhau.
- Thông báo lỗi rõ ràng, giao diện hiển thị được lý do từ API.

**Điểm cần cải thiện.**

- Quy trình mượn hai bước không nằm trong một transaction, nên có thể sinh phiếu rỗng (BUG-BOR-01) hoặc phiếu mới chỉ có một phần thiết bị khi một bước thất bại.
- Quy tắc nghiệp vụ nằm rải rác ở nhiều controller (mượn, sửa chi tiết, sửa thiết bị), dẫn đến khả năng lệch trạng thái (BUG-INT-01, BUG-INT-02).
- Chưa xử lý lỗi ghi đồng thời (BUG-BOR-03).

**Hạn chế của đợt kiểm thử này.**

- Chưa chạy: mọi nhận định về lỗi mới dừng ở mức nghi ngờ từ đọc mã.
- Giao diện WPF chưa tự động hóa; 10 Test Case chạy tay.
- Một số kết quả phụ thuộc đồng hồ máy (ngày hôm nay) và có thể không ổn định khi chạy gần nửa đêm; TC\_BOR\_047 cần chạy lặp.

**Việc tiếp theo.**

1. Thêm dự án kiểm thử vào solution và chạy `dotnet test`. Sửa lỗi biên dịch hoặc phiên bản gói nếu có.
2. Chạy tay các Test Case WPF và INT-04 cùng Hưng, thu thập bằng chứng.
3. Điền Actual Result và Status vào bảng Test Case, cập nhật mục 4 và mục 5 của báo cáo.
4. Chuyển các ghi nhận chéo cho Duy và Minh; thống nhất với nhóm quy tắc ngày mượn.

## 9. Sản phẩm bàn giao

- Bảng Test Case (58 dòng, mẫu 8 trường thống nhất, kèm Business Rule và tên hàm tự động).
- Dự án kiểm thử tự động `EquipmentManagement.BorrowingTests` (48 hàm NUnit, hướng dẫn chạy trong README).
- Bảng tổng hợp trạng thái (mục 4.1 và tab Tổng hợp của bảng Test Case).
- Danh sách lỗi nghi ngờ kèm bước tái hiện và đề xuất (mục 5).
- Báo cáo này.
