# Kiểm thử nghiệp vụ khách sạn ngày 22/12/2026

**Bản cập nhật mới nhất** nằm trong [biên bản kiểm thử theo PTTK](KiemThuPTTK.md). Đợt sau có 232 ca riêng biệt, đạt cả 294 lượt chạy. Nhật ký dưới đây giữ lại kết quả 213 ca của đợt trước để so sánh.

## Kết quả sau khi sửa đợt trước

**213/213 ca riêng biệt đạt trong 258 lượt chạy cuối.** Bộ 45 ca hồi quy chạy trên cả Chrome và Edge. Không có ca bị bỏ qua. Bản kiểm tra là mã cục bộ trên nhánh `CNPM_phamdangkhoi` sau commit nền `35e7fbe` ngày 22/12/2026. Các ảnh lỗi ở phần lịch sử được chụp trước khi sửa.

| Nhóm | Đạt | Không đạt | Bỏ qua |
|---|---:|---:|---:|
| .NET đơn vị | 51 | 0 | 0 |
| SQL Server LocalDB và API | 98 | 0 | 0 |
| Vitest | 6 | 0 | 0 |
| Playwright nghiệp vụ cũ trên Chrome | 11 | 0 | 0 |
| Demo SQL trên Chrome | 1 | 0 | 0 |
| Hiệu năng và in trên Chrome | 1 | 0 | 0 |
| Hồi quy trên Chrome | 45 | 0 | 0 |
| Hồi quy trên Edge | 45 | 0 | 0 |

Đã build Release và Vite, chạy ESLint, Prettier và `git diff --check`. Lượt cuối dùng API thật và CSDL tạm riêng cho từng bộ trình duyệt. Chỉ các ca cần mô phỏng 503, trì hoãn phản hồi hoặc đổi trường mode của health mới can thiệp mạng. Không thay ảnh chuẩn để đạt kiểm thử. Hai tệp TRX được ghi tại `tests/{UnitTests,IntegrationTests}/TestResults/Fixes.trx`.

Bộ 50 phòng, 300 phiếu thuê đã qua 15 phép đo thời gian. Ba lượt theo thứ tự PERF-01 đến PERF-05 lần lượt là `345/287/176/160/156`, `42/151/94/94/91` và `42/166/93/94/91` ms. Hóa đơn PDF có 3 trang, báo cáo có 1 trang.

### Những gì đã kiểm chứng sau khi sửa

| Ca | Hành vi quan sát được |
|---|---|
| INV-201, INV-204 | Đọc lại sau khi lưu cho kết quả 201 → 202, phiếu và khách đều là 202. Chiều 204 → 203 có phiếu và khách đều là 203. Phiếu ban đầu còn mở. |
| INV-RACE, INV-LOCK | Khóa lựa chọn trong lúc chờ phản hồi. Đổi lựa chọn sau đó làm mất hiệu lực bản xem trước. Tên, địa chỉ khách và ngày chỉ đọc. |
| INV-MIX, INV-GROUP | Hai khách độc lập không thể tự động chốt chung. Nếu chọn rõ cơ quan, nhập thông tin và xem trước lại, hóa đơn lưu đủ hai phòng cùng người trả. |
| CheckoutRejectsStalePayerMixedGuestsAndWrongDayWithoutClosingStays | Gọi thẳng API với tên sai, địa chỉ sai, ngày cũ, ngày tương lai hoặc hai khách khác nhau bị từ chối. Không có dòng hóa đơn mới. Chốt riêng hai phòng sau đó thành công. |
| SEARCH-RACE, REC-HISTORY, REC-DIR | Phản hồi M001 về muộn không thay kết quả M002. Không còn báo lỗi cũ sau khi sửa ngày hoặc khi API hoạt động trở lại. |
| EMPTY-*, NO-GUEST, FILTER, SEARCH-RESET | Chặn bấm tìm với từ khóa trắng, kể cả khi chỉ chọn ngày. Phân biệt mã không tồn tại với khách chưa có lượt ở. Xóa bộ lọc khôi phục danh sách. |
| TZ, TZ-OPEN | Bốn múi giờ theo cùng ngày khách sạn. Mở qua nửa đêm gửi ngày mới. API kiểm tra lại ngày khi chốt. Ngày lập phiếu đặt được đổi từ UTC sang giờ Việt Nam trước khi lấy phần ngày. |
| DOC-*, PHONE-* | Thiếu dữ liệu, giấy tờ một chữ số và điện thoại 8 số đều trả HTTP 400 và không lưu. Dữ liệu hợp lệ giữ số 0 đầu. |
| PW-*, TITLE-*, VIS-* | Hiện và ẩn bằng bàn phím, phân biệt môi trường trên tab, đối chiếu lại 16 ảnh ở bốn độ rộng trên hai trình duyệt. |
| RES-*, INV-SINGLE, SVC-ZERO | Theo 2.2.7, khi đặt trước phải chọn ngày trả dự kiến sau ngày nhận. Theo 2.2.5, nhận và trả cùng ngày tính một ngày. Nước suối chưa ghi nhận không phát sinh chi phí. |

