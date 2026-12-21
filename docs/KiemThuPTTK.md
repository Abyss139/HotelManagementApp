# Đối chiếu phần mềm với PTTK ngày 22/12/2026

Bản kiểm tra nằm trên nhánh `CNPM_phamdangkhoi`, nền `35e7fbe`. Tài liệu chuẩn là [Nhom4QLKS.docx](Nhom4QLKS.docx). Mã Git của nội dung tệp trước và sau vẫn là `6c55bdae3556d1228c4b65f20b396fe7dd541507`.

## Kết quả

**232/232 ca riêng biệt đạt, 294 lượt chạy đạt, không có ca bỏ qua.** So với đợt trước có thêm 13 ca SQL/API, 1 ca Vitest và 5 ca trình duyệt. Mỗi ca hồi quy được chạy lại trên Edge. 11 ca nghiệp vụ và 1 ca Demo cũng được chạy lại qua Docker. Chỉ tính một lần mỗi ca khi cộng số ca riêng biệt.

| Bộ kiểm thử | Đạt | Lỗi | Bỏ qua |
|---|---:|---:|---:|
| xUnit đơn vị .NET | 51 | 0 | 0 |
| Tích hợp API và SQL Server LocalDB | 111 | 0 | 0 |
| Vitest | 7 | 0 | 0 |
| Playwright nghiệp vụ trên Chrome | 11 | 0 | 0 |
| Demo SQL trên Chrome | 1 | 0 | 0 |
| Hiệu năng và in trên Chrome | 1 | 0 | 0 |
| Hồi quy trên Chrome | 50 | 0 | 0 |
| Hồi quy trên Edge | 50 | 0 | 0 |
| Docker qua Nginx trên Chrome, Production | 11 | 0 | 0 |
| Docker qua Nginx trên Chrome, Demo | 1 | 0 | 0 |
| **Tổng lượt chạy** | **294** | **0** | **0** |

Đã kiểm tra build Release, Vite production, ESLint, định dạng Prettier và `git diff --check`. EF Core báo mô hình khớp migration. Các CSDL thử nghiệm được tạo riêng. Không áp dụng migration vào CSDL làm việc của người dùng.

Docker Compose dùng tên dự án, cổng web nội bộ ngẫu nhiên và volume SQL riêng. Không xuất cổng SQL ra máy chủ. Sau khi build, kiểm tra API kết nối CSDL đúng chế độ ở cả 5 lần khởi động theo thứ tự Production → Demo → Production → Demo → Production. Đã dọn container, volume và image ứng dụng của lượt thử. Không thay đổi các dịch vụ đang dùng.

## Bổ sung sau kiểm tra PR #7

