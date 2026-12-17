# Kế hoạch thiết kế và triển khai HotelManagementApp

Ứng dụng nội bộ cho khách sạn 20–50 phòng. Sau khi đăng nhập, nhân viên mở **Sơ đồ phòng** để tìm phòng theo thời gian, nhận khách, ghi dịch vụ và thanh toán. Mỗi giao dịch phải truy ngược được đến phiếu thuê, người thực hiện và các khoản tiền đã áp dụng.

Phạm vi nghiệm thu gồm 11 yêu cầu ở bảng 2.1 của báo cáo nhóm 4 (`Nhom4QLKS.docx`). Dùng mục 2.2 để xác định thao tác, chương 3 cho kiến trúc và mục 4.2–4.4 cho lược đồ gốc. BM là biểu mẫu, QĐ là quy định. Mục 3 và 4 ghi rõ các quyền và thay đổi dữ liệu do nhóm đề xuất để giải quyết những điểm còn thiếu trong báo cáo.

## 1. Lộ trình triển khai

**Đã hoàn thành giai đoạn 0. Giai đoạn 1 đang thực hiện.** Sơ đồ hiển thị 24 phòng mẫu trên 4 tầng. Lễ tân đã có thể tìm theo số phòng, lọc loại và tình trạng, xem giá và đặt lại bộ lọc. Việc tiếp theo là nối phòng đã chọn với phiếu đặt BM6 và phiếu thuê BM2 trên bản mẫu.

- [x] **Giai đoạn 0 · Khung dự án** — Tạo solution ba lớp, React, Docker Compose, bộ kiểm thử và workflow CI/CD.
- [ ] **Giai đoạn 1 · Giao diện mẫu** — Hoàn thiện luồng tra cứu → đặt phòng → nhận phòng trên dữ liệu giả lập.
- [ ] **Giai đoạn 2 · Dữ liệu và phân quyền** — Tạo CSDL bằng migration, nạp dữ liệu ban đầu, đăng nhập và chọn vai trò.
- [ ] **Giai đoạn 3 · Phòng và khách hàng** — Quản lý phòng, hồ sơ khách, đặt phòng, nhận phòng và nhập Excel.
- [ ] **Giai đoạn 4 · Dịch vụ và thanh toán** — Ghi dịch vụ, trả phòng, in hóa đơn và xem lịch sử lưu trú.
- [ ] **Giai đoạn 5 · Báo cáo và quy định** — Tổng hợp doanh thu tháng, quản lý giá và phụ thu theo ngày hiệu lực.
- [ ] **Giai đoạn 6 · Nghiệm thu và bàn giao** — Kiểm thử toàn hệ thống, phục hồi dữ liệu và kiểm tra hướng dẫn cài đặt.

### Tiêu chí hoàn thành từng giai đoạn