### Các quyết định và thay đổi kiểm thử

- Theo mục 2.2.5, khách hoặc cơ quan có thể thanh toán nhóm phòng. API tạo hóa đơn mặc định kiểm tra khách đầu tiên của mỗi phiếu theo cùng thứ tự mã khách với màn hình. Để ghi nhận một cơ quan, client phải truyền `isOrganization: true`. Đã cập nhật các bộ dữ liệu kiểm thử trả chung và in, giữ kiểm tra thành tiền, tranh chấp và số trang. Không sửa hóa đơn lịch sử.
- PTTK yêu cầu giấy tờ và số điện thoại, không quy định đầy đủ cú pháp quốc tế. Quy tắc nhập liệu áp dụng cho khách là CCCD 12 chữ số hoặc hộ chiếu 4–20 ký tự gồm cả chữ Latin và số. Số trong nước bắt đầu 0, dài 10–11 chữ số. Chấp nhận +84 với 9–10 số theo sau hoặc mã quốc tế khác có dấu + với tổng 8–14 chữ số. Đây là kiểm tra cú pháp. Hộ chiếu chỉ có số mà không đủ 12 chữ số cần quy tắc bổ sung nếu khách sạn tiếp nhận.
- Đã cập nhật kỳ vọng cũ từng coi giấy tờ 1 chữ số và điện thoại 8 chữ số là hợp lệ. Các dữ liệu thử hợp lệ được điều chỉnh để ca tranh chấp và hoàn tác kiểm tra đúng giai đoạn giao dịch. Lần đầu ca mất kết nối khi chốt bị dừng sớm do dùng tên “Test”. Đổi dữ liệu thành khách thực trên phiếu và chạy lại, kiểm tra hoàn tác cùng nhật ký đã đạt.
- So với 198 ca trước sửa, thêm 11 ca .NET đơn vị, 1 ca SQL, 2 ca Vitest và 1 ca khôi phục bộ lọc. Giữ mã các ca còn lại, bổ sung kiểm tra chi tiết luồng cơ quan trả chung và phản hồi chậm. Chưa thử người dùng thật, Firefox, Safari hay triển khai Docker trong đợt này.

## Nhật ký 45 ca hồi quy

Cột trước sửa ghi kết quả chung của hai trình duyệt trong đợt đầu. Các cột sau sửa lấy từ hai tệp JSON của lượt chạy toàn bộ ngày 22/12/2026.

