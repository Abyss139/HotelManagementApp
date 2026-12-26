# Biên bản kiểm thử HotelManagementApp

## Kiểm thử sau sửa lỗi và đồng bộ PTTK ngày 26/12/2026

Phiên bản **[`9ab3ab4`](https://github.com/Abyss139/HotelManagementApp/commit/9ab3ab4)** trên nhánh `CNPM_phamdangkhoi` (nền `main` `ddab730`). Các thay đổi chính:
- Đồng bộ ma trận phân quyền `ReferenceData.cs` theo mục `2.1.3.1` (`reports: [2, 3]`, `services: [1, 3]`) và cấp mặc định `cancel_stay` cho `Ban quản lý (lễ tân)` (`[3]`).
- Gỡ quyền `restore` không sử dụng khỏi `CHUCNANG` / `BANGPHANQUYEN` (giữ `NHATKY.BanSaoPhieuThue`).
- Đồng bộ ràng buộc `NextDate > today` (`RulesAndReports.cs`), `End > Start` khi nhận phòng (`HotelServices.cs`, `CK_PhieuThue`), và chặn nhận phòng sớm từ phiếu đặt tương lai (`FrontDeskStore.cs`).
- Bỏ giới hạn 100 bản ghi ở `GET /api/access/audit`, thêm phân trang `20 bản ghi/trang` (tối đa `50`) và lọc theo `username` trên cả BE lẫn tab `Nhật ký` (`Access.jsx`).
- Thêm hai trigger bất biến `TR_HoaDon_Immutable`, `TR_ChiTietHoaDon_Immutable` (mã lỗi `50001`) cùng script backup/restore; xem [Hướng dẫn bảo vệ và phục hồi dữ liệu](HuongDanPhucHoiDuLieu.md).

| Bộ kiểm thử | Kết quả | Ghi chú |
| --- | --- | --- |
| FE (`eslint`, `prettier --check`, `vitest`, `vite build`) | Đạt | Vitest **9/9** |
| BE (`dotnet build -c Release`, `UnitTests`) | Đạt | 0 warning/error; **53/53** ca đơn vị (thêm test `NextDate == today`, `End == Start`) |
| SQL `IntegrationTests` (LocalDB) | Đạt | Lượt đầu **110/113** (3 ca `DatabaseBootstrapTests` vướng `Seed-Demo.sql`); sau khi tạm tắt/bật trigger trong giao dịch bootstrap: **5/5** (`DatabaseBootstrapTests` + `InvoiceTriggersBlockDirectUpdateAndDelete`) |
| Playwright E2E `main` (Chrome) | **11/11** đạt | Bao gồm kiểm tra ẩn `Phục hồi dữ liệu`, phân trang và lọc tài khoản ở tab `Nhật ký` (`access.spec.js`) |
| Playwright E2E `demo` (Chrome) | **1/1** đạt | `demo.smoke.js` |
| Playwright `audit` (Chrome) | **49/50** đạt | `ROLE-*` **3/3** đạt theo ma trận mới; **`TITLE-DEMO`** fail sẵn từ PR #9 (`7c8f739` bỏ nhãn *"Demo"* khỏi `document.title`) |
| Docker Compose (`HotelManagementApp_Demo`) | Đạt | Cả 3 container `healthy`; 2 migration đã áp dụng; `DELETE FROM HOADON` bị chặn (`Msg 50001`); `Backup-Database.ps1` backup và `VERIFYONLY` thành công |

## Kiểm thử sau đối chiếu PTTK ngày 22/12/2026

**232/232 ca riêng biệt đạt trong 294 lượt chạy.** Gồm 51 ca đơn vị .NET, 111 ca SQL/API, 7 ca Vitest, 11 ca nghiệp vụ, 1 ca Demo, 1 ca hiệu năng và in, 50 ca hồi quy. Tổng lượt chạy bao gồm 50 lượt lặp trên Edge và 12 lượt qua Docker. Xem [ma trận yêu cầu, kết quả chi tiết, 21 phép đo và các điểm cần xác nhận](KiemThuPTTK.md).

## Đợt sửa lỗi trước khi đối chiếu PTTK ngày 22/12/2026

**213/213 ca riêng biệt đạt, không bỏ qua ca nào.** Tổng 258 lượt chạy do 45 ca hồi quy được thực hiện trên cả Chrome và Edge. Bao gồm 51 ca đơn vị .NET, 98 ca tích hợp SQL/API, 6 ca Vitest, 11 ca nghiệp vụ Playwright, 1 ca Demo SQL, 1 ca hiệu năng và in, 45 ca hồi quy. Xem [biên bản đối chiếu kết quả trước và sau sửa, các giả định và hướng dẫn chạy lại](KiemThuNghiepVu.md). Kết quả dưới đây thuộc các phiên bản trước.

## Kiểm thử Demo và Production

Ngày 19/12/2026, **154/154 ca tự động đạt trên máy**. Có 40 ca đơn vị, 97 ca tích hợp SQL và API, 4 ca Vitest, 11 ca Playwright nghiệp vụ, 1 ca Demo SQL và 1 ca hiệu năng kèm in. Hai tệp kết quả .NET là `Deployment_net10.0_20261219010717.trx` và `Deployment_net10.0_20261219010915.trx`. Không có ca .NET bị bỏ qua khi bật SQL Server. Lượt riêng tắt SQL đạt 45 ca và báo bỏ qua 29 mục.

| Mã | Tình huống kiểm tra | Kết quả thực tế |
|---|---|---|
| DEP-01 | Khởi tạo mặc định, thêm phòng P001, đổi sang Demo rồi quay lại Production | Đạt. Production giữ P001 và admin. Demo có 50 phòng, 200 khách, 10 dịch vụ, 100 phiếu đặt, 300 phiếu thuê, 250 hóa đơn. Tổng từng báo cáo khớp tiền phòng trong 12 tháng. |
| DEP-02 | Đăng nhập theo vai trò, đổi mật khẩu và sửa tên phòng rồi khởi động lại khi không còn mật khẩu mẫu | Đạt. Giữ tên phòng đã sửa, mật khẩu đã đổi, 3 tài khoản, 12 báo cáo và một lần ghi nhật ký khởi tạo. |
| DEP-03 | Đặt mật khẩu mẫu giống admin hoặc quá ngắn, sau đó sửa cấu hình | Đạt. Giao dịch lỗi không để lại tài khoản hoặc nhật ký dở dang. Lần chạy lại tạo đủ 250 hóa đơn. |
| DEP-04 | Thử nạp mẫu khi đã có phòng hoặc sai CSDL | Đạt. Từ chối thao tác, giữ nguyên phòng có sẵn và không thêm tài khoản. |
| DEP-05 | Đăng nhập lễ tân trên Chrome trong Demo SQL, đổi mật khẩu và mở báo cáo | Đạt. Hiện cảnh báo dữ liệu thử, nhãn Demo, 50 phòng và 12 kỳ báo cáo. |

[Bốn ca tích hợp](../tests/IntegrationTests/DatabaseBootstrapTests.cs) chạy với `TEST_SQL_SERVER` trên CSDL ngẫu nhiên. [Ca trình duyệt](../tests/E2ETests/demo.smoke.js) chạy với `HOTEL_DEMO_SMOKE=1`, `E2E_BASE_URL` trỏ đến Demo SQL mới và `HOTEL_DEMO_PASSWORD` là mật khẩu tạm của lễ tân. Ca này tự đặt mật khẩu mới ngẫu nhiên, chỉ chạy trên CSDL thử dùng một lần.

Đã kiểm tra cấu hình Compose gốc và GHCR với ba lựa chọn bỏ trống, true và false. Chạy Chrome với API và Vite trên máy, kiểm tra đủ 15 phép đo hiệu năng và xác nhận bản in hóa đơn 3 trang, báo cáo 1 trang. Job [Compose trên CI](../.github/workflows/ci.yml) chạy qua Nginx và thử đổi chế độ nhiều lần với cùng volume.

## Kết quả các phiên bản trước

**Cập nhật ngày 18/12/2026 · [8099d9c](https://github.com/Abyss139/HotelManagementApp/commit/8099d9c)** — Đã bổ sung 105 ca, tổng cộng 149/149 ca tự động đạt trong các lượt chạy cục bộ cuối. Xem [kết quả từng ca và các lượt lỗi](KiemThuDongThoi.md). Số liệu 44 ca bên dưới thuộc các phiên bản trước.

**Đợt nghiệm thu ngày 18/12/2026 · Nhóm 4 · SE104.R11**

Phiên bản đã kiểm tra [7bf545d](https://github.com/Abyss139/HotelManagementApp/commit/7bf545dd261f96b2caeaded40d987d4d06d332ad) dựa trên `1cfaafd`, nhánh `CNPM_phamdangkhoi`, có migration `20261218140705_StayCancellation`. Các số liệu dưới đây lấy từ lượt chạy cục bộ. REC-01 thực hiện trên bản trước khi đổi nhãn hiển thị, cùng lược đồ dữ liệu. Không dùng kết quả CI của phiên bản cũ để kết luận về phiên bản này.

**Tổng cộng 44/44 ca tự động đạt** gồm 20 ca đơn vị, 8 ca tích hợp, 4 ca giao diện Vitest, 11 kịch bản trình duyệt và 1 kịch bản hiệu năng kèm in. Việc phục hồi SQL và đọc lại văn bản PDF được kiểm tra riêng.

## Môi trường và phạm vi

- Windows x64, Intel Core i5-12500H, SQL Server 2025 Developer 17.0.1000.7 trên localhost, .NET 10 Release, SDK 11.0.101, Node 22.23.2, Vite và Playwright với Chrome. API ở cổng 5089, giao diện ở cổng 5179. Các cơ sở dữ liệu kiểm thử tách khỏi dữ liệu phát triển.
- Đối chiếu [báo cáo nhóm](Nhom4QLKS.docx) và [kế hoạch](KeHoachThietKe.md). Mã BM và QĐ trong tài liệu giúp nối từng yêu cầu với ca kiểm thử. Giao diện dùng tên nghiệp vụ.
- Số ca do công cụ đếm khác số dòng trong bảng. Một bài tích hợp có thể kiểm tra nhiều điều kiện trong cùng giao dịch nghiệp vụ. Chỉ ghi đạt khi điều kiện tương ứng đã chạy thành công.

### Kết quả theo bộ kiểm thử

| Bộ | Kết quả | Bằng chứng hoặc cách tìm |
|---|---|---|
| [xUnit đơn vị](../tests/UnitTests/) | 20/20 đạt | TRX trong `tests/UnitTests/TestResults/` |
| [xUnit tích hợp](../tests/IntegrationTests/) | 8/8 đạt, 0 bỏ qua | TRX trong `tests/IntegrationTests/TestResults/`, gồm 3 luồng SQL riêng |
| [Vitest](../client/src/rooms.test.js) | 4/4 đạt | Lọc và đặt lại, lịch liền kề, giấy tờ trùng |
| [Playwright](../tests/E2ETests/) | 11/11 đạt trong 44,2 giây | Một worker, dữ liệu khởi tạo riêng |
| [Playwright nghiệm thu](../tests/E2ETests/acceptance.spec.js) | 1/1 đạt trong 17,3 giây | 15 lần đo và 2 tệp PDF từ lượt riêng |
| Kiểm tra frontend | Đạt | ESLint, Prettier và Vite build |
| Sao lưu và phục hồi | Đạt | 21 bảng khớp khi so sánh hai chiều, xem REC-01 |

## Đối chiếu 11 yêu cầu của nhóm

| Mã | Dữ liệu và thao tác | Kết quả mong đợi | Kết quả thực tế | Bằng chứng |
|---|---|---|---|---|
| TC-01 · BM1 | Giám đốc lưu một lô phòng rồi gửi lô trùng. Lễ tân thử gọi API tạo phòng. | Lưu nguyên lô hợp lệ, hoàn tác lô lỗi, chặn sai quyền | Đạt. Không lưu một phần, lễ tân nhận 403 | [Phase3SqlTests](../tests/IntegrationTests/Phase3SqlTests.cs) |
| TC-02 · BM2 | Nhận trực tiếp phòng 102 và nhận 101 từ phiếu đặt cọc 100.000 đ. Nhập Excel có 4 khách trong một phòng rồi nhập lại lô đúng | Chốt giá, giữ cọc, một phiếu thuê trên một phiếu đặt. Lô lỗi không ghi phòng khác | Đạt. 102 chốt 170.000 đ, 101 giữ cọc, nhập lỗi bị chặn. Tệp hỏng trả 400 | [Phase3SqlTests](../tests/IntegrationTests/Phase3SqlTests.cs) |
| TC-03 · BM3 | Tìm 206 loại A, lọc đang thuê rồi đặt lại. Thử khoảng phòng có lịch tương lai | Phân biệt lịch đặt và trạng thái hiện tại, thông báo rỗng, khôi phục danh sách | Đạt sau khi dùng lại phiên lễ tân. Lọc ra 206, báo rỗng đúng và đặt lại được | [rooms](../tests/E2ETests/rooms.spec.js), [frontdesk](../tests/E2ETests/frontdesk.spec.js) |
| TC-04 · BM4 | Gộp phòng A, B. Phòng A có khách nước ngoài, phụ thu, dịch vụ 40.000 đ và cọc 100.000 đ | 562.500 + 170.000 + 40.000 − 100.000 = 672.500 đ. Không lập hai hóa đơn | Đạt. Hai yêu cầu đồng thời trả một 200 và một 409. In lại giữ giá chốt | [Phase4SqlTests](../tests/IntegrationTests/Phase4SqlTests.cs) |
| TC-05 · BM5 | Tổng hợp tháng có hóa đơn trên, lập lại rồi thử tháng 01/2020 không có phát sinh | Doanh thu phòng 732.500 đ, không cộng dịch vụ hoặc trừ cọc. Một báo cáo mỗi kỳ | Đạt. A 562.500 đ, B 170.000 đ. Kỳ rỗng có tổng và tỷ lệ bằng 0 | [Phase5SqlTests](../tests/IntegrationTests/Phase5SqlTests.cs) |
| TC-06 · QĐ6 | Hẹn đổi giá A từ 150.000 lên 180.000 đ ngày mai. Thử phụ thu trùng, ngoài miền, ngày quá khứ | Đổi đúng ngày, giữ giá phiếu cũ, từ chối cấu hình sai | Đạt. Giá hôm nay và ngày mai đúng, phiếu cũ giữ 150.000 đ | [Phase5RulesReportTests](../tests/UnitTests/Phase5RulesReportTests.cs), [Phase5SqlTests](../tests/IntegrationTests/Phase5SqlTests.cs) |
| TC-07 · BM6 | Thử lịch liền kề, chồng ngày, sửa chính phiếu, 0 và 4 khách khi tối đa 3 | Cho lịch liền kề, từ chối trùng và sai số khách | Đạt. Hai phiên đặt trùng chỉ một phiên thành công | [Phase3RulesTests](../tests/UnitTests/Phase3RulesTests.cs), [Phase3SqlTests](../tests/IntegrationTests/Phase3SqlTests.cs) |
| TC-08 · BM10 | Tạo, sửa khách có giấy tờ 001099000101. Tạo lại cùng giấy tờ | Giữ mã và số 0 đầu, chặn trùng | Đạt. Mã không đổi, tạo lại trả 400 | [Phase3SqlTests](../tests/IntegrationTests/Phase3SqlTests.cs) |
| TC-09 · BM7 | Tìm lịch sử theo giấy tờ trước và sau thanh toán | Hiển thị đúng phòng, trạng thái và hóa đơn | Đạt. Có trạng thái chưa thanh toán và đã thanh toán theo thời điểm | [phase4](../tests/E2ETests/phase4.spec.js) |
| TC-10 · BM8 | Ngừng giặt ủi, ghi hai chai nước 20.000 đ rồi thử ghi sau khi trả phòng | Không nhận dịch vụ đã ngừng hoặc phiếu đã đóng | Đạt. Tổng dịch vụ 40.000 đ, hai trường hợp không hợp lệ bị chặn | [Phase4SqlTests](../tests/IntegrationTests/Phase4SqlTests.cs) |
| TC-11 · BM9 | Đổi mật khẩu tạm, chọn nhóm, thu hồi quyền, cấp lại rồi khóa tài khoản | Mỗi phiên chỉ có một vai trò. Áp dụng thay đổi ở yêu cầu tiếp theo | Đạt. API lần lượt trả 403, 200, 401 và có nhật ký khóa | [access](../tests/E2ETests/access.spec.js) |

## Kiểm thử chất lượng bổ sung

Áp dụng có chọn lọc mô hình chất lượng của [ISO/IEC 25010:2023](https://www.iso.org/standard/78176.html) và kỹ thuật thiết kế ca theo [ISO/IEC/IEEE 29119-4:2021](https://www.iso.org/standard/79430.html). Các ca bảo mật tham chiếu [OWASP ASVS](https://asvs.owasp.org/). Các ca bàn phím tham chiếu [WCAG 2.2](https://www.w3.org/TR/WCAG22/). Phạm vi này không chứng nhận tuân thủ toàn bộ bất kỳ tiêu chuẩn nào.

| Mã | Thao tác và tiêu chí | Kết quả thực tế |
|---|---|---|
| SEC-01 | Gọi API trước đăng nhập và sai vai trò. Kiểm tra cookie HttpOnly, SameSite Strict. Gửi yêu cầu ghi thiếu header rồi dùng lại cookie sau đăng xuất | Đạt. 401 khi chưa đăng nhập và sau đăng xuất, 403 khi thiếu quyền, 400 khi thiếu header. [Kịch bản](../tests/E2ETests/quality.spec.js) |
| SEC-02 | Gọi trực tiếp thao tác xóa phòng đang thuê, loại đang dùng và hóa đơn. Không được xóa qua API | Đạt. Các URL không cung cấp thao tác xóa hợp lệ. Ngừng loại phòng đang có khách bị từ chối. Không kiểm tra quyền của quản trị viên SQL ngoài ứng dụng |
| CANCEL-01 | Khi chưa có quyền, gọi hủy phiếu. Cấp quyền và thử lý do rỗng, xuống dòng, dài 81 ký tự, phiếu có dịch vụ hoặc đã thanh toán | Đạt. Lần lượt nhận 403, 400 và 409. Thu hồi quyền có hiệu lực ngay |
| CANCEL-02 | Hai lễ tân hủy cùng phiếu gắn đặt phòng 101. Chỉ một lần được ghi nhận | Đạt. Một 204 và một 409. Xóa phiếu và chi tiết, khôi phục đặt phòng chưa nhận và giữ cọc 100.000 đ. Có bản sao nội bộ, API nhật ký không trả nội dung bản sao |
| CON-01 | Hai yêu cầu nhận cùng một phòng và hai yêu cầu thanh toán cùng phiếu | Đạt. Mỗi cặp chỉ một giao dịch được ghi, giao dịch còn lại nhận 409 |
| REC-01 | [Sao lưu](../scripts/Verify-Recovery.sql) COPY_ONLY với CHECKSUM, VERIFYONLY, khôi phục sang CSDL tên mới, DBCC CHECKDB, so sánh EXCEPT hai chiều | Đạt trên 21 bảng với 6 phiếu thuê, 1 hóa đơn và 1 báo cáo. Không ghi đè CSDL gốc. Đã sửa lỗi thiếu dấu phân cách ở đường dẫn sao lưu |
| A11Y-01 | Gõ 99999 để kiểm tra thông báo rỗng. Chọn phòng 206 bằng Enter, Escape phải đưa tiêu điểm về nút đã mở | Ban đầu lỗi mất tiêu điểm. Đã sửa vòng đời hộp thoại và chạy lại đạt. Phạm vi kiểm tra bàn phím và thứ tự tiêu điểm tương ứng 2.1.1, 2.4.3 |
| UI-01 | Kiểm tra tiêu đề, nội dung, nhãn truy cập trên các màn hình theo vai trò. Kiểm tra tệp Excel và cách hiện nhật ký cũ | Đạt. Không thấy mã biểu mẫu trong các màn hình đã thử. Tên tệp MauNhapPhieuThue.xlsx, trang tính Nhận phòng. Nhật ký gốc được giữ nguyên |

## Hiệu năng và bản in

Dữ liệu [Seed-Demo.sql](../scripts/Seed-Demo.sql) gồm 50 phòng, 200 khách, 100 phiếu đặt, 300 phiếu thuê, 250 hóa đơn trong 12 tháng và 10 dịch vụ. Trước khi đo, bộ thử xác nhận trang thứ hai của lịch sử có đủ 50 dòng. Playwright chạy lần lượt 3 phòng 101, 102 và 103. Mỗi mốc đo bắt đầu trước khi nhập hoặc bấm, kết thúc khi kết quả tương ứng hiện ra và trình duyệt đã qua hai nhịp vẽ. Bảng dùng mili giây.

| Mã | Thao tác và điều kiện kết thúc | Lần 1 | Lần 2 | Lần 3 | Ngưỡng | Kết luận |
|---|---|---:|---:|---:|---:|---|
| PERF-01 | Lọc sơ đồ đến khi còn đúng một phòng khớp số | 183 | 58 | 46 | 2.000 | Đạt |
| PERF-02 | Xác nhận nhận phòng đến khi thấy đơn giá chốt | 900 | 415 | 260 | 2.000 | Đạt |
| PERF-03 | Mở trang khách hàng đến khi thấy 10 dòng đầu | 226 | 178 | 180 | 3.000 | Đạt |
| PERF-04 | Xem trước hóa đơn đến khi thấy số tiền còn phải thu | 322 | 188 | 138 | 3.000 | Đạt |
| PERF-05 | Lập báo cáo tháng đến khi có nút xem trước | 304 | 179 | 113 | 5.000 | Đạt |

Các ngưỡng lấy từ bảng 2.6 của báo cáo nhóm. Kết quả phản ánh một người dùng cục bộ và bao gồm độ trễ của Playwright. Đợt này chưa đo tải cao, mạng LAN nhiều máy hoặc phân vị p95. PERF-02 đo lưu phiếu thuê. Phần lọc theo số phòng chạy trên danh sách đã tải.

**PRINT-01** — Kiểm tra PDF trên Chromium với khổ A4. Phiếu in hóa đơn HD251 có 3 trang lần lượt chứa 16, 27 và 22 dòng dịch vụ. Đủ 65 dòng nước suối, tổng dịch vụ 650.000 đ, tiền phòng 150.000 đ và tổng phải trả 800.000 đ. Báo cáo 1 trang ghi 150.000 đ. Đọc lại văn bản bằng pypdf xác nhận số dòng và số tiền, không còn mã biểu mẫu trong cả hai tệp. Chưa thử máy in vật lý.

## Lỗi đã gặp và cách kiểm tra lại

| Hiện tượng | Điều chỉnh | Kiểm tra lại |
|---|---|---|
| Nhấn Escape mất vị trí phòng | Đóng hộp thoại trước khi React gỡ phần tử, trả tiêu điểm về nút mở | A11Y-01 đạt |
| Khung in nằm trong phần bị ẩn khi in | Hiển thị hộp thoại hóa đơn và báo cáo trực tiếp dưới body, cho bảng ngắt trang và lặp tiêu đề | PRINT-01 đạt, đọc lại đủ dữ liệu |
| SQL Server ghép đường dẫn sao lưu thiếu dấu phân cách | Xử lý đường dẫn, dừng khi thao tác SQL lỗi | REC-01 đạt |
| Nạp dữ liệu mẫu lỗi với chỉ mục có điều kiện | Bật QUOTED_IDENTIFIER trong giao dịch nạp mẫu | Đủ 50 phòng và 250 hóa đơn |
| Ca tra cứu cuối không đăng nhập được khi chạy cả bộ | Dùng lại cookie của phiên chuẩn bị dữ liệu trong bộ nhớ cho các ca tra cứu. Không chỉnh giới hạn đăng nhập máy chủ | 11/11 kịch bản đạt |
| Không kết nối SQL nhưng ba ca trước đây tự kết thúc và có thể báo đạt | Dùng SqlFact, báo bỏ qua khi không có TEST_SQL_SERVER và báo lỗi khi đã cấu hình mà không kết nối được | Chạy với localhost đạt 8/8 tích hợp, 0 bỏ qua |

## Chạy lại

**Đơn vị và tích hợp** — Tại gốc repo, dùng một SQL Server kiểm thử với Windows Authentication. Các bài tích hợp tạo và dọn CSDL riêng theo GUID.

```powershell
$env:TEST_SQL_SERVER = 'localhost'
dotnet test HotelManagementApp.slnx -c Release --logger "trx;LogFilePrefix=HotelQA"
npm.cmd --prefix client ci
npm.cmd --prefix client run lint
npm.cmd --prefix client run format:check
npm.cmd --prefix client test
npm.cmd --prefix client run build
```

**Playwright** — Dùng một CSDL mới cho mỗi lượt. Không trỏ vào bản phát triển hay vận hành vì bước chuẩn bị sẽ đổi mật khẩu quản trị, tạo tài khoản và ghi giao dịch. Dừng các máy chủ cũ trên cổng 5080 và 5173 trước khi dùng cấu hình dưới đây. Ở terminal thứ nhất, chạy tại gốc repo. Chọn tên CSDL khác nhau cho mỗi lượt.

```powershell
$db = 'HotelManagementApp_E2E_' + [guid]::NewGuid().ToString('N')
$env:ConnectionStrings__DefaultConnection = "Server=localhost;Database=$db;Trusted_Connection=True;TrustServerCertificate=True"
$env:Database__Initialize = 'true'
$env:Bootstrap__Password = [Net.NetworkCredential]::new('', (Read-Host 'Mat khau tam' -AsSecureString)).Password
Write-Output $db
dotnet run --project src/HotelManagementApp.Api -c Release --no-launch-profile --urls http://127.0.0.1:5080
```

Trong terminal thứ hai, chạy `npm.cmd --prefix client run dev`. Ở terminal thứ ba, nhập đúng mật khẩu tạm của lượt thử. Lần đầu cần cài thư viện. Nếu không có Chrome, dùng `npx.cmd playwright install chromium` trong thư mục E2ETests và bỏ biến PLAYWRIGHT_CHANNEL.

```powershell
$env:E2E_BOOTSTRAP = [Net.NetworkCredential]::new('', (Read-Host 'Mat khau tam' -AsSecureString)).Password
$env:E2E_BASE_URL = 'http://localhost:5173'
$env:PLAYWRIGHT_CHANNEL = 'chrome'
$env:HOTEL_ACCEPTANCE = '0'
npm.cmd --prefix tests/E2ETests ci
npm.cmd --prefix tests/E2ETests test -- --workers=1
```

**Lượt 50 phòng** — Khởi động API trên CSDL mới như trên, chờ migration và tạo admin xong. Trước khi chạy Playwright, nhập tên CSDL mà terminal 1 in ra. Dùng lại cùng mật khẩu tạm trong terminal thứ ba hoặc đặt lại E2E_BOOTSTRAP nếu đã thay mật khẩu. Tệp PDF nằm trong `tests/E2ETests/test-results` cho đến khi chạy lại Playwright.

```powershell
$db = Read-Host 'Ten CSDL E2E moi'
sqlcmd -S localhost -E -C -b -f 65001 -d $db -i scripts/Seed-Demo.sql
if ($LASTEXITCODE -ne 0) { throw 'Khong the nap du lieu mau' }
$env:HOTEL_ACCEPTANCE = '1'
npm.cmd --prefix tests/E2ETests test -- --workers=1
```

**Phục hồi** — Khi đã dừng ghi vào CSDL thử, chạy `sqlcmd -S localhost -E -C -b -d $db -i scripts/Verify-Recovery.sql`. Script dành cho CSDL có một tệp dữ liệu và một tệp nhật ký. Tài khoản SQL cần có quyền sao lưu và tạo CSDL. Dịch vụ SQL phải ghi được vào thư mục backup. Script in tên bản phục hồi và đường dẫn tệp .bak. Bảo vệ bản sao như dữ liệu gốc. Chỉ dọn tài nguyên thử sau khi đối chiếu đúng tên. Ca này xác minh khôi phục toàn bộ vào bản sao, không tự nhập ngược các giao dịch vào CSDL vận hành.

## Bàn giao

- [CI nhánh cá nhân](https://github.com/Abyss139/HotelManagementApp/actions/runs/50314949655) đã đạt 4/4 job trên commit 7bf545d gồm frontend, backend, sql-integration và compose. Phần đo hiệu năng, đọc lại PDF và phục hồi là các lượt kiểm tra riêng tại máy.
- Ngày 19/12/2026, xác minh [PR #4](https://github.com/Abyss139/HotelManagementApp/pull/4) đã hợp nhất vào `main`. [Workflow phát hành](https://github.com/Abyss139/HotelManagementApp/actions/runs/50343273204) đạt 6/6 job, gồm bốn job kiểm tra và hai job phát hành. GHCR trả HTTP 200 cho cả hai manifest có tag `1302e336405639ebdcd96e5a830177ae424f500e`. Mục 6.8 đạt.

| Image | Digest do GHCR trả về |
|---|---|
| `ghcr.io/abyss139/hotelmanagementapp-api` | `sha256:c9f914c766e5cc12fca60eec5004e305abc9a11a426c409c795860d829330405` |
| `ghcr.io/abyss139/hotelmanagementapp-client` | `sha256:036d562f372ebf01672c9dc658fb1ffccd2d2e1fce0a2647fce97d1bfe3ac6cf` |

### Đối chiếu hướng dẫn chạy ngày 19/12/2026

- Cùng mã ứng dụng với `1302e33`. Khi không đặt `TEST_SQL_SERVER`, kết quả cuối đạt 40/40 ca đơn vị và 5/5 ca tích hợp độc lập. xUnit hiển thị 25 mục bị bỏ qua, tương ứng 88 ca dữ liệu khi bật SQL. Lượt đầu có 4 lỗi tích hợp do môi trường giới hạn quyền ghi Windows Event Log. Chạy lại ngoài môi trường giới hạn đã đạt.
- Vitest đạt 4/4. Playwright với Chrome và dữ liệu mẫu trên cổng 5197 đạt 4 ca, bỏ qua 7 ca cần tài khoản. Các kết quả này là kiểm tra lại một phần của bộ 149 ca.
- Docker Compose v5.8.1 đã kiểm tra cú pháp cấu hình gốc và [cấu hình GHCR](../compose.ghcr.yaml). `config --images` trả đúng ba image. Thiếu `HOTEL_IMAGE_TAG` thì Compose từ chối cấu hình GHCR. Chưa khởi động bộ container từ GHCR trên máy này. Job Compose trên CI chạy bản build từ mã nguồn.
- [Lượt CI của bản 2d7e0ec](https://github.com/Abyss139/HotelManagementApp/actions/runs/50348717700) khởi động được ba dịch vụ nhưng lỗi ở bước Playwright. Khi mô phỏng 17:24 UTC ngày 18/12, `dayOffset(0)` trên máy UTC cho ngày 18/12 trong khi API đã sang ngày 19/12. [Cấu hình Playwright](../tests/E2ETests/playwright.config.js) dùng `Asia/Ho_Chi_Minh` cho cả dữ liệu khởi tạo và trình duyệt. Đã đối chiếu hai phía mốc 17:00 UTC và thời điểm chuyển năm. Các phép kiểm tra này không cộng vào tổng 149 ca.

### Nghiệm thu độc lập

**Mục 6.9 đang chờ thành viên khác thực hiện.** Clone repo vào thư mục mới và dùng CSDL thử trống. Làm theo [hướng dẫn chạy](../README.md#tải-mã-nguồn) và [tình huống phòng 101](../README.md#đăng-nhập-và-chạy-thử). Ghi tên người thử, ngày, SHA từ `git rev-parse HEAD`, cách chạy và kết quả thực tế. Nếu dùng GHCR, ghi thêm tag image.

| Bước | Mong đợi trên CSDL mới | Kết quả thực tế |
|---|---|---|
| Khởi động, đăng nhập và tạo tài khoản | SQL kết nối được, đổi mật khẩu và vào đúng vai trò | Chờ kiểm tra |
| Tạo phòng và dịch vụ | Có phòng 101 loại A và nước suối 20.000 đ/chai | Chờ kiểm tra |
| Nhận khách và ghi dịch vụ | Phòng đang thuê, hai chai nước thành tiền 40.000 đ | Chờ kiểm tra |
| Thanh toán trong ngày | Hóa đơn 190.000 đ, in được và phòng trở về Trống | Chờ kiểm tra |
| Lập báo cáo tháng | Doanh thu phòng 150.000 đ, loại A chiếm 100% | Chờ kiểm tra |

Ghi lại lỗi hoặc bước hướng dẫn còn thiếu trước khi đánh dấu mục 6.9 trong [kế hoạch](KeHoachThietKe.md).

## Kiểm thử lại giao diện Material Symbols ngày 18/12/2026

Phiên bản [8864f8f](https://github.com/Abyss139/HotelManagementApp/commit/8864f8f) trên nhánh `CNPM_phamdangkhoi`. Kiểm tra bản dựng Vite trong Chrome. Các lượt Playwright dùng SQL Server cục bộ với CSDL mới cho từng lượt.

| Hạng mục | Kết quả trên máy phát triển |
|---|---|
| Kiểm tra mã nguồn và bản dựng | ESLint, Prettier, Vite build và Vitest 4/4 đạt |
| Kiểm thử .NET | 20/20 đơn vị. Ban đầu 7/8 tích hợp do mất kết nối khi dọn CSDL Phase3. Đã dọn CSDL thử còn lại và chạy tuần tự bằng `xUnit.ParallelizeTestCollections=false`, đạt 8/8 |
| UI-01 và các luồng trình duyệt | 11/11 đạt. Kiểm tra tên truy cập của nút đang chọn, icon hiển thị và đường dẫn SVG trên màn hình các vai trò. Các SVG trang trí có aria-hidden |
| Đối chiếu giao diện với dữ liệu mẫu | 43/43 đường dẫn SVG có kích thước hợp lệ trong khung 960 × 960. Kiểm tra sơ đồ phòng ở 320, 390, 1220 và 1366 px, quy định ở 390 và 1344 px. Thanh menu cuộn ngang trên màn hình hẹp |
| PERF-01 đến PERF-05 | 50 phòng, 300 phiếu thuê. Lượt đầu đạt 14/15 lần đo. PERF-02 nhận phòng mất 2.120, 979 và 956 ms so với giới hạn 2.000 ms. Lượt kiểm tra riêng đạt 15/15 với cùng ngưỡng. Ba lần nhận phòng mất 1.026, 403 và 946 ms. Cần theo dõi độ trễ lần đầu |
| PRINT-01 | Cả hai lượt xuất được hóa đơn A4 3 trang và báo cáo 1 trang. Đã kiểm tra số trang tự động |
