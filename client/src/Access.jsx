import { useState, useEffect, useId } from "react";
import { Icon } from "./Icon";
import { hotelTimeZone } from "./rooms";

export async function request(path, method = "GET", body) {
  const res = await fetch("/api/" + path, {
    method,
    headers: { "Content-Type": "application/json", "X-Hotel-Request": "1" },
    body: JSON.stringify(body),
  });
  if (res.status === 204) return;
  const data = await res.json().catch(() => null);
  if (!res.ok) {
    if (res.status === 401 && !(path === "session" && method === "POST"))
      window.dispatchEvent(new Event("session-ended"));
    const status = {
      401: "Tên đăng nhập hoặc mật khẩu không đúng, hoặc tài khoản đã bị khóa.",
      403: "Vai trò hiện tại không có quyền thực hiện thao tác này.",
      429: "Quá nhiều lần thử. Vui lòng thử lại sau một phút.",
    };
    const error = new Error(
      data?.message ||
        status[res.status] ||
        "Không thể thực hiện yêu cầu. Vui lòng kiểm tra dữ liệu.",
    );
    error.status = res.status;
    error.errors = data?.errors ?? [];
    throw error;
  }
  return data;
}

function PasswordField({ label, ...props }) {
  const [visible, setVisible] = useState(false);
  const id = useId();
  return (
    <div>
      <label htmlFor={id}>{label}</label>
      <div className="passwordField">
        <input id={id} {...props} type={visible ? "text" : "password"} />
        <button
          type="button"
          aria-controls={id}
          aria-pressed={visible}
          onClick={() => setVisible((v) => !v)}
        >
          {visible ? "Ẩn" : "Hiện"}
          <span className="sr-only"> {label.toLowerCase()}</span>
        </button>
      </div>
    </div>
  );
}

export function SignIn({ user, onSession, cancel, seeded }) {
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState("");
  const password = user?.mustChange || cancel;
  async function submit(event) {
    event.preventDefault();
    const data = Object.fromEntries(new FormData(event.currentTarget));
    setBusy(true);
    setError("");
    setNotice("");
    try {
      if (password) {
        if (data.password !== data.confirm)
          throw new Error("Hai mật khẩu mới chưa khớp.");
        await request("session/password", "POST", {
          current: data.current,
          password: data.password,
        });
        setNotice("Đã đổi mật khẩu. Hãy đăng nhập lại.");
        onSession(null);
      } else if (user)
        onSession(
          await request("session/role", "POST", { role: Number(data.role) }),
        );
      else onSession(await request("session", "POST", data));
    } catch (e) {
      setError(e.message);
    } finally {
      setBusy(false);
    }
  }
  return (
    <main className="authShell">
      <section className="authArt">
        <div className="brand">
          <Icon name="apartment" />
          Hotel Desk
        </div>
        <h2>Vận hành khách sạn mượt mà từ lúc đặt phòng đến lúc trả phòng</h2>
        <p>
          Sơ đồ phòng trực quan, nhận khách nhanh chóng, theo dõi lưu trú và báo
          cáo doanh thu trên một nền tảng duy nhất.
        </p>
      </section>
      <section className="authPanel">
        <form
          key={password ? "password" : user ? "role" : "login"}
          onSubmit={submit}
          className="grid gap-5"
        >
          <div>
            <h1>
              {password ? "Đổi mật khẩu" : user ? "Chọn vai trò" : "Đăng nhập"}
            </h1>
            <p className="muted">
              {user?.mustChange
                ? "Đổi mật khẩu tạm trước khi bắt đầu làm việc."
                : password
                  ? "Nhập mật khẩu hiện tại và mật khẩu mới tối thiểu 10 ký tự."
                  : user
                    ? "Chọn vai trò bạn muốn sử dụng trong phiên làm việc này."
                    : "Đăng nhập bằng tài khoản nội bộ của khách sạn."}
            </p>
          </div>
          {seeded && (
            <p className="muted">
              Hệ thống có lưu thay đổi. Chỉ sử dụng thông tin khách giả lập.
            </p>
          )}
          {notice && (
            <p role="status" className="bannerOk">
              {notice}
            </p>
          )}
          {password ? (
            <>
              <PasswordField
                label="Mật khẩu hiện tại"

                name="current"
                autoComplete="current-password"
                required
              />
              <PasswordField
                label="Mật khẩu mới"

                name="password"
                minLength={10}
                placeholder="Ít nhất 10 ký tự"
                autoComplete="new-password"
                required
              />
              <PasswordField
                label="Nhập lại mật khẩu mới"

                name="confirm"
                autoComplete="new-password"
                required
              />
            </>
          ) : user ? (
            <label>
              Vai trò trong phiên
              <select name="role">
                {user.roles.map((r) => (
                  <option key={r.id} value={r.id}>
                    {r.name}
                  </option>
                ))}
              </select>
            </label>
          ) : (
            <>
              <label>
                Tên đăng nhập
                <input name="username" autoComplete="username" required />
              </label>
              <PasswordField
                label="Mật khẩu"

                name="password"
                autoComplete="current-password"
                required
              />
            </>
          )}
          {error && (
            <p className="bannerError" role="alert">
              {error}
            </p>
          )}
          <button disabled={busy} className="btn primary justify-center">
            {password ? "Lưu mật khẩu" : user ? "Tiếp tục" : "Đăng nhập"}
          </button>
          {user && (
            <button
              type="button"
              className="ghost"
              onClick={
                cancel ||
                (async () => {
                  await request("session", "DELETE");
                  onSession(null);
                })
              }
            >
              {cancel ? "Quay lại" : "Đăng xuất"}
            </button>
          )}
        </form>
      </section>
    </main>
  );
}

