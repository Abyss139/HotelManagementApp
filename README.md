# HotelManagementApp

Đồ án **Quản lý khách sạn** của nhóm 4, môn Nhập môn Công nghệ Phần mềm (SE104.R11), Trường Đại học Công nghệ Thông tin – ĐHQG TP.HCM.

Nhóm thiết kế ứng dụng web nội bộ cho khách sạn từ 20 đến 50 phòng. Từ sơ đồ phòng trên trình duyệt, lễ tân có thể tìm phòng trống theo ngày, lập phiếu đặt, nhận khách, ghi dịch vụ và tính tiền khi trả phòng. Ban giám đốc thiết lập giá phòng và phụ thu. Quản trị viên cấp quyền theo vai trò.

> **Tiến độ hiện tại · Giai đoạn thiết kế.** Repo có README và kế hoạch triển khai. Mã nguồn React, solution .NET và migration SQL Server chưa được đưa lên. Bạn có thể chuẩn bị môi trường ngay. Các lệnh chạy ứng dụng bên dưới thuộc lộ trình triển khai.

**[Đọc kế hoạch thiết kế và triển khai](docs/KeHoachThietKe.md)** để xem sơ đồ màn hình, 11 yêu cầu nghiệp vụ, 21 bảng dữ liệu gốc, công thức tính tiền và các ca nghiệm thu.

## Phạm vi chức năng

| Nghiệp vụ | Thao tác dự kiến | Biểu mẫu và quy định |
|---|---|---|
| Phòng | Lập danh mục, xem sơ đồ, lọc theo loại, giá, trạng thái và khoảng ngày | BM1, BM3, QĐ1 |
| Đặt và nhận phòng | Kiểm tra trùng lịch, ghi cọc, nhận khách đặt trước hoặc khách đến trực tiếp, nhập phiếu thuê từ Excel | BM6, BM2, QĐ7, QĐ2 |
| Khách hàng | Quản lý hồ sơ, tìm theo giấy tờ hoặc điện thoại, xem lịch sử lưu trú | BM10, BM7, QĐ10 |
| Dịch vụ và thanh toán | Ghi dịch vụ theo lượt thuê, tính phụ thu, trừ cọc, gộp nhiều phòng vào một hóa đơn và in | BM8, BM4, QĐ8, QĐ4 |
| Báo cáo | Tổng hợp doanh thu tiền phòng và tỷ lệ đóng góp từng loại phòng theo tháng | BM5 |
| Quản trị | Cấu hình giá, loại khách, giới hạn khách, phụ thu, tài khoản và quyền theo nhóm | BM9, QĐ6, QĐ9 |

## Công nghệ và kiến trúc

| Thành phần | Công nghệ dự kiến | Vai trò |
|---|---|---|
| Giao diện | React, Tailwind CSS | Dựng sơ đồ phòng, biểu mẫu, hộp thoại xác nhận và bản in |
| Công cụ frontend | Node.js, npm, Vite | Cài thư viện, chạy môi trường phát triển và đóng gói giao diện |
| API và nghiệp vụ | ASP.NET Core Web API, C#, .NET 10 | Xác thực, phân quyền, kiểm tra lịch phòng và tính tiền |
| Dữ liệu | Entity Framework Core 10, SQL Server | Ánh xạ bảng, quản lý migration và giao dịch |

Giao diện React gọi API qua HTTPS. API chuyển yêu cầu cho lớp nghiệp vụ (BUS), lớp truy cập dữ liệu (DAL) làm việc với SQL Server. Các máy lễ tân dùng chung dữ liệu qua API. Khi triển khai, máy tại quầy chỉ cần trình duyệt và địa chỉ hệ thống.

## Chuẩn bị môi trường trên Windows

### 1. Cài công cụ trên máy phát triển

