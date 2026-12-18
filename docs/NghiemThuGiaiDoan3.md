# Báo cáo nghiệm thu Giai đoạn 3 · Phòng và khách hàng

- **Nhánh thực hiện:** `CNPM_QuocHuy`
- **Ngày nghiệm thu:** 18/12/2026
- **Phạm vi:** 10/10 đầu việc từ **3.1 → 3.10** theo [KeHoachThietKe.md](KeHoachThietKe.md)
- **Trạng thái chung:** **ĐẠT (10/10 đầu việc, 100% kiểm thử xanh)**

---

## 1. Đối chiếu chi tiết 10 đầu việc (3.1 → 3.10)

| Mã | Yêu cầu theo kế hoạch | Thành phần đã triển khai | Kết quả kiểm chứng |
|---|---|---|---|
| **3.1** | Lưu danh mục phòng BM1 theo lô; kiểm tra trùng số phòng, loại phòng đang áp dụng; hoàn tác toàn lô nếu có dòng sai | `RoomService.CreateBatch` ([HotelServices.cs](../src/HotelManagementApp.BUS/HotelServices.cs)), `RoomStore.CreateBatch` ([RoomStore.cs](../src/HotelManagementApp.DAL/RoomStore.cs)), `POST /api/rooms/batch` ([RoomsController.cs](../src/HotelManagementApp.Api/Controllers/RoomsController.cs)), [Catalog.jsx](../client/src/Catalog.jsx) | **Đạt** — Chặn trùng trong lô và trong CSDL (không phân biệt hoa/thường), chỉ nhận loại phòng `Đang áp dụng`, rollback toàn bộ transaction khi có 1 dòng lỗi, chỉ nhóm có quyền `catalog` được ghi (lễ tân nhận 403). |
| **3.2** | Thay `DemoRoomCatalog` bằng truy vấn EF Core cho BM3; đối chiếu giá và tình trạng với CSDL | `RoomStore.QueryRooms` ([RoomStore.cs](../src/HotelManagementApp.DAL/RoomStore.cs)), `GET /api/rooms` & `GET /api/rooms/types` ([RoomsController.cs](../src/HotelManagementApp.Api/Controllers/RoomsController.cs)), [main.jsx](../client/src/main.jsx) | **Đạt** — Khi có kết nối SQL Server, `/api/rooms` truy vấn EF Core (kèm lọc số phòng, loại, giá, trạng thái, khoảng ngày); chế độ demo không có SQL vẫn giữ nguyên `DemoRoomCatalog`. |
| **3.3** | Thêm và sửa hồ sơ BM10, kiểm tra trường bắt buộc và bảo toàn mã khách hàng | `GuestService` ([HotelServices.cs](../src/HotelManagementApp.BUS/HotelServices.cs)), `GuestStore` ([GuestStore.cs](../src/HotelManagementApp.DAL/GuestStore.cs)), [GuestsController.cs](../src/HotelManagementApp.Api/Controllers/GuestsController.cs), [Guests.jsx](../client/src/Guests.jsx) | **Đạt** — Giữ số `0` đầu cho CCCD/hộ chiếu và SĐT, chặn trùng CCCD, bảo toàn `MaKhachHang` (`KH{id}`) khi cập nhật, cho phép giữ loại khách cũ đã ngừng khi sửa nhưng bắt chọn loại đang nhận nếu đổi. |
| **3.4** | Tìm khách BM7 theo mã, tên, giấy tờ hoặc SĐT; phân trang và sắp xếp lượt ở mới nhất trước | `GuestStore.SearchGuests` & `GuestStore.SearchHistory` ([GuestStore.cs](../src/HotelManagementApp.DAL/GuestStore.cs)), `GET /api/guests` & `GET /api/guests/history` ([GuestsController.cs](../src/HotelManagementApp.Api/Controllers/GuestsController.cs)), [Guests.jsx](../client/src/Guests.jsx) | **Đạt** — Tìm kiếm, sắp xếp lượt ở mới nhất trước và phân trang (`Skip`/`Take`) thực thi trực tiếp tại SQL Server; hiển thị phòng hiện ở và trạng thái hóa đơn (`Chưa thanh toán` / mã hóa đơn). |
| **3.5** | Kiểm tra lịch của cả phiếu đặt và lượt thuê; thử liền ngày trả, chồng lịch và sửa chính phiếu đang xét | `ScheduleRules` ([ScheduleRules.cs](../src/HotelManagementApp.BUS/ScheduleRules.cs)), `FrontDeskStore` ([FrontDeskStore.cs](../src/HotelManagementApp.DAL/FrontDeskStore.cs)) | **Đạt** — Áp dụng khoảng nửa mở `[nhận, trả)`: cho phép đặt liền kề (`[10,12)` và `[12,14)`), chặn chồng lịch (`[11,13)` → 409), loại trừ chính phiếu khi sửa, lượt thuê quá hạn/chưa trả chặn đặt mới. |
| **3.6** | Lưu và sửa BM6 theo QĐ7; chặn sửa phiếu đã nhận hoặc quá ngày nhận | `FrontDeskService` ([HotelServices.cs](../src/HotelManagementApp.BUS/HotelServices.cs)), `FrontDeskStore.CreateReservation` / `UpdateReservation` ([FrontDeskStore.cs](../src/HotelManagementApp.DAL/FrontDeskStore.cs)), [ReservationsController.cs](../src/HotelManagementApp.Api/Controllers/ReservationsController.cs), [Forms.jsx](../client/src/Forms.jsx) | **Đạt** — Kiểm tra giới hạn khách từ bảng `THAMSO` (`SoKhachToiDa`), cọc nguyên không âm, giữ nguyên `MaDatPhong`/`NgayLap`/`TrangThai` khi sửa, chặn sửa phiếu đã nhận hoặc quá ngày nhận (HTTP 400). |
| **3.7** | Nhận khách trực tiếp bằng BM2, lưu khách cùng phòng, chốt giá và đổi trạng thái trong một giao dịch | `FrontDeskStore.CheckIn` ([FrontDeskStore.cs](../src/HotelManagementApp.DAL/FrontDeskStore.cs)), `POST /api/stays` ([StaysController.cs](../src/HotelManagementApp.Api/Controllers/StaysController.cs)), [Forms.jsx](../client/src/Forms.jsx) | **Đạt** — Lưu `PHIEUTHUE` (chốt `DonGiaPhong` hiệu lực và `MaLoaiPhong`), `CT_PHIEUTHUE`, cập nhật `CT_KHACHHANG` và chuyển `PHONG.TinhTrang = N'Đang thuê'` trong cùng 1 transaction. |
| **3.8** | Nhận khách từ BM6, liên kết mã đặt với đúng một phiếu thuê, giữ cọc để đối chiếu khi trả phòng | `FrontDeskStore.CheckIn` ([FrontDeskStore.cs](../src/HotelManagementApp.DAL/FrontDeskStore.cs)), [main.jsx](../client/src/main.jsx) | **Đạt** — Liên kết `PHIEUTHUE.MaDatPhong`, chuyển phiếu đặt sang `Đã nhận`, giữ nguyên `TienDatCoc` từ phiếu đặt để hiển thị và đối chiếu khi trả phòng; chặn dùng lại cùng mã đặt lần 2 (HTTP 409). |
| **3.9** | Nhập BM2 từ Excel, hiển thị dòng lỗi và xem trước; thử lô hợp lệ và lô có dòng sai | `StaysController` + `ClosedXML` ([StaysController.cs](../src/HotelManagementApp.Api/Controllers/StaysController.cs)), `FrontDeskStore.PreviewExcel` / `CommitExcel` ([FrontDeskStore.cs](../src/HotelManagementApp.DAL/FrontDeskStore.cs)), [ExcelImport.jsx](../client/src/ExcelImport.jsx) | **Đạt** — Có nút tải tệp mẫu `.xlsx`, đọc CCCD/SĐT dạng chuỗi giữ số `0` đầu, nhóm theo phòng & ngày, báo đúng số dòng Excel bị lỗi; lô lỗi hoàn tác toàn bộ (0 phiếu tạo dở), lô hợp lệ lưu toàn bộ trong 1 transaction. |
| **3.10** | Hai phiên đồng thời đặt hoặc nhận cùng phòng; kiểm tra 409, dữ liệu sau tải lại và chọn phòng khác | `UPDLOCK, HOLDLOCK` trên `PHONG` theo thứ tự `MaPhong` tăng dần ([FrontDeskStore.cs](../src/HotelManagementApp.DAL/FrontDeskStore.cs)), middleware xử lý `ConflictError` → HTTP 409 ([Program.cs](../src/HotelManagementApp.Api/Program.cs)), [Forms.jsx](../client/src/Forms.jsx) | **Đạt** — 2 phiên tranh chấp cùng phòng: đúng 1 phiên thành công, phiên kia nhận HTTP 409, giữ nguyên dữ liệu khách đã nhập, tự làm mới sơ đồ phòng và cho chọn phòng khác ngay trên form. |