| Mã | Tình huống | Trước sửa | Chrome sau sửa | Edge sau sửa |
|---|---|---|---|---|
| INV-201 | Đổi phòng 201 → 202 sau xem trước | Không đạt | Đạt | Đạt |
| INV-204 | Đổi phòng 204 → 203 sau xem trước | Không đạt | Đạt | Đạt |
| INV-SINGLE | Trả trong ngày, đúng khách, một ngày tiền phòng | Đạt | Đạt | Đạt |
| INV-MIX | Hai khách độc lập cần xác nhận người trả chung | Không đạt | Đạt | Đạt |
| INV-LOCK | Tên, địa chỉ, ngày chỉ đọc | Không đạt | Đạt | Đạt |
| INV-RACE | Phản hồi xem trước cũ về sau khi đổi phòng | Không đạt | Đạt | Đạt |
| INV-NONE | Không chọn phòng | Đạt | Đạt | Đạt |
| TZ-OPEN | Qua nửa đêm khi giữ màn hình hóa đơn | Không đạt | Đạt | Đạt |
| REC-HISTORY | Khoảng ngày sai → tìm thành công → xóa lỗi | Không đạt | Đạt | Đạt |
| REC-DIR | Lỗi tạm thời → tra cứu lại hồ sơ | Không đạt | Đạt | Đạt |
| EMPTY-HISTORY | Tìm thủ công chỉ với khoảng trắng | Không đạt | Đạt | Đạt |
| EMPTY-DIR | Tìm thủ công chỉ với khoảng trắng | Không đạt | Đạt | Đạt |
| FILTER | Từ khóa hợp lệ, khoảng ngày bằng nhau | Đạt | Đạt | Đạt |
| DOC-EMPTY | Giấy tờ toàn dấu cách | Đạt | Đạt | Đạt |
| PHONE-EMPTY | Thiếu số điện thoại | Đạt | Đạt | Đạt |
| PHONE-ALPHA | SĐT chứa chữ | Đạt | Đạt | Đạt |
| DOC-SHORT | Giấy tờ chỉ có 1 ký tự | Không đạt | Đạt | Đạt |
| DOC-LONG | Giấy tờ 21 ký tự | Đạt | Đạt | Đạt |
| DOC-VALID | Giấy tờ 12 chữ số, SĐT 10 chữ số | Đạt | Đạt | Đạt |
| PHONE-VN | SĐT có đầu +84 | Đạt | Đạt | Đạt |
| PHONE-SHORT | SĐT nội địa 8 chữ số | Không đạt | Đạt | Đạt |
| RES-401 | Đặt phòng, chênh lệch ngày -1 | Đạt | Đạt | Đạt |
| RES-402 | Đặt phòng, chênh lệch ngày 0 | Đạt | Đạt | Đạt |
| RES-403 | Đặt phòng, chênh lệch ngày 1 | Đạt | Đạt | Đạt |
| SVC-ZERO | Có nước suối trong danh mục nhưng chưa ghi sử dụng | Đạt | Đạt | Đạt |
| PW-login | Hiển thị và ẩn lại mật khẩu bằng bàn phím | Không đạt | Đạt | Đạt |
| PW-admin | Hiển thị và ẩn lại mật khẩu bằng bàn phím | Không đạt | Đạt | Đạt |
| TITLE-PROD | Nhận biết môi trường qua tab | Không đạt | Đạt | Đạt |
| VIS-320 | Bố cục tìm kiếm và bộ lọc | Đạt | Đạt | Đạt |
| VIS-390 | Bố cục tìm kiếm và bộ lọc | Đạt | Đạt | Đạt |
| VIS-768 | Bố cục tìm kiếm và bộ lọc | Đạt | Đạt | Đạt |
| VIS-1366 | Bố cục tìm kiếm và bộ lọc | Đạt | Đạt | Đạt |
| SEARCH-RACE | Tìm lần hai trước khi kết quả lần đầu về | Không đạt | Đạt | Đạt |
| ROLE-reception | Menu và quyền chỉnh sửa | Đạt | Đạt | Đạt |
| ROLE-admin | Menu và quyền chỉnh sửa | Đạt | Đạt | Đạt |
| ROLE-director | Menu và quyền chỉnh sửa | Đạt | Đạt | Đạt |
| EMPTY-DATE | Chọn ngày không thay thế từ khóa theo mục 2.2.9 B2 | Không đạt | Đạt | Đạt |
| NO-GUEST | Phân biệt khách không tồn tại với khách chưa lưu trú theo B5 | Không đạt | Đạt | Đạt |
| TITLE-DEMO | Nhận biết môi trường qua tab khi health trả demo | Không đạt | Đạt | Đạt |
| INV-GROUP | Cơ quan chủ động trả cho hai phòng | Đạt | Đạt | Đạt |
| SEARCH-RESET | Hồ sơ chưa lưu trú và xóa bộ lọc | Ca mới | Đạt | Đạt |
| TZ Asia/Ho_Chi_Minh | Ngày khách sạn ở hai phía nửa đêm | Đạt | Đạt | Đạt |
| TZ UTC | Ngày khách sạn ở hai phía nửa đêm | Không đạt | Đạt | Đạt |
| TZ America/Los_Angeles | Ngày khách sạn ở hai phía nửa đêm | Không đạt | Đạt | Đạt |
| TZ Asia/Tokyo | Ngày khách sạn ở hai phía nửa đêm | Không đạt | Đạt | Đạt |

