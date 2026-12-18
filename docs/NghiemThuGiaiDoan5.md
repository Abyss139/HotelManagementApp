# Báo cáo nghiệm thu Giai đoạn 5 · Báo cáo và quy định

- **Nhánh thực hiện:** `CNPM_QuocHuy`
- **Ngày nghiệm thu:** 18/12/2026
- **Phạm vi:** 7/7 đầu việc từ **5.1 → 5.7** theo [KeHoachThietKe.md](KeHoachThietKe.md)
- **Trạng thái chung:** **ĐẠT (7/7 đầu việc, 100% kiểm thử xanh)**

---

## 1. Đối chiếu chi tiết 7 đầu việc (5.1 → 5.7)

| Mã | Yêu cầu theo kế hoạch | Thành phần đã triển khai | Kết quả kiểm chứng |
|---|---|---|---|
| **5.1** | Quản lý loại phòng và giá theo ngày hiệu lực; giá mới đúng ngày và phiếu thuê cũ giữ giá chốt | `RulesService` ([RulesAndReports.cs](../src/HotelManagementApp.BUS/RulesAndReports.cs)), `RulesStore` ([RulesStore.cs](../src/HotelManagementApp.DAL/RulesStore.cs)), [RulesController.cs](../src/HotelManagementApp.Api/Controllers/RulesController.cs), [Rules.jsx](../client/src/Rules.jsx) | **Đạt** — Hẹn đổi giá (`DonGiaKeTiep`, `NgayDoiGia`): tra cứu phòng ngày mai hiển thị `180.000 đ`, phiếu thuê hiện tại giữ nguyên `150.000 đ`; chặn ngừng loại phòng đang có lượt thuê mở hoặc phiếu đặt chưa nhận (HTTP 400). |
| **5.2** | Quản lý loại khách, hệ số và giới hạn khách; thử cập nhật hồ sơ có loại khách đã ngừng nhận | `RulesStore.CreateGuestType` / `UpdateGuestType` / `UpdateMaxGuests` ([RulesStore.cs](../src/HotelManagementApp.DAL/RulesStore.cs)), [Rules.jsx](../client/src/Rules.jsx) | **Đạt** — Ngừng nhận loại khách giữ lịch sử, hồ sơ cũ vẫn cập nhật được khi giữ loại cũ; cập nhật `THAMSO.SoKhachToiDa` kiểm tra nguyên dương. |
| **5.3** | Thay đổi phụ thu QĐ6 theo thứ tự khách và ngày áp dụng; kiểm tra trùng dòng, tỷ lệ ngoài miền và sửa mức đã có hiệu lực | `RulesService.SaveSurchargesBatch`, `RulesStore.SaveSurchargesBatch` ([RulesStore.cs](../src/HotelManagementApp.DAL/RulesStore.cs)), [Rules.jsx](../client/src/Rules.jsx) | **Đạt** — Kiểm tra `2 ≤ KhachThu ≤ SoKhachToiDa`, tỷ lệ `0–100%` (lưu `0–1`), ngày từ hôm nay, chặn sửa mức đã hiệu lực (`NgayApDung <= today`) và rollback toàn lô khi có dòng lỗi. |
| **5.4** | Hiển thị giá trị cũ, giá trị mới, đơn vị và lỗi tại trường nhập; kiểm tra quyền thay đổi từng danh mục | [Rules.jsx](../client/src/Rules.jsx), [Program.cs](../src/HotelManagementApp.Api/Program.cs) | **Đạt** — Hiển thị rõ giá trị cũ → mới kèm đơn vị (`đ/ngày`, `×`, `khách/phòng`, `%`), báo lỗi ngay tại dòng/trường; API trả HTTP 403 khi lễ tân gọi `/api/rules` hoặc giám đốc gọi `/api/revenue-reports`. |
| **5.5** | Tổng hợp BM5 theo tháng thanh toán và loại phòng đã chốt; tách tiền phòng riêng với dịch vụ và cọc | `ReportStore.Generate` ([ReportStore.cs](../src/HotelManagementApp.DAL/ReportStore.cs)), [RevenueReportsController.cs](../src/HotelManagementApp.Api/Controllers/RevenueReportsController.cs) | **Đạt** — Lọc `HOADON.NgayThanhToan` theo tháng, nhóm theo `PHIEUTHUE.MaLoaiPhong`, cộng `CT_HOADON.ThanhTien` (không tính dịch vụ và cọc). |
| **5.6** | Tính tỷ lệ từng loại, xử lý tháng doanh thu bằng 0 và cập nhật cùng kỳ khi lập lại báo cáo | `RevenueCalculator.Compute` ([RulesAndReports.cs](../src/HotelManagementApp.BUS/RulesAndReports.cs)), `ReportStore.Generate` ([ReportStore.cs](../src/HotelManagementApp.DAL/ReportStore.cs)) | **Đạt** — Tháng rỗng trả tổng `0 đ`, mọi tỷ lệ `0%`; lập lại cùng `(Thang, Nam)` cập nhật trong cùng transaction, CSDL luôn giữ đúng 1 bản ghi `BAOCAODOANHTHU`. |
| **5.7** | Xem trước và in BM5, đối chiếu tổng trên màn hình, bản in và chi tiết hóa đơn | [Reports.jsx](../client/src/Reports.jsx) (`ReportPrintModal`) | **Đạt** — Xem bảng tổng hợp + hộp thoại xem trước & in A4, tổng khớp 100% với chi tiết hóa đơn. |

---

## 2. Đối chiếu số liệu nghiệm thu

- **Bộ dữ liệu hóa đơn gộp Giai đoạn 4 (Phòng A 562.500 đ + Phòng B 170.000 đ + dịch vụ 40.000 đ − cọc 100.000 đ = 672.500 đ):**
  - Tổng doanh thu tiền phòng BM5: **`732.500 đ`** (**Khớp 100%**)
  - Loại A: `562.500 đ` (`76,79%`) · Loại B: `170.000 đ` (`23,21%`) · Loại C: `0 đ` (`0%`)
  - Lập lại cùng kỳ: giữ nguyên `MaBaoCao`, tổng số bản ghi `BAOCAODOANHTHU` cho kỳ đó = **`1`**

---

## 3. Kết quả kiểm thử thực tế

| Bộ kiểm thử | Kết quả | Chi tiết |
|---|---|---|
| **UnitTests (xUnit)** | **20/20 Đạt** | Gồm 3 ca mới trong [Phase5RulesReportTests.cs](../tests/UnitTests/Phase5RulesReportTests.cs) |
| **IntegrationTests (xUnit + SQL Server)** | **8/8 Đạt** | Gồm [Phase5SqlTests.cs](../tests/IntegrationTests/Phase5SqlTests.cs) kiểm tra 5.1 → 5.7 và quyền 403 |
| **Frontend (ESLint / Prettier / Vitest / Vite)** | **Đạt (4/4 Vitest)** | 0 lỗi lint, format chuẩn, build sạch |
| **E2E (Playwright + Chrome + SQL Server)** | **8/8 Đạt (22.1s)** | Gồm [phase5.spec.js](../tests/E2ETests/phase5.spec.js) chạy QĐ6 + BM5 + xem trước in A4 |

