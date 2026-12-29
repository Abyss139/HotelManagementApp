using HotelManagementApp.BUS;
using HotelManagementApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementApp.DAL;

public sealed class InvoiceStore(HotelDbContext db) : IInvoiceStore
{
    private const string ActiveStay = "Đang thuê";
    private const string PaidStay = "Đã thanh toán";

    public async Task<InvoiceCalculation> Preview(int[] stayIds, DateOnly paymentDate)
    {
        var inputs = await BuildChargeInputs(stayIds, requireActive: true);
        var surcharges = await LoadSurcharges();
        return BillingCalculator.Calculate(inputs, surcharges, paymentDate);
    }

    public async Task<InvoiceDetailDto> CreateInvoice(string actor, InvoiceCreateInput input, DateOnly paymentDate)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var orderedStayIds = input.StayIds.Distinct().Order().ToArray();
        var lockedStays = new List<PhieuThue>(orderedStayIds.Length);
        foreach (var stayId in orderedStayIds)
        {
            var stay = await db.Set<PhieuThue>()
                .FromSqlInterpolated($"SELECT * FROM PHIEUTHUE WITH (UPDLOCK, HOLDLOCK) WHERE MaPhieuThue = {stayId}")
                .SingleOrDefaultAsync()
                ?? throw new ValidationError($"Không tìm thấy phiếu thuê PT{stayId}.");
            lockedStays.Add(stay);
        }

        if (lockedStays.Any(s => s.TinhTrang != ActiveStay))
            throw new ConflictError("Một hoặc nhiều phiếu thuê đã được thanh toán.");

        if (await db.Set<ChiTietHoaDon>().AnyAsync(ct => orderedStayIds.Contains(ct.MaPhieuThue)))
            throw new ConflictError("Phiếu thuê đã tồn tại trên một hóa đơn khác.");

        var orderedRoomIds = lockedStays.Select(s => s.MaPhong).Distinct().Order().ToArray();
        var lockedRooms = new Dictionary<int, Phong>(orderedRoomIds.Length);
        foreach (var roomId in orderedRoomIds)
        {
            var room = await db.Set<Phong>()
                .FromSqlInterpolated($"SELECT * FROM PHONG WITH (UPDLOCK, HOLDLOCK) WHERE MaPhong = {roomId}")
                .SingleAsync();
            lockedRooms[roomId] = room;
        }

        var inputs = await BuildChargeInputs(orderedStayIds, requireActive: true);
        var surcharges = await LoadSurcharges();
        var calc = BillingCalculator.Calculate(inputs, surcharges, paymentDate);

        if (calc.RefundDue > 0)
            throw new ValidationError(
                $"Tiền đặt cọc vượt tổng chi phí {calc.RefundDue:N0} đ. Cần xử lý hoàn tiền trước khi chốt hóa đơn.");

        if (input.ExpectedTotal.HasValue && input.ExpectedTotal.Value != calc.NetTotal)
            throw new ConflictError(
                "Số tiền hóa đơn đã thay đổi sau khi xem trước (có phát sinh dịch vụ mới). Vui lòng xem trước lại trước khi xác nhận.");

        // Use the same guest order as FrontDeskStore.LoadStays. Hold the guest row
        // until commit so that an edit cannot change the payer after validation.
        if (!input.IsOrganization)
        {
            var primaryIds = await db.Set<ChiTietPhieuThue>().AsNoTracking()
                .Where(d => orderedStayIds.Contains(d.MaPhieuThue))
                .GroupBy(d => d.MaPhieuThue)
                .Select(g => g.Min(d => d.MaKhachHang)).ToArrayAsync();
            if (primaryIds.Length != orderedStayIds.Length || primaryIds.Distinct().Count() != 1)
                throw new ValidationError("Các phòng có khách khác nhau. Hãy lập riêng hoặc chọn cơ quan thanh toán chung.");

            var guest = await db.Set<KhachHang>()
                .FromSqlInterpolated($"SELECT * FROM CT_KHACHHANG WITH (HOLDLOCK) WHERE MaKhachHang = {primaryIds[0]}")
                .AsNoTracking().SingleAsync();
            var name = ScheduleRules.Normalize(guest.HoTen);
            var address = ScheduleRules.Normalize(guest.DiaChi);
            if (name != input.PayerName || address != (input.PayerAddress ?? ""))
                throw new ConflictError("Thông tin khách thanh toán đã thay đổi. Vui lòng kiểm tra lại phiếu thuê.");
        }

        var paymentDateTime = RoomService.VietnamNow();
        if (DateOnly.FromDateTime(paymentDateTime) != paymentDate)
            throw new ConflictError("Đã sang ngày mới. Vui lòng xem trước lại hóa đơn.");
        var invoice = new HoaDon
        {
            NgayThanhToan = paymentDateTime,
            TenKhachHangCoQuan = input.PayerName,
            DiaChi = input.PayerAddress,
            TienPhong = calc.TotalRoomAmount,
            TienDichVu = calc.TotalServiceAmount,
            TienDatCoc = calc.TotalDepositAmount,
            TriGia = calc.NetTotal,
            TenDangNhap = actor
        };
        db.Set<HoaDon>().Add(invoice);
        await db.SaveChangesAsync();

