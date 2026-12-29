using System.Text;
using System.Text.RegularExpressions;

namespace HotelManagementApp.BUS;

public record Role(int Id, string Name);
public record Account(string Username, string Name, string? Phone, bool Locked, bool MustChange, int[] Roles);
public record Grant(int Id, string Name, string Code, int[] Roles);
public record DirectoryData(Account[] Accounts, Role[] Roles, Grant[] Permissions);
public record Credentials(Account Account, string PasswordHash, DateTime Version);
public record AuditEntry(string Username, string Action, string Target, DateTime Time);
public record NewAccount(string Username, string Name, string? Phone, string Password, int[] Roles);
public record Assignment(bool Locked, bool MustChange, int[] Roles);

public class AccessError(string message) : Exception(message);

public interface IAccessStore
{
    Task<Credentials?> Find(string username);
    Task<Role[]> Roles();
    Task<string[]> Permissions(int role);
    Task<DirectoryData> Directory();
    Task<PagedResult<AuditEntry>> Audit(string? username = null, int page = 1, int pageSize = 20);
    Task Log(string actor, string action, string target);
    Task Create(string actor, NewAccount data, string hash);
    Task Assign(string actor, string username, Assignment data);
    Task GrantRole(string actor, int role, int[] ids);
    Task Password(Credentials current, string hash);
}

public sealed class AccessService(IAccessStore store)
{
    public async Task<Credentials?> Login(string username, string password)
    {
        var match = await store.Find(username.Trim());
        if (match is null || match.Account.Locked || !Matches(password, match.PasswordHash))
            return null;
        var name = match.Account.Username;
        await store.Log(name, "Đăng nhập", name);
        return match;
    }

    public async Task Create(string actor, NewAccount data)
    {
        var username = data.Username.Trim().ToLowerInvariant();
        if (!Regex.IsMatch(username, @"\A[a-z0-9][a-z0-9._-]{2,49}\z"))
            throw new AccessError("Dùng 3–50 ký tự, bắt đầu bằng chữ không dấu hoặc số. Có thể thêm dấu chấm, gạch ngang hoặc gạch dưới.");
        var name = data.Name.Trim();
        if (name.Length is 0 or > 100) throw new AccessError("Họ tên cần 1–100 ký tự.");
        var phone = data.Phone?.Trim();
        if (!string.IsNullOrEmpty(phone) && !Regex.IsMatch(phone, @"\A\+?[0-9]{8,14}\z"))
            throw new AccessError("Số điện thoại không hợp lệ.");
        var roles = await CheckRoles(data.Roles);
        await store.Create(actor, new(username, name, phone, "", roles), Hash(data.Password));
    }

    public async Task Assign(string actor, string username, Assignment data)
    {
        if (username.Equals(actor, StringComparison.OrdinalIgnoreCase))
            throw new AccessError("Không thể tự khóa hoặc đổi nhóm của tài khoản đang dùng.");
        await store.Assign(actor, username, data with { Roles = await CheckRoles(data.Roles) });
    }

    private async Task<int[]> CheckRoles(int[] ids)
    {
        var roles = await store.Roles();
        if (ids.Length == 0 || ids.Except(roles.Select(r => r.Id)).Any())
            throw new AccessError("Hãy chọn ít nhất một nhóm hợp lệ.");
        return ids.Distinct().ToArray();
    }

    public async Task ChangePassword(Credentials user, string current, string password)
    {
        if (!Matches(current, user.PasswordHash)) throw new AccessError("Mật khẩu hiện tại chưa đúng.");
        if (password == current) throw new AccessError("Hãy chọn mật khẩu khác mật khẩu hiện tại.");
        await store.Password(user, Hash(password));
    }

    private static bool Matches(string password, string hash) =>
        Encoding.UTF8.GetByteCount(password) <= 72 && BCrypt.Net.BCrypt.Verify(password, hash);

    private static string Hash(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 10 || Encoding.UTF8.GetByteCount(password) > 72)
            throw new AccessError("Mật khẩu cần ít nhất 10 ký tự và tối đa 72 byte UTF-8.");
        return BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);
    }
}
