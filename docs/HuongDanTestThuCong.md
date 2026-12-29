# Hotel Desk · Hướng dẫn thao tác và kiểm thử thủ công

[Mở web](http://localhost:8080/) · [Kiểm tra API](http://localhost:8080/api/health) · [Hai lỗi đã ghi nhận](BaoCaoLoiVaKiemThuBoSung.md)

Đây là kế hoạch để người dùng tự thử bản Demo. Đánh dấu mỗi ô sau khi đã đối chiếu kết quả. Dữ liệu Demo **được lưu sau khi tải lại trang**. Dùng thông tin giả, ghi lại mã phiếu và tránh sửa tài khoản đang dùng. Không ghi mật khẩu vào tài liệu này.

## 1. Các nút theo màn hình

Quyền thực tế phụ thuộc nhóm đang chọn. Nếu thiếu menu, kiểm tra vai trò trước. Trên bản mặc định, lễ tân lập báo cáo, giám đốc quản lý danh mục và quản trị viên phân quyền. Khách lưu trú có hồ sơ riêng, chưa có cổng tự đăng nhập.

| Màn hình | Nút và tác dụng |
|---|---|
| Đăng nhập | **Đăng nhập** mở phiên. **Lưu mật khẩu** xác nhận đổi mật khẩu rồi đăng nhập lại. Nếu có nhiều nhóm, chọn một nhóm và bấm **Tiếp tục**. **Quay lại** rời bước đổi mật khẩu tự nguyện. |
| Thanh tài khoản | **Vai trò hiện tại** chuyển nhóm nếu tài khoản có nhiều nhóm. Hai biểu tượng **Đổi mật khẩu** và **Đăng xuất** quản lý phiên. Rê chuột lên biểu tượng để xem tên. |
| Sơ đồ phòng | Lọc bằng số, loại, ngày nhận/trả, giá từ/đến. **Tất cả**, **Trống**, **Đang thuê**, **Đã đặt**, **Đang dọn dẹp** lọc trạng thái. **Đặt lại** xóa bộ lọc. **Thẻ phòng** và **Danh sách** đổi bố cục. Nhấn thẻ hoặc **Chi tiết** để mở phòng. Các ô thống kê cho biết số phòng và công suất. |
| Chi tiết phòng | Chọn một dòng trong **Lịch phòng** để mở phiếu. **Đặt phòng** tạo phiếu đặt, **Nhận phòng** lập phiếu thuê trực tiếp khi đủ điều kiện. **×** đóng cửa sổ. |
| Phiếu đặt | **Chọn phòng** trở về sơ đồ. **Xem phiếu** mở phiếu có sẵn. **Sửa phiếu** chỉnh phiếu chưa nhận còn hạn. **Nhận phòng** xuất hiện khi đến đúng ngày nhận và có quyền. |
| Form đặt | Gõ tên, CCCD hoặc điện thoại rồi nhấn kết quả để điền hồ sơ. **Xem trước** kiểm tra, **Quay lại** chỉnh thông tin, **Lưu phiếu đặt** ghi vào dữ liệu. |
| Form nhận | **Thêm khách** tạo dòng khách lưu trú. **Xóa khách** bỏ dòng tương ứng. **Quay lại** trở về bước trước. **Xác nhận nhận phòng** tạo lượt thuê. |
| Phiếu thuê | Chọn dịch vụ và số lượng rồi bấm **Ghi dịch vụ**. **In phiếu** mở hộp thoại in. **Thanh toán** chuyển sang hóa đơn. **Hoàn tất** đóng phiếu. |
| Hủy phiếu thuê | **Hủy phiếu lập nhầm** mở phần lý do. **Giữ phiếu** bỏ thao tác hủy. **Xác nhận hủy phiếu** hủy lượt thuê đủ điều kiện. Cần cả quyền lập phiếu thuê và `cancel_stay`. Đây là thao tác trên phiếu thuê. |
| Khách hàng | **Hồ sơ khách → Tìm** theo mã, tên, giấy tờ hoặc điện thoại. **Thêm khách hàng**, **Sửa**, **Lưu hồ sơ**, **Hủy** quản lý hồ sơ. **Lịch sử → Tra cứu** lọc lượt ở theo khách và ngày. **Trước / Sau** chuyển trang. |
| Hóa đơn | **Lập hóa đơn** cho phép tích chọn một hoặc nhiều phòng. **Xem trước hóa đơn** tính thử. **Xác nhận thanh toán** chốt tiền và trả phòng. **In hóa đơn (A4)** mở hộp in. **Hoàn tất** đóng bản xem. **Hóa đơn đã lập → Xem / In lại** mở chứng từ cũ. |
| Báo cáo | Chọn tháng, năm và bấm **Lập báo cáo tháng**. **Xem trước và in** mở bản vừa lập. **Xem / In** mở kỳ đã lưu. **In báo cáo (A4)** mở hộp in, **Hoàn tất** đóng bản xem. |
| Nhập Excel | **Tải tệp mẫu (.xlsx)** lấy mẫu phiếu thuê. **Chọn tệp Excel → Xem trước** kiểm tra từng dòng. **Xác nhận nhập lô** ghi các phiếu hợp lệ của cả lô. |
| Danh mục phòng | **Thêm dòng** nhập thêm phòng, **Xóa dòng** bỏ dòng đang nhập. **Lưu danh mục** ghi các phòng mới. |
| Dịch vụ | **Thêm dịch vụ**, **Sửa**, **Lưu dịch vụ**, **Hủy** quản lý tên, đơn vị, giá và trạng thái. **Ngừng cung cấp / Mở lại** thay đổi khả năng chọn dịch vụ. |
| Quy định | **Loại phòng & Giá → Thêm loại phòng / Sửa** đặt giá và lịch đổi giá. **Loại khách & Hệ số → Thêm loại khách / Sửa** đặt hệ số. **Giới hạn khách** chỉnh sức chứa. **Xác nhận lưu** ghi thay đổi, **Hủy** bỏ chỉnh sửa khi có. |
| Quy định → Phụ thu | **Thêm dòng**, **Xóa dòng phụ thu** chỉnh bảng theo thứ tự khách, tỷ lệ và ngày áp dụng. **Xác nhận lưu phụ thu** ghi bảng. |
| Quản trị → Tài khoản | **Tạo tài khoản** nhập thông tin và chọn nhóm. **Chỉnh sửa** đổi nhóm, bật/tắt **Tạm khóa tài khoản** hoặc yêu cầu đổi mật khẩu. **Lưu tài khoản** ghi thay đổi, **Hủy** bỏ sửa. |
| Quản trị → Phân quyền | Chọn nhóm, đánh dấu hoặc bỏ quyền rồi **Lưu quyền**. Thay đổi áp dụng cho cả nhóm. **Nhật ký** dùng để đối chiếu hoạt động. |
| Khi có lỗi tải trang | **Thử lại** tải lại trang. Kiểm tra phiếu đã lưu trước khi gửi lại để tránh tạo trùng. |

## 2. Chuẩn bị dữ liệu

Đăng nhập bằng **reception**. Chọn hai phòng trống P và Q không vướng lịch hôm nay đến ngày mai, ưu tiên P loại A. Dùng ngày Việt Nam. Ví dụ dùng khách giả An, Bình, Chi với giấy tờ TEST001, TEST002, TEST003 và số 0900000101, 0900000102, 0900000103. Nếu đã có hồ sơ cùng giấy tờ, chọn mã khác. Ghi số phòng thực tế thay cho P và Q.

## 3. Lễ tân · Thử theo thứ tự

- [ ] **01 · Tra cứu.** Lọc phòng loại A, chọn ngày và giá, chuyển Thẻ phòng ↔ Danh sách. Hai chế độ phải cho cùng tập phòng. Thử số phòng không tồn tại, sau đó Đặt lại để khôi phục danh sách.
- [ ] **02 · Hồ sơ.** Vào Khách hàng → Thêm khách hàng. Tạo An nội địa, tìm theo giấy tờ, sửa địa chỉ, lưu và tải lại. Thử thêm khách trùng giấy tờ. Kiểm tra không có hai hồ sơ trùng. Tạo Bình nội địa và Chi nước ngoài.
- [ ] **03 · Đặt trước.** Chọn P → Đặt phòng → tìm An → hôm nay đến mai, 3 khách, cọc 100.000 đ. Xem trước → Quay lại → kiểm tra dữ liệu → Xem trước → Lưu phiếu đặt. Ghi mã phiếu. Mở Phiếu đặt → Xem phiếu → Sửa phiếu, chỉnh ghi chú và kiểm tra lại.
- [ ] **04 · Trùng lịch.** Thử đặt P trùng ngày ở cửa sổ khác. Web phải chặn hoặc báo xung đột. Xem lịch P để chắc chắn chỉ có một phiếu. Thử ngày trả bằng ngày nhận, kiểm tra thông báo.
- [ ] **05 · Nhận từ phiếu.** Phiếu đặt → Xem phiếu → Nhận phòng. Chọn An, thêm Bình và Chi. Thử xóa rồi thêm lại Chi, thêm quá giới hạn hoặc dùng trùng giấy tờ. Sửa hợp lệ và xác nhận. P chuyển sang Đang thuê, cọc được giữ. In phiếu rồi đóng hộp in.
- [ ] **06 · Dịch vụ.** Mở lượt thuê P từ Lịch phòng. Chọn một dịch vụ, ghi lại đơn giá, nhập 2 và Ghi dịch vụ một lần. Mở lại phiếu để kiểm tra số lượng và thành tiền. Thử 0, không được phát sinh thêm tiền.
- [ ] **07 · Đối chiếu tiền.** Từ phiếu P chọn Thanh toán. Điền người trả, địa chỉ, ngày hôm nay rồi Xem trước hóa đơn. Chưa chốt. Với giá mặc định và nhận/trả cùng ngày, tiền phòng phải là 150.000 × 1,25 × 1,5 = **281.250 đ**. Còn thu **181.250 đ + tiền dịch vụ**. Nếu đã đổi quy định, tính theo giá và hệ số thực tế.
- [ ] **08 · Nhận trực tiếp và gộp phòng.** Rời bản xem trước. Chọn Q → Nhận phòng, nhập một khách nội địa khác rồi xác nhận. Vào Hóa đơn → Lập hóa đơn → chọn P và Q → Xem trước. So từng dòng, tổng cọc và tổng tiền. Có thể bỏ chọn Q để thử lại một phòng rồi chọn lại cả hai.
- [ ] **09 · Chốt và in.** Khi số tiền đúng, Xác nhận thanh toán một lần. In hóa đơn (A4) → đóng hộp in → Hoàn tất. Tìm trong Hóa đơn đã lập → Xem / In lại. Phải có một hóa đơn đã chốt cho hai phòng, P và Q hết lượt thuê, không thể thu lần hai.
- [ ] **09a · Dọn phòng.** Trên Sơ đồ phòng, P và Q đều phải hiện **Đang dọn dẹp**. Thử nhận khách ngay, hệ thống phải chặn. Mở P bằng tài khoản có quyền lập phiếu thuê, chọn **Xác nhận đã dọn xong**. P chuyển sang **Trống** nếu không có lịch đặt, Q vẫn đang dọn. Để Q quá 60 phút, kiểm tra lời nhắc trên Sơ đồ phòng và xác nhận Q chưa tự mở. Xác nhận dọn xong Q rồi kiểm tra nhật ký.
- [ ] **10 · Lịch sử và báo cáo.** Tra cứu An trong Khách hàng → Lịch sử theo ngày. Mở Báo cáo → lập tháng hiện tại hai lần → Xem trước và in → In báo cáo (A4). Mở lại kỳ đó bằng Xem / In. Không nhân đôi doanh thu. Đối chiếu tiền phòng theo loại, không cộng dịch vụ hoặc trừ cọc. Tính cả các hóa đơn Demo đã có trong tháng.
- [ ] **11 · Excel.** Tải mẫu, điền hai khách khác nhau cùng phòng trống và cùng ngày theo mẫu. Thử một bản lỗi thiếu thông tin, xem trước và kiểm tra dòng lỗi. Sửa tệp, chọn lại, xem trước rồi xác nhận nhập lô. Kiểm tra một phiếu thuê gồm hai khách. Thanh toán phiếu thử sau khi kiểm tra.

## 4. Ban giám đốc · Đăng nhập director

- [ ] **12 · Phòng.** Danh mục phòng → Thêm dòng → nhập số trùng phòng hiện có, kiểm tra lỗi. Thêm và xóa một dòng nháp. Dùng số chưa có, chọn loại, nhập ghi chú và Lưu danh mục. Tìm lại phòng trên sơ đồ.
- [ ] **13 · Dịch vụ.** Tạo dịch vụ thử giá 10.000 đ, sửa giá, ngừng cung cấp. Kiểm tra ở phiên lễ tân rằng không thể ghi dịch vụ đó. Mở lại và kiểm tra lần nữa. Kết thúc bằng Ngừng cung cấp nếu không dùng tiếp.
- [ ] **14 · Giá và hệ số.** Trong Quy định, thử thêm và sửa loại phòng thử, hẹn giá kế tiếp vào ngày mai. Thử hệ số loại khách không hợp lệ rồi sửa thành giá trị hợp lệ trên loại thử. Kiểm tra lại sau tải trang. Muốn xác nhận giá tương lai cần thử tiếp vào ngày áp dụng.
- [ ] **15 · Sức chứa và phụ thu.** Ghi lại cấu hình gốc. Thử giới hạn 0, phụ thu trên 100% và thứ tự khách vượt sức chứa. Kiểm tra thông báo, thử thêm/xóa dòng nháp. Chỉ thay đổi hợp lệ trên dữ liệu riêng của nhóm rồi đối chiếu form nhận phòng và hóa đơn. Hoàn nguyên cấu hình sau thử.

## 5. Quản trị · Đăng nhập admin

- [ ] **16 · Tài khoản và vai trò.** Tạo tài khoản thử với hai nhóm Khác và Ban quản lý. Dùng cửa sổ riêng tư để đăng nhập, đổi mật khẩu tạm, đăng nhập lại và chuyển nhóm. Nhóm Khác mặc định chỉ tra cứu phòng. Đổi mật khẩu qua thanh tài khoản rồi đăng nhập lại.
- [ ] **17 · Khóa và nhật ký.** Chỉnh sửa tài khoản thử → Tạm khóa tài khoản → Lưu tài khoản. Thử thao tác từ phiên đang mở và đăng nhập mới. Kiểm tra bị từ chối. Mở khóa, thử yêu cầu đổi mật khẩu, xem Nhật ký. Không khóa admin.
- [ ] **18 · Phân quyền và hủy phiếu.** Trên môi trường riêng, ghi quyền ban đầu rồi cấp quyền hủy cho nhóm có quyền lập phiếu thuê. Lập một phiếu thuê thử chưa ghi dịch vụ. Mở phiếu → Hủy phiếu lập nhầm → Giữ phiếu. Mở lại, thử lý do trống, sau đó nhập lý do hợp lệ → Xác nhận hủy phiếu. Phòng phải được giải phóng. Kiểm tra phiếu đã có dịch vụ hoặc đã thanh toán không thể hủy. Khôi phục quyền nhóm, kiểm tra nút hủy biến mất và khóa tài khoản thử.

## 6. Kết thúc

Kiểm tra lại lịch phòng, các phiếu chưa thanh toán và quyền đã thay đổi. Các hóa đơn, báo cáo và nhật ký đã ghi vẫn được lưu. Nếu cần thử lại từ dữ liệu sạch, dùng bản Demo riêng. Không xóa volume đang dùng.

Mẫu ghi kết quả cho mỗi lỗi

| Ca | Vai trò, phòng, mã phiếu | Bước gây lỗi | Mong đợi | Thực tế | Ảnh đã che thông tin cá nhân |
|---|---|---|---|---|---|
|  |  |  |  |  |  |