## Lịch sử kiểm tra trước khi sửa

Các mục dưới đây ghi nhận hiện trạng cũ để đối chiếu. Kết quả sau sửa nằm ở đầu biên bản.

Mã ứng dụng `35e7fbe`, nhánh `CNPM_phamdangkhoi`. Đối chiếu báo cáo `Report/Nhom4QLKS.docx` của nhóm 4, đặc biệt các mục 2.2.1–2.2.10, với yêu cầu bổ sung của người dùng. Mỗi lượt chạy trình duyệt dùng một CSDL LocalDB mới và tài khoản tạm. Không dùng dữ liệu quầy lễ tân.

**Vấn đề ở bản cũ.** Sau khi đổi phòng, SQL lưu đúng phiếu thuê mới nhưng vẫn có thể lưu tên và địa chỉ của khách phòng trước. Đã xác nhận bằng cách tải lại hóa đơn qua API theo mã vừa lập.

### Kết quả cũ

| Bộ kiểm thử | Tổng | Đạt | Không đạt | Bỏ qua |
|---|---:|---:|---:|---:|
| Bộ cũ chạy lại | 154 | 154 | 0 | 0 |
| Ca mới trên Chrome | 44 | 22 | 22 | 0 |
| Cùng các ca mới trên Edge | 44 | 22 | 22 | 0 |

Tổng cộng **198 kịch bản riêng biệt**, 242 lượt thực thi trong các lượt chốt. Hai trình duyệt có kết quả trùng khớp từng ca mới. 13 ca không đạt liên quan đến tính đúng đắn của dữ liệu, ngày khách sạn, khôi phục sau lỗi và yêu cầu tra cứu. 9 ca còn lại kiểm tra các tiêu chí bổ sung ở mục riêng bên dưới.

Bộ cũ gồm 40 ca đơn vị .NET, 97 ca SQL/API, 4 ca Vitest, 11 ca Playwright nghiệp vụ, 1 ca Demo SQL và 1 ca hiệu năng kèm in. Không bỏ qua ca .NET nào. Đo 5 thao tác, mỗi thao tác 3 lần, trong khoảng 53–558 ms trên máy thử. PDF hóa đơn có 3 trang và báo cáo có 1 trang. [Biên bản bộ cũ](KiemThu.md) mô tả từng nhóm.

Mỗi ca mới có cùng mã trên hai trình duyệt. Một lỗi có thể làm nhiều ca không đạt. Các ca kiểm tra đề xuất bổ sung được tách khỏi quy định của báo cáo. Kết quả không phải chứng nhận tiêu chuẩn hoặc tỷ lệ hoàn thành dự án.

### Các lỗi đã tái hiện ở bản cũ

