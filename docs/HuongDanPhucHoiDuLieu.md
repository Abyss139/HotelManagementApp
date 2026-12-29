# Hướng dẫn bảo vệ và phục hồi dữ liệu (SQL Server)

Tài liệu này hướng dẫn cách sao lưu, bảo vệ và phục hồi ba nhóm dữ liệu chính của HotelManagementApp: **Hóa đơn**, **Phiếu thuê / Phiếu đặt** và **Báo cáo doanh thu**.

## 1. Tổng quan cơ chế bảo vệ & phục hồi

| Nhóm dữ liệu | Bảo vệ trong ứng dụng & CSDL | Cách phục hồi |
| --- | --- | --- |
| **Hóa đơn** (`HOADON`, `CT_HOADON`) | Không có API/nút sửa hoặc xóa; FK `DeleteBehavior.Restrict`; trigger `TR_HoaDon_Immutable` và `TR_ChiTietHoaDon_Immutable` chặn mọi lệnh `UPDATE` / `DELETE` trực tiếp (`Msg 50001`). | Phục hồi toàn bộ CSDL từ bản sao lưu `.bak` bằng script bên dưới. |
| **Phiếu đặt phòng** (`PHIEUDATPHONG`) | Không có API xóa cứng (chỉ đổi trạng thái `Chưa nhận phòng` / `Đã nhận` / `Đã hủy`). | Nếu mất do sự cố DB, phục hồi từ bản sao lưu `.bak`. |
| **Phiếu thuê** (`PHIEUTHUE`, `CT_PHIEUTHUE`) | Hủy phiếu lập nhầm (`POST /api/stays/{id}/cancel`, quyền `cancel_stay` + `stays`) lưu bản sao JSON vào `NHATKY.BanSaoPhieuThue` trước khi xóa. | Xem JSON trong `NHATKY.BanSaoPhieuThue` để khôi phục thủ công 1 phiếu, hoặc phục hồi từ bản sao lưu `.bak`. |
| **Báo cáo doanh thu** (`BM5`, `BM11`) | BM5 chỉ ghi đè khi lập lại cùng kỳ; BM11 không lưu bảng riêng. | **BM5**: lập lại từ `HOADON` + `CT_HOADON` qua `POST /api/revenue-reports`. **BM11**: tự tính trực tiếp từ hóa đơn đã thanh toán. |

## 2. Sao lưu và phục hồi toàn bộ CSDL (Docker SQL Server)

Các script nằm trong thư mục `scripts/` và tự đọc `MSSQL_SA_PASSWORD` từ tệp `.env` (hoặc nhận qua tham số `-SaPassword` / biến môi trường `MSSQL_SA_PASSWORD`).

### Sao lưu (Backup)

```powershell
.\scripts\Backup-Database.ps1
```

Script thực hiện:
1. Tạo thư mục `/var/opt/mssql/backup` trong container `hotelmanagementapp-db-1`.
2. Chạy `BACKUP DATABASE [HotelManagementApp_Demo] ... WITH INIT, CHECKSUM`.
3. Tự kiểm tra tính toàn vẹn bằng `RESTORE VERIFYONLY ... WITH CHECKSUM`.
4. In ra đường dẫn tệp `.bak` (ví dụ: `/var/opt/mssql/backup/HotelManagementApp_Demo_20261226_175222.bak`).

Tùy chọn cho môi trường Production hoặc tên container khác:

```powershell
.\scripts\Backup-Database.ps1 -Container "hotelmanagementapp-db-1" -Database "HotelManagementApp"
```

### Phục hồi (Restore)

```powershell
.\scripts\Restore-Database.ps1 -BackupFile "/var/opt/mssql/backup/HotelManagementApp_Demo_20261226_175222.bak"
```

Script thực hiện:
1. Kiểm tra lại tệp `.bak` bằng `RESTORE VERIFYONLY ... WITH CHECKSUM`.
2. Chuyển CSDL sang `SINGLE_USER WITH ROLLBACK IMMEDIATE` để ngắt kết nối cũ.
3. Chạy `RESTORE DATABASE ... WITH REPLACE, CHECKSUM`.
4. Trả CSDL về chế độ `MULTI_USER`.

> **Lưu ý**: Lệnh `RESTORE ... WITH REPLACE` sẽ ghi đè toàn bộ dữ liệu hiện tại bằng dữ liệu tại thời điểm sao lưu. Nên sao lưu bản hiện tại trước khi phục hồi.

### Kiểm chứng sao lưu sang CSDL bản sao (không ghi đè CSDL gốc)

Với SQL Server cục bộ (Windows Authentication), có thể dùng sẵn script:

```powershell
sqlcmd -S localhost -E -C -b -d <TenCSDL> -i scripts/Verify-Recovery.sql
```

## 3. Khôi phục một phiếu thuê đã hủy nhầm

Khi lễ tân hủy phiếu thuê lập nhầm, hệ thống lưu bản sao JSON trong cột `NHATKY.BanSaoPhieuThue` (chứa `stay`, `details`, `room.TinhTrang`, `TrangThaiDat`).

1. Truy vấn bản sao trên SQL Server:

```sql
SELECT TOP 10 MaNhatKy, TenDangNhap, ThaoTac, DoiTuong, ThoiGian, BanSaoPhieuThue
FROM dbo.NHATKY
WHERE ThaoTac = N'Hủy phiếu thuê'
  AND BanSaoPhieuThue IS NOT NULL
ORDER BY MaNhatKy DESC;
```

2. Đối chiếu `MaPhong`, `NgayBatDauThue`, `MaDatPhong` để chắc chắn phòng hiện đang `Trống` và không trùng lịch mới.
3. Trong một giao dịch SQL (`BEGIN TRAN ... COMMIT`), dùng dữ liệu JSON để:
   - Chèn lại dòng `PHIEUTHUE` (dùng `SET IDENTITY_INSERT dbo.PHIEUTHUE ON` nếu cần giữ nguyên mã `MaPhieuThue`) và các dòng `CT_PHIEUTHUE`.
   - Cập nhật `PHONG.TinhTrang = N'Đang thuê'`.
   - Nếu `MaDatPhong` khác `NULL`, cập nhật `PHIEUDATPHONG.TrangThai = N'Đã nhận'`.

## 4. Lưu ý về Trigger bảo vệ hóa đơn

Migration `20261226105130_ProtectInvoicesFromModification` tạo hai trigger:
- `dbo.TR_HoaDon_Immutable` trên bảng `dbo.HOADON`
- `dbo.TR_ChiTietHoaDon_Immutable` trên bảng `dbo.CT_HOADON`

Cả hai trigger chặn trực tiếp `UPDATE` và `DELETE` với mã lỗi **`50001`**. Riêng `DatabaseBootstrap.Initialize` khi nạp `Seed-Demo.sql` trên CSDL demo hoàn toàn rỗng sẽ tạm tắt và bật lại hai trigger ngay trong cùng giao dịch khởi tạo; nếu giao dịch lỗi và rollback, trigger vẫn ở trạng thái bật.
