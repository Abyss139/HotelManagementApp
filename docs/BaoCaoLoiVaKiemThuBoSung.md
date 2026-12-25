# Báo cáo lỗi và kế hoạch kiểm thử bổ sung

**Ngày kiểm thử** 20/12/2026 · **Nhánh** `main` · **Commit** `6036811`

Nhóm cần xử lý hai vấn đề còn mở. Ưu tiên BUG-01 vì ngày mặc định có thể khiến lễ tân không nhận được khách. Với BUG-02, cần xác minh nguyên nhân trước khi sửa cấu hình triển khai.

| Mã | Hiện tượng | Mức độ đề xuất | Trạng thái |
|---|---|---|---|
| [BUG-01](#bug-01) | Form nhận phòng tự điền ngày mai | Trung bình | Đã tái hiện trên Edge |
| [BUG-02](#bug-02) | Đăng nhập gặp HTTP 502 ngay sau khi chuyển sang Demo | Thấp đến trung bình | Đã xác nhận qua log, sau đó tự phục hồi |

## Phạm vi kiểm thử

Kiểm thử trên Microsoft Edge bằng Playwright, dùng cùng image Docker với bản local và SQL Server riêng. Cả 11 kịch bản trình duyệt và 4 kiểm thử đơn vị frontend đều đạt. Hai lỗi dưới đây xuất hiện khi thử thêm tình huống ngoài bộ test. Chưa sửa mã nguồn hoặc kiểm tra lại sau sửa.

## BUG-01

### Ngày nhận phòng lệch với ngày nghiệp vụ tại Việt Nam

**Điều kiện** — Dùng tài khoản lễ tân trên bản Demo. Chọn thời điểm mà múi giờ trình duyệt đã sang ngày mới nhưng Việt Nam vẫn ở ngày hôm trước. Ví dụ, 20 giờ ngày 20/12 tại Việt Nam tương ứng 3 giờ ngày 21/12 tại Kiritimati.

**Cách tái hiện**

1. Đặt `timezoneId` của trình duyệt Playwright thành `Pacific/Kiritimati` và tải lại trang.
2. Đăng nhập bằng `reception`, mở phòng 101 đang trống và chọn **Nhận phòng**.
3. Giữ ngày mặc định, nhập đủ thông tin hợp lệ của một khách rồi chọn **Xác nhận nhận phòng**.

| Nội dung | Mong đợi | Thực tế |
|---|---|---|
| Nhãn “Hôm nay” và ngày bắt đầu thuê | 20/12/2026 theo giờ Việt Nam | 21/12/2026 |
| Xác nhận với ngày mặc định | Nhận phòng thành công nếu các điều kiện khác hợp lệ | HTTP 400 với thông báo “Chưa đến ngày nhận phòng.” |

**Nguyên nhân** — Hàm [dateAt](../client/src/rooms.js#L12) lấy ngày theo thiết bị. [Sơ đồ phòng](../client/src/main.jsx) và [form nhận phòng](../client/src/Forms.jsx) dùng ngày này, trong khi [TodayVietnam](../src/HotelManagementApp.BUS/HotelServices.cs#L63) tính theo UTC+7.

**Đề xuất sửa** — Dùng ngày nghiệp vụ Việt Nam cho nhãn “Hôm nay”, ngày mặc định và giới hạn nhập ngày. Giữ kiểm tra ngày tương lai tại API.

**Tiêu chí đóng lỗi** — Thử ở `Asia/Ho_Chi_Minh` và `Pacific/Kiritimati` tại cùng thời điểm có chênh lệch ngày. Cả hai phải hiển thị đúng ngày Việt Nam, nhận phòng được với ngày mặc định và chặn ngày mai. Kiểm tra thêm khi để trang mở qua nửa đêm tại Việt Nam.

## BUG-02

### Đăng nhập gặp HTTP 502 ngay sau khi chuyển sang Demo

**Cách kiểm tra lại** — Chỉ thực hiện trên môi trường thử có dữ liệu riêng.

1. Khởi động Docker Compose với `SEED_DEMO_DATA=false`. Giữ client và SQL Server đang chạy.
2. Đặt `SEED_DEMO_DATA=true`, cấu hình mật khẩu Demo hợp lệ và chạy lại `docker compose up --no-build --wait` trong cùng dự án Compose để tạo lại API.
3. Ngay khi lệnh hoàn tất, đăng nhập bằng tài khoản lễ tân. Ghi thời điểm, mã HTTP của `POST /api/session` và kết quả `GET /api/health`.
4. Nếu nhận 502, thử lại sau vài giây và đối chiếu với `docker compose logs --timestamps api client`. Không ghi mật khẩu hay cookie vào báo cáo.

**Mong đợi** — Sau khi Compose báo sẵn sàng, lần đăng nhập hợp lệ đầu tiên nhận phản hồi từ API.

**Thực tế** — Nginx ghi nhận `POST /api/session` trả HTTP 502 lúc `2026-12-20 13:48:35 UTC`. Khi thử lại, API trả HTTP 200 và điểm kiểm tra sức khỏe báo `database=connected`, `mode=demo`. Chưa đo thời gian gián đoạn chính xác.

**Giả thuyết cần xác minh** — [Compose](../compose.yaml) chưa có healthcheck riêng cho API. Khi API được tạo lại, client đang chạy có thể nhận yêu cầu trước khi API sẵn sàng. Cần đối chiếu thời điểm API bắt đầu lắng nghe với log [Nginx](../client/nginx.conf) để xác nhận.

**Đề xuất sửa nếu giả thuyết đúng** — Thêm healthcheck cho API, yêu cầu client chờ API đạt trạng thái `service_healthy` và kiểm tra cả trường hợp client vẫn đang chạy khi API được tạo lại.

**Tiêu chí đóng lỗi** — Thử ít nhất 3 lần khởi động mới và 3 lần chuyển chế độ. Sau mỗi lần `--wait` thành công, kiểm tra đúng chế độ dữ liệu và đăng nhập ngay bằng tài khoản hợp lệ. Không lần nào trả 502.

## Các tình huống cần kiểm thử sâu thêm

Đây là danh sách đề xuất, chưa có kết luận lỗi cho các tình huống này. Ưu tiên kiểm tra tiền và tính toàn vẹn dữ liệu trước khi bàn giao.

| Mã | Tình huống cần thử | Kết quả cần đối chiếu |
|---|---|---|
| KT-01 | Gộp nhiều phòng có tiền dịch vụ, tổng cọc vượt tổng chi phí | Tiền hoàn bằng cọc trừ tiền phòng và dịch vụ. Hóa đơn, bản in và trạng thái từng phòng khớp nhau. |
| KT-02 | Đổi đơn giá trong khi khách đang thuê, sau đó nhận lượt khách mới cùng loại phòng | Phiếu cũ giữ giá đã chốt. Phiếu mới áp dụng giá có hiệu lực ngày nhận phòng. |
| KT-03 | Nhập Excel có dòng hợp lệ xen kẽ dòng thiếu thông tin, trùng giấy tờ hoặc trùng lịch | Báo đúng dòng và trường lỗi. Đối chiếu dữ liệu trước và sau khi nhập để phát hiện bản ghi trùng hoặc lưu ngoài dự kiến. |
| KT-04 | Đặt và nhận phòng lúc 23 giờ 59 và 0 giờ 01 theo giờ Việt Nam, giữ trang mở qua đêm | Ngày mặc định, bộ lọc và trạng thái phòng đồng nhất với API. Hai lịch liền kề không bị báo trùng. |
| KT-05 | Khách quá hạn chưa trả phòng, lễ tân khác thử nhận khách mới vào cùng phòng | Chặn nhận phòng chồng lấn. Sau khi trả thực tế, trạng thái và lịch phòng được cập nhật đúng. |
| KT-06 | Lập hóa đơn vào cuối tháng, ngày 31/12 và ngày 01/01 rồi lập lại báo cáo cùng kỳ | BM5 chỉ tính tiền phòng đúng kỳ, không cộng dịch vụ hay trừ cọc. Không nhân đôi doanh thu khi lập lại. |
| KT-07 | Mở từng màn hình trên điện thoại, thử bàn phím ảo, hộp thoại và bảng dài | Đọc được lỗi và thao tác được các nút lưu, xác nhận, đóng. Lần trước chỉ kiểm tra tràn ngang sơ đồ phòng ở 320, 375, 768 và 1280 px. |
| KT-08 | Nhiều lễ tân cùng tra cứu, đặt một phòng hoặc thanh toán cùng phiếu trên môi trường thử | Không tạo phiếu hoặc hóa đơn trùng. Ghi số phiên, tỷ lệ lỗi và độ trễ p95, đối chiếu với [kế hoạch kiểm thử](KiemThu.md) và [kiểm thử đồng thời](KiemThuDongThoi.md). |

Khi nhận một ca, thành viên ghi mã ca, người thực hiện, commit, môi trường, kết quả thực tế và bằng chứng đã che dữ liệu cá nhân. Nếu phát hiện lỗi, bổ sung các bước tái hiện và kết quả mong đợi.