export function Profile({ user, onSession, change }) {
  const [error, setError] = useState("");
  async function update(role) {
    try {
      if (role) onSession(await request("session/role", "POST", { role }));
      else {
        await request("session", "DELETE");
        onSession(null);
      }
    } catch (e) {
      setError(e.message);
    }
  }
  return (
    <div className="profile">
      <div>
        {user.name}
        {user.roles.length === 1 ? (
          <small>{user.roles[0].name}</small>
        ) : (
          <select
            aria-label="Vai trò hiện tại"
            value={user.role}
            onChange={(e) => update(Number(e.target.value))}
          >
            {user.roles.map((r) => (
              <option key={r.id} value={r.id}>
                {r.name}
              </option>
            ))}
          </select>
        )}
      </div>
      <button onClick={change} title="Đổi mật khẩu" aria-label="Đổi mật khẩu">
        <Icon name="key" />
      </button>
      <button onClick={() => update()} title="Đăng xuất" aria-label="Đăng xuất">
        <Icon name="logout" />
      </button>
      {error && <p role="alert">{error}</p>}
    </div>
  );
}

function Check({ name, value, checked, disabled, children }) {
  return (
    <label className="choice">
      <input
        type="checkbox"
        name={name}
        defaultChecked={checked}
        value={value}
        disabled={disabled}
      />
      {children}
    </label>
  );
}

