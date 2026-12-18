# Kiểm thử đồng thời, toàn vẹn dữ liệu và phục hồi

Ngày 18/12/2026 · HotelManagementApp · nhánh `CNPM_phamdangkhoi` · nền mã `8864f8f`

**Kết quả cục bộ cuối cùng đạt 149/149 ca** gồm 40 ca xUnit đơn vị, 93 ca xUnit tích hợp, 4 ca Vitest, 11 ca trình duyệt và 1 ca hiệu năng kèm in. Lượt SQL cuối trên `localhost` không bỏ qua ca nào. Biên bản dùng `Reliability_net10.0_20261218231908.trx` và `Reliability_net10.0_20261218232034.trx`. Kết quả này chưa bao gồm trạng thái CI trên GitHub.

## Đọc kết quả

Mỗi dòng dữ liệu của một bài kiểm thử tham số hóa được xUnit chạy và báo cáo riêng. Đợt này bổ sung 105 ca, gồm 20 ca đơn vị và 85 ca tích hợp. Bộ kiểm thử cũ có 44 ca. Các lượt chạy lại, các lần thử lại giao dịch, 15 phép đo tốc độ và số yêu cầu gửi trong một đợt tải đều không cộng thêm vào tổng.

| Nhóm | Số ca mới | Mã kiểm thử |
|---|---:|---|
| Giá trị biên và chuẩn hóa hồ sơ | 20 | [GuestBoundaryTests](../tests/UnitTests/GuestBoundaryTests.cs) |
| Ràng buộc dữ liệu SQL | 15 | [DatabaseRejectsInvalidWrite](../tests/IntegrationTests/DataAndAccessTests.cs) |
| Phân quyền API | 15 | [AccessMatrix](../tests/IntegrationTests/DataAndAccessTests.cs) |
| Tranh chấp giữa hai lễ tân | 15 | [ConcurrentDeskTests](../tests/IntegrationTests/ConcurrentDeskTests.cs) |
| Gửi nhiều yêu cầu đồng thời | 8 | [BurstOnOneRoom và ReadBurst](../tests/IntegrationTests/ConcurrentDeskTests.cs) |
| Deadlock và tính nguyên tử của giao dịch | 10 | [DeadlockAndTransactionTests](../tests/IntegrationTests/DeadlockAndTransactionTests.cs) |
| Nhật ký | 12 | [AuditTests](../tests/IntegrationTests/AuditTests.cs) |
| Mất kết nối ngay trước khi xác nhận giao dịch | 10 | [RecoveryTests](../tests/IntegrationTests/RecoveryTests.cs) |

## Cách tái hiện

Chạy từ thư mục gốc của repo trên Windows, dùng SQL Server dành cho kiểm thử với tài khoản Windows có quyền tạo và dọn CSDL. Bộ kiểm thử tự sinh tên CSDL và mật khẩu. Khi thiếu `TEST_SQL_SERVER`, xUnit sẽ bỏ qua các ca cần SQL. Không coi lượt đó là nghiệm thu đầy đủ.

```powershell
$env:TEST_SQL_SERVER = 'localhost'
dotnet test HotelManagementApp.slnx -c Release --logger "trx;LogFilePrefix=Reliability"
```

Kết quả TRX nằm trong thư mục `TestResults` của hai dự án kiểm thử. [Fixture](../tests/IntegrationTests/ReliabilityFixture.cs) tạo hai tài khoản lễ tân khác nhau. Các lớp SQL dùng CSDL riêng và chạy lần lượt. Các yêu cầu tranh chấp trong từng ca cùng chờ tín hiệu xuất phát. Để chạy riêng 85 ca tích hợp mới, dùng `dotnet test tests/IntegrationTests -c Release --filter FullyQualifiedName~ReliabilityTests` sau khi đặt biến môi trường trên.

## Kết quả và giới hạn

