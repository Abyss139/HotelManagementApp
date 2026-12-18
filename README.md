# HotelManagementApp · Quản lý khách sạn

Đồ án nhóm 4, môn Nhập môn Công nghệ Phần mềm (SE104.R11), Trường Đại học Công nghệ Thông tin – ĐHQG TP.HCM.

[![CI cho Pull Request](https://github.com/Abyss139/HotelManagementApp/actions/workflows/ci.yml/badge.svg?event=pull_request)](https://github.com/Abyss139/HotelManagementApp/actions/workflows/ci.yml)
[![Phát hành image trên main](https://github.com/Abyss139/HotelManagementApp/actions/workflows/cd.yml/badge.svg?branch=main)](https://github.com/Abyss139/HotelManagementApp/actions/workflows/cd.yml)

**Hotel Desk** là ứng dụng web nội bộ cho khách sạn 20–50 phòng. Lễ tân tra cứu phòng, tiếp nhận khách, ghi dịch vụ, xác nhận thu tiền, in hóa đơn và lập báo cáo tháng. Ban giám đốc quản lý danh mục phòng, dịch vụ, giá và phụ thu.

| Bạn muốn làm gì? | Cách chạy | Cần chuẩn bị |
|---|---|---|
| Xem giao diện với 24 phòng mẫu | [Chạy nhanh](#chạy-nhanh) | Node.js và npm |
| Phát triển trên Windows với dữ liệu lưu trong SQL Server | [Visual Studio và React](#chạy-api-và-giao-diện-trên-windows) | .NET 10 SDK, SQL Server, Node.js và npm |
| Chạy đầy đủ ứng dụng trong container | [Docker Compose](#docker-compose) | Docker Desktop với Linux containers trên máy x64 |

[Phân quyền](#phân-quyền-mặc-định) · [Kiểm thử](#kiểm-thử) · [Xử lý sự cố](#xử-lý-sự-cố) · [Kế hoạch và nghiệm thu](docs/KeHoachThietKe.md)

<details>
<summary>Xem ảnh giao diện lễ tân và quản trị với dữ liệu thử</summary>

![Sơ đồ phòng của lễ tân với bộ lọc và trạng thái từng phòng](docs/images/so-do-phong.png)

![Màn hình quy định với giá từng loại phòng và lịch áp dụng](docs/images/quy-dinh.png)

</details>

## Tải mã nguồn

Cài [Git](https://git-scm.com/downloads/win) và mở PowerShell. Nếu đã có repo, mở terminal ở thư mục gốc chứa `HotelManagementApp.slnx` và bỏ qua bước clone.

```powershell
git clone https://github.com/Abyss139/HotelManagementApp.git
Set-Location HotelManagementApp
```

## Chạy nhanh

Cài [Node.js](https://nodejs.org/en/download) 22.12+ hoặc 24 LTS kèm npm. Từ gốc repo, chạy

```powershell
npm.cmd --prefix client ci
npm.cmd --prefix client run dev:mock
```

Mở [localhost:5173](http://localhost:5173). Tìm **101**, chọn **Loại A** để xem phòng trống giá 150.000 đ/ngày. Chọn **Đang thuê** để thử bộ lọc khi không có kết quả, sau đó nhấn **Đặt lại**.

Chế độ mẫu cho phép thử tra cứu, đặt và nhận phòng. Tải lại trang sẽ mất các thay đổi. Để dùng tài khoản, dịch vụ, hóa đơn và báo cáo, dừng Vite bằng Ctrl+C rồi chọn một trong hai cách chạy với SQL Server bên dưới.

## Công nghệ và cấu trúc

```mermaid
flowchart LR
    UI["React và Tailwind CSS"] -->|"/api"| Web["Vite hoặc Nginx"]
    Web --> API["ASP.NET Core Web API"]
    API --> BUS["BUS · Nghiệp vụ"]
    BUS --> DAL["DAL · EF Core"]
    DAL --> DB[("SQL Server")]
```

Sơ đồ mô tả luồng xử lý khi chạy với SQL Server. Vite chuyển tiếp yêu cầu trong lúc phát triển, còn Nginx phục vụ bản dựng trong Docker. Xem [sơ đồ triển khai](docs/KeHoachThietKe.md#kiến-trúc-và-triển-khai).

| Thư mục | Công nghệ | Trách nhiệm |
|---|---|---|
| [client](client/) | React, Tailwind CSS, Node.js, Vite | Giao diện lễ tân, danh mục, báo cáo và quản trị |
| [src/HotelManagementApp.Api](src/HotelManagementApp.Api/) | C#, ASP.NET Core Web API, .NET 10 | Tiếp nhận HTTP, trả JSON và tài liệu OpenAPI |
| [src/HotelManagementApp.BUS](src/HotelManagementApp.BUS/) | C# | Dịch vụ nghiệp vụ và hợp đồng truy cập dữ liệu |
| [src/HotelManagementApp.DAL](src/HotelManagementApp.DAL/) | EF Core 10, SQL Server | Migrations, truy vấn, giao dịch và khóa dữ liệu |
| [tests](tests/) | xUnit, Playwright | Kiểm thử đơn vị, tích hợp API và trình duyệt. Các ca Vitest nằm cạnh mã React |
| [.github/workflows](.github/workflows/) | GitHub Actions | Kiểm tra mã nguồn, thử Docker Compose và phát hành image |
| [docs](docs/) | Markdown, Mermaid | Thiết kế màn hình, dữ liệu và tiêu chí nghiệm thu |

## Chạy API và giao diện trên Windows

Chuẩn bị Node.js như ở phần [Chạy nhanh](#chạy-nhanh), [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) và SQL Server. Nếu dùng [Visual Studio Community](https://visualstudio.microsoft.com/vs/community/), chọn workload **ASP.NET and web development**. Mở hai terminal ở gốc repo.

**Terminal 1 · API và SQL Server**

Profile `HotelSql` dùng SQL Server tại `localhost` với xác thực Windows. Tài khoản chạy API cần quyền tạo CSDL phát triển và áp dụng migration. Nếu dùng SQL Express, đổi phần `Server=localhost` thành `Server=localhost\\SQLEXPRESS` trong chuỗi JSON của profile `HotelSql` tại [launchSettings.json](src/HotelManagementApp.Api/Properties/launchSettings.json). Dùng đúng tên instance trên máy.

Lần đầu, khi API chưa chạy, nhập

```powershell
dotnet restore HotelManagementApp.slnx
dotnet tool restore
.\scripts\Start-HotelSql.ps1 -FirstRun
```

Đặt mật khẩu tạm của `admin` từ 10 ký tự và tối đa 72 byte UTF-8. [Script](scripts/Start-HotelSql.ps1) chạy API, áp dụng migration cho `HotelManagementApp_Dev` và tạo `admin` nếu chưa có người dùng. Giữ terminal mở, chờ API lắng nghe trên cổng 5080. Chưa cần nhấn F5.

Từ lần sau, chạy `.\scripts\Start-HotelSql.ps1` hoặc mở [HotelManagementApp.slnx](HotelManagementApp.slnx), đặt **HotelManagementApp.Api** làm startup project, chọn profile **HotelSql** và nhấn **F5**. Tham số `-FirstRun` không đổi mật khẩu tài khoản đã tồn tại.

**Terminal 2 · React**

```powershell
npm.cmd --prefix client ci
npm.cmd --prefix client run dev
```

Mở [localhost:5173](http://localhost:5173), làm theo [hướng dẫn đăng nhập](#đăng-nhập-và-chạy-thử). Vite chuyển tiếp `/api` đến cổng 5080.

| Địa chỉ | Kết quả mong đợi |
|---|---|
| [Kiểm tra kết nối](http://localhost:5080/api/health) | Với `HotelSql`, kết quả có `rooms: sql` và `database: connected`. HTTP 503 nếu mất kết nối. |
| [Danh sách phòng](http://localhost:5173/api/rooms) · [Phòng loại A](http://localhost:5173/api/rooms?type=A) | Mở trong cùng trình duyệt sau khi đăng nhập, đổi mật khẩu và có quyền tra cứu. CSDL mới chưa có phòng sẽ trả `[]`. |
| [OpenAPI JSON](http://localhost:5080/openapi/v1.json) | Đặc tả API trong môi trường Development. |

## Docker Compose

[compose.yaml](compose.yaml) chạy SQL Server, API và Nginx phục vụ React. Chọn **một** chế độ dữ liệu trong `.env`. Cả hai dùng SQL Server, đăng nhập thật và lưu thay đổi qua các lần khởi động.

| Chế độ | Cấu hình | CSDL và dữ liệu khi tạo lần đầu |
|---|---|---|
| Production (mặc định) | `SEED_DEMO_DATA=false` | `HotelManagementApp` có `admin`, nhóm quyền, loại phòng, loại khách, giá và phụ thu. Các danh mục phòng, khách, dịch vụ và giao dịch còn trống. |
| Demo | `SEED_DEMO_DATA=true` | `HotelManagementApp_Demo` có thêm `director`, `reception`, 50 phòng, 200 khách giả lập, 10 dịch vụ, 100 phiếu đặt đã nhận, 300 phiếu thuê đã thanh toán, 250 hóa đơn và 12 báo cáo tháng. |

Khác với `dev:mock` dùng 24 phòng trong trình duyệt, Demo SQL có đầy đủ nghiệp vụ. Lịch sử mẫu thuộc 12 tháng trọn vẹn trước lần tạo đầu tiên. Có 50 hóa đơn gộp hai phòng. Mở **Báo cáo → Các kỳ báo cáo đã lưu** để xem lịch sử.

### Chuẩn bị cấu hình

Mở Docker Desktop ở chế độ Linux containers. Ở gốc repo, tạo tệp cấu hình nếu chưa có

```powershell
if (-not (Test-Path -LiteralPath .env)) { Copy-Item -LiteralPath .env.example -Destination .env }
```

Điền vào `.env` theo [.env.example](.env.example). Nếu đã có `.env` từ bản trước, chỉ thêm các biến còn thiếu. Đặt mật khẩu riêng cho từng biến, chẳng hạn chuỗi ngẫu nhiên 20 ký tự gồm chữ hoa, chữ thường và số. Không commit `.env`.

| Biến | Cách đặt |
|---|---|
| `MSSQL_SA_PASSWORD` | Mật khẩu SQL Server. Giữ nguyên khi dùng lại volume. |
| `HOTEL_ADMIN_PASSWORD` | Mật khẩu ban đầu của `admin` trong từng CSDL. Compose yêu cầu biến này mỗi lần chạy. |
| `SEED_DEMO_DATA` | Đặt `true` để chạy thử có dữ liệu. Đặt `false` hoặc bỏ biến để chạy Production. |
| `HOTEL_DEMO_PASSWORD` | Đặt mật khẩu tạm khác mật khẩu admin cho lần đầu tạo Demo. Hai tài khoản mẫu dùng chung mật khẩu tạm này, sau đó từng tài khoản phải đổi mật khẩu riêng. Để trống khi chạy Production. |
| `HOTEL_PORT` | Cổng trên máy, mặc định `8080`. |
| `MSSQL_PID` | Phiên bản SQL Server. Mặc định `Developer` dành cho phát triển và kiểm thử. |

**Phạm vi Production** ở đây là chế độ dữ liệu sạch. Cấu hình đi kèm chỉ mở Nginx trên `127.0.0.1`, dùng tài khoản SQL `sa` để khởi tạo và truy cập dữ liệu. Trước khi vận hành với dữ liệu thật, chọn phiên bản SQL phù hợp, tách tài khoản ứng dụng khỏi tài khoản quản trị, cấu hình HTTPS, bảo vệ bí mật và kiểm tra phục hồi từ bản sao lưu. Đọc điều khoản SQL Server trước khi chạy vì Compose đặt `ACCEPT_EULA=Y`.

### A. Build từ mã nguồn đang mở

Dùng cách này để thử cả hai chế độ trên nhánh cá nhân.

```powershell
docker compose config --quiet
docker compose up --build --wait --wait-timeout 180
docker compose ps
Invoke-RestMethod http://localhost:8080/api/health
```

### B. Dùng image đã phát hành trên GHCR

Chỉ dùng [cấu hình GHCR](compose.ghcr.yaml) với phiên bản đã tích hợp hai chế độ. Sau khi merge, lấy SHA đầy đủ của commit trên `main` đã [phát hành thành công cả hai image](https://github.com/Abyss139/HotelManagementApp/actions/workflows/cd.yml). Các image cũ có thể bỏ qua cờ Demo và kết nối thẳng tới dữ liệu Production. Nếu chưa có bản phát hành tương ứng, dùng cách A.

```powershell
$env:HOTEL_IMAGE_TAG = Read-Host 'SHA cua phien ban da phat hanh'
docker compose -f compose.yaml -f compose.ghcr.yaml config --images
docker compose -f compose.yaml -f compose.ghcr.yaml pull
if ($LASTEXITCODE -ne 0) { throw 'Khong tai duoc image' }
docker compose -f compose.yaml -f compose.ghcr.yaml up --no-build --wait --wait-timeout 180
Invoke-RestMethod http://localhost:8080/api/health
```

### Kiểm tra và đổi chế độ

1. Kiểm tra [trạng thái API](http://localhost:8080/api/health) trước khi nhập liệu. Cần có `database: connected` và `mode: demo` hoặc `mode: production` đúng với lựa chọn. Nếu đổi `HOTEL_PORT`, dùng địa chỉ tương ứng.
2. Mở [Hotel Desk](http://localhost:8080). Demo có thông báo tại trang đăng nhập và nhãn **Hotel Desk · Demo** sau đăng nhập. Chỉ sử dụng thông tin giả lập khi thử.
3. Muốn chuyển chế độ, dừng bằng `docker compose down`, sửa `SEED_DEMO_DATA` trong `.env`, rồi chạy lại cách A hoặc B. Kiểm tra `mode`, tải lại trang và đăng nhập lại. `docker compose restart` không đọc lại `.env`.

Mỗi CSDL khởi tạo một lần. Khi mở lại, hệ thống giữ nguyên mật khẩu đã đổi, phòng, giao dịch và báo cáo. Hai CSDL nằm trên cùng volume `sql-data` của dự án Compose. **Không dùng `docker compose down -v` để chuyển chế độ** vì lệnh này xóa cả volume. Nên dùng dự án Compose và máy chủ riêng khi trình diễn để tách khỏi dữ liệu vận hành.

## Đăng nhập và chạy thử

**Demo SQL** — Đăng nhập bằng `reception` để xem phòng, khách, hóa đơn và báo cáo, hoặc `director` để quản lý danh mục và quy định. Dùng `HOTEL_DEMO_PASSWORD` lần đầu, đổi mật khẩu rồi đăng nhập lại. `admin` dùng `HOTEL_ADMIN_PASSWORD`. Mỗi mật khẩu ứng dụng cần tối thiểu 10 ký tự và tối đa 72 byte UTF-8. Không chạy thêm `scripts/Seed-Demo.sql`.

**Production hoặc Windows với CSDL thử trống** — Các bước dưới đây dành cho dữ liệu thử mới. Trong Demo, phòng 101 và dịch vụ nước suối đã tồn tại.

1. Đăng nhập bằng `admin` và mật khẩu tạm đã đặt trong script hoặc `HOTEL_ADMIN_PASSWORD`. Đổi mật khẩu rồi đăng nhập lại. Nếu tài khoản thuộc nhiều nhóm, chọn vai trò cho phiên hiện tại.
2. Trong **Quản trị**, tạo hai tài khoản riêng thuộc nhóm **Ban giám đốc** và **Ban quản lý (lễ tân)**. Mỗi tài khoản đổi mật khẩu ở lần đầu đăng nhập.
3. Dùng tài khoản Ban giám đốc vào **Danh mục phòng**, thêm phòng 101 loại A. Vào **Dịch vụ**, thêm nước suối giá 20.000 đ/chai.
4. Dùng tài khoản lễ tân mở **Sơ đồ phòng** → **101** → **Nhận phòng**. Trên CSDL mới, nhận một khách nội địa với dữ liệu giả, không cọc, ghi hai chai nước và thanh toán trong ngày.
5. Chọn **Thanh toán** → **Xem trước hóa đơn**. Với giá mặc định, tổng là **190.000 đ** gồm 150.000 đ tiền phòng và 40.000 đ dịch vụ. Chọn **Xác nhận thanh toán** để ghi nhận đã thu tiền tại quầy. Hệ thống lưu hóa đơn, cho phép in và trả phòng về trạng thái **Trống**.
6. Vào **Báo cáo**, lập báo cáo cho tháng vừa thanh toán. Nếu đây là hóa đơn duy nhất, doanh thu tiền phòng là **150.000 đ**. Báo cáo này không cộng tiền dịch vụ.

### Phân quyền mặc định

| Nhóm | Chức năng ban đầu |
|---|---|
| Quản trị hệ thống | Tra cứu phòng, tài khoản, phân quyền, nhật ký, quy định và danh mục dịch vụ. Quyền phục hồi được khai báo trong CSDL, quy trình [kiểm tra phục hồi](scripts/Verify-Recovery.sql) chạy riêng trên SQL Server |
| Ban giám đốc | Tra cứu và lập danh mục phòng, quản lý dịch vụ và quy định |
| Ban quản lý (lễ tân) | Tra cứu, đặt và nhận phòng, hồ sơ và lịch sử khách, nhập Excel, ghi dịch vụ, hóa đơn và báo cáo tháng |
| Khác | Tra cứu phòng |

Theo [dữ liệu phân quyền ban đầu](src/HotelManagementApp.DAL/ReferenceData.cs), chỉ nhóm lễ tân có quyền **Báo cáo**. Muốn hủy phiếu lập nhầm, quản trị viên cần cấp thêm quyền `cancel_stay` cho nhóm có quyền lập phiếu thuê. Phiếu đã phát sinh dịch vụ hoặc đã thanh toán sẽ bị chặn hủy.

## Kiểm thử

[Lượt kiểm thử ngày 19/12/2026](docs/KiemThu.md#kiểm-thử-demo-và-production) đạt **154/154 ca** trên máy. Bộ này bổ sung 5 ca cho hai chế độ triển khai vào [149 ca trước đó](docs/KiemThuDongThoi.md).

| Bộ kiểm thử | Số ca đạt | Điều kiện |
|---|---:|---|
| xUnit đơn vị | 40 | .NET 10 |
| xUnit tích hợp | 97 | 5 ca độc lập và 92 ca cần SQL Server |
| Vitest | 4 | Node.js và thư viện trong `client` |
| Playwright nghiệp vụ | 11 | API, giao diện và CSDL thử mới |
| Playwright Demo SQL | 1 | Đổi mật khẩu lễ tân, kiểm tra nhãn Demo, số phòng và các kỳ báo cáo |
| Playwright hiệu năng và in | 1 | Lượt riêng với 50 phòng và 300 phiếu thuê lịch sử |

**.NET và React** — Chạy tại gốc repo. Thay `localhost` bằng instance SQL thử nếu cần. Tài khoản Windows phải có quyền tạo và dọn các CSDL kiểm thử riêng.

```powershell
$env:TEST_SQL_SERVER = 'localhost'
dotnet test HotelManagementApp.slnx -c Release
npm.cmd --prefix client ci
npm.cmd --prefix client run lint
npm.cmd --prefix client run format:check
npm.cmd --prefix client test
npm.cmd --prefix client run build
```

Khi chưa đặt `TEST_SQL_SERVER`, .NET chỉ chạy 40 ca đơn vị và 5 ca tích hợp. xUnit báo **29 mục bị bỏ qua** vì các bài tham số hóa chưa tách thành 92 ca dữ liệu.

**Playwright với dữ liệu mẫu** — Giữ `dev:mock` chạy trên cổng 5173. Mở terminal mới tại gốc repo, không đặt `E2E_BOOTSTRAP`, `HOTEL_ACCEPTANCE` hoặc `HOTEL_DEMO_SMOKE`.

```powershell
Set-Location tests/E2ETests
npm.cmd ci
npx.cmd playwright install chromium
npm.cmd test
```

Nếu đã có Chrome, có thể thay bước cài Chromium bằng `$env:PLAYWRIGHT_CHANNEL='chrome'`. Chế độ mẫu chạy 4 trong 11 ca và bỏ qua 7 ca cần đăng nhập. Không cộng trùng 4 ca này vào tổng.

**Playwright với SQL Server** — Làm theo [hướng dẫn chạy lại](docs/KiemThu.md#chạy-lại) để chạy đủ 11 ca và lượt hiệu năng riêng. Chỉ đặt `E2E_BOOTSTRAP` trên CSDL thử mới vì bước chuẩn bị sẽ đổi mật khẩu quản trị và ghi dữ liệu. [Ca Demo SQL](tests/E2ETests/demo.smoke.js) chạy riêng trên CSDL Demo dùng một lần trong CI vì sẽ đổi mật khẩu lễ tân.

## Xử lý sự cố

| Hiện tượng | Cách kiểm tra |
|---|---|
| PowerShell chặn tệp `.ps1` | Xem `Get-ExecutionPolicy -List`. Nếu máy có chính sách chặn script, dùng cách chạy Docker hoặc nhờ người quản trị máy hỗ trợ. |
| API không kết nối được SQL Server | Kiểm tra tên instance và dịch vụ bằng `Get-Service -Name 'MSSQL*'`. Đối chiếu profile `HotelSql` và quyền tạo CSDL của tài khoản Windows. |
| `/api/health` trả `database: disabled` | Dừng API đang chạy bằng profile `http` hoặc `https`. Khởi động lại bằng `HotelSql`, dùng `-FirstRun` nếu CSDL chưa có người dùng. |
| Cổng 5080 hoặc 5173 đang được dùng | Tìm tiến trình bằng `Get-NetTCPConnection -LocalPort 5080,5173 -State Listen`. Dừng đúng phiên API hoặc Vite cũ trước khi chạy lại. |
| Cổng Docker 8080 đang được dùng | Đổi `HOTEL_PORT` trong `.env`, ví dụ thành `8081`, rồi chạy lại lệnh `up` tương ứng và mở cổng mới. |
| Demo không khởi động hoặc API báo sai chế độ | Xem `docker compose logs --tail 60 api`. Kiểm tra mật khẩu tạm, giá trị `SEED_DEMO_DATA` và phiên bản image. Nếu CSDL demo đã có dữ liệu từ nguồn khác, giữ nguyên dữ liệu và chạy thử trên một dự án Compose mới. |
| Đăng nhập được nhưng chưa có phòng hoặc thiếu menu | CSDL mới chỉ có danh mục ban đầu. Kiểm tra vai trò đang chọn và làm theo [các bước tạo dữ liệu](#đăng-nhập-và-chạy-thử). |
| Không đăng nhập được bằng mật khẩu tạm sau lần đầu | Dùng mật khẩu đã đổi. Việc thay `HOTEL_ADMIN_PASSWORD` hoặc chạy lại `-FirstRun` không đặt lại tài khoản có sẵn. |

## Quy trình làm việc và CI/CD

Thành viên phát triển trên nhánh cá nhân, push rồi mở Pull Request vào `main`. Kiểm tra kết quả trong [GitHub Actions](https://github.com/Abyss139/HotelManagementApp/actions) trước khi merge.

- [CI](.github/workflows/ci.yml) chạy trên các lần push lên nhánh phát triển và Pull Request vào `main`. Bốn job kiểm tra frontend, build và test .NET, chạy kiểm thử tích hợp với SQL Server LocalDB trên Windows và thử luồng Playwright qua Nginx trong Docker Compose.
- [CD](.github/workflows/cd.yml) chạy lại CI sau khi cập nhật `main`. Khi tất cả kiểm tra đạt, workflow dùng `GITHUB_TOKEN` với quyền `packages: write` để đẩy hai image `ghcr.io/abyss139/hotelmanagementapp-api` và `ghcr.io/abyss139/hotelmanagementapp-client` với tag là mã SHA của commit. Phạm vi CD hiện tại kết thúc ở bước phát hành image.

## Phạm vi chức năng

| Nghiệp vụ | Thao tác | Biểu mẫu và quy định |
|---|---|---|
| Phòng | Lập danh mục, xem sơ đồ, lọc theo loại, giá, trạng thái và khoảng ngày | BM1, BM3, QĐ1 |
| Đặt và nhận phòng | Kiểm tra trùng lịch, ghi cọc, nhận khách đặt trước hoặc khách đến trực tiếp, nhập phiếu thuê từ Excel | BM6, BM2, QĐ7, QĐ2 |
| Khách hàng | Quản lý hồ sơ, tìm theo giấy tờ hoặc điện thoại, xem lịch sử lưu trú | BM10, BM7, QĐ10 |
| Dịch vụ và thanh toán | Ghi dịch vụ, tính phụ thu, trừ cọc và gộp phòng. Khi lễ tân xác nhận đã thu tiền, hệ thống lưu hóa đơn, đánh dấu phiếu đã thanh toán, trả phòng về trạng thái trống và cho phép in | BM8, BM4, QĐ8, QĐ4 |
| Báo cáo | Tổng hợp doanh thu tiền phòng và tỷ lệ đóng góp từng loại phòng theo tháng | BM5 |
| Quản trị | Cấu hình giá, loại khách, giới hạn khách, phụ thu, tài khoản và quyền theo nhóm | BM9, QĐ6, QĐ9 |

## Lộ trình

- [x] **Giai đoạn 0 · Khung dự án** — Tạo solution ba lớp, React, Docker Compose, bộ kiểm thử và workflow CI/CD.
- [x] **Giai đoạn 1 · Giao diện mẫu** — Hoàn thiện luồng tra cứu → đặt phòng → nhận phòng trên dữ liệu giả lập.
- [x] **Giai đoạn 2 · Dữ liệu và phân quyền** — Tạo CSDL bằng migration, nạp dữ liệu ban đầu, đăng nhập và chọn vai trò.
- [x] **Giai đoạn 3 · Phòng và khách hàng** — Quản lý phòng, hồ sơ khách, đặt phòng, nhận phòng và nhập Excel.
- [x] **Giai đoạn 4 · Dịch vụ và thanh toán** — Ghi dịch vụ, trả phòng, in hóa đơn và xem lịch sử lưu trú.
- [x] **Giai đoạn 5 · Báo cáo và quy định** — Tổng hợp doanh thu tháng, quản lý giá và phụ thu theo ngày hiệu lực.
- [ ] **Giai đoạn 6 · Nghiệm thu và bàn giao** — Đã hoàn thành 8/9 mục, tổng cộng **60/61 đầu việc**. Đã [xác minh hai image](docs/KiemThu.md#bàn-giao). Còn một thành viên khác nghiệm thu độc lập từ bản clone mới theo [luồng chạy thử](#đăng-nhập-và-chạy-thử).

Xem [tiêu chí hoàn thành từng giai đoạn](docs/KeHoachThietKe.md#tiêu-chí-hoàn-thành-từng-giai-đoạn) để đối chiếu khi review Pull Request.
