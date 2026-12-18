# Kế hoạch thiết kế và triển khai HotelManagementApp

Ứng dụng nội bộ cho khách sạn 20–50 phòng. Sau khi đăng nhập, nhân viên mở **Sơ đồ phòng** để tìm phòng theo thời gian, nhận khách, ghi dịch vụ và thanh toán. Mỗi giao dịch phải truy ngược được đến phiếu thuê, người thực hiện và các khoản tiền đã áp dụng.

Phạm vi nghiệm thu gồm 11 yêu cầu ở bảng 2.1 của báo cáo nhóm 4 (`Nhom4QLKS.docx`). Dùng mục 2.2 để xác định thao tác, chương 3 cho kiến trúc và mục 4.2–4.4 cho lược đồ gốc. BM là biểu mẫu, QĐ là quy định. Mục 3 và 4 ghi rõ các quyền và thay đổi dữ liệu do nhóm đề xuất để giải quyết những điểm còn thiếu trong báo cáo.

## 1. Lộ trình triển khai

**Hoàn thành 60/61 đầu việc.** Các mục 6.1–6.7 có [biên bản 154 ca tự động](KiemThu.md). Mục 6.8 đã xác minh hai image sau khi [hợp nhất PR #4 vào main](https://github.com/Abyss139/HotelManagementApp/pull/4). Còn mục 6.9, nghiệm thu độc lập từ bản clone mới. Luồng nghiệp vụ theo báo cáo nhóm 4. ThamKhao chỉ dùng để đối chiếu yêu cầu của giảng viên.

| Giai đoạn | Đã xong | Trạng thái |
|---|---:|---|
| 0 · Khung dự án | 8/8 | Hoàn thành |
| 1 · Giao diện mẫu | 9/9 | Hoàn thành |
| 2 · Dữ liệu và phân quyền | 10/10 | Hoàn thành |
| 3 · Phòng và khách hàng | 10/10 | Hoàn thành |
| 4 · Dịch vụ và thanh toán | 8/8 | Hoàn thành |
| 5 · Báo cáo và quy định | 7/7 | Hoàn thành |
| 6 · Nghiệm thu và bàn giao | 8/9 | Chờ thành viên khác nghiệm thu từ bản clone mới |

### Tiêu chí hoàn thành từng giai đoạn

Theo phương pháp **từ trên xuống và tăng trưởng** ở Chương 8, nhóm thử giao diện sớm, thay từng phần giả lập bằng xử lý thật và kiểm tra lại cùng một tình huống. Mỗi ô tương ứng một đầu việc. Khi đã kiểm tra được kết quả, đánh dấu `[x]` và cập nhật số việc đã xong ở bảng trên. Dùng mã đầu việc để phân công và ghi nhận lỗi, ví dụ `1.6` cho phần kiểm tra trùng lịch trên bản mẫu.

#### 0. Khung dự án

- [x] **0.1** Tạo [solution .NET 10](../HotelManagementApp.slnx) gồm API, BUS, DAL và hai project kiểm thử.
- [x] **0.2** Cấu hình React, Vite và Tailwind CSS. Chạy được cả giao diện giả lập và giao diện gọi API.
- [x] **0.3** Cho `GET /api/rooms` đọc danh mục mẫu qua `RoomSearch` và `DemoRoomCatalog`, hỗ trợ lọc theo loại.
- [x] **0.4** Thêm `GET /api/health` để kiểm tra kết nối SQL Server và mở đặc tả OpenAPI trong môi trường phát triển.
- [x] **0.5** Chạy ba dịch vụ Compose, kiểm tra Nginx chuyển tiếp yêu cầu đến API và API kết nối được SQL Server.
- [x] **0.6** Chạy thành công xUnit, Vitest và Playwright cho luồng tra cứu mẫu.
- [x] **0.7** Cấu hình CI cho nhánh phát triển và Pull Request, kiểm tra cả ba job trên GitHub Actions.
- [x] **0.8** Cấu hình workflow CD để phát hành hai image lên GHCR khi CI trên `main` đạt.

**Nghiệm thu** — [CI của bản khởi tạo](https://github.com/Abyss139/HotelManagementApp/actions/runs/50124718173) đã đạt cả ba job. Việc kiểm tra image sau lần phát hành trên `main` thuộc giai đoạn 6.

#### 1. Giao diện mẫu

- [x] **1.1** Hiển thị 24 phòng mẫu theo 4 tầng, mỗi thẻ có số phòng, loại, đơn giá và nhãn trạng thái (BM3).
- [x] **1.2** Kết hợp bộ lọc số phòng, loại, tình trạng. Hiện thông báo khi rỗng và khôi phục đủ 24 phòng khi đặt lại.
- [x] **1.3** Bổ sung bộ lọc khoảng giá, ngày nhận và ngày trả. Dùng lịch mẫu để phân biệt phòng trống hiện tại và phòng có thể đặt trong khoảng đã chọn.
- [x] **1.4** Cho chuyển giữa thẻ và bảng BM3, giữ bộ lọc khi mở chi tiết rồi quay lại.
- [x] **1.5** Mở BM6 từ phòng đã chọn, điền sẵn phòng và ngày, cho nhập số khách, người đặt, giấy tờ, điện thoại, cọc và ghi chú.
- [x] **1.6** Hiện tóm tắt trước khi lưu BM6. Cho sửa phiếu mẫu hợp lệ và báo trùng lịch ngay trên biểu mẫu.
- [x] **1.7** Mở BM2 từ phiếu đặt hoặc từ phòng trống. Cho tìm khách mẫu, thêm người ở cùng và hiển thị số khách so với giới hạn.
- [x] **1.8** Báo lỗi thiếu giấy tờ, trùng giấy tờ hoặc vượt số khách tại đúng dòng, giữ lại dữ liệu đã nhập.
- [x] **1.9** Cập nhật sơ đồ và trạng thái phiếu đặt sau khi xác nhận nhận phòng. Chạy Playwright cho luồng BM3 → BM6 → BM2.

**Nghiệm thu** — Đặt phòng 101 cho hai khách đến hôm nay, nhận khách từ đúng phiếu và thấy phòng chuyển sang “Đang thuê”. Thử lại với lịch trùng và một khách thiếu giấy tờ.

Đã kiểm tra bản `244845f` bằng 4 ca Vitest, 4 kịch bản Playwright và 6 ca xUnit. [GitHub Actions](https://github.com/Abyss139/HotelManagementApp/actions/runs/50130045369) đạt cả frontend, backend và Compose.

#### 2. Dữ liệu và phân quyền

- [x] **2.1** Đối chiếu 21 bảng gốc với mục 4. Ghi quyết định về lịch giá, khóa phụ thu, ngày trả dự kiến và loại phòng tại thời điểm nhận.
- [x] **2.2** Tạo CSDL khách sạn riêng cho môi trường phát triển và cấu hình API kết nối đúng CSDL.
- [x] **2.3** Ánh xạ các bảng vào EF Core, khai báo khóa, quan hệ, kiểu tiền và ràng buộc dữ liệu theo thiết kế đã chốt.
- [x] **2.4** Tạo migration đầu tiên trong DAL, chạy thử từ CSDL trống và kiểm tra chạy lại an toàn.
- [x] **2.5** Nạp loại phòng, giá A/B/C, loại khách, hệ số, phụ thu và giới hạn khách mặc định. Kiểm tra nạp lại không tạo bản ghi trùng.
- [x] **2.6** Nạp nhóm, chức năng và quyền ban đầu theo mục 3. Tạo tài khoản thử thuộc hai nhóm.
- [x] **2.7** Thực hiện đăng nhập, đăng xuất, băm mật khẩu bằng BCrypt và yêu cầu đổi mật khẩu lần đầu.
- [x] **2.8** Xây màn hình BM9 để tạo, khóa tài khoản, gán nhóm và cấp hoặc thu hồi quyền.
- [x] **2.9** Áp dụng đúng một vai trò cho từng phiên, cập nhật menu và kiểm tra quyền ở API khi chuyển vai trò.
- [x] **2.10** Ghi nhật ký người thao tác, đối tượng và thời điểm. Kiểm thử truy cập trái quyền, khóa tài khoản và thu hồi quyền.

**Nghiệm thu** — Dựng CSDL từ đầu, đăng nhập cùng tài khoản với hai vai trò và xác minh API từ chối thao tác ngoài quyền của vai trò đang chọn.

Bản `f23d6df` đã kiểm tra trên SQL Server cục bộ. Migration tạo 21 bảng nghiệp vụ, 21 khóa ngoại và 14 ràng buộc kiểm tra. Chạy lần hai không nạp trùng. Hai CSDL E2E tạm đã được dọn sau khi kiểm thử. Tài khoản thử chỉ tạo trong môi trường kiểm thử. [CI giai đoạn 2](https://github.com/Abyss139/HotelManagementApp/actions/runs/50133136788) đã đạt cả ba job. Kiểm tra cục bộ đạt 9 ca xUnit với cả SDK 10.0.405 và 11.0.101, 4 ca Vitest, 5 ca Playwright với SQL Server.

- Lần đầu trên máy có SDK hỗ trợ .NET 10 và SQL Server localhost, chạy `.\scripts\Start-HotelSql.ps1 -FirstRun` tại gốc repo, nhập mật khẩu tạm cho `admin` và chạy `npm.cmd run dev` trong `client`. Đăng nhập tại http://localhost:5173, đổi mật khẩu rồi đăng nhập lại. Các lần sau dùng profile `HotelSql` trong Visual Studio.
- Với Compose, đặt `HOTEL_ADMIN_PASSWORD` riêng với `MSSQL_SA_PASSWORD` trong `.env`. Không dùng chuỗi kết nối trỏ đến `master`. Chạy `npm.cmd run dev:mock` khi chỉ cần xem bản mẫu.
- Phiên đăng nhập dùng cookie và bộ nhớ của một tiến trình API. Khởi động lại API cần đăng nhập lại. Các quyền bổ sung cho lễ tân dựa vào mục 3, cần đối chiếu trước khi nghiệm thu.

#### 3. Phòng và khách hàng

- [x] **3.1** Lưu danh mục phòng BM1 theo lô. Kiểm tra trùng số phòng, loại phòng đang áp dụng và hoàn tác khi một dòng sai.
- [x] **3.2** Thay `DemoRoomCatalog` bằng truy vấn EF Core cho BM3. Đối chiếu giá và tình trạng hiển thị với CSDL.
- [x] **3.3** Thêm và sửa hồ sơ BM10, kiểm tra trường bắt buộc và bảo toàn mã khách hàng.
- [x] **3.4** Tìm khách BM7 theo mã, tên, giấy tờ hoặc điện thoại. Phân trang và sắp xếp lượt ở mới nhất trước.
- [x] **3.5** Kiểm tra lịch của cả phiếu đặt và lượt thuê. Thử đặt liền ngày trả, đặt chồng lịch và sửa chính phiếu đang xét.
- [x] **3.6** Lưu và sửa BM6 theo QĐ7. Xác nhận phiếu đã nhận hoặc quá ngày nhận bị chặn sửa.
- [x] **3.7** Nhận khách trực tiếp bằng BM2, lưu khách cùng phòng, chốt giá và đổi trạng thái trong một giao dịch.
- [x] **3.8** Nhận khách từ BM6, liên kết mã đặt với đúng một phiếu thuê, giữ cọc để đối chiếu khi trả phòng.
- [x] **3.9** Nhập BM2 từ Excel, hiển thị dòng lỗi và xem trước. Thử một lô hợp lệ và một lô có dòng sai.
- [x] **3.10** Chạy hai phiên đồng thời đặt hoặc nhận cùng phòng. Kiểm tra lỗi 409, dữ liệu sau khi tải lại và khả năng chọn phòng khác.

**Nghiệm thu** — Lặp lại tình huống phòng 101 từ giai đoạn 1 trên hai máy. Chỉ một lượt thuê được tạo và cả hai máy thấy đúng trạng thái sau khi tải lại. Xem chi tiết kết quả kiểm thử tại [NghiemThuGiaiDoan3.md](NghiemThuGiaiDoan3.md) (12 ca xUnit đơn vị, 6 ca tích hợp SQL Server, 4 ca Vitest, 6 ca Playwright E2E trên SQL Server).

#### 4. Dịch vụ và thanh toán

- [x] **4.1** Thêm, sửa, ngừng cung cấp dịch vụ BM8. Chỉ cho chọn dịch vụ đang cung cấp khi ghi phát sinh.
- [x] **4.2** Ghi từng lần dùng dịch vụ cho phiếu đang thuê. Lưu thời điểm, số lượng, đơn giá và thành tiền tại lúc ghi.
- [x] **4.3** Tính số ngày thuê, phụ thu theo số khách và hệ số khách cao nhất. Viết kiểm thử cho trả cùng ngày, khách thứ ba và phòng có khách nước ngoài.
- [x] **4.4** Xem trước BM4 bằng hàm tính tiền dùng chung. Tách tiền phòng, phụ thu, dịch vụ, cọc và số còn phải thu.
- [x] **4.5** Gộp nhiều phòng trên một hóa đơn. Đối chiếu số tiền khi mỗi phòng có nhiều khách và nhiều lần dùng dịch vụ.
- [x] **4.6** Chốt hóa đơn, chi tiết, phiếu thuê và tình trạng phòng trong một giao dịch. Thử nhấn hai lần và ghi dịch vụ khi đang thanh toán.
- [x] **4.7** In và in lại BM4 từ số liệu đã chốt sau khi đổi giá. Kiểm tra bản in nhiều trang.
- [x] **4.8** Hiển thị ngày trả, trạng thái và mã hóa đơn trên BM7. Kiểm tra tổng tiền khi một hóa đơn có nhiều phòng.

**Nghiệm thu** — Đối chiếu ví dụ ở mục 5. Phòng A còn thu 502.500 đ. Khi gộp thêm phòng B như mục 7, tổng còn thu là 672.500 đ. Xem chi tiết kết quả kiểm thử tại [NghiemThuGiaiDoan4.md](NghiemThuGiaiDoan4.md) (17 ca xUnit đơn vị, 7 ca tích hợp SQL Server, 4 ca Vitest, 7 ca Playwright E2E trên SQL Server).

#### 5. Báo cáo và quy định

- [x] **5.1** Quản lý loại phòng và giá theo ngày hiệu lực. Kiểm tra giá mới đúng ngày và phiếu thuê cũ vẫn giữ giá chốt.
- [x] **5.2** Quản lý loại khách, hệ số và giới hạn khách. Thử cập nhật hồ sơ có loại khách đã ngừng nhận.
- [x] **5.3** Thay đổi phụ thu QĐ6 theo thứ tự khách và ngày áp dụng. Kiểm tra trùng dòng, tỷ lệ ngoài miền và sửa mức đã có hiệu lực.
- [x] **5.4** Hiển thị giá trị cũ, giá trị mới, đơn vị và lỗi tại trường nhập. Kiểm tra quyền thay đổi từng danh mục.
- [x] **5.5** Tổng hợp BM5 theo tháng thanh toán và loại phòng đã chốt. Đối chiếu tiền phòng riêng với dịch vụ và cọc.
- [x] **5.6** Tính tỷ lệ từng loại, xử lý tháng doanh thu bằng 0 và cập nhật cùng kỳ khi lập lại báo cáo.
- [x] **5.7** Xem trước và in BM5, đối chiếu tổng trên màn hình, bản in và chi tiết hóa đơn.

**Nghiệm thu** — Với bộ dữ liệu chỉ gồm hóa đơn gộp ở giai đoạn 4, BM5 ghi nhận đúng 732.500 đ tiền phòng (A: 562.500 đ · 76,79%, B: 170.000 đ · 23,21%). Lập lại cùng kỳ vẫn có đúng một báo cáo. Xem chi tiết kết quả kiểm thử tại [NghiemThuGiaiDoan5.md](NghiemThuGiaiDoan5.md) (20 ca xUnit đơn vị, 8 ca tích hợp SQL Server, 4 ca Vitest, 8 ca Playwright E2E trên SQL Server).

#### 6. Nghiệm thu và bàn giao

- [x] **6.1** Đối chiếu 11 yêu cầu ở mục 2 với ca kiểm thử, kết quả thực tế và phiên bản đã kiểm tra.
- [x] **6.2** Thử quyền theo từng nhóm và gọi trực tiếp các API bị hạn chế. Kiểm tra nhật ký sau thao tác.
- [x] **6.3** Kiểm tra chặn xóa hóa đơn, phòng đang thuê và loại phòng đang dùng. Thử hủy phiếu lập nhầm theo mục 3.
- [x] **6.4** Phục hồi phiếu, hóa đơn và báo cáo trên bản sao. So sánh khóa liên kết, trạng thái và số tiền trước và sau phục hồi.
- [x] **6.5** Đo thời gian cho năm thao tác ở mục 7 với 50 phòng và đủ lịch sử để phân trang. Ghi kết quả so với từng ngưỡng.
- [x] **6.6** Kiểm tra nhập liệu bằng bàn phím, tình huống rỗng, lỗi nhập và bản in A4 nhiều trang.
- [x] **6.7** Chạy lại ca lỗi sau khi sửa, kiểm thử hồi quy các luồng liên quan và ghi nhận kết quả CI của phiên bản bàn giao.
- [x] **6.8** [Đã kiểm tra hai image trên GHCR](KiemThu.md#bàn-giao). API và client cùng mang tag SHA của commit `1302e33` trên `main`.
- [ ] **6.9** Một thành viên khác clone mới, làm theo [README](../README.md#đăng-nhập-và-chạy-thử) từ nhận phòng đến báo cáo và ghi [kết quả nghiệm thu độc lập](KiemThu.md#nghiệm-thu-độc-lập).

**Nghiệm thu** — Đính kèm kết quả nghiệm thu, danh sách lỗi còn mở, hướng dẫn chạy và mã commit dùng để demo.

### Kiến trúc và triển khai

[Solution .NET 10](../HotelManagementApp.slnx) gồm ba project ứng dụng và hai project kiểm thử. Theo chương 3 của báo cáo, React và controller thuộc lớp giao diện, BUS xử lý nghiệp vụ và DAL truy cập dữ liệu.

| Thành phần | Trách nhiệm đã triển khai |
|---|---|
| [React và Tailwind](../client/src/) | Giao diện theo vai trò, sơ đồ phòng, đặt và nhận phòng, hồ sơ khách, dịch vụ, hóa đơn, báo cáo, quy định và quản trị |
| [ASP.NET Core Web API](../src/HotelManagementApp.Api/) | Nhận yêu cầu, xác thực phiên, kiểm tra quyền và trả kết quả hoặc lỗi nghiệp vụ |
| [BUS](../src/HotelManagementApp.BUS/) | Kiểm tra dữ liệu, quy tắc lưu trú, tính tiền phòng, dịch vụ, phụ thu và doanh thu |
| [DAL](../src/HotelManagementApp.DAL/) | EF Core, migration, danh mục ban đầu, truy vấn, khóa, giao dịch SQL và nhật ký |

Trong `client`, `npm.cmd run dev:mock` đọc [24 phòng mẫu](../src/HotelManagementApp.DAL/Data/rooms.json) qua Vite. Với `npm.cmd run dev`, Vite chuyển tiếp `/api` tới ASP.NET Core ở cổng 5080. Profile `HotelSql` áp dụng migration vào `HotelManagementApp_Dev`. Danh sách phòng trong CSDL mới ban đầu trống.

**Sơ đồ chạy bằng [Docker Compose](../compose.yaml)**

```mermaid
flowchart LR
    Browser["Trình duyệt"] -->|"localhost:8080"| Web
    subgraph Compose["Docker Compose"]
        Web["client · Nginx và React"] -->|"/api/"| Api["api · ASP.NET Core"]
        Api -->|"EF Core"| Db[("db · SQL Server Developer")]
        Db --> Volume[("Volume sql-data")]
    end
```

[Hướng dẫn Docker](../README.md#docker-compose) có hai cách chạy. Cấu hình mặc định build từ mã nguồn. [Cấu hình GHCR](../compose.ghcr.yaml) chọn image API và client theo cùng SHA, dùng chung cấu hình SQL và mạng.

`SEED_DEMO_DATA=false` mặc định dùng `HotelManagementApp`. Khi bật `true`, API chọn `HotelManagementApp_Demo` trước khi chạy migration. [Khởi tạo dữ liệu](../src/HotelManagementApp.DAL/DatabaseBootstrap.cs) khóa theo CSDL, tạo tài khoản, nạp lịch sử và lập báo cáo trong cùng một giao dịch. Dữ liệu của hai chế độ được lưu riêng trong cùng volume. Chỉ chạy image có hỗ trợ chế độ đã chọn.

### Giao tiếp giữa giao diện và API

**Đã triển khai trong ASP.NET Core**

| Đường dẫn | Kết quả |
|---|---|
| `GET /api/rooms` | Với SQL, cần quyền `rooms`. Hỗ trợ lọc số phòng, loại, trạng thái, giá và thời gian. Khi không cấu hình SQL, API dùng danh mục mẫu và lọc loại bằng `?type=A`. |
| `GET /api/health` | Trả `rooms: sql` và `database: connected` khi kết nối được, hoặc `rooms: demo` và `database: disabled` khi chưa cấu hình SQL. Nếu mất kết nối SQL, trả HTTP 503. |
| `GET /openapi/v1.json` | Mô tả API khi chạy trực tiếp ASP.NET Core trong môi trường Development. |
| `GET`, `POST`, `DELETE /api/session` | Xem phiên, đăng nhập và đăng xuất. Sau khi đổi mật khẩu phải đăng nhập lại. |
| `POST /api/session/password`, `POST /api/session/role` | Đổi mật khẩu hoặc chọn một nhóm đã được gán. |
| `GET /api/access`, `GET /api/access/audit` | Đọc tài khoản, nhóm và quyền hoặc 100 mục nhật ký gần nhất. |
| `POST /api/access/accounts`, `PUT /api/access/accounts/{username}` | Tạo, khóa, mở khóa, gán nhóm và yêu cầu đổi mật khẩu. |
| `PUT /api/access/roles/{role}` | Cập nhật danh sách chức năng của nhóm. Phiên đang mở được kiểm tra lại ở yêu cầu tiếp theo. |

**Các API nghiệp vụ đã triển khai**

Ngày nhận, trả dùng `YYYY-MM-DD`, tiền tính theo đồng và mã giấy tờ dùng chuỗi để giữ số 0 đầu.

| Thao tác | API | Dữ liệu và phản hồi cần kiểm tra |
|---|---|---|
| Tra cứu BM3 | `GET /api/rooms` | Lọc theo khoảng ngày, loại, giá và trạng thái. Mỗi kết quả có mã phòng, tên phòng, giá, tình trạng hiện tại và khả năng đặt theo lịch. |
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
3. [CI](../.github/workflows/ci.yml) chạy khi push nhánh phát triển hoặc cập nhật Pull Request vào `main`. Kiểm tra cả bốn job ở mục 7, xử lý lỗi và nhờ thành viên khác review trước khi merge.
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

Thanh điều hướng phía trên tùy quyền. Mỗi thẻ có nhãn chữ và màu đi kèm (xanh lá cho trống, xanh lam cho đang thuê, vàng cho đã đặt, xám cho đang dọn dẹp). Tách tình trạng hiện tại và khả năng nhận khách trong khoảng đang tìm. Khi chọn ngày tương lai, chỉ hiện tác vụ phù hợp với lịch. Giữ bộ lọc khi quay lại. Trên màn hình hẹp, thu menu và đưa khung tóm tắt xuống dưới biểu mẫu.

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
- Hủy phiếu thuê lập nhầm theo mục 2.1.3.2 cần cả quyền lập phiếu và quyền `cancel_stay`. Quyền hủy mặc định chưa cấp. Phiếu phải đang thuê, chưa thanh toán và chưa có dịch vụ. Lưu lý do, người thực hiện và bản sao phiếu trong NHATKY, xóa chi tiết và phiếu, trả phòng về trạng thái trống và khôi phục phiếu đặt liên quan trong cùng giao dịch.
- Phục hồi phiếu, hóa đơn và báo cáo bằng cách khôi phục bản sao lưu sang CSDL riêng, kiểm tra khóa và đối chiếu với dữ liệu hiện tại trước khi phục hồi phần thiếu. Thử quy trình trên dữ liệu mẫu ở giai đoạn 6.

## 4. Thiết kế dữ liệu và ràng buộc

Mục 3.1 ghi 22 bảng. Sơ đồ 4.2, danh sách 4.3 và mô tả 4.4.1–4.4.21 cùng xác định **21 bảng gốc**. Dùng đúng tên bảng ở chương 4, kể cả `CT_KHACHHANG` mà thuật toán chương 2 gọi là KHACHHANG.

**Trạng thái dữ liệu.** Giữ 21 bảng theo mục 4.2–4.4. Các điều chỉnh dưới đây là quyết định triển khai cho những điểm chưa khớp giữa lược đồ và luồng xử lý.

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
| Giá hiện tại và lịch đổi giá | Giữ giá đang dùng trên LOAIPHONG và thêm cặp DonGiaKeTiep, NgayDoiGia để hẹn một lần đổi giá theo bảng 2.3. Khi nhận phòng, lấy giá đã hiệu lực theo ngày rồi chốt trên PHIEUTHUE. Nếu cần hẹn nhiều lần đổi giá cùng lúc sẽ phải mở rộng lược đồ. |
| Khóa và giới hạn phụ thu | Mục 4.4.19 ghi khóa KhachThu, ngày duy nhất và KhachThu ≥ số khách tối đa. Áp dụng thuật toán 2.2.1.4 với khóa ghép (KhachThu, NgayApDung), cho phép nhiều mức cùng ngày và nhiều phiên bản theo thời gian. BUS kiểm tra 2 ≤ KhachThu ≤ SoKhachToiDa. |
| Lịch của khách thuê trực tiếp | BM2 thiếu ngày trả dự kiến để kiểm tra QĐ7. Thêm `PHIEUTHUE.NgayTraDuKien`, lấy từ BM6 hoặc nhập tại quầy. Khi khách quá hạn, cảnh báo xung đột và chặn nhận khách mới đến khi phòng thực sự trống. |
| Nhiều khách thuê trực tiếp | Tạo chỉ mục duy nhất có điều kiện trên MaDatPhong khi khác NULL và trên MaPhong khi phiếu “Đang thuê”. Như vậy nhiều lượt thuê trực tiếp được phép để trống mã đặt. |
| Giữ đúng loại phòng khi lập lại báo cáo | Lưu thêm MaLoaiPhong tại thời điểm nhận trên PHIEUTHUE, khóa ngoại đến LOAIPHONG. BM5 nhóm theo giá trị này để việc đổi loại phòng về sau không làm dịch chuyển doanh thu cũ. |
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

[154/154 ca tự động đã đạt trên máy](KiemThu.md#kiểm-thử-demo-và-production), gồm [149 ca trước đó](KiemThuDongThoi.md) và 5 ca kiểm tra triển khai. Mỗi ca chỉ tính một lần. Lượt đo hiệu năng và in với 50 phòng chạy riêng ngoài CI.

| Job CI | Công cụ và ca kiểm thử đã có | Phạm vi |
|---|---|---|
| `frontend` | ESLint, Prettier, [4 ca Vitest](../client/src/rooms.test.js), Vite build | Tra cứu, lịch phòng và kiểm tra biểu mẫu |
| `backend` | Build Release, [40 ca đơn vị](../tests/UnitTests/) và 5 ca tích hợp không cần SQL Server | Lịch phòng, hồ sơ khách, giá, tính tiền, báo cáo và lược đồ EF Core |
| `sql-integration` | [97 ca tích hợp](../tests/IntegrationTests/) trên Windows, trong đó 92 ca cần SQL Server | Khởi tạo, phân quyền, nhận phòng, dịch vụ, thanh toán, báo cáo, toàn vẹn dữ liệu, tranh chấp, deadlock, nhật ký và phục hồi |
| `compose` | SQL Server, API, Nginx và [12 ca Playwright](../tests/E2ETests/) | 11 ca nghiệp vụ và 1 ca Demo SQL, chuyển chế độ trên cùng volume |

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