- Khi 100 yêu cầu đặt cùng phòng được gửi từ hai tài khoản vào máy chủ thử ASP.NET Core trong tiến trình, kiểm tra có đúng một phản hồi 200, 99 phản hồi 409, một bản ghi nghiệp vụ và một dòng nhật ký. Mức tải này không đại diện cho 100 máy trạm độc lập hoặc tải kéo dài qua mạng.
- Hai kết nối SQL khóa hai phòng theo thứ tự ngược nhau trong CSDL thử. Kiểm tra SQL Server chọn giao dịch của ứng dụng làm nạn nhân, ghi cảnh báo 1205 và chạy lại từ đầu. Khi cả ba lần đều gặp deadlock, không còn phiếu, khách hoặc nhật ký thành công của yêu cầu này. Lỗi hết thời gian chờ hoặc mất kết nối không được tự động gửi lại.
- Chủ động đóng kết nối sau khi ghi SQL và trước COMMIT. So sánh số dòng trong 12 bảng bằng kết nối mới, kiểm tra lại tiền cọc, trạng thái phòng và chi tiết phiếu liên quan. Chưa mô phỏng mất điện toàn máy, tắt dịch vụ SQL Server hoặc mất phản hồi sau khi máy chủ đã commit.
- Kiểm tra quyền truy cập qua API, trường dữ liệu trong nhật ký nghiệp vụ và nội dung cảnh báo deadlock. Quyền sửa trực tiếp bảng của quản trị viên SQL và hệ thống thu log hạ tầng nằm ngoài phạm vi.
- API cập nhật hồ sơ khách yêu cầu gửi lại trường `version` từ lần tải hồ sơ. Nếu dữ liệu đã thay đổi hoặc thiếu phiên bản, API trả 409. Ứng dụng giữ bản nhập và tải lại danh sách để nhân viên đối chiếu. Cơ chế này áp dụng cho chức năng sửa hồ sơ khách. Không cần migration mới.
- [Kịch bản Chrome](../tests/E2ETests/phase3.spec.js) kiểm tra bổ sung hai cửa sổ cùng sửa một hồ sơ trong luồng đang có. Số kịch bản trình duyệt không thay đổi.

## Lịch sử chạy và cách đối chiếu

| Lượt | Kết quả | Ghi nhận |
|---|---|---|
| SQL Server localhost, trước khi tách kết nối | 92/93 tích hợp | Kết nối Shared Memory bị ngắt khi tạo dữ liệu cho ca nhật ký thanh toán |
| SQL Server localhost, chỉ tách kết nối gây lỗi | 91/93 tích hợp | Hai ca deadlock bị gián đoạn trong bước tạo phòng thử |
| LocalDB đối chiếu | 90/93 tích hợp | Named Pipes bị gián đoạn ở bước tạo phòng của hai ca phục hồi và dọn CSDL của một ca thanh toán |
| Tách kết nối, trước khi sửa bước dọn | 90/93 tích hợp | Các ca mới đạt. Ba lớp cũ lỗi khi xóa CSDL còn kết nối mở và fixture mới cũng báo lỗi dọn. Đã dọn riêng theo GUID |
| Chrome qua bản dựng Vite và API thật | 11/11 | Chạy một worker, CSDL mới, xác nhận giữ bản nháp khi hai người cùng sửa |
| Hiệu năng và PDF | 1/1 | 50 phòng, 300 phiếu thuê, 15/15 lần đo đạt. In hóa đơn 3 trang và báo cáo 1 trang |
| React | 4/4 | ESLint, Prettier và Vite build đều hoàn tất |

Các lỗi kết nối xảy ra trước khi tạo deadlock hoặc khi dọn dữ liệu, tách biệt với những lỗi được chủ động tạo trong bài thử. Sau các lượt trên, kết nối chuẩn bị, kiểm tra và mô phỏng lỗi đã tách khỏi nhóm kết nối HTTP. Khi dọn, bộ kiểm thử xác thực tên CSDL theo GUID, giải phóng kết nối của riêng CSDL đó rồi dùng kết nối mới đến master. Không tự chạy lại ca thất bại để che lỗi.

| Chỉ tiêu | Lượt 1 (ms) | Lượt 2 (ms) | Lượt 3 (ms) | Giới hạn (ms) |
|---|---:|---:|---:|---:|
| PERF-01 | 740 | 79 | 53 | 2.000 |
| PERF-02 | 948 | 469 | 407 | 2.000 |
| PERF-03 | 486 | 312 | 325 | 3.000 |
| PERF-04 | 1.107 | 229 | 230 | 3.000 |
| PERF-05 | 487 | 354 | 325 | 5.000 |

## Chi tiết từng ca bổ sung

Mỗi dòng tương ứng một kết quả TRX. Trong kiểm thử lịch, 0 là ngày chạy theo giờ Việt Nam. Khoảng [a, b) nhận ngày a và trả ngày b. Các lệnh kiểm tra ràng buộc chỉ chạy trên CSDL thử trong giao dịch có hoàn tác. Mã CUT chỉ các ca ngắt kết nối trước khi xác nhận giao dịch.