---

## 2. Danh sách API đã triển khai

Tất cả thao tác ghi yêu cầu header `X-Hotel-Request: 1`, kiểm tra quyền theo vai trò phiên hiện tại và ghi nhật ký vào bảng `NHATKY`.

| Method & Đường dẫn | Quyền yêu cầu | Mô tả |
|---|---|---|
| `GET /api/rooms` | `rooms` | Tra cứu sơ đồ phòng BM3 từ EF Core (hỗ trợ `number`, `type`, `status`, `minPrice`, `maxPrice`, `start`, `end`) |
| `GET /api/rooms/types` | `rooms` | Danh sách loại phòng và đơn giá |
| `POST /api/rooms/batch` | `catalog` | Lưu danh mục phòng BM1 theo lô (atomic transaction) |
| `GET /api/guests/types` | `rooms` | Danh sách loại khách và hệ số |
| `GET /api/guests` | `guests` | Tìm kiếm hồ sơ khách phân trang, sắp xếp lượt ở mới nhất trước |
| `POST /api/guests`, `PUT /api/guests/{id}` | `guests` | Thêm và sửa hồ sơ khách hàng BM10 |
| `GET /api/guests/history`, `GET /api/guests/{id}/history` | `guests` | Tra cứu lịch sử lưu trú BM7 phân trang |
| `GET /api/reservations`, `POST /api/reservations`, `PUT /api/reservations/{id}` | `bookings` | Danh sách, lập và sửa phiếu đặt phòng BM6 theo QĐ7 |
| `GET /api/stays`, `POST /api/stays` | `stays` | Danh sách lượt đang thuê và nhận phòng BM2 (trực tiếp hoặc từ BM6) |
| `GET /api/stays/import/template` | `import` | Tải tệp mẫu Excel `.xlsx` cho BM2 |
| `POST /api/stays/import/preview`, `POST /api/stays/import/commit` | `import` | Xem trước (báo dòng lỗi) và nhập toàn bộ lô phiếu thuê từ Excel |

