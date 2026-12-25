# Nhật ký lỗi do người dùng phát hiện

Mỗi phát hiện có mã riêng. Khi kiểm tra lại, cập nhật kết quả và trạng thái ngay trong mục tương ứng.

## UX-001 — Thông báo lọc giá dễ gây hiểu nhầm

**Ngày ghi nhận** 25/12/2026 · **Màn hình** Sơ đồ phòng (BM3) · **Mức độ** Thấp · **Trạng thái** Đang mở

### Cách tái hiện

1. Mở **Sơ đồ phòng** và nhấn **Đặt lại**.
2. Nhập **Giá từ** là `150000` và **Giá đến** là `100000`.

### Kết quả người dùng quan sát

> Giá phải từ 0 đ và giá đến phải lớn hơn hoặc bằng giá từ.

Hệ thống chặn khoảng giá đảo ngược là đúng. Tuy nhiên, cụm “Giá phải từ 0 đ” dễ khiến người dùng nghĩ rằng ô **Giá từ** bắt buộc phải nhập 0. Giá khởi điểm 150.000 đ hợp lệ nếu giá kết thúc bằng hoặc cao hơn mức này.

### Phương án 2 đã được chấp nhận

Giữ nguyên logic kiểm tra trong [Board.jsx](../client/src/Board.jsx#L170). Dùng thông báo chung sau cho cả trường hợp nhập giá âm và khoảng giá đảo ngược.

> Giá không được âm và giá đến phải lớn hơn hoặc bằng giá từ.

### Tiêu chí kiểm tra lại

| Giá từ (đ) | Giá đến (đ) | Kết quả mong đợi |
|---:|---:|---|
| 150.000 | 100.000 | Hiển thị thông báo chung ở trên. |
| -1 | 100.000 | Hiển thị thông báo chung ở trên. |
| 0 | -1 | Hiển thị thông báo chung ở trên. |
| -100.000 | -150.000 | Hiển thị thông báo chung ở trên. |
| 0 | 100.000 | Chấp nhận mức giá bắt đầu bằng 0 đ. |
| 150.000 | 150.000 | Cho phép lọc theo đúng mức 150.000 đ. |
| 150.000 | 200.000 | Cho phép lọc từ 150.000 đến 200.000 đ. |
| 150.000 | Để trống | Cho phép lọc các phòng có giá từ 150.000 đ trở lên. |

**Kiểm tra lại** — Chưa thực hiện. Đã đối chiếu nội dung thông báo trong mã nguồn.

## UX-002 — Cho phép xem lại và sửa thông tin trước khi nhận phòng

**Ngày ghi nhận** 25/12/2026 · **Màn hình** Nhận phòng (BM2) · **Mức độ đề xuất** Trung bình · **Trạng thái** Đã thống nhất phương án, chưa triển khai

### Tình huống và bất tiện

1. Mở phiếu đặt đến ngày nhận, chọn **Nhận phòng** và nhập ba khách lưu trú.
2. Nhấn **Xác nhận nhận phòng**. Khi xem danh sách trên phiếu thuê, lễ tân phát hiện đã chọn nhầm một khách.
3. Phiếu đã được lưu. **Hoàn tất** chỉ đóng cửa sổ. Lễ tân không thể quay lại thay khách ngay trên phiếu. Muốn hủy và lập lại, người dùng cần quyền hủy và phiếu phải chưa phát sinh dịch vụ, chưa thanh toán.

Chọn nhầm khách có thể làm sai lịch sử lưu trú và số tiền phải thu nếu loại khách thay đổi.

### Phương án đã thống nhất

Áp dụng cho cả nhận phòng trực tiếp và nhận từ phiếu đặt. Sau khi nhập thông tin, nhấn **Xem trước phiếu thuê** để kiểm tra phòng, ngày thuê, tiền cọc nếu có, số khách và thông tin từng người, gồm cả loại khách. Tại đây có hai lựa chọn.

- **Quay lại sửa** mở lại biểu mẫu và giữ nguyên dữ liệu đã nhập.
- **Xác nhận nhận phòng** kiểm tra lại điều kiện và lưu phiếu khi hợp lệ.

Giữ nguyên quy trình hủy đối với phiếu đã lưu. [Đặc tả](Nhom4QLKS.docx) mục 2.1.2.4, 2.1.3.2 và 2.2.3 có yêu cầu kiểm tra, xác nhận và hỗ trợ hủy phiếu thuê. Bước xem trước là đề xuất cải tiến trải nghiệm.

### Tiêu chí kiểm tra lại

- [ ] Xem trước, quay lại hoặc đóng trước khi xác nhận không tạo phiếu thuê, không đổi trạng thái phòng hay phiếu đặt.
- [ ] Quay lại thay khách thứ hai vẫn giữ thông tin các khách khác, ngày thuê và tiền cọc. Bản xem trước cập nhật đúng danh sách mới.
- [ ] Xác nhận thành công chỉ tạo một phiếu thuê với danh sách đã sửa. Khách bị thay không có lượt lưu trú từ phiếu này.
- [ ] Thử cả hai luồng nhận phòng. Sau khi lưu, quyền và điều kiện hủy phiếu vẫn giữ nguyên.

## NV-001 — Kiểm tra một khách lưu trú ở hai phòng trùng thời gian

**Ngày ghi nhận** 25/12/2026 · **Trạng thái** Đã xác nhận hai lượt thuê chồng thời gian, đã chọn phương án cảnh báo, chưa triển khai

**Bằng chứng** — Ảnh Khách hàng → Lịch sử do người thử cung cấp hiển thị cùng mã KH1006 và cùng giấy tờ trên hai phiếu thuê. Cả hai đều chưa ghi nhận ngày trả thực tế.

| Phiếu thuê | Phòng | Ngày nhận | Trả dự kiến |
|---|---|---|---|
| PT1002 | 101 | 25/12/2026 | 26/12/2026 |
| PT1003 | 102 | 25/12/2026 | 28/12/2026 |

**Cách tái hiện** — Cho khách ở cùng người khác tại phòng 101. Khi chưa trả phòng 101, sửa ngày nhận của phiếu đặt phòng 102 thành cùng ngày và xác nhận nhận phòng với khách đó. Tra cứu mã khách trong Lịch sử. Hai lượt cùng bắt đầu ngày 25/12 và chồng lịch đến ngày trả dự kiến 26/12 của phòng 101.

**Phương án đã chọn** — Cho phép một người đứng tên đặt nhiều phòng. Khi nhận phòng, cảnh báo ngay lần đầu phát hiện khách trong danh sách lưu trú đang có lượt thuê chưa trả ở phòng khác, kể cả khách được điền sẵn từ phiếu đặt.

> Khách KH1006 đang lưu trú tại phòng 101, dự kiến trả ngày 26/12/2026. Bạn có muốn thêm khách này vào phòng 102 không?

- **Kiểm tra lại** — Quay về dòng khách để sửa, giữ nguyên thông tin khác.
- **Vẫn tiếp tục** — Giữ khách trong danh sách và cho phép hoàn tất nhận phòng. Không lặp lại cảnh báo cho cùng khách và cùng lượt thuê trong lần nhập này nếu thông tin không đổi.

**Kiểm tra lại** — Không cảnh báo khi khách chỉ đứng tên đặt nhiều phòng hoặc đã trả phòng cũ. Nếu chọn trùng khách ngay trong cùng một phiếu thuê, vẫn chặn theo BM2 mục 2.2.3.

## NV-002 — Không thể điều chỉnh dịch vụ ghi nhầm trên phiếu thuê

**Ngày ghi nhận** 25/12/2026 · **Trạng thái** Đã chọn phương án sửa và xóa trước khi thanh toán, chưa triển khai

**Cách tái hiện** — Mở phòng đang thuê → Lịch phòng → chọn phiếu thuê → chọn dịch vụ và số lượng → Ghi dịch vụ. Ví dụ khách dùng 1 chai nước nhưng lễ tân ghi 2 chai. Không có nút sửa số lượng hay hủy riêng dòng đã lưu. Khách có thể bị tính thừa tiền.

**Đối chiếu** — [Đặc tả](Nhom4QLKS.docx) mục 1.3.3 yêu cầu lưu vết để đối soát. Mục 4.4.9 quy định số lượng dương. Chưa thấy quy trình xử lý sai sót trên phiếu thuê. [API phiếu thuê](../src/HotelManagementApp.Api/Controllers/StaysController.cs#L31) chỉ hỗ trợ xem và ghi thêm dịch vụ.

**Phương án đã chọn** — Trước khi xác nhận thanh toán, lễ tân có thể sửa hoặc xóa từng dòng dịch vụ trên phiếu thuê, kể cả khi khách đã xem trước hóa đơn. Không cần lập phiếu riêng hoặc nhập lý do.

- **Sửa** — Cho phép đổi dịch vụ hoặc số lượng. Chọn **Lưu** để tính lại tiền hoặc **Hủy** để giữ nguyên. Nếu chỉ sửa số lượng, giữ đơn giá đã ghi.
- **Xóa** — Hỏi “Bạn có chắc chắn muốn xóa dịch vụ này?” với hai lựa chọn **Hủy** và **Xóa**. Chỉ xóa dòng đã chọn.
- Sau mỗi thay đổi, cập nhật tổng tiền và yêu cầu xem lại hóa đơn mới trước khi chốt. Sau khi thanh toán, khóa cả sửa và xóa.

**Kiểm tra lại** — Sửa 2 chai thành 1, xóa một trong hai dòng trùng và thử hủy thao tác. Đối chiếu tổng tiền trên phiếu, bản xem trước, hóa đơn và lịch sử. Không cho chốt bản xem trước đã cũ hoặc sửa, xóa dịch vụ sau thanh toán.

## UX-003 — Xem chi tiết dịch vụ từng phòng trước khi thanh toán

**Màn hình** Hóa đơn → Lập hóa đơn → Xem trước hóa đơn (BM4) · **Trạng thái** Đã thống nhất phương án, chưa triển khai

**Bất tiện** — Chọn một phòng có dịch vụ rồi bấm **Xem trước hóa đơn**. Bản xem trước chỉ hiển thị tổng tiền dịch vụ của phòng. Để đối chiếu từng khoản với khách trước khi thu tiền, lễ tân phải quay về Sơ đồ phòng và mở lại phiếu thuê.

**Phương án** — Thêm nút **Xem chi tiết dịch vụ** bên cạnh tổng tiền dịch vụ của từng phòng. Gộp các lần ghi theo UX-006, hiển thị tên dịch vụ, tổng số lượng, đơn vị tính, đơn giá, thành tiền và tổng tiền của phòng. Cho phép mở từng nhóm để **Sửa** hoặc **Xóa** từng lần ghi theo NV-002 trước khi chốt. Sau mỗi thay đổi, cập nhật bản xem trước để khách kiểm tra lại trước khi lễ tân xác nhận thanh toán.

**Tiêu chí kiểm tra lại**

- [ ] Với ví dụ phòng 101, gộp 5 lần ghi thành 3 dòng gồm nước suối × 17 chai (15 + 1 + 1), đưa đón × 1 lượt và giặt ủi × 1 kg. Tổng vẫn là 445.000 đ.
- [ ] Khi gộp nhiều phòng, mỗi nút chỉ mở dịch vụ của phòng tương ứng. Phòng không có dịch vụ hiển thị 0 đ.
- [ ] Xóa một dòng nước suối 10.000 đ thì tổng dịch vụ phòng 101 còn 435.000 đ và tổng phải thu giảm 10.000 đ. Không thay đổi các phòng khác.
- [ ] Đóng chi tiết vẫn giữ các phòng đã chọn và thông tin người thanh toán. Xem chi tiết không chốt hóa đơn hay trả phòng.

## UX-004 — Cột phụ thu chưa thể hiện hệ số khách trong phép tính

**Màn hình** Hóa đơn → Xem trước hóa đơn (BM4) · **Trạng thái** Đã thống nhất phương án, chưa triển khai

Phòng 101 có giá chốt 150.000 đ. Cách ghi “25% · 56.250 đ” cạnh giá chốt dễ khiến người đọc hiểu rằng 56.250 đ là 25% của 150.000 đ. Hệ số ×1,5 ở cột kế bên cũng được áp dụng cho phụ thu.

**Phương án đã chọn** — Tách tỷ lệ phụ thu, hệ số khách và tiền phụ thu thành ba cột riêng. Giữ nguyên cách tính theo QĐ4. Ví dụ cho phòng 101 thuê một ngày

| Giá chốt | Tỷ lệ phụ thu | Hệ số khách | Tiền phụ thu | Đơn giá áp dụng |
|---:|---:|---:|---:|---:|
| 150.000 đ | 25% | ×1,5 | 56.250 đ | 281.250 đ |

Ghi rõ tiền phụ thu đã nằm trong tiền phòng. Trong ví dụ này, tiền phụ thu là 150.000 đ × 1,5 × 25% = 56.250 đ.

**Căn cứ** — [Đặc tả](Nhom4QLKS.docx) mục 2.1.2.4 yêu cầu trình bày rõ từng khoản. Mục 2.2.5 quy định cách tính theo QĐ4. Việc tách ba cột là lựa chọn trình bày của nhóm.

**Kiểm tra lại** — Với cùng giá, tỷ lệ và một ngày thuê, hệ số 1 cho phụ thu 37.500 đ, hệ số 1,5 cho 56.250 đ. Khi thuê nhiều ngày, thể hiện số ngày nếu hiển thị phụ thu cả kỳ. Tổng tiền không đổi.

## UX-005 — Cho phép tra cứu lịch sử mà không cần nhập khách hàng

**Màn hình** Khách hàng → Lịch sử · **Trạng thái** Đề xuất cập nhật đặc tả nhóm, chưa triển khai

**Bất tiện** — Khi chỉ chọn **Từ ngày** rồi bấm **Tra cứu**, người dùng mới biết phải nhập từ khóa qua thông báo “Hãy nhập từ khóa tìm kiếm.”

**Phương án** — Trường **Khách hàng** là tùy chọn, không thêm dấu sao. Cho phép tra cứu lịch sử của tất cả khách theo **Từ ngày**, **Đến ngày** hoặc cả hai. Nếu nhập từ khóa khách hàng, kết hợp từ khóa với các mốc ngày đã chọn. Cập nhật [đặc tả của nhóm](Nhom4QLKS.docx) mục 2.2.9, bước B2 để bỏ yêu cầu bắt buộc nhập từ khóa.

**Kiểm tra lại** — Để trống **Khách hàng**, chỉ chọn **Từ ngày** 26/12/2026 rồi bấm **Tra cứu**. Hiển thị các lượt có ngày nhận từ 26/12/2026 trở đi hoặc thông báo không có kết quả. Không báo thiếu từ khóa. Thử thêm trường hợp chỉ chọn ngày kết thúc, chọn cả hai ngày và kết hợp với từ khóa khách hàng.

## UX-006 — Gộp dịch vụ ghi nhiều lần thành một dòng

**Màn hình** Phiếu thuê → Dịch vụ phát sinh và bản xem trước hóa đơn (UX-003) · **Trạng thái** Đã ghi nhận, chưa triển khai

**Bất tiện** — Mỗi lần ghi thêm một chai nước, danh sách lại dài thêm một dòng. Lễ tân và khách phải tự cộng số lượng để kiểm tra.

**Phương án** — Trong cùng phiếu thuê, các lần ghi cùng mã dịch vụ, đơn vị tính và đơn giá hiển thị trên một dòng. Cộng số lượng và thành tiền. Tách dòng khi đơn giá khác nhau. Giữ dữ liệu từng lần ghi để có thể mở chi tiết, đối chiếu và điều chỉnh theo NV-002.

**Kiểm tra lại**

- [ ] Ghi 1 chai nước suối giá 10.000 đ hai lần. Chỉ hiển thị **Nước suối × 2 chai — 20.000 đ**.
- [ ] Ghi thêm 8 chai cùng giá. Dòng trên cập nhật thành **Nước suối × 10 chai — 100.000 đ**.
- [ ] Xóa một lần ghi 1 chai trong phần chi tiết. Dòng gộp còn 9 chai, thành tiền 90.000 đ.
- [ ] Không gộp dịch vụ giữa các phòng hoặc tính thêm tiền lần nữa khi mở chi tiết.

## UX-007 — Đặt ô tích và nhãn “Cơ quan thanh toán” trên cùng một dòng

**Màn hình** Hóa đơn → Lập hóa đơn → Chọn các phòng cần thanh toán · **Trạng thái** Đã ghi nhận, chưa triển khai

**Hiện tại** — Ô tích nằm ở dòng trên, nhãn “Cơ quan thanh toán” nằm ở dòng dưới.

**Mong đợi** — Đặt ô tích ngay bên trái nhãn, căn giữa theo chiều dọc trên cùng một dòng như sau: ☑ Cơ quan thanh toán

**Kiểm tra lại** — Khi tích hoặc bỏ tích, ô và nhãn vẫn cùng dòng. Nhấn vào nhãn cũng bật hoặc tắt lựa chọn và hiện hoặc ẩn các trường thông tin cơ quan tương ứng.

## NV-003 — Thêm mục Doanh thu dịch vụ bên cạnh Doanh thu tiền phòng

**Màn hình** Báo cáo · **Trạng thái** Đề xuất mở rộng, chưa triển khai

**Bố cục đề xuất** — Đặt hai tab **Doanh thu tiền phòng** và **Doanh thu dịch vụ** cạnh nhau. Giữ nguyên tháng, năm đã chọn khi chuyển tab. Tab tiền phòng giữ nguyên cách tính và tỷ lệ theo loại phòng của BM5.

**Tab Doanh thu dịch vụ** — Tổng hợp theo từng dịch vụ, hiển thị tên, đơn vị tính, tổng số lượng, thành tiền và tổng doanh thu dịch vụ trong kỳ. Chỉ tính dịch vụ trên hóa đơn đã thanh toán trong tháng được chọn, dùng đơn giá ghi nhận khi sử dụng dịch vụ.

**Kiểm tra lại** — Với kỳ chỉ có một hóa đơn gồm 281.250 đ tiền phòng và 445.000 đ dịch vụ, hai tab lần lượt hiển thị 281.250 đ và 445.000 đ. Kiểm tra hóa đơn gộp nhiều phòng không làm tính trùng dịch vụ và tháng không có dịch vụ hiển thị tổng 0 đ.

## UX-008 — Mở hộp thoại sửa dịch vụ ngay giữa màn hình

**Màn hình** Dịch vụ → Sửa · **Trạng thái** Đã chọn phương án 2, chưa triển khai

**Bất tiện** — Khi bấm **Sửa** ở cuối danh sách, biểu mẫu xuất hiện phía trên bảng, ngoài vùng đang xem. Người dùng dễ tưởng nút không hoạt động.

**Phương án** — Mở hộp thoại giữa màn hình với dữ liệu của dòng đã chọn. Giữ vị trí cuộn của danh sách. Sau khi **Lưu dịch vụ** thành công hoặc **Hủy**, đóng hộp thoại và đưa con trỏ về nút **Sửa** của dòng đó.

**Ràng buộc** — Giữ nguyên phân quyền và [BM8, QĐ8 mục 2.2.10](Nhom4QLKS.docx). Mã dịch vụ chỉ đọc. Giữ kiểm tra trường bắt buộc, tên trùng, đơn giá dương và trạng thái hợp lệ. Giá mới chỉ áp dụng cho lần sử dụng sau khi thay đổi.

**Kiểm tra lại** — Bấm **Sửa** ở dòng cuối, kiểm tra hộp thoại hiện ngay và đúng dịch vụ. Hủy không làm thay đổi dữ liệu. Khi nhập sai, giữ dữ liệu và đưa con trỏ đến ô lỗi đầu tiên. Khi lưu thành công, bảng cập nhật đúng dòng và giữ vị trí cuộn.