Trên commit `80e793e`, bước kiểm thử qua Nginx trong [lượt PR đầu](https://github.com/Abyss139/HotelManagementApp/actions/runs/50866239570/job/157000928389) và [lượt chạy lại](https://github.com/Abyss139/HotelManagementApp/actions/runs/50866239570/job/157006689774) đều chờ quá 30 giây ở bước chọn M001 cho khách thứ hai. Cùng mã nguồn đã qua lượt push.

- **Tái hiện** — Khi gửi phiếu thiếu thông tin rồi chuyển ngay sang ô tìm khách thứ hai, thao tác đặt con trỏ trễ có thể đưa M001 vào ô Họ tên. Đã tái hiện bằng cách điều khiển thời gian giữa lúc chọn ô và nhập. Log GitHub chỉ xác nhận hết thời gian chờ, không ghi giá trị từng ô.
- **Sửa** — Biểu mẫu đặt và nhận phòng đặt con trỏ ngay khi hiển thị lỗi, trong phạm vi biểu mẫu vừa gửi. Người dùng có thể chuyển ô ngay sau đó.
- **Kiểm tra** — [Ca đặt và nhận phòng](../tests/E2ETests/frontdesk.spec.js) kiểm tra vị trí con trỏ, nội dung cả hai ô, cảnh báo khi chọn trùng M001 và nhận phòng thành công sau khi chọn M002. Vẫn dùng giới hạn thời gian cũ.
- **Kết quả cục bộ sau sửa** — 7/7 Vitest, 11/11 Playwright nghiệp vụ trên Chrome và 11/11 trên Edge. Build Vite, ESLint và kiểm tra định dạng tệp sửa đều đạt. Đây là kiểm tra bổ sung cho một ca hiện có. Bảng 232 ca phía trên ghi nhận đợt kiểm thử đầy đủ trước PR.

## Đối chiếu yêu cầu và kiểm thử

Các mã P0 và P1 bên dưới dùng để theo dõi đợt rà soát trong tài liệu này. Tên ca rút gọn ở cột cuối trỏ đến [kiểm thử SQL mới](../tests/IntegrationTests/ReportAlignmentTests.cs), [bộ hồi quy trình duyệt](../tests/E2ETests/desk.audit.js) và các tệp liên kết riêng.

| Mã | Mục báo cáo | Kết quả trên bản sửa | Bằng chứng |
|---|---|---|---|
| P0-01 | 2.1.3.1, 2.2.4 | Sơ đồ dùng trạng thái và giá của API theo kỳ chọn. Người chỉ được xem phòng thấy đúng phòng đang thuê, đã đặt và không tải danh sách khách thuê. | BOARD-admin và BOARD-director kiểm tra phòng 102, 103 và kỳ sau khi lịch kết thúc. |
| P0-02 | 2.2.3, 2.2.4, 2.2.7 | Phiếu chưa trả phòng vẫn mở khi qua ngày trả dự kiến. Khi sửa phiếu đặt, chỉ bỏ qua đúng phiếu đặt đó, kể cả khi mã số trùng mã phiếu thuê. | OVERDUE, [kiểm thử khoảng ngày](../client/src/rooms.test.js), [quy tắc lịch phía máy chủ](../tests/UnitTests/Phase3RulesTests.cs). |
| P0-03 | 2.2.3 B5, 2.2.7 B7 | Đặt và nhận phòng lấy giới hạn hiện hành. Đổi thành 4 cho phép thêm khách thứ 4 và chặn khách thứ 5. | LIMIT-LIVE kiểm tra cả hai biểu mẫu. |
| P0-04 | 2.2.3 B7, 2.2.7 B7–B8 | Đọc lại giới hạn, loại phòng và loại khách trong giao dịch. Khóa giữ đến khi kết thúc giao dịch. | LimitChangedAfterValidationIsEnforcedByEveryWrite hạ giới hạn sau khi xem trước Excel rồi kiểm tra tạo, sửa phiếu đặt, nhận phòng và nhập lô. [Kiểm thử deadlock](../tests/IntegrationTests/DeadlockAndTransactionTests.cs) kiểm tra thử lại và hoàn tác. |
| P0-05 | 2.2.3, 2.2.8 | Giữ mã và loại khách khi dùng lại hồ sơ. Thông tin mâu thuẫn bị từ chối, hướng dẫn sửa tại Hồ sơ khách. Có thể điền địa chỉ trước đó còn trống. | ReservationWithoutTypeReusesTheActualGuest và ba ca StaleDeskFormCannotOverwriteProfile cho đặt, nhận và Excel. |
| P1-01 | 2.2.1.4 B5–B8 | Sửa được tỷ lệ cho cùng khách thứ và ngày tương lai. Không đổi mức đã hiệu lực. Một dòng sai hủy cả lô. | RULE-FUTURE và FutureSurchargesCanBeRevisedButEffectiveRatesAreImmutable. |
| P1-02 | 2.2.1.1, 4.1.2 | Đến hạn thì danh mục và quy định dùng giá mới. Hẹn giá tiếp theo vẫn giữ đúng giá và ngày hiệu lực hiện hành. | NewSchedulePreservesPriceAlreadyInEffect và [Phase5SqlTests](../tests/IntegrationTests/Phase5SqlTests.cs). |
| P1-03 | 2.2.9, 4.1.8 | Lịch sử có thực thu từng lượt riêng với tổng hóa đơn. Phòng A có tiền phòng 562.500 đ, dịch vụ 40.000 đ, cọc 100.000 đ, thực thu 502.500 đ và hóa đơn gộp 672.500 đ. | [Phase4SqlTests](../tests/IntegrationTests/Phase4SqlTests.cs) kiểm tra thêm phụ thu 112.500 đ đã nằm trong tiền phòng. |
| P1-04 | 2.2.1.1–4, 2.2.8 B6 | Lưu lại cùng dữ liệu trả HTTP 204 và hiện “Không có thay đổi”. Không tạo thêm nhật ký cập nhật. | UnchangedUpdatesLeaveNoAuditEvent kiểm tra hồ sơ, dịch vụ, giới hạn, loại khách và loại phòng. RULE-FUTURE kiểm tra phụ thu. |
| P1-05 | 2.2.1.1, 2.2.3, 2.2.7, 2.2.8 | Chặn giao dịch mới với loại đã ngừng. Cho phép sửa thông tin khác trên hồ sơ còn giữ loại cũ. | InactiveRoomTypeBlocksManualAndExcelCheckInAndBooking, InactiveGuestTypeCannotBeReusedOnNewStay, CannotRetireRoomTypeAndCreateBookingAtTheSameTime và Phase5SqlTests. |
| P1-06 | 2.1.2.3 | Tìm khách và tra lịch sử trả tối đa 50 bản ghi mỗi trang. | GuestEndpointsCapPageSizeAtFifty yêu cầu 100 và kiểm tra phản hồi 50. |
| P1-07 | 2.2.1.4 D5 | Tách mức phụ thu đang áp dụng, sắp áp dụng và lịch sử. Chỉ cho sửa mức tương lai. | Kiểm tra một mức hiện hành theo thứ tự khách ở SQL và thao tác sửa trên hai trình duyệt. |
| Giao diện | 2.2.1–2.2.10 | Bổ sung số thứ tự cho bảng còn thiếu, danh sách phòng vừa lưu, tiền phụ thu ở xem trước và bản in. Kiểm tra trường bắt buộc, ngày và miền giá trị ở biểu mẫu quy định. | [Nghiệp vụ](../tests/E2ETests/phase3.spec.js), [hóa đơn](../tests/E2ETests/phase4.spec.js), [quy định](../tests/E2ETests/phase5.spec.js), [kiểm tra giao diện](../tests/E2ETests/quality.spec.js). Việc rà soát cột có cả phần đọc mã, chưa kiểm tra tự động từng ô. |
| Dữ liệu | 4.4.19 | Thêm migration LimitSurchargeRate giới hạn tỷ lệ lưu trong khoảng 0–1. | [DataAndAccessTests](../tests/IntegrationTests/DataAndAccessTests.cs) xác nhận SQL từ chối 1,01 và số âm. |

## Hiệu năng theo mục 2.1.2.3

[Ca nghiệm thu](../tests/E2ETests/acceptance.spec.js) chạy với 50 phòng và 300 phiếu thuê lịch sử. Đo từ thao tác tới khi kết quả xuất hiện, đơn vị mili giây. Mỗi dòng đạt cả ba lượt.

| Thao tác | Lượt 1 | Lượt 2 | Lượt 3 | Tối đa |
|---|---:|---:|---:|---:|
| Lọc phòng theo số | 892 | 120 | 70 | 2.000 |
| Lưu phiếu đặt | 442 | 309 | 286 | 2.000 |
| Lưu phiếu thuê | 1.039 | 329 | 302 | 2.000 |
| Mở trang khách đầu tiên | 338 | 185 | 207 | 3.000 |
| Tìm đúng khách theo giấy tờ | 213 | 194 | 119 | 3.000 |
| Xem trước hóa đơn | 330 | 183 | 125 | 3.000 |
| Lập báo cáo tháng | 323 | 327 | 186 | 5.000 |

Đã tạo PDF hóa đơn 65 dòng dịch vụ dài 3 trang và báo cáo 1 trang. Thời gian là số đo trên máy thử. Chưa đo độ trễ từ mạng ngoài hoặc máy chủ khách sạn. Ca OVERDUE mô phỏng ngày trả dự kiến trong phản hồi API để kiểm tra giao diện, còn quy tắc chặn trùng ngày được kiểm tra riêng. Các ca BOARD dùng API thật của hai vai trò hạn chế. Chưa có lượt đăng nhập độc lập cho vai trò Khác.

## Các quyết định khi báo cáo chưa thống nhất

- Giữ giá đã chốt trên phiếu thuê theo 4.1.2 và 4.1.6. Giá hẹn đổi áp dụng cho lượt thuê mới. Không tính lại hóa đơn đã phát hành.
- Giữ khóa ghép thứ tự khách và ngày áp dụng để lưu lịch sử theo 2.2.1.4. Tỷ lệ lưu dạng phần số với hai chữ số thập phân theo 4.4.19, nên giao diện nhận phần trăm nguyên từ 0 đến 100 để tránh làm tròn âm thầm.
- Giữ 21 bảng nghiệp vụ được mô tả chi tiết, các cột hỗ trợ lịch giá, ngày trả dự kiến, loại phòng tại lúc thuê và bản sao phiếu hủy. Không tạo thêm bảng chỉ dựa vào con số 22 ở phần tổng quan. Giữ ràng buộc giấy tờ duy nhất và đơn giá phòng dương.
- Chương 1 nhắc báo cáo mật độ sử dụng nhưng chưa quy định cách tính hoặc biểu mẫu ở chương 2 và 4. Chưa thêm báo cáo riêng. Khôi phục dữ liệu vẫn thực hiện bằng [quy trình SQL](../scripts/Verify-Recovery.sql) và [kiểm thử phục hồi](../tests/IntegrationTests/RecoveryTests.cs), chưa có màn hình phục hồi.
- Khi cập nhật CSDL cũ, cần kiểm tra trước các dòng PHUTHU ngoài khoảng 0–1. Migration từ chối dữ liệu sai và không tự sửa lịch sử.

## Chạy lại

Dùng [hướng dẫn Windows](KiemThuNghiepVu.md#chạy-lại-trên-windows) với tên kết quả `PTTK.trx` cho lệnh .NET. Hai tệp kết quả nằm trong `tests/UnitTests/TestResults/` và `tests/IntegrationTests/TestResults/`. Playwright xuất kết quả hồi quy ở `tests/E2ETests/test-results/results-chrome.json` và `results-msedge.json`. Các tệp kết quả tạm thuộc thư mục bỏ qua của Git. Có thể đối chiếu quy trình Docker ở [ci.yml](../.github/workflows/ci.yml).
