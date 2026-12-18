# HotelManagementApp · Quản lý khách sạn

Đồ án nhóm 4, môn Nhập môn Công nghệ Phần mềm (SE104.R11), Trường Đại học Công nghệ Thông tin – ĐHQG TP.HCM.

Ứng dụng web nội bộ dành cho khách sạn 20–50 phòng. Mục tiêu là giúp lễ tân xử lý từ lúc đặt phòng đến khi in hóa đơn, đồng thời hỗ trợ ban giám đốc quản lý giá, phụ thu và theo dõi doanh thu theo tháng.

**Bản hiện tại** có sơ đồ 24 phòng mẫu trên 4 tầng. Có thể tìm theo số phòng, lọc theo loại và tình trạng, xem đơn giá và đặt lại bộ lọc. Chạy được với Vite độc lập hoặc qua ASP.NET Core API. Dữ liệu phòng chỉ đọc từ [tệp mẫu](src/HotelManagementApp.DAL/Data/rooms.json). SQL Server dùng để kiểm tra kết nối. Việc lưu nghiệp vụ, đăng nhập và migration cho các bảng khách sạn thuộc các mốc tiếp theo.

[Chạy nhanh](#chạy-nhanh) · [Docker Compose](#docker-compose) · [Kiểm thử](#kiểm-thử) · [Kế hoạch thiết kế và nghiệm thu](docs/KeHoachThietKe.md)

## Chạy nhanh

Cài [Git](https://git-scm.com/downloads/win) và [Node.js](https://nodejs.org/en/download) 22.12+ hoặc 24 LTS kèm npm. Các lệnh dùng PowerShell. Nếu đã có repo, mở terminal ở thư mục gốc và bỏ qua bước clone.

```powershell
git clone https://github.com/Abyss139/HotelManagementApp.git
Set-Location HotelManagementApp
```

Để xem giao diện bằng dữ liệu mẫu, chạy từ thư mục gốc.

```powershell
Set-Location client
npm.cmd ci
npm.cmd run dev:mock
```

Mở [localhost:5173](http://localhost:5173). Tìm **101**, chọn **Loại A** để xem phòng trống giá 150.000 đ/ngày. Chọn **Đang thuê** để kiểm tra trường hợp không có kết quả, sau đó nhấn **Đặt lại**. Dừng Vite bằng Ctrl+C trước khi đổi chế độ chạy.

## Công nghệ và cấu trúc

| Thư mục | Công nghệ | Trách nhiệm |
|---|---|---|
| [client](client/) | React, Tailwind CSS, Node.js, Vite | Giao diện tra cứu phòng và bộ lọc |
| [src/HotelManagementApp.Api](src/HotelManagementApp.Api/) | C#, ASP.NET Core Web API, .NET 10 | Tiếp nhận HTTP, trả JSON và tài liệu OpenAPI |
| [src/HotelManagementApp.BUS](src/HotelManagementApp.BUS/) | C# | Dịch vụ nghiệp vụ và hợp đồng truy cập dữ liệu |
| [src/HotelManagementApp.DAL](src/HotelManagementApp.DAL/) | EF Core 10, SQL Server | Danh mục mẫu và DbContext kiểm tra kết nối |
| [tests](tests/) | xUnit, Playwright | Kiểm thử đơn vị, tích hợp API và trình duyệt. Các ca Vitest nằm cạnh mã React |
| [.github/workflows](.github/workflows/) | GitHub Actions | Kiểm tra mã nguồn, thử Docker Compose và phát hành image |
| [docs](docs/) | Markdown, Mermaid | Thiết kế màn hình, dữ liệu và tiêu chí nghiệm thu |

## Chạy API và giao diện trên Windows

Cài [Visual Studio Community](https://visualstudio.microsoft.com/vs/community/) với workload **ASP.NET and web development** và [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Mở hai terminal ở gốc repo.

**Terminal 1 · API**

```powershell
dotnet restore HotelManagementApp.slnx
dotnet tool restore
dotnet run --project src/HotelManagementApp.Api --launch-profile http
```

Trong Visual Studio, có thể mở [HotelManagementApp.slnx](HotelManagementApp.slnx), đặt **HotelManagementApp.Api** làm startup project, chọn profile **http** và nhấn **F5** thay cho lệnh `dotnet run`.

**Terminal 2 · React**

```powershell
Set-Location client
npm.cmd ci
npm.cmd run dev
```

Vite chuyển tiếp yêu cầu `/api` đến cổng 5080. Mở [giao diện](http://localhost:5173) và kiểm tra các địa chỉ sau.

| Địa chỉ | Kết quả |
|---|---|
| [GET /api/rooms](http://localhost:5080/api/rooms) | Danh sách phòng mẫu |
| [GET /api/rooms?type=A](http://localhost:5080/api/rooms?type=A) | Danh sách phòng loại A |
| [GET /api/health](http://localhost:5080/api/health) | `database: disabled` khi chưa cấu hình SQL, `connected` khi kết nối được, HTTP 503 nếu kết nối thất bại |
| [OpenAPI JSON](http://localhost:5080/openapi/v1.json) | Đặc tả API trong môi trường Development |

Để thử kết nối SQL Server có sẵn trên máy, đặt chuỗi kết nối trong User Secrets rồi khởi động lại API. Ví dụ dưới đây dùng Windows Authentication và database hệ thống `master` để kiểm tra kết nối. Nếu dùng SQL Express, đổi `localhost` thành `.\SQLEXPRESS`.

```powershell
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' 'Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True' --project src/HotelManagementApp.Api
```

## Docker Compose

[compose.yaml](compose.yaml) chạy ba dịch vụ cho môi trường phát triển. Nginx phục vụ bản dựng React, chuyển tiếp `/api` đến ASP.NET Core và API kiểm tra kết nối đến SQL Server Developer. Chỉ cổng của Nginx được mở trên máy cục bộ.

1. Mở Docker Desktop ở chế độ Linux containers trên máy x64. Cấu hình SQL Server Developer dành cho phát triển và kiểm thử. Đọc điều khoản SQL Server trước khi khởi chạy vì Compose đặt `ACCEPT_EULA=Y`.
2. Tại gốc repo, sao chép [.env.example](.env.example) thành `.env` trong lần chạy đầu. Điền `MSSQL_SA_PASSWORD` riêng cho máy của bạn, ví dụ dùng chuỗi ngẫu nhiên dài từ 16 ký tự có chữ hoa, chữ thường và số. Giữ mật khẩu này cho các lần chạy lại với cùng volume.
3. Kiểm tra cấu hình và chạy các dịch vụ.

```powershell
docker compose config --quiet
docker compose up --build --wait
docker compose ps
```

Mở [localhost:8080](http://localhost:8080) và [kiểm tra kết nối SQL](http://localhost:8080/api/health). Nếu cổng bị chiếm, đổi `HOTEL_PORT` trong `.env` và dùng cổng tương ứng. Xem log bằng `docker compose logs --tail 60`. Dừng bằng `docker compose down` để giữ dữ liệu trong volume.

## Kiểm thử

Từ gốc repo, sau khi cài thư viện frontend, chạy các kiểm tra .NET và React.

```powershell
dotnet test HotelManagementApp.slnx -c Release
Set-Location client
npm.cmd run lint
npm.cmd run format:check
npm.cmd test
npm.cmd run build
```

**Playwright** cần một phiên giao diện đang chạy. Mở terminal mới tại gốc repo. Mặc định bài kiểm thử truy cập Vite ở cổng 5173. Nếu dùng Compose, đặt `$env:E2E_BASE_URL='http://127.0.0.1:8080'` trong terminal này trước khi chạy.

```powershell
Set-Location tests/E2ETests
npm.cmd ci
npx.cmd playwright install chromium
npm.cmd test
```

Có thể dùng Chrome đã cài bằng cách đặt `$env:PLAYWRIGHT_CHANNEL='chrome'` thay cho bước cài Chromium.

## Quy trình làm việc và CI/CD

Thành viên phát triển trên nhánh cá nhân, push rồi mở Pull Request vào `main`. Kiểm tra kết quả trong [GitHub Actions](https://github.com/Abyss139/HotelManagementApp/actions) trước khi merge.

- [CI](.github/workflows/ci.yml) chạy trên các lần push lên nhánh phát triển và Pull Request vào `main`. Các job kiểm tra frontend, build và test .NET, khởi động ba container, xác nhận kết nối SQL và chạy Playwright qua Nginx.
- [CD](.github/workflows/cd.yml) chạy lại CI sau khi cập nhật `main`. Khi tất cả kiểm tra đạt, workflow dùng `GITHUB_TOKEN` với quyền `packages: write` để đẩy hai image `ghcr.io/abyss139/hotelmanagementapp-api` và `ghcr.io/abyss139/hotelmanagementapp-client` với tag là mã SHA của commit. Phạm vi CD hiện tại kết thúc ở bước phát hành image.

## Phạm vi chức năng

| Nghiệp vụ | Thao tác dự kiến | Biểu mẫu và quy định |
|---|---|---|
| Phòng | Lập danh mục, xem sơ đồ, lọc theo loại, giá, trạng thái và khoảng ngày | BM1, BM3, QĐ1 |
| Đặt và nhận phòng | Kiểm tra trùng lịch, ghi cọc, nhận khách đặt trước hoặc khách đến trực tiếp, nhập phiếu thuê từ Excel | BM6, BM2, QĐ7, QĐ2 |
| Khách hàng | Quản lý hồ sơ, tìm theo giấy tờ hoặc điện thoại, xem lịch sử lưu trú | BM10, BM7, QĐ10 |
| Dịch vụ và thanh toán | Ghi dịch vụ theo lượt thuê, tính phụ thu, trừ cọc, gộp nhiều phòng vào một hóa đơn và in | BM8, BM4, QĐ8, QĐ4 |
| Báo cáo | Tổng hợp doanh thu tiền phòng và tỷ lệ đóng góp từng loại phòng theo tháng | BM5 |
| Quản trị | Cấu hình giá, loại khách, giới hạn khách, phụ thu, tài khoản và quyền theo nhóm | BM9, QĐ6, QĐ9 |

## Lộ trình

- [x] **Giai đoạn 0 · Khung dự án** — Tạo solution ba lớp, React, Docker Compose, bộ kiểm thử và workflow CI/CD.
- [x] **Giai đoạn 1 · Giao diện mẫu** — Hoàn thiện luồng tra cứu → đặt phòng → nhận phòng trên dữ liệu giả lập.
- [x] **Giai đoạn 2 · Dữ liệu và phân quyền** — Tạo CSDL bằng migration, nạp dữ liệu ban đầu, đăng nhập và chọn vai trò.
- [ ] **Giai đoạn 3 · Phòng và khách hàng** — Quản lý phòng, hồ sơ khách, đặt phòng, nhận phòng và nhập Excel.
- [ ] **Giai đoạn 4 · Dịch vụ và thanh toán** — Ghi dịch vụ, trả phòng, in hóa đơn và xem lịch sử lưu trú.
- [ ] **Giai đoạn 5 · Báo cáo và quy định** — Tổng hợp doanh thu tháng, quản lý giá và phụ thu theo ngày hiệu lực.
- [ ] **Giai đoạn 6 · Nghiệm thu và bàn giao** — Kiểm thử toàn hệ thống, phục hồi dữ liệu và kiểm tra hướng dẫn cài đặt.

Xem [tiêu chí hoàn thành từng giai đoạn](docs/KeHoachThietKe.md#tiêu-chí-hoàn-thành-từng-giai-đoạn) để đối chiếu khi review Pull Request.