| Ưu tiên và mã | Cách làm lại | Mong đợi và kết quả quan sát |
|---|---|---|
| P0 · INV-201, INV-204 | Nhận hai khách khác nhau. Xem trước phòng 201, bỏ chọn, chọn 202, xem trước lại, xác nhận rồi đọc lại hóa đơn. Lặp lại theo chiều số phòng giảm 204 → 203. | Hóa đơn phải theo khách phòng cuối. Phiếu 202 mang tên và địa chỉ khách 201. Phiếu 203 mang thông tin khách 204. Phòng ban đầu vẫn đang thuê. |
| P0 · INV-RACE | Giữ phản hồi xem trước 102, chuyển sang 303, sau đó trả phản hồi cũ. | Không được xác nhận bản cũ. Nút xác nhận hoạt động trở lại. Ca này dừng trước khi chốt. |
| P1 · SEARCH-RACE | Giữ phản hồi tìm M001, tìm M002, đợi bảng hiện M002 rồi trả phản hồi M001. | Ô nhập vẫn là M002, bảng bị thay bằng M001. Có nguy cơ bấm sửa nhầm người. |
| P1 · REC-HISTORY, REC-DIR | Tra cứu khoảng ngày đảo ngược rồi sửa đúng. Ở hồ sơ, mô phỏng một lần lỗi HTTP 503 rồi nhập M002. | API đã thành công và bảng có kết quả nhưng thông báo cũ vẫn hiện ở cả hai tab. |
| P1 · TZ, TZ-OPEN | Đặt đồng hồ trình duyệt ở 16 giờ 30 và 17 giờ 30 UTC ngày 19/12/2026. Thử thêm mở hóa đơn từ 23 giờ 59 đến 0 giờ 01 theo giờ Việt Nam. | UTC và Los Angeles chậm ngày sau nửa đêm Việt Nam. Tokyo sang ngày sớm. Múi giờ Việt Nam đúng khi mở mới, nhưng màn hình để qua đêm vẫn gửi ngày 19 thay vì ngày 20. Kiểm tra này chỉ thay đồng hồ trình duyệt. |
| P1 · EMPTY-HISTORY, EMPTY-DATE | Bấm tra cứu lịch sử với toàn khoảng trắng hoặc chỉ chọn khoảng ngày. | Thiếu thông báo từ khóa bắt buộc theo mục 2.2.9 B2. Phân biệt với việc tự tải danh sách ban đầu. |
| P2 · NO-GUEST | Tìm mã không tồn tại ZNOEXIST0001. | B5 yêu cầu thông báo “Không tìm thấy khách hàng”. Ứng dụng trả trạng thái chung “Không có lượt lưu trú phù hợp”. |

Ảnh chụp Chrome trên dữ liệu thử cho thấy [hóa đơn phòng 202 ghi tên khách 201](minh-chung/INV-201.png) và [ô tìm M002 nhưng bảng trả M001](minh-chung/SEARCH-RACE.png).

### Ma trận đối chiếu yêu cầu trước sửa

