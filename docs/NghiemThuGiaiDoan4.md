# Báo cáo nghiệm thu Giai đoạn 4 · Dịch vụ và thanh toán

- **Nhánh thực hiện:** `CNPM_QuocHuy`
- **Ngày nghiệm thu:** 18/12/2026
- **Phạm vi:** 8/8 đầu việc từ **4.1 → 4.8** theo [KeHoachThietKe.md](KeHoachThietKe.md)
- **Trạng thái chung:** **ĐẠT (8/8 đầu việc, 100% kiểm thử xanh)**

---

## 1. Đối chiếu chi tiết 8 đầu việc (4.1 → 4.8)

| Mã | Yêu cầu theo kế hoạch | Thành phần đã triển khai | Kết quả kiểm chứng |
|---|---|---|---|
| **4.1** | Thêm, sửa, ngừng cung cấp dịch vụ BM8; chỉ cho chọn dịch vụ đang cung cấp khi ghi phát sinh | `ServiceCatalogService` ([BillingServices.cs](../src/HotelManagementApp.BUS/BillingServices.cs)), `ServiceStore` ([ServiceStore.cs](../src/HotelManagementApp.DAL/ServiceStore.cs)), [ServicesController.cs](../src/HotelManagementApp.Api/Controllers/ServicesController.cs), [Services.jsx](../client/src/Services.jsx) | **Đạt** — Kiểm tra trùng tên không phân biệt hoa/thường, ngừng cung cấp giữ lịch sử, `GET /api/services?activeOnly=true` lọc dịch vụ đang cung cấp và chặn ghi dịch vụ đã ngừng (HTTP 400). |
| **4.2** | Ghi từng lần dùng dịch vụ cho phiếu đang thuê; lưu thời điểm, số lượng, đơn giá và thành tiền tại lúc ghi | `ServiceStore.RecordUsage` ([ServiceStore.cs](../src/HotelManagementApp.DAL/ServiceStore.cs)), `POST/GET /api/stays/{id}/services` ([StaysController.cs](../src/HotelManagementApp.Api/Controllers/StaysController.cs)), `StayReceipt` ([main.jsx](../client/src/main.jsx)) | **Đạt** — Khóa dòng `PHIEUTHUE` (`UPDLOCK, HOLDLOCK`), chốt `DonGiaSuDung` & `ThanhTien` tại thời điểm ghi; đổi giá dịch vụ sau đó không làm thay đổi khoản đã ghi. |
| **4.3** | Tính số ngày thuê, phụ thu theo số khách và hệ số khách cao nhất (trả cùng ngày, khách thứ 3, khách nước ngoài) | `BillingCalculator` ([BillingCalculator.cs](../src/HotelManagementApp.BUS/BillingCalculator.cs)), [Phase4BillingTests.cs](../tests/UnitTests/Phase4BillingTests.cs) | **Đạt** — Trả cùng ngày tính 1 ngày, cộng phụ thu theo thứ tự khách có hiệu lực, nhân hệ số khách cao nhất, làm tròn nửa đồng lên (`MidpointRounding.AwayFromZero`). |
| **4.4** | Xem trước BM4 bằng hàm tính tiền dùng chung; tách tiền phòng, phụ thu, dịch vụ, cọc và còn phải thu | `InvoiceStore.Preview` ([InvoiceStore.cs](../src/HotelManagementApp.DAL/InvoiceStore.cs)), `POST /api/invoices/preview` ([InvoicesController.cs](../src/HotelManagementApp.Api/Controllers/InvoicesController.cs)), [Invoices.jsx](../client/src/Invoices.jsx) | **Đạt** — Dùng chung `BillingCalculator.Calculate`, tách rõ từng khoản và cảnh báo nếu tiền cọc vượt tổng chi phí. |
| **4.5** | Gộp nhiều phòng trên một hóa đơn; đối chiếu số tiền nhiều khách và nhiều lần dùng dịch vụ | `InvoiceStore.Preview` & `CreateInvoice` ([InvoiceStore.cs](../src/HotelManagementApp.DAL/InvoiceStore.cs)), [Invoices.jsx](../client/src/Invoices.jsx) | **Đạt** — Tổng hợp riêng dịch vụ và cọc theo từng phiếu thuê trước khi cộng hóa đơn, không bị nhân đôi khi nhiều khách. |
| **4.6** | Chốt hóa đơn, chi tiết, phiếu thuê và tình trạng phòng trong một giao dịch; thử nhấn đúp và ghi dịch vụ khi đang thanh toán | `InvoiceStore.CreateInvoice` ([InvoiceStore.cs](../src/HotelManagementApp.DAL/InvoiceStore.cs)) | **Đạt** — Khóa `PHIEUTHUE` và `PHONG` theo thứ tự mã tăng dần; phát hiện tổng thay đổi sau xem trước (`ExpectedTotal`) → 409; 2 yêu cầu thanh toán đồng thời → 1 OK + 1 409; ghi dịch vụ sau thanh toán → 409; phòng trả về `Trống`. |
| **4.7** | In và in lại BM4 từ số liệu đã chốt sau khi đổi giá; bản in A4 | `GET /api/invoices`, `GET /api/invoices/{id}` ([InvoicesController.cs](../src/HotelManagementApp.Api/Controllers/InvoicesController.cs)), `InvoicePrintModal` ([Invoices.jsx](../client/src/Invoices.jsx)) | **Đạt** — Đọc trực tiếp từ `HOADON`, `CT_HOADON`, `CT_SUDUNGDICHVU`; sau khi đổi giá phòng A lên 999.000 đ, in lại hóa đơn cũ vẫn giữ nguyên 732.500 đ tiền phòng và 672.500 đ tổng thu. |
| **4.8** | Hiển thị ngày trả, trạng thái và mã hóa đơn trên BM7; kiểm tra tổng tiền hóa đơn nhiều phòng | `GuestStore.SearchHistory` ([GuestStore.cs](../src/HotelManagementApp.DAL/GuestStore.cs)), [Guests.jsx](../client/src/Guests.jsx) | **Đạt** — Hiển thị ngày thanh toán thực tế, `HD{id}`, trạng thái `Đã thanh toán`, tách rõ cột **Tiền phòng** riêng (562.500 đ) và **Tổng hóa đơn** (672.500 đ). |