Áp dụng phương pháp **từ trên xuống và tăng trưởng** của Chương 8, trang 5–6. Nhóm thử giao diện sớm, thay từng phần giả lập bằng xử lý thật và kiểm tra lại cùng một tình huống. Khi hoàn thành một giai đoạn, cập nhật checklist ở đây và trong [README](../README.md#lộ-trình), kèm kết quả kiểm thử trong Pull Request.

| Giai đoạn | Công việc và tiêu chí nghiệm thu |
|---|---|
| 0 | Mở được solution, build frontend và backend, chạy ba dịch vụ Compose, kiểm tra kết nối SQL và tra cứu phòng qua Nginx. [CI của bản khởi tạo](https://github.com/Abyss139/HotelManagementApp/actions/runs/50124718173) đã đạt cả ba job. |
| 1 | Tìm phòng 101 trống trên BM3, lập BM6 cho hai khách đến hôm nay, nhận khách từ phiếu đó bằng BM2. Sơ đồ đổi sang “Đang thuê”. Thử trùng lịch và thiếu giấy tờ, kiểm tra dữ liệu nhập được giữ lại khi có lỗi. |
| 2 | Chốt các đề xuất ở mục 4 trước khi tạo migration. Tạo CSDL khách sạn từ đầu, nạp danh mục và tham số mặc định để các giai đoạn sau có thể tính giá. Với BM9, dùng một tài khoản có hai nhóm để kiểm tra đổi vai trò và truy cập API trái quyền. |
| 3 | Nối BM1, BM3, BM10, BM7, BM6 và BM2 với SQL Server. Chạy lại tình huống phòng 101 từ hai phiên lễ tân. Chỉ một lượt thuê được ghi, giá và khách được lưu đúng, tải lại trang vẫn thấy trạng thái mới. Kiểm tra thêm khách đến trực tiếp và lô Excel có dòng lỗi. |
| 4 | Quản lý dịch vụ BM8, đối chiếu từng khoản của BM4 với ví dụ mục 5, xem lại hóa đơn trong BM7. Gộp nhiều phòng, thử nhấn thanh toán hai lần và in lại sau khi đổi giá. |
| 5 | Thay đổi quy định QĐ6 và kiểm tra ngày hiệu lực. Đối chiếu BM5 với chi tiết hóa đơn, lập lại cùng kỳ và thử tháng có doanh thu bằng 0. |
| 6 | Chạy các ca mục 7, đo hiệu năng, thử hủy và phục hồi trên bản sao. Một thành viên khác làm theo README từ bản clone mới và thực hiện trọn luồng nhận phòng đến báo cáo. |

### Kiến trúc và triển khai

[Solution .NET 10](../HotelManagementApp.slnx) gồm ba project ứng dụng và hai project kiểm thử. Theo chương 3 của báo cáo, React và controller thuộc lớp giao diện, BUS xử lý nghiệp vụ và DAL truy cập dữ liệu.

| Thành phần | Hiện đã có | Phần cần triển khai |
|---|---|---|
| [React và Tailwind](../client/src/) | Sơ đồ, thẻ phòng và bộ lọc tại trình duyệt | Lọc theo thời gian và giá, biểu mẫu giao dịch, bản in |
| [ASP.NET Core Web API](../src/HotelManagementApp.Api/) | Controller tra cứu phòng, kiểm tra kết nối và OpenAPI | Xác thực, kiểm tra quyền, nhận dữ liệu và trả lỗi theo trường |
| [BUS](../src/HotelManagementApp.BUS/) | `RoomSearch` lọc loại phòng qua hợp đồng `IRoomCatalog` | Kiểm tra lịch, điều phối giao dịch, dùng chung hàm tính tiền cho xem trước và chốt hóa đơn |
| [DAL](../src/HotelManagementApp.DAL/) | `DemoRoomCatalog` đọc JSON, `HotelDbContext` kiểm tra kết nối SQL khi có cấu hình | Ánh xạ bảng, tạo migration, triển khai truy vấn và giao dịch bằng EF Core |

Khi chạy `npm run dev:mock`, Vite phục vụ trực tiếp [dữ liệu phòng mẫu](../src/HotelManagementApp.DAL/Data/rooms.json). Khi chạy `npm run dev`, Vite chuyển tiếp `/api` tới cổng 5080 của ASP.NET Core. Cả hai chế độ cùng dùng một bộ dữ liệu để đối chiếu kết quả.

**Sơ đồ chạy bằng [Docker Compose](../compose.yaml)**

```mermaid
flowchart LR
    Browser["Trình duyệt"] -->|"localhost:8080"| Web
    subgraph Compose["Docker Compose"]
        Web["client · Nginx và bản dựng React"] -->|"/api/"| Api["api · ASP.NET Core"]
        Api -->|"Tra cứu phòng"| Demo["DemoRoomCatalog · rooms.json"]
        Api -->|"Kiểm tra kết nối"| Db[("db · SQL Server Developer")]
        Db --> Volume[("Volume sql-data")]
    end
```

Hiện tại, API kiểm tra kết nối tới `master`. Giai đoạn 2 sẽ tạo CSDL riêng cho khách sạn và chạy migration tại đó. Giai đoạn 3 sẽ chuyển tra cứu phòng sang repository EF Core và đối chiếu kết quả với dữ liệu trong CSDL.

### Giao tiếp giữa giao diện và API

**Đã triển khai trong ASP.NET Core**

| Đường dẫn | Kết quả |
|---|---|
| `GET /api/rooms` | Trả danh sách phòng mẫu với `number`, `type`, `price`, `status`. API hỗ trợ lọc loại bằng `?type=A`. Giao diện hiện tải cả danh sách và lọc tại trình duyệt. |
| `GET /api/health` | Trả `rooms: demo` và `database: disabled` hoặc `connected`. Nếu đã cấu hình SQL nhưng kết nối thất bại, trả HTTP 503. |
| `GET /openapi/v1.json` | Mô tả API khi chạy trực tiếp ASP.NET Core trong môi trường Development. |

**Hợp đồng dự kiến cho các giai đoạn tiếp theo**

Ngày nhận, trả dùng `YYYY-MM-DD`, tiền tính theo đồng và mã giấy tờ dùng chuỗi để giữ số 0 đầu.

| Thao tác | API đề xuất | Dữ liệu và phản hồi cần kiểm tra |
|---|---|---|
| Mở rộng tra cứu BM3 | `GET /api/rooms` | Lọc theo khoảng ngày, loại, giá và trạng thái. Mỗi kết quả có mã phòng, tên phòng, giá, tình trạng hiện tại và khả năng đặt theo lịch. |
| Lập hoặc sửa BM6 | `POST /api/reservations`, `PUT /api/reservations/{id}` | Gửi phòng, khách đại diện, ngày, số khách và cọc. Trả mã phiếu cùng trạng thái hoặc báo xung đột lịch. |
| Nhận phòng BM2 | `POST /api/stays` | Gửi phòng, ngày, danh sách khách và mã đặt nếu có. Trả mã thuê và đơn giá đã chốt. Tải lại sơ đồ sau khi thành công. |
| Ghi dịch vụ | `POST /api/stays/{id}/services` | Gửi mã dịch vụ và số lượng. Máy chủ chốt giá, trả thành tiền. |
| Thanh toán BM4 | `POST /api/invoices/preview`, `POST /api/invoices` | Gửi danh sách mã thuê và thông tin thanh toán. Xem trước chỉ tính tiền. Xác nhận lưu một lần, trả mã hóa đơn để in. |
| Báo cáo BM5 | `POST /api/revenue-reports` | Gửi tháng và năm. Trả tổng cùng các dòng theo loại phòng sau khi lưu kỳ báo cáo. |

Khi API báo lỗi nhập liệu (400), giữ dữ liệu và đánh dấu trường sai. Nếu hết phiên (401), yêu cầu đăng nhập. Nếu thiếu quyền (403), báo thao tác bị từ chối. Khi hai máy cùng đặt một phòng (409), giữ thông tin khách và làm mới danh sách phòng để lễ tân chọn lại.

### Quy ước lập trình

Theo Chương 8, trang 8–9, nhóm thống nhất cách đặt tên, bố cục và chú thích. Đặt tên component React, lớp và phương thức C# theo PascalCase, biến cục bộ và thuộc tính JSON theo camelCase. Mỗi dịch vụ phụ trách một nhóm nghiệp vụ. Ghi rõ đầu vào, đầu ra và tình huống lỗi cho các phép tính, cập nhật chú thích khi thay đổi quy định. Trước mỗi lần tích hợp, chạy lại ca kiểm thử liên quan và ghi kết quả.

### Quy trình Git và CI/CD

1. Mỗi thành viên làm việc trên nhánh cá nhân. Chia commit theo công việc, ví dụ `feat: lập phiếu đặt phòng BM6`, `fix: chặn trùng lịch khi sửa phiếu` hoặc `test: kiểm tra ngày nhận và trả liền kề`.
2. Push nhánh lên GitHub và mở Pull Request vào `main`. Ghi rõ BM/QĐ liên quan, cách kiểm tra và kết quả. Đính kèm ảnh khi thay đổi màn hình và hướng dẫn migration khi thay đổi lược đồ.
3. [CI](../.github/workflows/ci.yml) chạy khi push nhánh phát triển hoặc cập nhật Pull Request vào `main`. Kiểm tra cả ba job ở mục 7, xử lý lỗi và nhờ thành viên khác review trước khi merge.
4. Khi `main` được cập nhật, [CD](../.github/workflows/cd.yml) gọi lại CI. Nếu đạt, workflow phát hành hai image API và client lên GitHub Container Registry, gắn cùng mã SHA của commit. Việc triển khai lên máy chủ là bước riêng khi nhóm có môi trường đích.

## 2. Màn hình và luồng thao tác dự kiến

Áp dụng bài giảng *Thiết kế giao diện* trang 7–18, 20–25, 31–34 và ví dụ đặt phòng trong *Thiết kế giao diện với AI* trang 27–31. Mỗi màn hình có tiêu đề, vùng nhập, nút thao tác và kết quả. Các công việc chính cách màn hình đầu tối đa ba thao tác điều hướng.

```mermaid
flowchart TD
    Login[Đăng nhập và chọn vai trò] --> Rooms[Sơ đồ phòng BM3]
    Rooms --> Book[Đặt phòng BM6]
    Rooms --> Checkin[Nhận phòng BM2]
    Book --> Checkin
    Checkin --> Stay[Chi tiết lưu trú]
    Rooms --> Stay
    Stay --> Use[Ghi dịch vụ]
    Use --> Stay
    Stay --> Pay[Xem trước và thanh toán BM4]
    Pay --> Print[In hóa đơn]
    Pay --> Rooms
    Rooms --> Guests[Khách hàng BM10 và lịch sử BM7]
    Rooms --> Setup[Danh mục BM1, BM8 và quy định]
    Rooms --> Reports[Doanh thu tháng BM5]
    Rooms --> Admin[Tài khoản và phân quyền BM9]
```

### Bố cục tại quầy

```text
Quản lý khách sạn                                      Lễ tân ▾   Đăng xuất
────────────────────────────────────────────────────────────────────────────
Sơ đồ phòng   │ Sơ đồ phòng                          [Thẻ phòng] [Danh sách]
Đặt phòng    │ Từ ngày [  ]  Đến ngày [  ]  Loại [Tất cả ▾]  Trạng thái [▾]
Khách hàng   │ Số phòng [    ]   Giá từ [     ] đến [     ]   [Tìm] [Đặt lại]
Hóa đơn      │
Báo cáo      │ 101 · A             102 · B                103 · C
             │ Trống               Đang thuê              Đã đặt
             │ 150.000 đ/ngày      170.000 đ/ngày         200.000 đ/ngày
             │ [Nhận] [Đặt]        [Xem lưu trú]          [Xem phiếu đặt]
```

Thanh bên tùy quyền. Mỗi thẻ có nhãn chữ và màu đi kèm (xanh lá cho trống, xanh lam cho đang thuê, vàng cho đã đặt, xám cho đang dọn dẹp). Tách tình trạng hiện tại và khả năng nhận khách trong khoảng đang tìm. Khi chọn ngày tương lai, chỉ hiện tác vụ phù hợp với lịch. Giữ bộ lọc khi quay lại. Trên màn hình hẹp, thu menu và đưa khung tóm tắt xuống dưới biểu mẫu.

### Đối chiếu 11 yêu cầu với giao diện

| STT theo bảng 2.1 | Màn hình và loại | Dữ liệu, sự kiện và kết quả |
|---|---|---|
| 1 · BM1, QĐ1 | Danh mục phòng · Nhập liệu | Bảng thêm nhiều dòng gồm số/tên phòng, loại chọn từ danh mục, giá chỉ đọc và ghi chú. Kiểm tra trùng trong lô và CSDL. Lưu toàn bộ hoặc báo lỗi theo dòng. Phòng mới là “Trống”. |
| 2 · BM2, QĐ2 | Nhận phòng · Nhập liệu | Chọn phòng trống hoặc phiếu đặt, ngày bắt đầu, danh sách khách và địa chỉ. Tìm khách cũ bằng giấy tờ, thêm khách mới tại chỗ. Hiện số khách/giới hạn, giá chốt và nút nhập Excel. Lưu xong mở chi tiết lưu trú. |
| 3 · BM3 | Sơ đồ phòng · Chính, tra cứu | Lọc theo mã hoặc số phòng, loại, giá, trạng thái, khoảng ngày. Bảng kết quả gồm STT, phòng, loại, đơn giá, tình trạng. Khi rỗng, hiện “Không tìm thấy phòng phù hợp” và nút đặt lại. |
| 4 · BM4, QĐ4 | Trả phòng · Kết xuất | Chọn một hoặc nhiều lượt thuê, tên khách/cơ quan, địa chỉ và ngày thanh toán. Xem ngày thuê, giá gốc, phụ thu, hệ số, đơn giá áp dụng, tiền từng phòng, dịch vụ, cọc và còn phải thu. Xác nhận xong cho in và tra lại theo mã. |
| 5 · BM5 | Doanh thu · Báo biểu | Chọn tháng, năm. Lập bảng STT, loại phòng, doanh thu, tỷ lệ, tổng cộng. Cho xem trước và in. |
| 6 · QĐ6 | Quy định · Nhập liệu | Các tab loại phòng và giá, loại khách và hệ số, số khách tối đa, phụ thu, dịch vụ. Hiện giá trị cũ, mới, đơn vị, ngày áp dụng khi có. Xác nhận trước khi lưu. |
| 7 · BM6, QĐ7 | Đặt phòng · Tra cứu, nhập liệu | Chọn ngày nhận/trả và số khách → chọn phòng khả dụng → nhập khách, giấy tờ, điện thoại, cọc, ghi chú. Khung bên hiển thị tóm tắt để xác nhận. Danh sách cho mở, sửa và nhận phòng từ phiếu. |
| 8 · BM10, QĐ10 | Hồ sơ khách · Nhập liệu | Mã tự sinh chỉ đọc. Bắt buộc họ tên, loại khách, CCCD/hộ chiếu, điện thoại. Nhập địa chỉ để nhận phòng. Hiển thị phòng hiện ở từ lượt thuê. |
| 9 · BM7 | Lịch sử lưu trú · Tra cứu | Tìm theo mã, tên, giấy tờ hoặc điện thoại, lọc thêm theo ngày. Yêu cầu từ khóa. Hiện mã phiếu, phòng, loại, ngày nhận/trả, tổng thanh toán, trạng thái hóa đơn, mới nhất trước. |
| 10 · BM8, QĐ8 | Dịch vụ · Danh mục và phát sinh | Quản lý mã tự sinh, tên, đơn vị, đơn giá, trạng thái. Từ chi tiết lưu trú chọn dịch vụ, nhập số lượng, xem thành tiền và lưu lần sử dụng. |
| 11 · BM9, QĐ9 | Quản trị · Nhập liệu | Tạo hoặc khóa tài khoản, gán nhóm, cấp và thu hồi chức năng theo nhóm, yêu cầu đổi mật khẩu, tra nhật ký. Đăng nhập cho chọn một nhóm đã gán. |

Nhãn tiếng Việt, dấu * cho trường bắt buộc, lịch chọn ngày, số tiền căn phải theo VNĐ. Giữ dữ liệu đã nhập khi trả lỗi, đưa con trỏ tới ô sai đầu tiên. Nút lưu hiển thị trạng thái xử lý. Trước thao tác hủy, hộp thoại nêu rõ mã phiếu và phòng. Bản in A4 ẩn menu, lặp tiêu đề bảng khi sang trang.

**Nhập Excel BM2** — Đề xuất mẫu một dòng một khách, gồm số phòng, ngày bắt đầu, ngày trả dự kiến, họ tên, loại khách, CCCD/hộ chiếu, điện thoại, địa chỉ. Đọc giấy tờ và điện thoại dưới dạng chuỗi. Nhóm theo phòng và ngày, hiển thị bản xem trước với số dòng gốc. Dùng lại kiểm tra BM2, báo hết lỗi trước khi xác nhận. Khi lưu, kiểm tra lại toàn bộ lô trong giao dịch.

## 3. Phân quyền và an toàn dữ liệu

Quyền khởi tạo theo bảng bảo mật mục 2.1.3.1. Một tài khoản có thể thuộc nhiều nhóm. Mỗi phiên chỉ dùng quyền của **một nhóm đang chọn**.

| Nhóm | Quyền ghi rõ trong báo cáo | Quyền bổ sung đề xuất để vận hành |
|---|---|---|
| Quản trị hệ thống | Phân quyền, tra cứu phòng, thay đổi quy định | Quản lý tài khoản, xem nhật ký, phục hồi |
| Ban giám đốc | Lập danh mục phòng, tra cứu phòng, thay đổi quy định | Quản lý danh mục dịch vụ qua QĐ6 |
| Ban quản lý (lễ tân) | Lập phiếu thuê, tra cứu phòng, lập hóa đơn, lập báo cáo tháng | Đặt phòng, hồ sơ và lịch sử khách, ghi dịch vụ, nhập Excel |
| Khác | Tra cứu phòng | Chưa cấp thêm |

Các quyền bổ sung cần có mã chức năng riêng. Gán quyền quản lý danh mục dịch vụ cho cả hai nhóm có QĐ6. Tách quyền hủy thật sự khỏi quyền lập phiếu. Buồng phòng và thu ngân là đối tượng ở chương 1, có thể cấu hình nhóm tương ứng qua BM9 khi có ma trận quyền cụ thể.

- Dùng BCrypt theo chương 3, cookie xác thực, kiểm tra trạng thái khóa và cờ đổi mật khẩu. Kiểm tra quyền tại máy chủ cho cả URL trực tiếp và thao tác ghi. Khi đổi nhóm hoặc thu hồi quyền, kiểm tra lại quyền trước yêu cầu tiếp theo.
- Ghi người dùng, thao tác, đối tượng, thời gian vào nhật ký. Giữ ổn định tên đăng nhập đã liên kết với hóa đơn. Chặn xóa hóa đơn, phòng đang thuê và loại phòng có phòng tham chiếu.
- Theo mục 2.1.3.2, đề xuất chỉ hủy thật sự phiếu thuê lập nhầm khi có quyền riêng, chưa có hóa đơn và đã xử lý các phát sinh. Sao lưu trước khi hủy, ghi nhật ký, xóa chi tiết và phiếu, khôi phục trạng thái phòng và phiếu đặt liên quan trong cùng giao dịch. Chặn hủy nếu còn dịch vụ chưa xử lý.
- Phục hồi phiếu, hóa đơn và báo cáo bằng cách khôi phục bản sao lưu sang CSDL riêng, kiểm tra khóa và đối chiếu với dữ liệu hiện tại trước khi phục hồi phần thiếu. Thử quy trình trên dữ liệu mẫu ở giai đoạn 6.

## 4. Thiết kế dữ liệu và ràng buộc

Mục 3.1 ghi 22 bảng. Sơ đồ 4.2, danh sách 4.3 và mô tả 4.4.1–4.4.21 cùng xác định **21 bảng gốc**. Dùng đúng tên bảng ở chương 4, kể cả `CT_KHACHHANG` mà thuật toán chương 2 gọi là KHACHHANG.

**Trạng thái dữ liệu.** 21 bảng dưới đây thuộc thiết kế gốc. Giai đoạn 2 cần xác nhận các thay đổi ở cuối bảng, đặc biệt là đề xuất thêm `LICHGIAPHONG`, trước khi tạo migration đầu tiên trong DAL.

| Nhóm | Bảng gốc | Quan hệ và ràng buộc cần triển khai |
|---|---|---|
| Phòng | `LOAIPHONG`, `PHONG` | Một loại có nhiều phòng. Mã là INT IDENTITY. Số phòng nhập ở BM1 lưu vào TenPhong duy nhất. Tên loại duy nhất, giá dương. |
| Khách | `LOAIKHACH`, `CT_KHACHHANG` | Mỗi khách có một loại. Khi sửa hồ sơ được giữ loại cũ đã ngừng, khi đổi phải chọn loại đang nhận. |
| Đặt và thuê | `PHIEUDATPHONG`, `PHIEUTHUE`, `CT_PHIEUTHUE` | Phiếu đặt gắn một khách đại diện và một phòng. Phiếu thuê có thể có MaDatPhong. Khóa ghép (MaPhieuThue, MaKhachHang) liên kết nhiều khách với một lượt thuê. |
| Dịch vụ | `DICHVU`, `CT_SUDUNGDICHVU` | Mỗi lần sử dụng có MaSuDung riêng, liên kết phiếu thuê và dịch vụ, lưu thời điểm, số lượng nguyên dương, đơn giá và thành tiền lúc ghi. |
| Thanh toán | `HOADON`, `CT_HOADON` | Một hóa đơn có nhiều phiếu thuê. Khóa ghép (MaHoaDon, MaPhieuThue), thêm UNIQUE trên MaPhieuThue. TenDangNhap tham chiếu người lập. |
| Thống kê | `BAOCAODOANHTHU`, `CT_BAOCAODOANHTHU` | Duy nhất (Thang, Nam), tháng từ 1 đến 12. Khóa chi tiết (MaBaoCao, MaLoaiPhong). |
| Quy định | `PHUTHU`, `THAMSO` | Đọc tỷ lệ theo thứ tự khách và ngày hiệu lực. TenThamSo là khóa, SoKhachToiDa phải có giá trị nguyên dương. |
| Tài khoản | `NGUOIDUNG`, `NGUOIDUNG_NHOM`, `NHOMNGUOIDUNG` | Khóa tài khoản là TenDangNhap. Khóa ghép (TenDangNhap, MaNhom) tránh gán trùng. |
| Quyền và nhật ký | `CHUCNANG`, `BANGPHANQUYEN`, `NHATKY` | Nạp trước chức năng và định danh màn hình. Mỗi cặp (MaNhom, MaChucNang) duy nhất. Nhật ký tham chiếu người dùng. |

### Các quyết định đề xuất trước khi viết migration

| Vấn đề cần giải quyết | Phương án và lý do |
|---|---|
| Giá hiện tại và lịch đổi giá | Mục 4.1.1 chỉ lưu một giá trên loại phòng, trong khi bảng 2.3 cho hẹn ngày. Đề xuất thêm bảng thứ 22 `LICHGIAPHONG(MaLoaiPhong, NgayApDung, DonGia)`, khóa ghép hai cột đầu. Nạp giá ban đầu, lấy bản gần nhất đã hiệu lực và đồng bộ giá hiện hành trên LOAIPHONG khi đến hạn. Khi nhận phòng, tra lịch trực tiếp để chốt giá kể cả lúc tác vụ đồng bộ chạy muộn. |
| Khóa và giới hạn phụ thu | Mục 4.4.19 ghi khóa KhachThu, ngày duy nhất và KhachThu ≥ số khách tối đa. Áp dụng thuật toán 2.2.1.4 với khóa ghép (KhachThu, NgayApDung), cho phép nhiều mức cùng ngày và nhiều phiên bản theo thời gian. BUS kiểm tra 2 ≤ KhachThu ≤ SoKhachToiDa. |
| Lịch của khách thuê trực tiếp | BM2 thiếu ngày trả dự kiến để kiểm tra QĐ7. Đề xuất thêm `PHIEUTHUE.NgayTraDuKien`, lấy từ BM6 hoặc nhập tại quầy. Khi khách quá hạn, cảnh báo xung đột và chặn nhận khách mới đến khi phòng thực sự trống. |
| Nhiều khách thuê trực tiếp | Tạo chỉ mục duy nhất có điều kiện trên MaDatPhong khi khác NULL và trên MaPhong khi phiếu “Đang thuê”. Như vậy nhiều lượt thuê trực tiếp được phép để trống mã đặt. |
| Giữ đúng loại phòng khi lập lại báo cáo | Đề xuất lưu thêm MaLoaiPhong tại thời điểm nhận trên PHIEUTHUE, khóa ngoại đến LOAIPHONG. BM5 nhóm theo giá trị này để việc đổi loại phòng về sau không làm dịch chuyển doanh thu cũ. |
| Trạng thái phòng | Dùng “Trống” sau thanh toán theo mục 2.2.5. “Đang dọn dẹp” chặn nhận phòng. “Đã đặt” hiển thị theo lịch còn hiệu lực trong khoảng tìm, tránh khóa phòng hôm nay do có đặt trong tương lai. |
| Báo cáo mật độ sử dụng | Chương 1 nhắc đến mật độ. Bảng 2.1 và BM5 đặc tả doanh thu. Đề xuất đưa mật độ vào đợt mở rộng sau khi chốt mẫu, cách tính ngày sử dụng và mẫu số. |

### Quy tắc khi ghi dữ liệu

1. **Danh mục và quy định.** Khởi tạo A 150.000 đ, B 170.000 đ, C 200.000 đ mỗi ngày. Khách nội địa hệ số 1, nước ngoài 1,5. Tối đa 3 khách, khách thứ ba phụ thu 25%. Các giá trị này đọc từ CSDL. Chuẩn hóa khoảng trắng, kiểm tra tên trùng không phân biệt hoa thường. Chặn ngừng loại phòng có lượt thuê mở hoặc đặt chưa nhận. Giữ lịch sử khi ngừng loại khách hoặc dịch vụ.
2. **Thay đổi giá và phụ thu.** Ngày áp dụng mới từ hôm nay trở đi. Nhập tỷ lệ 0–100%, lưu 0–1. Chặn sửa mức phụ thu đã có hiệu lực. Kiểm tra trùng cặp thứ tự khách và ngày, báo lỗi theo dòng và hoàn tác cả lô nếu có lỗi.
3. **Đặt phòng.** Mỗi mã đặt ứng với một phòng. Ngày nhận từ hôm nay, ngày trả sau ngày nhận, cọc ≥ 0, số khách nguyên từ 1 đến giới hạn hiện hành. Chỉ sửa phiếu “Chưa nhận phòng” khi chưa quá ngày nhận. Giữ mã, ngày lập, trạng thái và loại trừ chính phiếu đang sửa khỏi phép kiểm tra trùng.
4. **Kiểm tra lịch.** Đề xuất dùng khoảng nửa mở [nhận, trả). Hai khoảng trùng khi `nhận_mới < trả_cũ && nhận_cũ < trả_mới`. Đối chiếu phiếu chưa nhận và lượt đang thuê. Bỏ qua đặt đã hủy. Khi ghi, khóa dòng phòng trong giao dịch rồi đọc lại lịch. Khi đổi phòng, khóa cả hai phòng theo thứ tự mã tăng dần.
5. **Nhận phòng.** Kiểm tra lại phòng trống, lịch, giới hạn khách và loại khách sau khi khóa. Mỗi người có đủ tên, loại, giấy tờ, địa chỉ, điện thoại. Cho phép ở chung khác loại, chặn trùng giấy tờ trong phiếu. Nếu nhận từ BM6, kiểm tra đúng phòng và loại trừ phiếu đặt nguồn khi dò lịch. Lưu khách, phiếu, giá chốt, chi tiết, đổi đặt sang “Đã nhận” và phòng sang “Đang thuê” cùng giao dịch.
6. **Dịch vụ và trả phòng.** Khi ghi dịch vụ hoặc thanh toán, cùng khóa phiếu thuê và kiểm tra còn mở. Chỉ chọn dịch vụ “Đang cung cấp”, giá và số lượng dương. Khi thu tiền nhiều phòng, khóa phiếu theo thứ tự mã, kiểm tra lại toàn bộ khoản thu. Nếu số tiền thay đổi sau khi xem trước, yêu cầu xác nhận lại. Lưu hóa đơn, chi tiết, trạng thái phiếu “Đã thanh toán” và trả phòng trong một giao dịch. In sau khi lưu thành công.

## 5. Cách tính tiền và đối chiếu báo cáo

Theo mục 4.1.2 và 4.1.4, lấy giá đã chốt tại `PHIEUTHUE.DonGiaPhong`. Đề xuất xác định phụ thu tại ngày thanh toán, lấy mức mới nhất có hiệu lực cho từng thứ tự khách từ 2 đến số khách thực tế, cộng mỗi mức một lần. Dùng hệ số cao nhất của khách trong phòng. Lưu tỷ lệ, hệ số, giá gốc, giá áp dụng và số ngày vào chi tiết hóa đơn.

```text
Số ngày           = max(1, ngày thanh toán − ngày bắt đầu thuê)
Đơn giá áp dụng   = giá chốt × (1 + tổng tỷ lệ phụ thu) × hệ số cao nhất
Thành tiền phòng  = số ngày × đơn giá áp dụng
Tiền dịch vụ      = tổng (số lượng × đơn giá tại lần sử dụng)
Trị giá hóa đơn   = tổng tiền các phòng + tổng dịch vụ − tổng cọc
```

Chặn ngày thanh toán trước ngày bắt đầu. Dùng kiểu decimal, đề xuất làm tròn đơn giá áp dụng đến đồng gần nhất, nửa đồng làm tròn lên. Tổng hợp phòng, dịch vụ và cọc riêng theo phiếu trước khi cộng hóa đơn để tránh nhân đôi khi có nhiều khách hoặc nhiều dịch vụ. Nếu cọc vượt tổng chi phí, hiển thị phần chênh cần hoàn và yêu cầu xử lý trước khi chốt vì báo cáo chưa mô tả quy trình hoàn tiền.

**Ví dụ nghiệm thu** — Phòng A, 3 người trong đó có 1 khách nước ngoài, ở 2 ngày, dịch vụ 40.000 đ và cọc 100.000 đ.

| Khoản | Phép tính | Kết quả |
|---|---|---:|
| Đơn giá áp dụng | 150.000 × 1,25 × 1,5 | 281.250 đ |
| Tiền phòng | 281.250 × 2 | 562.500 đ |
| Còn phải thu | 562.500 + 40.000 − 100.000 | **502.500 đ** |
| Doanh thu loại A ghi nhận trong BM5 | Tổng thành tiền phòng A của hóa đơn này | **562.500 đ** |

## 6. Truy vấn lịch sử và báo cáo

- **BM7** đi từ khách qua CT_PHIEUTHUE đến PHIEUTHUE, ghép thêm chi tiết và hóa đơn nếu đã thanh toán. Với hóa đơn nhiều phòng, đề xuất hiển thị trị giá toàn hóa đơn kèm mã hóa đơn và tiền phòng tương ứng. Chỉ tính một lần mỗi hóa đơn khi cộng tổng. Phiếu mở hiển thị “Chưa thanh toán”.
- **BM5** lọc NgayThanhToan từ đầu tháng đến trước đầu tháng sau. Cộng CT_HOADON.ThanhTien theo loại phòng, bao gồm phụ thu và hệ số. Dịch vụ và tiền cọc chỉ tham gia tính trị giá hóa đơn. Tỷ lệ bằng doanh thu loại chia tổng doanh thu nhân 100, bằng 0% khi tổng bằng 0. Lập lại cùng kỳ thì cập nhật đầu báo cáo và thay chi tiết trong cùng giao dịch.
- **Hiệu năng.** Ưu tiên chỉ mục cho lịch đặt theo phòng, trạng thái và ngày, khách theo số điện thoại và giấy tờ, CT_PHIEUTHUE theo khách, lần dùng dịch vụ theo phiếu và hóa đơn theo ngày thanh toán. Lọc, tổng hợp và phân trang tại SQL Server. Đo từ lúc bấm nút đến khi giao diện hiển thị kết quả.

## 7. Kiểm thử và nghiệm thu

### Phạm vi kiểm thử hiện tại

| Job CI | Công cụ và ca kiểm thử đã có | Phạm vi |
|---|---|---|
| `frontend` | ESLint, Prettier, [2 ca Vitest](../client/src/rooms.test.js), Vite build | Kết hợp ba bộ lọc và đặt lại danh sách phòng |
| `backend` | Build Release, xUnit với [4 ca đơn vị](../tests/UnitTests/RoomSearchTests.cs) và [2 ca tích hợp](../tests/IntegrationTests/RoomsApiTests.cs) | Lọc loại phòng với dữ liệu biên, kiểm tra kết quả API loại A và phản hồi health |
| `compose` | Khởi động các container, kiểm tra SQL qua `/api/health`, chạy [1 ca Playwright](../tests/E2ETests/rooms.spec.js) qua Nginx | Xem 24 phòng, tìm phòng 101, lọc đến khi rỗng rồi đặt lại |

### Kế hoạch mở rộng theo Chương 9

Áp dụng tiến trình của Chương 9, trang 10–19. Với từng ca, lưu mã BM/QĐ, dữ liệu đầu vào, bước thực hiện, kết quả mong đợi, kết quả thực tế, phiên bản kiểm tra và trạng thái đạt hoặc lỗi. Sau khi sửa, chạy lại ca bị lỗi và các nghiệp vụ dùng chung dữ liệu.

| Cấp kiểm thử | Nội dung kiểm tra | Thời điểm |
|---|---|---|
| Đơn vị | Kiểm tra nhánh xử lý và giá trị biên trong BUS, như 0, 1, 3, 4 khách khi giới hạn là 3, ngày trả bằng ngày nhận và tổng doanh thu bằng 0. | Khi viết từng quy tắc |
| Tích hợp | Gọi API với SQL Server thử nghiệm. Kiểm tra khóa, rollback khi lỗi giữa giao dịch và quyền của từng nhóm. | Khi thay phần giả lập bằng API |
| Hệ thống | Chạy luồng từ trình duyệt đến hóa đơn và BM5, kiểm tra hai phiên đồng thời, quyền truy cập, hiệu năng và bản in. | Cuối mỗi giai đoạn có luồng hoàn chỉnh |
| Chấp nhận | Người đóng vai lễ tân và quản lý làm theo tình huống tại quầy, đối chiếu biểu mẫu, số tiền và báo cáo với kết quả dự kiến. | Khi demo và trước bàn giao |

### Các tình huống cần chạy

| Tình huống | Kết quả mong đợi |
|---|---|
| Đặt phòng 101 ngày 10–12 của tháng tới, thử đặt 11–13 và 12–14 | Từ chối 11–13, nhận 12–14. Sửa ghi chú phiếu gốc thành công. Hai yêu cầu đồng thời trùng lịch chỉ một yêu cầu được lưu. |
| Nhập Excel có khách thứ tư, giấy tờ trùng hoặc phòng vừa được nhận | Chỉ rõ dòng và lý do. Toàn bộ lô được giữ để sửa, CSDL chưa phát sinh phiếu dở dang. |
| Nhận hai phòng trực tiếp, sau đó thử dùng cùng một mã đặt hai lần | Hai phiếu trực tiếp đều lưu được. Mỗi mã đặt chỉ tạo tối đa một phiếu thuê. |
| Trả trong ngày, hai khách nội địa phòng B | Tính một ngày, 170.000 đ trước dịch vụ và cọc. Từ chối ngày trả trước ngày nhận. |
| Đổi giá khi khách đang ở, thêm mức phụ thu có hiệu lực ngày mai | Phiếu cũ giữ giá nhận phòng. Phụ thu đổi đúng ngày. Dịch vụ đã ghi giữ nguyên giá. Hóa đơn đã chốt in lại giống bản đầu. |
| Gộp ví dụ mục 5 với phòng B ở một ngày, hai khách nội địa, không cọc hay dịch vụ thêm | Thu 672.500 đ. BM5 ghi 732.500 đ tiền phòng. Thử thanh toán lại hoặc nhấn đúp chỉ có một hóa đơn. |
| Lập BM5 hai lần, thử tháng không phát sinh | Một báo cáo mỗi kỳ. Tổng tiền khớp chi tiết. Tháng rỗng có tổng 0, tỷ lệ 0%. |
| Đổi vai trò, thử URL quản trị bằng quyền lễ tân, khóa tài khoản | Menu phản ánh nhóm đã chọn. Máy chủ từ chối thao tác trái quyền và phiên của tài khoản đã khóa. |
| Thử xóa hóa đơn, hủy phiếu nhầm và phục hồi trên bản sao | Chặn xóa hóa đơn. Đối chiếu được phiếu, khách, trạng thái, tiền và nhật ký sau phục hồi. |
| Kiểm tra giao diện và in | Hoàn tất luồng chính bằng bàn phím, đọc được trạng thái qua nhãn, không mất dữ liệu khi báo lỗi, bản in nhiều trang đủ cột và tổng. |

**Mục tiêu theo bảng 2.6** — Dùng bộ dữ liệu thử 50 phòng và lịch sử đủ để phân trang. Ghi số bản ghi, cấu hình máy và thời gian từng lần chạy để đối chiếu các ngưỡng sau.

| Thao tác | Thời gian tối đa |
|---|---:|
| Tìm phòng | 2 giây |
| Lưu đặt phòng hoặc phiếu thuê | 2 giây |
| Trang kết quả khách đầu tiên, tối đa 50 bản ghi/trang | 3 giây |
| Tính và hiển thị hóa đơn | 3 giây |
| Tổng hợp và hiển thị báo cáo tháng | 5 giây |