| Nguồn | Ca và điều kiện | Đánh giá |
|---|---|---|
| 2.2.1 · Giá, loại khách, phụ thu, dịch vụ | TC-06, phase5, ROLE-director | Luồng điều chỉnh quy định và phân quyền đã kiểm tra. |
| 2.2.2 · Danh mục phòng | TC-01, phase3 | Thêm lô phòng hợp lệ, từ chối lô trùng và người thiếu quyền. |
| 2.2.3 · Nhận phòng | TC-02, frontdesk, quality, INV-SINGLE | Nhận trực tiếp, nhận từ đặt phòng, hủy phiếu nhập nhầm có quyền. Không suy ra quyền sửa phiếu đã chốt. |
| 2.2.4 · Tìm phòng | TC-03, rooms, frontdesk | Tìm theo số, loại, tình trạng và khoảng ngày. |
| 2.2.5 · Thanh toán | TC-04, INV-NONE, INV-SINGLE, INV-GROUP, INV-201, INV-204, INV-RACE | Không chọn phòng thì nút xem trước bị khóa. Trả cùng ngày tính 1 ngày. Nhóm phòng có cơ quan trả chung là trường hợp hợp lệ. Đổi lựa chọn có rủi ro sai khách. |
| 2.2.6 · Doanh thu tháng | TC-05, phase5, acceptance | Kiểm tra tổng theo loại phòng, lập lại và in. |
| 2.2.7 · Đặt phòng | TC-07, RES-401/402/403 | Báo cáo quy định ngày trả dự kiến phải sau ngày nhận. Chênh −1, 0 ngày bị từ chối, +1 ngày được lưu. Đề xuất cho đặt cùng ngày cần thay đổi đặc tả. |
| 2.2.8 · Hồ sơ khách | TC-08, phase3, DOC-*, PHONE-*, REC-DIR | Kiểm tra lưu và đọc lại, xung đột sửa hồ sơ. Dữ liệu bắt buộc bị bỏ trống được chặn. Quy tắc định dạng chặt hơn xét riêng bên dưới. |
| 2.2.9 · Tra cứu khách | TC-09, FILTER, EMPTY-HISTORY, EMPTY-DATE, NO-GUEST, REC-HISTORY | Từ khóa hợp lệ với hai đầu khoảng lọc bằng nhau được phép. Còn thiếu kiểm tra B2, thông báo B5 và xóa lỗi cũ. |
| 2.2.10 · Dịch vụ | phase4, SVC-ZERO | Khi nhận phòng, danh mục chọn sẵn nước suối số lượng 1. Không nhấn ghi dịch vụ thì API không có lượt sử dụng, hóa đơn có 0 đồng dịch vụ. |
| Phân quyền và trải nghiệm | TC-11, access, quality, ROLE-*, PW-*, VIS-* | Kiểm tra menu ba vai trò, thao tác sửa, bàn phím và hai thanh tìm kiếm. Chưa khảo sát người dùng thật. |

### Các tiêu chí bổ sung

- **INV-MIX** kiểm tra hai khách độc lập chưa xác nhận người trả chung. Phòng 301 và 302 vào cùng một hóa đơn tên khách 301. Báo cáo cho phép nhóm phòng, còn yêu cầu xác nhận riêng để ngăn gộp nhầm là đề xuất bổ sung. **INV-LOCK** kiểm tra đề nghị chỉ hiển thị tên, địa chỉ, ngày. Cả ba hiện sửa được.
- **DOC-SHORT và PHONE-SHORT** kiểm tra đề xuất siết định dạng cho khách nội địa. Giá trị giấy tờ `1` và số điện thoại `01234567` đều lưu được. Báo cáo bắt buộc nhập nhưng không nêu đầy đủ mẫu hợp lệ. Không áp quy tắc CCCD cho mọi hộ chiếu.
- **EMPTY-DIR** áp dụng đề nghị báo lỗi khi bấm tìm không có từ khóa tại Hồ sơ. B2 nêu rõ cho tra cứu lịch sử. **PW-login, PW-admin** kiểm tra nút hiện mật khẩu bằng bàn phím ở đăng nhập và tạo tài khoản. **TITLE-PROD, TITLE-DEMO** kiểm tra tiêu đề tab, tách khỏi nhãn trên thanh điều hướng. Ca TITLE-DEMO mô phỏng trường mode trong phản hồi health. Ca Demo SQL cũ dùng CSDL Demo thật.

## Cách thực hiện và giới hạn

