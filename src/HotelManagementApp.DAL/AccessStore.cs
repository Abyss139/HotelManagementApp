using HotelManagementApp.BUS;
using HotelManagementApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementApp.DAL;

public sealed class AccessStore(HotelDbContext db) : IAccessStore
{
    private const string Active = "Đang hoạt động";
    private const string Locked = "Tạm khóa";
    private DbSet<NguoiDung> Users => db.Set<NguoiDung>();
    private DbSet<NguoiDungNhom> Memberships => db.Set<NguoiDungNhom>();
    private DbSet<BangPhanQuyen> Grants => db.Set<BangPhanQuyen>();

    public async Task<Credentials?> Find(string username)
    {
        var user = await Users.AsNoTracking().SingleOrDefaultAsync(u => u.TenDangNhap == username);
        if (user is null) return null;
        var roles = await Memberships.Where(x => x.TenDangNhap == username)
            .OrderBy(x => x.MaNhom).Select(x => x.MaNhom).ToArrayAsync();
        return new(new(user.TenDangNhap, user.HoTen, user.SoDienThoai, user.TrangThai != Active,
            user.YeuCauDoiMatKhau, roles), user.MatKhau, user.NgayCapNhat);
    }

    public Task<Role[]> Roles() => db.Set<NhomNguoiDung>().OrderBy(r => r.MaNhom)
        .Select(r => new Role(r.MaNhom, r.TenNhom)).ToArrayAsync();

    public Task<string[]> Permissions(int role) =>
        (from g in Grants join p in db.Set<ChucNang>() on g.MaChucNang equals p.MaChucNang
         where g.MaNhom == role select p.TenManHinhDuocLoad).ToArrayAsync();

    public async Task<DirectoryData> Directory()
    {
        var accounts = await Users.OrderBy(u => u.TenDangNhap).Select(u => new Account(
            u.TenDangNhap, u.HoTen, u.SoDienThoai, u.TrangThai != Active, u.YeuCauDoiMatKhau,
            Memberships.Where(m => m.TenDangNhap == u.TenDangNhap).Select(m => m.MaNhom).ToArray())).ToArrayAsync();
        var permissions = await db.Set<ChucNang>().OrderBy(p => p.MaChucNang).Select(p => new Grant(
            p.MaChucNang, p.TenChucNang, p.TenManHinhDuocLoad,
            Grants.Where(g => g.MaChucNang == p.MaChucNang).Select(g => g.MaNhom).ToArray())).ToArrayAsync();
        return new(accounts, await Roles(), permissions);
    }

    public async Task<PagedResult<AuditEntry>> Audit(string? username = null, int page = 1, int pageSize = 20)
    {
        var p = Math.Max(1, page);
        var size = Math.Clamp(pageSize, 1, 50);
        var query = db.Set<NhatKy>().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(username))
        {
            var term = username.Trim();
            query = query.Where(a => a.TenDangNhap.Contains(term));
        }

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(a => a.MaNhatKy)
            .Skip((p - 1) * size)
            .Take(size)
            // Adapt old system-generated labels without modifying the audit trail.
            .Select(a => new AuditEntry(a.TenDangNhap,
                a.ThaoTac == "Thêm mức phụ thu QĐ6" ? "Thêm mức phụ thu" : a.ThaoTac,
                a.ThaoTac == "Lập báo cáo doanh thu tháng" && a.DoiTuong.StartsWith("BM5 · ") ? "Doanh thu tháng " + a.DoiTuong.Substring(6) : a.DoiTuong,
                a.ThoiGian))
            .ToArrayAsync();

        return new PagedResult<AuditEntry>(items, total, p, size);
    }

    public async Task Log(string actor, string action, string target)
    {
        db.Add(new NhatKy { TenDangNhap = actor, ThaoTac = action, DoiTuong = target, ThoiGian = DateTime.UtcNow });
        await db.SaveChangesAsync();
    }

    public async Task Create(string actor, NewAccount data, string hash)
    {
        if (await Users.AnyAsync(u => u.TenDangNhap == data.Username))
            throw new AccessError("Tên đăng nhập đã tồn tại.");
        var now = DateTime.UtcNow;
        Users.Add(new NguoiDung
        {
            TenDangNhap = data.Username, HoTen = data.Name, SoDienThoai = data.Phone, MatKhau = hash,
            TrangThai = Active, YeuCauDoiMatKhau = true, NgayTao = now, NgayCapNhat = now
        });
        AddRoles(data.Username, data.Roles);
        await Log(actor, "Tạo tài khoản", data.Username);
    }

    private void AddRoles(string username, IEnumerable<int> roles) =>
        Memberships.AddRange(roles.Select(id => new NguoiDungNhom { TenDangNhap = username, MaNhom = id }));

    public async Task Assign(string actor, string username, Assignment data)
    {
        var user = await Users.FindAsync(username) ?? throw new AccessError("Không tìm thấy tài khoản.");
        if (user.TenDangNhap == actor) throw new AccessError("Không thể sửa tài khoản đang dùng.");
        var old = await Memberships.Where(x => x.TenDangNhap == username).ToListAsync();
        Memberships.RemoveRange(old.Where(x => !data.Roles.Contains(x.MaNhom)));
        AddRoles(user.TenDangNhap, data.Roles.Except(old.Select(x => x.MaNhom)));
        user.TrangThai = data.Locked ? Locked : Active;
        user.YeuCauDoiMatKhau |= data.MustChange;
        user.NgayCapNhat = DateTime.UtcNow;
        await Log(actor, data.Locked ? "Khóa tài khoản" : "Cập nhật tài khoản và nhóm", user.TenDangNhap);
    }

    public async Task GrantRole(string actor, int role, int[] ids)
    {
        var group = await db.Set<NhomNguoiDung>().FindAsync(role) ?? throw new AccessError("Nhóm không hợp lệ.");
        var features = await db.Set<ChucNang>().ToListAsync();
        if (ids.Except(features.Select(p => p.MaChucNang)).Any())
            throw new AccessError("Chức năng không hợp lệ.");
        if (role == 1 && !ids.Contains(features.Single(p => p.TenManHinhDuocLoad == "access").MaChucNang))
            throw new AccessError("Nhóm quản trị phải giữ quyền phân quyền.");
        var old = await Grants.Where(p => p.MaNhom == role).ToListAsync();
        Grants.RemoveRange(old.Where(p => !ids.Contains(p.MaChucNang)));
        Grants.AddRange(ids.Except(old.Select(p => p.MaChucNang)).Select(id =>
            new BangPhanQuyen { MaNhom = role, MaChucNang = id }));
        await Log(actor, "Cập nhật quyền", group.TenNhom);
    }

    public async Task Password(Credentials current, string hash)
    {
        var user = await Users.SingleAsync(u => u.TenDangNhap == current.Account.Username);
        if (user.NgayCapNhat != current.Version) throw new AccessError("Phiên đã thay đổi. Hãy đăng nhập lại.");
        user.MatKhau = hash;
        user.YeuCauDoiMatKhau = false;
        user.NgayCapNhat = DateTime.UtcNow;
        await Log(user.TenDangNhap, "Đổi mật khẩu", user.TenDangNhap);
    }
}