export function Access({ user, refresh }) {
  const [data, setData] = useState(null);
  const [logs, setLogs] = useState({
    items: [],
    total: 0,
    page: 1,
    pageSize: 20,
  });
  const [auditQ, setAuditQ] = useState("");
  const [auditFilter, setAuditFilter] = useState({ term: "", page: 1 });
  const [tab, setTab] = useState(
    user.permissions.includes("access") ? "accounts" : "audit",
  );
  const [role, setRole] = useState(1);
  const [editing, setEditing] = useState(null);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [saving, setSaving] = useState(false);
  const admin = user.permissions.includes("access");
  const audit = user.permissions.includes("audit");
  useEffect(() => {
    let active = true;
    const params = new URLSearchParams({
      page: String(auditFilter.page),
      pageSize: "20",
    });
    if (auditFilter.term) params.set("username", auditFilter.term);
    const path = tab === "audit" ? `access/audit?${params}` : "access";
    request(path)
      .then((result) => {
        if (active) {
          if (tab === "audit") setLogs(result);
          else setData(result);
        }
      })
      .catch((e) => {
        if (active) setError(e.message);
      });
    return () => {
      active = false;
    };
  }, [tab, auditFilter]);
  const auditTotalPages = Math.max(1, Math.ceil(logs.total / logs.pageSize));
  function reset() {
    setError("");
    setNotice("");
    setEditing(null);
  }
  async function submit(event) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const ids = form.getAll("ids").map(Number);
    setError("");
    setNotice("");
    setSaving(true);
    try {
      if (tab === "permissions") {
        await request("access/roles/" + role, "PUT", ids);
        await refresh();
      } else if (editing.username) {
        await request(
          "access/accounts/" + encodeURIComponent(editing.username),
          "PUT",
          {
            roles: ids,
            locked: form.has("locked"),
            mustChange: form.has("mustChange"),
          },
        );
      } else {
        await request("access/accounts", "POST", {
          username: form.get("username"),
          name: form.get("name"),
          phone: form.get("phone"),
          password: form.get("password"),
          roles: ids,
        });
      }
      reset();
      setNotice("Đã lưu thay đổi.");
      setData(await request("access"));
    } catch (e) {
      setError(e.message);
    } finally {
      setSaving(false);
    }
  }
  const message = (
    <>
      {error && (
        <p role="alert" className="error">
          {error}
        </p>
      )}
      {notice && (
        <p role="status" className="py-3 text-teal-800">
          {notice}
        </p>
      )}
    </>
  );
  return (
    <>
      <div className="pageTitle">
        <h1>Quản trị</h1>
        {tab === "accounts" && data && !editing && (
          <button
            className="btn primary"
            onClick={() => {
              reset();
              setEditing({ roles: [] });
            }}
          >
            <Icon name="person_add" />
            Tạo tài khoản
          </button>
        )}
      </div>
      <div className="bar mb-4 flex-wrap">
        {Object.entries({
          ...(admin && { accounts: "Tài khoản", permissions: "Phân quyền" }),
          ...(audit && { audit: "Nhật ký" }),
        }).map(([key, label]) => (
          <button
            key={key}
            className={"btn " + (tab === key ? "primary" : "")}
            onClick={() => {
              reset();
              setTab(key);
            }}
          >
            {label}
          </button>
        ))}
      </div>
      {!editing && tab !== "permissions" && message}
      {tab === "accounts" &&
        data &&
        (editing ? (
          <form
            key={editing.username || "new"}
            className="tools grid max-w-2xl gap-4"
            onSubmit={submit}
          >
            <h2>
              {editing.username
                ? editing.name + " · " + editing.username
                : "Tạo tài khoản"}
            </h2>
            {editing.username ? (
              <>
                <Check name="locked" checked={editing.locked}>
                  Tạm khóa tài khoản
                </Check>
                <Check
                  name="mustChange"
                  disabled={editing.mustChange}
                  checked={editing.mustChange}
                >
                  Yêu cầu đổi mật khẩu khi đăng nhập
                </Check>
              </>
            ) : (
              <>
                <label>
                  Họ tên
                  <input name="name" required maxLength={100} />
                </label>
                <label>
                  Tên đăng nhập
                  <input
                    name="username"
                    required
                    minLength={3}
                    maxLength={50}
                    autoComplete="off"
                  />
                </label>
                <label>
                  Điện thoại
                  <input type="tel" name="phone" maxLength={15} />
                </label>
                <PasswordField
                  label="Mật khẩu tạm"
                  name="password"
                  placeholder="Ít nhất 10 ký tự"

                  autoComplete="new-password"
                  minLength={10}
                  required
                />
                <p className="muted">
                  Nhân viên sẽ đổi mật khẩu khi đăng nhập lần đầu.
                </p>
              </>
            )}
            <fieldset>
              <legend>Nhóm người dùng</legend>
              {data.roles.map((r) => (
                <Check
                  key={r.id}
                  name="ids"
                  value={r.id}
                  checked={editing.roles.includes(r.id)}
                >
                  {r.name}
                </Check>
              ))}
            </fieldset>
            {message}
            <div className="flex gap-3">
              <button className="btn primary" disabled={saving}>
                Lưu tài khoản
              </button>
              <button className="btn" type="button" onClick={reset}>
                Hủy
              </button>
            </div>
          </form>
        ) : (
          <div className="tableWrap">
            <table>
              <thead>
                <tr>
                  {[
                    "Họ tên",
                    "Tên đăng nhập",
                    "Điện thoại",
                    "Nhóm người dùng",
                    "Trạng thái",
                    "",
                  ].map((t) => (
                    <th key={t}>{t}</th>
                  ))}
                </tr>
              </thead>
              <tbody>
                {data.accounts.map((a) => (
                  <tr key={a.username}>
                    <td>{a.name}</td>
                    <td>{a.username}</td>
                    <td>{a.phone || "—"}</td>
                    <td>
                      {data.roles
                        .filter((r) => a.roles.includes(r.id))
                        .map((r) => r.name)
                        .join(", ")}
                    </td>
                    <td>
                      {a.locked
                        ? "Tạm khóa"
                        : a.mustChange
                          ? "Chờ đổi mật khẩu"
                          : "Đang hoạt động"}
                    </td>
                    <td>
                      {a.username !== user.username && (
                        <button
                          className="link"
                          onClick={() => {
                            reset();
                            setEditing(a);
                          }}
                        >
                          Chỉnh sửa
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ))}
      {tab === "permissions" &&
        (data ? (
          <form className="tools grid max-w-3xl gap-4" onSubmit={submit}>
            <label>
              Nhóm người dùng
              <select
                value={role}
                onChange={(e) => {
                  reset();
                  setRole(Number(e.target.value));
                }}
              >
                {data.roles.map((r) => (
                  <option key={r.id} value={r.id}>
                    {r.name}
                  </option>
                ))}
              </select>
            </label>
            <div className="grid gap-x-4 sm:grid-cols-2" key={role}>
              {data.permissions.map((p) => (
                <Check
                  name="ids"
                  key={p.id}
                  value={p.id}
                  checked={p.roles.includes(role)}
                >
                  {p.name}
                </Check>
              ))}
            </div>
            {message}
            <button
              className="btn primary justify-self-start"
              disabled={saving}
            >
              <Icon name="admin_panel_settings" />
              Lưu quyền
            </button>
          </form>
        ) : (
          message
        ))}
      {tab === "audit" && (
        <>
          <div className="tools mb-4">
            <form
              className="bar"
              onSubmit={(e) => {
                e.preventDefault();
                setError("");
                setAuditFilter({ term: auditQ.trim(), page: 1 });
              }}
            >
              <label className="search">
                <Icon name="search" />
                <input
                  aria-label="Lọc theo tài khoản"
                  placeholder="Người thao tác (tên đăng nhập)"
                  value={auditQ}
                  onChange={(e) => setAuditQ(e.target.value)}
                />
              </label>
              <button className="btn primary">Lọc</button>
              {(auditFilter.term || auditQ) && (
                <button
                  type="button"
                  className="btn"
                  onClick={() => {
                    setAuditQ("");
                    setAuditFilter({ term: "", page: 1 });
                  }}
                >
                  Đặt lại
                </button>
              )}
            </form>
          </div>
          <div className="tableWrap">
            <table>
              <thead>
                <tr>
                  <th>Thời điểm</th>
                  <th>Người thao tác</th>
                  <th>Thao tác</th>
                  <th>Đối tượng</th>
                </tr>
              </thead>
              <tbody>
                {logs.items.length === 0 ? (
                  <tr>
                    <td colSpan={4} className="text-center muted">
                      Không có bản ghi nhật ký phù hợp.
                    </td>
                  </tr>
                ) : (
                  logs.items.map((l, i) => (
                    <tr key={i}>
                      <td>
                        {new Date(
                          l.time.endsWith("Z") ? l.time : l.time + "Z",
                        ).toLocaleString("vi-VN", { timeZone: hotelTimeZone })}
                      </td>
                      <td>{l.username}</td>
                      <td>{l.action}</td>
                      <td>{l.target}</td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
          <div className="mt-3 flex items-center justify-between">
            <small className="muted">
              Trang {logs.page}/{auditTotalPages} · Tổng {logs.total} bản ghi
            </small>
            <div className="flex gap-2">
              <button
                type="button"
                className="btn"
                disabled={logs.page <= 1}
                onClick={() =>
                  setAuditFilter((p) => ({
                    ...p,
                    page: Math.max(1, p.page - 1),
                  }))
                }
              >
                Trước
              </button>
              <button
                type="button"
                className="btn"
                disabled={logs.page >= auditTotalPages}
                onClick={() =>
                  setAuditFilter((p) => ({ ...p, page: p.page + 1 }))
                }
              >
                Sau
              </button>
            </div>
          </div>
        </>
      )}
    </>
  );
}