- **Chuyển trạng thái và bảng quyết định** gồm các nhánh không chọn, chọn một, đổi phòng ở cả hai chiều, nhóm có cơ quan trả chung, nhóm hai khách độc lập. Đọc lại hóa đơn qua một GET mới và so sánh chi tiết phòng với người trả.
- **Kiểm thử âm và phục hồi** gồm dữ liệu trống, ký tự sai, độ dài biên, ngày đảo ngược, lỗi 503 được chủ động mô phỏng, tìm lại sau lỗi và phản hồi HTTP đến sai thứ tự. Hai ca RACE trì hoãn phản hồi API thật, không thay dữ liệu trong phản hồi.
- **Khám phá và khả dụng** gồm đổi lựa chọn khi đang tải, thay từ khóa nhanh, giữ màn hình qua đêm, so sánh thao tác từng vai trò và điều hướng bằng bàn phím. Đây là kiểm tra của người phát triển, chưa có buổi thử với lễ tân thật. Chưa xác lập quy trình sửa hóa đơn đã chốt.
- **Hồi quy hình ảnh** gồm 16 ảnh thanh công cụ của hai tab trên Chrome và Edge ở độ rộng 320, 390, 768, 1366 px. Kiểm tra biên, chồng lấn, tâm biểu tượng và hàng nút, sau đó đối chiếu ảnh trong lần chạy mới. [Ảnh mốc](../tests/E2ETests/audit-images/) được tạo và xem trong đợt này. Không có ảnh chuẩn phiên bản trước để kết luận về các bản cũ. Hai trình duyệt đều dùng Chromium, chưa kiểm Firefox, Safari hoặc thiết bị thật.
- **Phạm vi** gồm ứng dụng React được build từ bản hiện tại, API .NET 10 và SQL Server LocalDB. Không đánh giá triển khai Docker, hạ tầng Internet hoặc mọi tổ hợp quyền tùy chỉnh. Các ca từng chạy thăm dò hoặc điều chỉnh thao tác không được cộng thêm vào tổng.

## Chạy lại trên Windows

Dùng PowerShell tại thư mục gốc, với Node.js, SDK .NET hỗ trợ net10.0, LocalDB `MSSQLLocalDB`, `sqlcmd`, Chrome và Edge đã cài. Cần cài gói npm ở cả `client` và `tests/E2ETests`. Trình chạy chỉ sử dụng bản build tại `client/dist/audit` và API Release. Build lại hai phần khi mã ứng dụng thay đổi.

```powershell
npm --prefix client ci
npm --prefix tests/E2ETests ci
npm --prefix client run build -- --outDir dist/audit
npm --prefix client test
$env:TEST_SQL_SERVER = '(localdb)\MSSQLLocalDB'
dotnet test HotelManagementApp.slnx -c Release --logger "trx;LogFileName=Fixes.trx"
node tests/E2ETests/run-local.mjs main chrome
node tests/E2ETests/run-local.mjs demo chrome
node tests/E2ETests/run-local.mjs perf chrome
node tests/E2ETests/run-local.mjs audit chrome
node tests/E2ETests/run-local.mjs audit msedge
```

[Trình chạy](../tests/E2ETests/run-local.mjs) tự chọn cổng loopback, tạo CSDL tên ngẫu nhiên chưa tồn tại, chạy một worker và dọn CSDL vừa tạo khi kết thúc. Tên chế độ `main` ở đây chỉ bộ Playwright nghiệp vụ ban đầu. Không chuyển nhánh Git. [Bộ mới](../tests/E2ETests/desk.audit.js) dùng [cấu hình riêng](../tests/E2ETests/audit.config.js) để tránh ghi dữ liệu vào hệ thống đang vận hành. Bộ này không tự chạy khi gọi lệnh CI hiện có.

Khi còn ca không đạt, tiến trình audit trả mã khác 0. Không tự cập nhật ảnh chuẩn để làm test đạt. Xem `tests/E2ETests/test-results/results-chrome.json`, `results-msedge.json` và ảnh tại `audit-chrome`, `audit-msedge`. Chạy lại từng tình huống bằng `node tests/E2ETests/run-local.mjs audit chrome --grep INV-201`. Lệnh chạy lọc ghi đè báo cáo JSON cục bộ của trình duyệt đó.