---

## 3. Kết quả kiểm thử thực tế

Toàn bộ kiểm thử được chạy trên máy cục bộ (.NET 10 SDK `10.0.405`, Node.js `v24.21.0`, SQL Server cục bộ `localhost\MSSQLSERVER1`, Chrome):

| Bộ kiểm thử | Lệnh chạy | Kết quả | Chi tiết |
|---|---|---|---|
| **UnitTests (xUnit)** | `dotnet test HotelManagementApp.slnx -c Release` | **12/12 Đạt** | Bao gồm 4 ca cũ + 8 ca mới trong [Phase3RulesTests.cs](../tests/UnitTests/Phase3RulesTests.cs) (QĐ7 nửa mở, lượt thuê quá hạn, đổi giá theo ngày hiệu lực, kiểm tra trùng lô BM1, chuẩn hóa & giữ số `0` đầu BM10, giới hạn khách, trùng giấy tờ BM2). |
| **IntegrationTests (xUnit + SQL Server)** | `dotnet test HotelManagementApp.slnx -c Release` | **6/6 Đạt** | Bao gồm 5 ca cũ (`SchemaTests` giữ nguyên 21 bảng / 1 migration, `RoomsApiTests`) + `Phase3FullWorkflowAndConcurrencyOnSqlServer` trong [Phase3SqlTests.cs](../tests/IntegrationTests/Phase3SqlTests.cs) chạy toàn bộ 3.1 → 3.10 và 2 phiên `Task.WhenAll` tranh chấp đồng thời trên CSDL SQL Server tạm (tự dọn sau khi chạy). |
| **Frontend Lint & Format** | `npm.cmd run lint` & `npm.cmd run format:check` | **Đạt (0 lỗi)** | Toàn bộ mã nguồn React tuân thủ ESLint và Prettier. |
| **Frontend Unit (Vitest)** | `npm.cmd test` trong `client/` | **4/4 Đạt** | Giữ nguyên tương thích chế độ mẫu (`rooms.test.js`). |
| **Frontend Build (Vite)** | `npm.cmd run build` trong `client/` | **Đạt** | Build production sạch (`dist/`). |
| **E2E (Playwright + Chrome + SQL Server)** | `npm.cmd test` trong `tests/E2ETests/` | **6/6 Đạt (15.5s)** | Chạy đủ 6 kịch bản trên CSDL SQL Server tách biệt: `rooms.spec.js`, `frontdesk.spec.js` (3 ca), `access.spec.js` (BM9) và [phase3.spec.js](../tests/E2ETests/phase3.spec.js) (BM1, BM10, BM7, 2 tab lễ tân tranh chấp phòng 501 → 1 thành công, 1 nhận 409 và đổi sang phòng 502, tải lại trang kiểm tra trạng thái). |

---

## 4. Hướng dẫn chạy kiểm thử lại nhanh

```powershell
# 1. Kiểm thử Backend (Unit + Integration SQL Server)
dotnet test HotelManagementApp.slnx -c Release

# 2. Kiểm thử Frontend (Lint, Format, Vitest, Build)
Set-Location client
npm.cmd run lint; npm.cmd run format:check; npm.cmd test; npm.cmd run build
Set-Location ..
```

> [!NOTE]
> `Phase3SqlTests` tự động kết nối `localhost\MSSQLSERVER1` (hoặc `localhost`, hoặc biến môi trường `TEST_SQL_SERVER`), tạo một CSDL tạm riêng cho lần chạy và tự xóa sạch sau khi hoàn tất.

