-- SQL Server. Run only after migrations and bootstrap on a NEW demo instance.
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF NOT (DB_NAME() IN ('HotelManagementApp_Demo', 'HotelManagementApp_Dev_Demo') OR DB_NAME() LIKE 'HotelManagementApp[_]E2E[_]%')
    THROW 51000, 'Use a separate HotelManagementApp_Demo database.', 1;
IF EXISTS (SELECT 1 FROM PHONG) OR EXISTS (SELECT 1 FROM CT_KHACHHANG)
    OR EXISTS (SELECT 1 FROM DICHVU) OR EXISTS (SELECT 1 FROM BAOCAODOANHTHU)
    OR NOT EXISTS (SELECT 1 FROM NGUOIDUNG WHERE TenDangNhap='admin')
    THROW 51001, 'Only seed an empty, bootstrapped demo database.', 1;
BEGIN TRANSACTION;
DECLARE @today date = DATEADD(hour,7,GETUTCDATE());
DECLARE @seq TABLE (n int PRIMARY KEY);
DECLARE @i int = 1;
WHILE @i <= 300
BEGIN
    INSERT @seq VALUES (@i);
    SET @i += 1;
END;

INSERT PHONG (TenPhong, MaLoaiPhong, TinhTrang)
SELECT (1+(n-1)/10)*100 + (n-1)%10 + 1, (n-1)%3+1, N'Trống' FROM @seq WHERE n<=50;
INSERT CT_KHACHHANG (HoTen, MaLoaiKhach, CCCD, SoDienThoai, DiaChi)
SELECT CONCAT(N'Khách mẫu ',n), 1, CONCAT('DEMO',10000+n), CONCAT('090',1000000+n), N'Đà Nẵng'
FROM @seq WHERE n<=200;
INSERT DICHVU (TenDichVu,DonViTinh,DonGia,TrangThai)
SELECT name, unit, price, N'Đang cung cấp' FROM (VALUES
(N'Nước suối',N'Chai',10000),(N'Cà phê',N'Ly',35000),(N'Trà',N'Ấm',30000),
(N'Giặt ủi',N'Kg',25000),(N'Đưa đón',N'Lượt',250000),(N'Ăn sáng',N'Suất',75000),
(N'Trái cây',N'Đĩa',80000),(N'Thuê xe',N'Ngày',150000),(N'Nước cam',N'Ly',40000),
(N'Bánh ngọt',N'Phần',45000)) AS d(name, unit, price);

-- Six visits per room over the last twelve full months. The first 50 invoices each cover two rooms.
DECLARE @rooms TABLE (n int PRIMARY KEY, id int, kind int, price decimal(18,0));
INSERT @rooms SELECT ROW_NUMBER() OVER(ORDER BY TenPhong),p.MaPhong,p.MaLoaiPhong,l.DonGia
    FROM PHONG p JOIN LOAIPHONG l ON p.MaLoaiPhong=l.MaLoaiPhong;
DECLARE @anchor date = DATEFROMPARTS(YEAR(@today),MONTH(@today),1);
SET @i=1;
DECLARE @room int, @kind int, @price decimal(18,0), @guest int, @booking int, @stay int, @invoice int, @date date;
WHILE @i<=300
BEGIN
    SELECT @room=id,@kind=kind,@price=price FROM @rooms WHERE n=(@i-1)%50+1;
    SELECT @guest=MaKhachHang FROM CT_KHACHHANG WHERE CCCD=CONCAT('DEMO',10001+(@i-1)%200);
    SET @date=DATEADD(day, 1+((@i-1)%26)/2, DATEADD(month,-12+(@i-1)/26,@anchor));
    SET @booking=NULL;
    IF @i<=100
    BEGIN
        INSERT PHIEUDATPHONG (MaKhachHang,MaPhong,SoKhachDuKien,NgayNhanDuKien,NgayTraDuKien,NgayLap,TienDatCoc,TrangThai)
        VALUES (@guest,@room,1,@date,DATEADD(day,1,@date),DATEADD(day,-1,@date),0,N'Đã nhận');
        SET @booking=SCOPE_IDENTITY();
    END;
    INSERT PHIEUTHUE (MaPhong,NgayBatDauThue,NgayTraDuKien,MaDatPhong,TinhTrang,DonGiaPhong,MaLoaiPhong)
    VALUES (@room,@date,DATEADD(day,1,@date),@booking,N'Đã thanh toán',@price,@kind);
    SET @stay=SCOPE_IDENTITY();
    INSERT CT_PHIEUTHUE (MaPhieuThue,MaKhachHang) VALUES (@stay,@guest);
    IF @i<=100 AND @i%2=0
        UPDATE HOADON SET TienPhong=TienPhong+@price,TriGia=TriGia+@price WHERE MaHoaDon=@invoice;
    ELSE
    BEGIN
        INSERT HOADON (NgayThanhToan,TenKhachHangCoQuan,TienPhong,TienDichVu,TienDatCoc,TriGia,TenDangNhap)
        VALUES (DATEADD(day,1,@date),CONCAT(N'Đoàn mẫu ',@i),@price,0,0,@price,'admin');
        SET @invoice=SCOPE_IDENTITY();
    END;
    INSERT CT_HOADON (MaHoaDon,MaPhieuThue,SoNgayThue,DonGiaPhong,TiLePhuThuApDung,HeSoKhachApDung,DonGiaApDung,ThanhTien)
    VALUES (@invoice,@stay,1,@price,0,1,@price,@price);
    SET @i+=1;
END;
IF (SELECT COUNT(*) FROM HOADON)<>250 OR (SELECT COUNT(DISTINCT CONVERT(char(7),NgayThanhToan,126)) FROM HOADON)<>12
    THROW 51002, 'Demo totals do not match.', 1;
INSERT NHATKY (TenDangNhap,ThaoTac,DoiTuong,ThoiGian) VALUES ('admin',N'Tạo bộ dữ liệu mẫu',N'50 phòng, 300 phiếu thuê',GETUTCDATE());
COMMIT;
SELECT (SELECT COUNT(*) FROM PHONG) AS Rooms, (SELECT COUNT(*) FROM CT_KHACHHANG) AS Guests,
       (SELECT COUNT(*) FROM PHIEUDATPHONG) AS Bookings, (SELECT COUNT(*) FROM PHIEUTHUE) AS Stays,
       (SELECT COUNT(*) FROM HOADON) AS Invoices, (SELECT COUNT(*) FROM DICHVU) AS Services;