---

## 2. Đối chiếu số liệu nghiệm thu (Mục 5 & Mục 7)

- **Phòng A (150.000 đ, 3 khách có 1 khách nước ngoài, 2 ngày, dịch vụ 40.000 đ, cọc 100.000 đ):**
  - Đơn giá áp dụng: `150.000 × 1,25 × 1,5 = 281.250 đ`
  - Tiền phòng: `281.250 × 2 = 562.500 đ`
  - Còn phải thu: `562.500 + 40.000 − 100.000 = 502.500 đ` (**Khớp 100%**)
- **Gộp thêm Phòng B (170.000 đ, 2 khách nội địa, trả trong ngày = 1 ngày, không dịch vụ/cọc):**
  - Tổng tiền phòng: `562.500 + 170.000 = 732.500 đ` (khớp ngưỡng BM5 giai đoạn 5)
  - Tổng còn phải thu: `732.500 + 40.000 − 100.000 = 672.500 đ` (**Khớp 100%**)

---

## 3. Kết quả kiểm thử thực tế

| Bộ kiểm thử | Kết quả | Chi tiết |
|---|---|---|
| **UnitTests (xUnit)** | **17/17 Đạt** | Gồm 5 ca mới trong [Phase4BillingTests.cs](../tests/UnitTests/Phase4BillingTests.cs) |
| **IntegrationTests (xUnit + SQL Server)** | **7/7 Đạt** | Gồm [Phase4SqlTests.cs](../tests/IntegrationTests/Phase4SqlTests.cs) kiểm tra 4.1 → 4.8 và thanh toán đồng thời |
| **Frontend (ESLint / Prettier / Vitest / Vite)** | **Đạt (4/4 Vitest)** | 0 lỗi lint, format chuẩn, build sạch |
| **E2E (Playwright + Chrome + SQL Server)** | **7/7 Đạt (23.1s)** | Gồm [phase4.spec.js](../tests/E2ETests/phase4.spec.js) chạy trọn luồng BM8 → ghi dịch vụ → BM4 → BM7 |