| Mã | Thao tác hoặc đầu vào | Mong đợi | Kết quả |
|---|---|---|---|
| AUTH-01 | Quản trị · GET /api/guests | HTTP 403 và no-store | Đạt |
| AUTH-02 | Quản trị · GET /api/reservations | HTTP 403 và no-store | Đạt |
| AUTH-03 | Quản trị · GET /api/revenue-reports | HTTP 403 và no-store | Đạt |
| AUTH-04 | Quản trị · GET /api/stays/import/template | HTTP 403 và no-store | Đạt |
| AUTH-05 | Quản trị · POST /api/invoices | HTTP 403 và no-store | Đạt |
| AUTH-06 | Lễ tân · POST /api/access/accounts | HTTP 403 và no-store | Đạt |
| AUTH-07 | Lễ tân · POST /api/services | HTTP 403 và no-store | Đạt |
| AUTH-08 | Lễ tân · POST /api/session/role | HTTP 403 và no-store | Đạt |
| AUTH-09 | Lễ tân · PUT /api/access/roles/3 | HTTP 403 và no-store | Đạt |
| AUTH-10 | Lễ tân · PUT /api/rules/max-guests | HTTP 403 và no-store | Đạt |
| AUTH-11 | Chưa đăng nhập · GET /api/access/audit | HTTP 401 và no-store | Đạt |
| AUTH-12 | Chưa đăng nhập · GET /api/guests/history | HTTP 401 và no-store | Đạt |
| AUTH-13 | Chưa đăng nhập · GET /api/invoices | HTTP 401 và no-store | Đạt |
| AUTH-14 | Chưa đăng nhập · GET /api/rooms | HTTP 401 và no-store | Đạt |
| AUTH-15 | Chưa đăng nhập, thiếu X-Hotel-Request · POST /api/reservations | HTTP 400 và no-store | Đạt |
| LOG-01 | Lập phiếu đặt phòng | Một dòng đúng tài khoản, đối tượng, thời điểm | Đạt |
| LOG-02 | Lập hóa đơn thanh toán | Một dòng đúng tài khoản, đối tượng, thời điểm | Đạt |
| LOG-03 | Thêm hồ sơ khách hàng | Một dòng đúng tài khoản, đối tượng, thời điểm | Đạt |
| LOG-04 | Thêm dịch vụ | Một dòng đúng tài khoản, đối tượng, thời điểm | Đạt |
| LOG-05 | Nhận phòng trực tiếp | Một dòng đúng tài khoản, đối tượng, thời điểm | Đạt |
| LOG-06 | Ghi nhận sử dụng dịch vụ | Một dòng đúng tài khoản, đối tượng, thời điểm | Đạt |
| LOG-07 | Đối chiếu thông tin trong bảng nhật ký | Không có số giấy tờ thử, mật khẩu thử hay chuỗi băm mật khẩu | Đạt |
| LOG-08 | Ghi 102 dòng nhật ký | API trả 100 dòng mới nhất theo mã giảm dần | Đạt |
| LOG-09 | DELETE trực tiếp vào bản ghi qua API quản trị | 404 hoặc 405, giữ bản ghi cũ | Đạt |
| LOG-10 | PUT trực tiếp vào bản ghi qua API quản trị | 404 hoặc 405, giữ bản ghi cũ | Đạt |
| LOG-11 | Tiền cọc âm | HTTP 400, không ghi thành công | Đạt |
| LOG-12 | Tên dịch vụ đủ 100 ký tự | Lưu nguyên tên, giữ mã khi rút gọn nhật ký | Đạt |
| RACE-01 | Đặt hai khoảng ngày [0, 2) và [0, 2) | 1 phiếu, khớp khách và người ghi nhật ký | Đạt |
| RACE-02 | Đặt hai khoảng ngày [0, 2) và [2, 3) | 2 phiếu, khớp khách và người ghi nhật ký | Đạt |
| RACE-03 | Đặt hai khoảng ngày [1, 3) và [2, 5) | 1 phiếu, khớp khách và người ghi nhật ký | Đạt |
| RACE-04 | Đặt hai khoảng ngày [1, 4) và [1, 2) | 1 phiếu, khớp khách và người ghi nhật ký | Đạt |
| RACE-05 | Đặt hai khoảng ngày [2, 5) và [1, 6) | 1 phiếu, khớp khách và người ghi nhật ký | Đạt |
| RACE-06 | Đặt hai khoảng ngày [4, 5) và [1, 2) | 2 phiếu, khớp khách và người ghi nhật ký | Đạt |
| RACE-07 | Hai hóa đơn cùng nhóm phòng, đảo thứ tự mã phiếu | Một hóa đơn chứa đủ hai dòng | Đạt |
| RACE-08 | Tạo trùng giấy tờ | Chỉ có một hồ sơ | Đạt |
| RACE-09 | Đổi hai phòng ngược chiều, khác ngày | Cả hai đổi thành công | Đạt |
| RACE-10 | Đổi hai phòng ngược chiều, trùng ngày | Cả hai bị từ chối, giữ phòng cũ | Đạt |
| RACE-11 | Ghi dịch vụ cùng lúc chốt hóa đơn theo giá cũ | Chỉ một thao tác thành công | Đạt |
| RACE-12 | Hai người sửa cùng phiên bản hồ sơ | Một cập nhật thành công, một 409, đúng một nhật ký sửa | Đạt |
| RACE-13 | Hai người nhận cùng phiếu đặt | Một phiếu thuê, cọc 80.000 đ | Đạt |
| RACE-14 | Cùng ghi một dịch vụ với số lượng 1 và 2 | Tổng bằng ba lần đơn giá | Đạt |
| RACE-15 | Nhận trực tiếp đồng thời với đặt phòng | Một giao dịch được lưu, giao dịch còn lại trả 409 | Đạt |
| LOAD-01 | 10 yêu cầu POST /api/reservations cho cùng phòng | Một 200, còn lại 409, một phiếu và một nhật ký | Đạt |
| LOAD-02 | 10 yêu cầu POST /api/stays cho cùng phòng | Một 200, còn lại 409, một phiếu và một nhật ký | Đạt |
| LOAD-03 | 100 yêu cầu POST /api/reservations cho cùng phòng | Một 200, còn lại 409, một phiếu và một nhật ký | Đạt |
| LOAD-04 | 50 yêu cầu POST /api/reservations cho cùng phòng | Một 200, còn lại 409, một phiếu và một nhật ký | Đạt |
| LOAD-05 | 50 yêu cầu POST /api/stays cho cùng phòng | Một 200, còn lại 409, một phiếu và một nhật ký | Đạt |
| LOAD-06 | 25 yêu cầu GET /api/guests?pageSize=2 | Tất cả trả 200 | Đạt |
| LOAD-07 | 30 yêu cầu GET /api/reservations | Tất cả trả 200 | Đạt |
| LOAD-08 | 50 yêu cầu GET /api/rooms | Tất cả trả 200 | Đạt |
| DATA-01 | Tháng báo cáo bằng 13 | SQL 547 · CK_BaoCaoDoanhThu | Đạt |
| DATA-02 | Dịch vụ có đơn giá 0 | SQL 547 · CK_DichVu | Đạt |
| DATA-03 | Hóa đơn có trị giá 200 thay vì 105 | SQL 547 · CK_HoaDon | Đạt |
| DATA-04 | Nhật ký tham chiếu người dùng không tồn tại | SQL 547 · khóa ngoại | Đạt |
| DATA-05 | Hệ số loại khách bằng 0 | SQL 547 · CK_LoaiKhach | Đạt |
| DATA-06 | Trạng thái loại khách ngoài danh mục | SQL 547 · CK_LoaiKhach | Đạt |
| DATA-07 | Đơn giá phòng bằng 0 | SQL 547 · CK_LoaiPhong | Đạt |
| DATA-08 | Đã hẹn giá mới nhưng thiếu ngày đổi giá | SQL 547 · CK_LoaiPhong | Đạt |
| DATA-09 | Trạng thái tài khoản ngoài danh mục | SQL 547 · CK_NguoiDung | Đạt |
| DATA-10 | Phòng tham chiếu loại phòng không tồn tại | SQL 547 · khóa ngoại | Đạt |
| DATA-11 | Trạng thái phòng ngoài danh mục | SQL 547 · CK_Phong | Đạt |
| DATA-12 | Áp phụ thu cho khách đầu tiên | SQL 547 · CK_PhuThu | Đạt |
| DATA-13 | Tỷ lệ phụ thu âm | SQL 547 · CK_PhuThu | Đạt |
| DATA-14 | Giới hạn khách bằng 0 | SQL 547 · CK_ThamSo | Đạt |
| DATA-15 | Giới hạn khách là số lẻ 1,5 | SQL 547 · CK_ThamSo | Đạt |
| CUT-01 | Ngắt trước COMMIT khi nhập lô phòng | Không thử lại, khớp dữ liệu trước giao dịch | Đạt |
| CUT-02 | Ngắt trước COMMIT khi đặt phòng | Không thử lại, khớp dữ liệu trước giao dịch | Đạt |
| CUT-03 | Ngắt trước COMMIT khi hủy phiếu thuê | Không thử lại, khớp dữ liệu trước giao dịch | Đạt |
| CUT-04 | Ngắt trước COMMIT khi thanh toán | Không thử lại, khớp dữ liệu trước giao dịch | Đạt |
| CUT-05 | Ngắt trước COMMIT khi sửa phiếu đặt | Không thử lại, khớp dữ liệu trước giao dịch | Đạt |
| CUT-06 | Ngắt trước COMMIT khi lưu hồ sơ khách | Không thử lại, khớp dữ liệu trước giao dịch | Đạt |
| CUT-07 | Ngắt trước COMMIT khi lập báo cáo | Không thử lại, khớp dữ liệu trước giao dịch | Đạt |
| CUT-08 | Ngắt trước COMMIT khi thêm dịch vụ | Không thử lại, khớp dữ liệu trước giao dịch | Đạt |
| CUT-09 | Ngắt trước COMMIT khi ghi dịch vụ | Không thử lại, khớp dữ liệu trước giao dịch | Đạt |
| CUT-10 | Ngắt trước COMMIT khi nhận phòng trực tiếp | Không thử lại, khớp dữ liệu trước giao dịch | Đạt |
| TX-01 | Ghi đặt phòng với tài khoản không tồn tại | Vi phạm khóa ngoại nhật ký, hoàn tác thay đổi | Đạt |
| TX-02 | Ghi hồ sơ khách với tài khoản không tồn tại | Vi phạm khóa ngoại nhật ký, hoàn tác thay đổi | Đạt |
| TX-03 | Ghi loại khách với tài khoản không tồn tại | Vi phạm khóa ngoại nhật ký, hoàn tác thay đổi | Đạt |
| TX-04 | Ghi loại phòng với tài khoản không tồn tại | Vi phạm khóa ngoại nhật ký, hoàn tác thay đổi | Đạt |
| TX-05 | Ghi dịch vụ với tài khoản không tồn tại | Vi phạm khóa ngoại nhật ký, hoàn tác thay đổi | Đạt |
| TX-06 | Ghi nhận phòng với tài khoản không tồn tại | Vi phạm khóa ngoại nhật ký, hoàn tác thay đổi | Đạt |
| TX-07 | đặt phòng gặp 1 deadlock | Ghi đúng một lần, đủ cảnh báo 1205 | Đạt |
| TX-08 | đặt phòng gặp 2 deadlock | Ghi đúng một lần, đủ cảnh báo 1205 | Đạt |
| TX-09 | đặt phòng gặp 3 deadlock | Dừng sau 3 lần, báo xung đột, không lưu dở | Đạt |
| TX-10 | nhận phòng gặp 1 deadlock | Ghi đúng một lần, đủ cảnh báo 1205 | Đạt |
| BOUND-01 | address dài 0 ký tự | Chấp nhận, chuẩn hóa trường trống | Đạt |
| BOUND-02 | address dài 255 ký tự | Chấp nhận, chuẩn hóa trường trống | Đạt |
| BOUND-03 | address dài 256 ký tự | Báo lỗi đúng trường | Đạt |
| BOUND-04 | document dài 0 ký tự | Báo lỗi đúng trường | Đạt |
| BOUND-05 | document dài 1 ký tự | Chấp nhận, chuẩn hóa trường trống | Đạt |
| BOUND-06 | document dài 20 ký tự | Chấp nhận, chuẩn hóa trường trống | Đạt |
| BOUND-07 | document dài 21 ký tự | Báo lỗi đúng trường | Đạt |
| BOUND-08 | name dài 0 ký tự | Báo lỗi đúng trường | Đạt |
| BOUND-09 | name dài 1 ký tự | Chấp nhận, chuẩn hóa trường trống | Đạt |
| BOUND-10 | name dài 100 ký tự | Chấp nhận, chuẩn hóa trường trống | Đạt |
| BOUND-11 | name dài 101 ký tự | Báo lỗi đúng trường | Đạt |
| BOUND-12 | phone dài 14 ký tự | Chấp nhận, chuẩn hóa trường trống | Đạt |
| BOUND-13 | phone dài 15 ký tự | Báo lỗi đúng trường | Đạt |
| BOUND-14 | phone dài 7 ký tự | Báo lỗi đúng trường | Đạt |
| BOUND-15 | phone dài 8 ký tự | Chấp nhận, chuẩn hóa trường trống | Đạt |
| BOUND-16 | Họ tên và địa chỉ thừa khoảng trắng, giấy tờ 00042 | Giữ dấu tiếng Việt và số 0 đầu | Đạt |
| BOUND-17 | Điện thoại `+84123456789012` | Chấp nhận | Đạt |
| BOUND-18 | Điện thoại `0900 1234` | Từ chối | Đạt |
| BOUND-19 | Điện thoại `１２３４５６７８` | Từ chối | Đạt |
| BOUND-20 | Điện thoại `1234567a` | Từ chối | Đạt |