        foreach (var line in calc.Lines)
        {
            db.Set<ChiTietHoaDon>().Add(new ChiTietHoaDon
            {
                MaHoaDon = invoice.MaHoaDon,
                MaPhieuThue = line.StayId,
                SoNgayThue = line.Days,
                DonGiaPhong = line.BasePrice,
                TiLePhuThuApDung = line.SurchargeRate,
                HeSoKhachApDung = line.MaxGuestCoefficient,
                DonGiaApDung = line.AppliedUnitPrice,
                ThanhTien = line.RoomAmount
            });
        }

        foreach (var stay in lockedStays)
            stay.TinhTrang = PaidStay;
        var checkoutTime = DateTimeOffset.UtcNow;
        foreach (var room in lockedRooms.Values)
        {
            room.TinhTrang = "Đang dọn dẹp";
            room.CleaningStartedAt = checkoutTime;
        }

        db.Set<NhatKy>().Add(new NhatKy
        {
            TenDangNhap = actor,
            ThaoTac = "Lập hóa đơn thanh toán",
            DoiTuong = NhatKy.Summary($"HD{invoice.MaHoaDon} · {string.Join(", ", calc.Lines.Select(l => $"Phòng {l.RoomNumber}"))}"),
            ThoiGian = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return (await GetInvoice(invoice.MaHoaDon))!;
    }

    public async Task<InvoiceSummaryDto[]> ListInvoices()
    {
        var headers = await db.Set<HoaDon>().AsNoTracking()
            .OrderByDescending(h => h.MaHoaDon)
            .ToArrayAsync();

        if (headers.Length == 0) return [];

        var ids = headers.Select(h => h.MaHoaDon).ToArray();
        var roomsByInvoice = await (
            from ct in db.Set<ChiTietHoaDon>().AsNoTracking()
            join pt in db.Set<PhieuThue>().AsNoTracking() on ct.MaPhieuThue equals pt.MaPhieuThue
            join p in db.Set<Phong>().AsNoTracking() on pt.MaPhong equals p.MaPhong
            where ids.Contains(ct.MaHoaDon)
            orderby p.TenPhong
            select new { ct.MaHoaDon, p.TenPhong }
        ).ToArrayAsync();

        var lookup = roomsByInvoice.GroupBy(x => x.MaHoaDon)
            .ToDictionary(g => g.Key, g => g.Select(x => x.TenPhong).ToArray());

        return headers.Select(h =>
        {
            var rooms = lookup.GetValueOrDefault(h.MaHoaDon, []);
            return new InvoiceSummaryDto(
                h.MaHoaDon,
                $"HD{h.MaHoaDon}",
                h.NgayThanhToan,
                h.TenKhachHangCoQuan,
                h.DiaChi,
                h.TienPhong,
                h.TienDichVu,
                h.TienDatCoc,
                h.TriGia,
                h.TenDangNhap,
                rooms.Length,
                rooms);
        }).ToArray();
    }

    public async Task<InvoiceDetailDto?> GetInvoice(int id)
    {
        var header = await db.Set<HoaDon>().AsNoTracking()
            .SingleOrDefaultAsync(h => h.MaHoaDon == id);
        if (header is null) return null;

        var details = await (
            from ct in db.Set<ChiTietHoaDon>().AsNoTracking()
            join pt in db.Set<PhieuThue>().AsNoTracking() on ct.MaPhieuThue equals pt.MaPhieuThue
            join p in db.Set<Phong>().AsNoTracking() on pt.MaPhong equals p.MaPhong
            join lp in db.Set<LoaiPhong>().AsNoTracking() on pt.MaLoaiPhong equals lp.MaLoaiPhong
            join b in db.Set<PhieuDatPhong>().AsNoTracking() on pt.MaDatPhong equals b.MaDatPhong into bg
            from b in bg.DefaultIfEmpty()
            where ct.MaHoaDon == id
            orderby p.TenPhong
            select new { ct, pt, p, lp, Deposit = b != null ? b.TienDatCoc : 0m }
        ).ToArrayAsync();

        var stayIds = details.Select(d => d.pt.MaPhieuThue).ToArray();

        var guestCounts = stayIds.Length == 0
            ? new Dictionary<int, int>()
            : await db.Set<ChiTietPhieuThue>().AsNoTracking()
                .Where(x => stayIds.Contains(x.MaPhieuThue))
                .GroupBy(x => x.MaPhieuThue)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

        var services = stayIds.Length == 0
            ? []
            : await (
                from u in db.Set<SuDungDichVu>().AsNoTracking()
                join s in db.Set<DichVu>().AsNoTracking() on u.MaDichVu equals s.MaDichVu
                where stayIds.Contains(u.MaPhieuThue)
                orderby u.MaPhieuThue, u.NgaySuDung, u.MaSuDung
                select new ServiceUsageDto(
                    u.MaSuDung, u.MaPhieuThue, u.MaDichVu, s.TenDichVu, s.DonViTinh,
                    u.NgaySuDung, u.SoLuong, u.DonGiaSuDung, u.ThanhTien)
            ).ToArrayAsync();

        var svcByStay = services.GroupBy(s => s.StayId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

        var lines = details.Select(d =>
        {
            var svcTotal = svcByStay.GetValueOrDefault(d.pt.MaPhieuThue, 0m);
            var net = d.ct.ThanhTien + svcTotal - d.Deposit;
            return new StayChargeLine(
                d.pt.MaPhieuThue,
                $"PT{d.pt.MaPhieuThue}",
                d.pt.MaPhong,
                d.p.TenPhong,
                d.lp.TenLoaiPhong,
                d.pt.NgayBatDauThue,
                d.ct.SoNgayThue,
                guestCounts.GetValueOrDefault(d.pt.MaPhieuThue, 0),
                d.ct.DonGiaPhong,
                d.ct.TiLePhuThuApDung,
                d.ct.HeSoKhachApDung,
                d.ct.DonGiaApDung,
                d.ct.ThanhTien,
                svcTotal,
                d.Deposit,
                net);
        }).ToArray();

        return new InvoiceDetailDto(
            header.MaHoaDon,
            $"HD{header.MaHoaDon}",
            header.NgayThanhToan,
            header.TenKhachHangCoQuan,
            header.DiaChi,
            header.TienPhong,
            header.TienDichVu,
            header.TienDatCoc,
            header.TriGia,
            header.TenDangNhap,
            lines,
            services);
    }

    private async Task<StayChargeInput[]> BuildChargeInputs(int[] stayIds, bool requireActive)
    {
        var stays = await (
            from pt in db.Set<PhieuThue>().AsNoTracking()
            join p in db.Set<Phong>().AsNoTracking() on pt.MaPhong equals p.MaPhong
            join lp in db.Set<LoaiPhong>().AsNoTracking() on pt.MaLoaiPhong equals lp.MaLoaiPhong
            join b in db.Set<PhieuDatPhong>().AsNoTracking() on pt.MaDatPhong equals b.MaDatPhong into bg
            from b in bg.DefaultIfEmpty()
            where stayIds.Contains(pt.MaPhieuThue)
            orderby p.TenPhong
            select new { pt, p, lp, Deposit = b != null ? b.TienDatCoc : 0m }
        ).ToArrayAsync();

        if (stays.Length != stayIds.Length)
            throw new ValidationError("Một hoặc nhiều phiếu thuê không tồn tại.");

        if (requireActive && stays.Any(s => s.pt.TinhTrang != ActiveStay))
            throw new ConflictError("Một hoặc nhiều phiếu thuê đã được thanh toán.");

        var guestCoeffs = await (
            from ct in db.Set<ChiTietPhieuThue>().AsNoTracking()
            join k in db.Set<KhachHang>().AsNoTracking() on ct.MaKhachHang equals k.MaKhachHang
            join lk in db.Set<LoaiKhach>().AsNoTracking() on k.MaLoaiKhach equals lk.MaLoaiKhach
            where stayIds.Contains(ct.MaPhieuThue)
            select new { ct.MaPhieuThue, lk.HeSo }
        ).ToArrayAsync();

        var serviceTotals = await db.Set<SuDungDichVu>().AsNoTracking()
            .Where(u => stayIds.Contains(u.MaPhieuThue))
            .GroupBy(u => u.MaPhieuThue)
            .Select(g => new { StayId = g.Key, Total = g.Sum(x => x.ThanhTien) })
            .ToDictionaryAsync(x => x.StayId, x => x.Total);

        var coeffsByStay = guestCoeffs.GroupBy(x => x.MaPhieuThue)
            .ToDictionary(g => g.Key, g => g.Select(x => x.HeSo).ToArray());

        return stays.Select(s => new StayChargeInput(
            s.pt.MaPhieuThue,
            $"PT{s.pt.MaPhieuThue}",
            s.pt.MaPhong,
            s.p.TenPhong,
            s.lp.TenLoaiPhong,
            s.pt.NgayBatDauThue,
            s.pt.DonGiaPhong,
            coeffsByStay.GetValueOrDefault(s.pt.MaPhieuThue, []),
            serviceTotals.GetValueOrDefault(s.pt.MaPhieuThue, 0m),
            s.Deposit)).ToArray();
    }

    private Task<SurchargeRule[]> LoadSurcharges() =>
        db.Set<PhuThu>().AsNoTracking()
            .Select(p => new SurchargeRule(p.KhachThu, p.TiLePhuThu, p.NgayApDung))
            .ToArrayAsync();
}