| Công cụ | Thiết lập |
|---|---|
| [Git for Windows](https://git-scm.com/downloads/win) | Dùng để clone và cập nhật repo |
| [Visual Studio Community](https://visualstudio.microsoft.com/vs/community/) | Chọn workload **ASP.NET and web development** trong Visual Studio Installer |
| [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | Kiểm tra có SDK 10.x sau khi cài Visual Studio |
| [Node.js](https://nodejs.org/en/download) | Dùng Node.js 22.12+ thuộc dòng 22 hoặc bản 24 LTS, kèm npm |
| [SQL Server](https://www.microsoft.com/sql-server/sql-server-downloads) | Cài Database Engine bản Developer hoặc Express, ghi lại tên instance. Có thể dùng [SSMS](https://learn.microsoft.com/ssms/install/install) để kiểm tra kết nối |

### 2. Tải repo

Mở PowerShell tại thư mục chứa các dự án. Bản thiết kế này nằm trên nhánh `phamdangkhoi_branch`. Để tải đúng nhánh trong lần đầu, chạy các lệnh sau.

```powershell
git clone --branch phamdangkhoi_branch https://github.com/Abyss139/HotelManagementApp.git
Set-Location HotelManagementApp
```

Nếu đã clone, mở PowerShell tại thư mục chứa `README.md`, lưu các thay đổi đang làm rồi chuyển nhánh.

```powershell
git fetch origin
git switch phamdangkhoi_branch
```

Kiểm tra các công cụ và dịch vụ SQL Server cục bộ.

```powershell
git --version
dotnet --list-sdks
node --version
npm.cmd --version
Get-Service -Name 'MSSQL*' | Select-Object Name, Status
```

Với SQL Server mặc định, dịch vụ `MSSQLSERVER` cần ở trạng thái `Running`. Với SQL Server Express, tên dịch vụ thường là `MSSQL$SQLEXPRESS`. Thử kết nối bằng Windows Authentication trong SSMS với tên máy chủ tương ứng là `localhost` hoặc `.\SQLEXPRESS`.

## Hướng dẫn chạy dự kiến theo từng mốc

Các lệnh dưới đây giả định dự án đã có đúng các tệp nêu ở mỗi mốc. Chạy từ thư mục gốc repo trong PowerShell.

### Mốc 1 · Chạy giao diện với dữ liệu mẫu

Khi có `client/package-lock.json` và script `dev:mock` trong `client/package.json`, cài các gói và mở địa chỉ Vite in ra trong terminal.

```powershell
npm.cmd --prefix client ci
npm.cmd --prefix client run dev:mock
```

Thử tìm phòng 101, lập phiếu đặt cho hai khách đến hôm nay, sau đó nhận khách từ chính phiếu vừa tạo. Sơ đồ phải chuyển phòng 101 sang **Đang thuê**. Dữ liệu ở mốc này là dữ liệu giả lập.

### Từ mốc 2 · Kết nối ASP.NET Core và SQL Server

Khi có solution, manifest công cụ .NET, migration đầu tiên và cấu hình User Secrets cho API, khôi phục thư viện và công cụ của dự án.

```powershell
dotnet restore HotelManagementApp.slnx
dotnet tool restore
npm.cmd --prefix client ci
```

Ví dụ dưới đây dùng Windows Authentication với SQL Server mặc định và CSDL phát triển `HotelManagementApp_Dev`. Nếu dùng Express, thay `Server=localhost` bằng `Server=.\SQLEXPRESS`. Lưu chuỗi kết nối bằng User Secrets trên máy phát triển.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' 'Server=localhost;Database=HotelManagementApp_Dev;Trusted_Connection=True;TrustServerCertificate=True' --project src/HotelManagementApp.Api
dotnet ef database update --project src/HotelManagementApp.DAL --startup-project src/HotelManagementApp.Api
```

Mở `HotelManagementApp.slnx` trong Visual Studio. Chọn **HotelManagementApp.Api** làm startup project, chọn cấu hình HTTPS rồi nhấn **F5**. Kiểm tra địa chỉ chuyển tiếp `/api` trong cấu hình Vite khớp với địa chỉ HTTPS của API. Mở một terminal khác ở gốc repo và chạy giao diện.

```powershell
npm.cmd --prefix client run dev
```

Mở URL Vite hiển thị trong terminal. Từ mốc 2, kiểm tra đăng nhập và tra cứu phòng. Từ mốc 3, chạy lại tình huống phòng 101 rồi tải lại trang và đối chiếu trạng thái trên phiên đăng nhập thứ hai.

## Lộ trình

- [x] Đối chiếu báo cáo, thiết kế màn hình, dữ liệu và kịch bản nghiệm thu.
- [ ] **Mốc 1** — Thử luồng tìm, đặt và nhận phòng trên React với dữ liệu mẫu.
- [ ] **Mốc 2** — Kết nối API, SQL Server, phân quyền, danh mục và quy định.
- [ ] **Mốc 3** — Lưu hồ sơ khách, phiếu đặt và phiếu thuê, kiểm tra trùng lịch và nhập Excel.
- [ ] **Mốc 4** — Ghi dịch vụ, thanh toán, in hóa đơn và tra cứu lịch sử.
- [ ] **Mốc 5** — Lập báo cáo, kiểm thử toàn hệ thống và bàn giao.

## Tài liệu kỹ thuật

- [Hướng dẫn dùng Vite](https://vite.dev/guide/) và [tích hợp Tailwind CSS với Vite](https://tailwindcss.com/docs/installation/using-vite)
- [Quản lý cấu hình phát triển bằng User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets?view=aspnetcore-10.0)
- [Công cụ dòng lệnh Entity Framework Core](https://learn.microsoft.com/ef/core/cli/dotnet)
