import { useEffect, useState } from "react";
import { Icon } from "./Icon";
import { request } from "./Access";
import { dateLabel, guestErrors, money } from "./rooms";

function emptyForm(typeId) {
  return {
    id: null,
    code: "",
    name: "",
    guestTypeId: typeId ?? 1,
    document: "",
    phone: "",
    address: "",
  };
}

export function GuestsView() {
  const [tab, setTab] = useState("directory");
  const [types, setTypes] = useState([]);
  const [q, setQ] = useState("");
  const [directoryFilter, setDirectoryFilter] = useState({ term: "", page: 1 });
  const page = directoryFilter.page;
  const [data, setData] = useState({
    items: [],
    total: 0,
    page: 1,
    pageSize: 10,
  });
  const [historyQ, setHistoryQ] = useState("");
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const [historyFilter, setHistoryFilter] = useState({ term: "", page: 1 });
  const historyPage = historyFilter.page;
  const [searchError, setSearchError] = useState("");
  const [missing, setMissing] = useState(false);
  const [history, setHistory] = useState({
    items: [],
    total: 0,
    page: 1,
    pageSize: 10,
  });
  const [editing, setEditing] = useState(null);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    request("guests/types")
      .then(setTypes)
      .catch((e) => setError(e.message));
  }, []);

  const filter = tab === "history" ? historyFilter : directoryFilter;
  useEffect(() => {
    // Only the last submitted query may update the visible results.
    let active = true;
    const isHistory = tab === "history";
    const update = isHistory ? setHistory : setData;
    const { term, page, from, to, invalid } = filter;
    const clear = { items: [], total: 0, page, pageSize: 10 };
    setMissing(false);
    setSearchError("");
    if (invalid) {
      setSearchError("Hãy nhập từ khóa tìm kiếm.");
      update(clear);
      return;
    }
    update({ ...clear, loading: true });
    async function load() {
      const params = new URLSearchParams({
        page: String(page),
        pageSize: "10",
      });
      if (term) params.set("q", term);
      if (from) params.set("from", from);
      if (to) params.set("to", to);
      try {
        const result = await request(
          (isHistory ? "guests/history?" : "guests?") + params,
        );
        if (!active) return;
        if (isHistory && term && !result.total) {
          const customers = await request(
            "guests?pageSize=1&q=" + encodeURIComponent(term),
          );
          if (!active) return;
          setMissing(!customers.total);
        }
        update(result);
      } catch (err) {
        if (active) {
          update(clear);
          setSearchError(err.message);
        }
      }
    }
    load();
    return () => {
      active = false;
    };
  }, [filter, tab]);

  function submitSearch(e) {
    e.preventDefault();
    setNotice("");
    setError("");
    const term = (tab === "history" ? historyQ : q).trim();
    const next = { term, page: 1, invalid: !term && tab !== "history" };
    if (tab === "history") setHistoryFilter({ ...next, from, to });
    else setDirectoryFilter(next);
  }

  function resetSearch() {
    setError("");
    setNotice("");
    if (tab === "history") {
      setHistoryQ("");
      setFrom("");
      setTo("");
      setHistoryFilter({ term: "", page: 1 });
    } else {
      setQ("");
      setDirectoryFilter({ term: "", page: 1 });
    }
  }

  function switchTab(next) {
    setError("");
    setNotice("");
    setTab(next);
  }

  async function saveGuest(e) {
    e.preventDefault();
    const errors = guestErrors(editing);
    if (Object.keys(errors).length) {
      setError(Object.values(errors)[0]);
      setNotice("");
      return;
    }
    setBusy(true);
    setError("");
    setNotice("");
    try {
      const payload = {
        name: editing.name,
        guestTypeId: Number(editing.guestTypeId),
        document: editing.document,
        phone: editing.phone,
        address: editing.address,
        version: editing.version,
      };
      if (editing.id) {
        const updated = await request(`guests/${editing.id}`, "PUT", payload);
        setNotice(
          !updated
            ? "Không có thay đổi."
            : `Đã cập nhật hồ sơ ${updated.code}.`,
        );
      } else {
        const created = await request("guests", "POST", payload);
        setNotice(`Đã thêm khách hàng ${created.code}.`);
      }
      setEditing(null);
      setDirectoryFilter((prev) =>
        prev.invalid ? { term: "", page: 1 } : { ...prev },
      );
    } catch (err) {
      if (err.status === 409)
        setDirectoryFilter((prev) =>
          prev.invalid ? { term: "", page: 1 } : { ...prev },
        );
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  const totalPages = Math.max(1, Math.ceil(data.total / data.pageSize));
  const historyTotalPages = Math.max(
    1,
    Math.ceil(history.total / history.pageSize),
  );

  return (
    <section>
      <div className="pageTitle">
        <div>
          <h1>Khách hàng & Lịch sử lưu trú</h1>
          <p>Quản lý hồ sơ khách và tra cứu lịch sử lưu trú.</p>
        </div>
        <div className="switch">
          <button
            aria-pressed={tab === "directory"}
            onClick={() => switchTab("directory")}
          >
            <Icon name="group" />
            Hồ sơ khách
          </button>
          <button
            aria-pressed={tab === "history"}
            onClick={() => switchTab("history")}
          >
            <Icon name="history" />
            Lịch sử
          </button>
        </div>
      </div>

      {notice && (
        <p role="status" className="bannerOk">
          {notice}
        </p>
      )}
      {(error || searchError) && (
        <p role="alert" className="bannerError">
          {error || searchError}
        </p>
      )}

      {(filter.term || filter.invalid) && (
        <button className="btn mb-3" onClick={resetSearch} type="button">
          Xóa bộ lọc
        </button>
      )}
      {tab === "directory" && (
        <>
          <div className="tools">
            <form className="bar" onSubmit={submitSearch}>
              <label className="search">
                <Icon name="search" />
                <input
                  aria-label="Tìm khách hàng"
                  placeholder="Mã KH, họ tên, CCCD hoặc SĐT"
                  value={q}
                  onChange={(e) => setQ(e.target.value)}
                />
              </label>
              <button className="btn">Tìm</button>
              <button
                type="button"
                className="btn primary"
                onClick={() => {
                  setError("");
                  setEditing(
                    emptyForm(
                      types.find((t) => t.status === "Đang nhận")?.id ?? 1,
                    ),
                  );
                }}
              >
                <Icon name="add" />
                Thêm khách hàng
              </button>
            </form>
          </div>

          {editing && (
            <form onSubmit={saveGuest} noValidate className="panelCard mt-4">
              <h3>
                {editing.id
                  ? `Sửa hồ sơ ${editing.code}`
                  : "Thêm hồ sơ khách hàng"}
              </h3>
              <div className="fields mt-2">
                {editing.id && (
                  <label>
                    Mã khách hàng
                    <input value={editing.code} readOnly disabled />
                  </label>
                )}
                <label>
                  Họ tên <span className="required">*</span>
                  <input
                    aria-label="Họ tên khách"
                    maxLength={100}
                    required
                    value={editing.name}
                    onChange={(e) =>
                      setEditing({ ...editing, name: e.target.value })
                    }
                  />
                </label>
                <label>
                  Loại khách <span className="required">*</span>
                  <select
                    aria-label="Loại khách"
                    value={editing.guestTypeId}
                    onChange={(e) =>
                      setEditing({
                        ...editing,
                        guestTypeId: Number(e.target.value),
                      })
                    }
                  >
                    {types
                      .filter(
                        (t) =>
                          t.status === "Đang nhận" ||
                          t.id === editing.guestTypeId,
                      )
                      .map((t) => (
                        <option key={t.id} value={t.id}>
                          {t.name}
                        </option>
                      ))}
                  </select>
                </label>
                <label>
                  CCCD / Hộ chiếu <span className="required">*</span>
                  <input
                    aria-label="CCCD / Hộ chiếu khách"
                    maxLength={20}
                    required
                    value={editing.document}
                    onChange={(e) =>
                      setEditing({ ...editing, document: e.target.value })
                    }
                  />
                </label>
                <label>
                  Số điện thoại <span className="required">*</span>
                  <input
                    aria-label="Số điện thoại khách"
                    maxLength={15}
                    required
                    value={editing.phone}
                    onChange={(e) =>
                      setEditing({ ...editing, phone: e.target.value })
                    }
                  />
                </label>
                <label>
                  Địa chỉ
                  <input
                    aria-label="Địa chỉ khách"
                    maxLength={255}
                    value={editing.address ?? ""}
                    onChange={(e) =>
                      setEditing({ ...editing, address: e.target.value })
                    }
                  />
                </label>
              </div>
              <div className="mt-3 flex justify-end gap-2">
                <button
                  type="button"
                  className="btn"
                  onClick={() => setEditing(null)}
                >
                  Hủy
                </button>
                <button className="btn primary" disabled={busy}>
                  {busy ? "Đang lưu…" : "Lưu hồ sơ"}
                </button>
              </div>
            </form>
          )}

          <div className="tableWrap">
            <table>
              <thead>
                <tr>
                  <th>STT</th>
                  <th>Mã KH</th>
                  <th>Họ tên</th>
                  <th>Loại khách</th>
                  <th>CCCD / Hộ chiếu</th>
                  <th>Điện thoại</th>
                  <th>Địa chỉ</th>
                  <th>Phòng hiện ở</th>
                  <th>Lượt ở gần nhất</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                {data.items.length === 0 ? (
                  <tr>
                    <td colSpan={10} className="text-center muted">
                      {data.loading
                        ? "Đang tải hồ sơ…"
                        : searchError
                          ? "Kiểm tra lại điều kiện tìm kiếm."
                          : "Chưa có hồ sơ khách phù hợp."}
                    </td>
                  </tr>
                ) : (
                  data.items.map((g, i) => (
                    <tr key={g.id}>
                      <td>{(data.page - 1) * data.pageSize + i + 1}</td>
                      <td>{g.code}</td>
                      <td>{g.name}</td>
                      <td>{g.guestTypeName}</td>
                      <td>{g.document}</td>
                      <td>{g.phone}</td>
                      <td>{g.address || "—"}</td>
                      <td>{g.currentRoom || "—"}</td>
                      <td>
                        {g.lastStayDate ? dateLabel(g.lastStayDate) : "—"}
                      </td>
                      <td>
                        <button
                          className="link"
                          onClick={() => {
                            setError("");
                            setEditing({ ...g });
                          }}
                        >
                          <Icon name="edit" />
                          Sửa
                        </button>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
          <div className="mt-3 flex items-center justify-between">
            <small className="muted">
              Trang {page}/{totalPages} · Tổng {data.total} khách
            </small>
            <div className="flex gap-2">
              <button
                className="btn"
                disabled={page <= 1}
                onClick={() =>
                  setDirectoryFilter((p) => ({ ...p, page: p.page - 1 }))
                }
              >
                Trước
              </button>
              <button
                className="btn"
                disabled={page >= totalPages}
                onClick={() =>
                  setDirectoryFilter((p) => ({ ...p, page: p.page + 1 }))
                }
              >
                Sau
              </button>
            </div>
          </div>
        </>
      )}

      {tab === "history" && (
        <>
          <div className="tools">
            <form className="bar historyFilters" onSubmit={submitSearch}>
              <label>
                Khách hàng
                <span className="search">
                  <Icon name="search" />
                  <input
                    aria-label="Tìm lịch sử lưu trú"
                    placeholder="Mã KH, họ tên, CCCD hoặc SĐT"
                    value={historyQ}
                    onChange={(e) => setHistoryQ(e.target.value)}
                  />
                </span>
              </label>
              <label>
                Từ ngày
                <input
                  type="date"
                  value={from}
                  onChange={(e) => setFrom(e.target.value)}
                />
              </label>
              <label>
                Đến ngày
                <input
                  type="date"
                  value={to}
                  onChange={(e) => setTo(e.target.value)}
                />
              </label>
              <button className="btn primary">Tra cứu</button>
            </form>
          </div>

          <div className="tableWrap">
            <table>
              <thead>
                <tr>
                  <th>STT</th>
                  <th>Phiếu thuê</th>
                  <th>Khách hàng</th>
                  <th>CCCD / Hộ chiếu</th>
                  <th>Phòng</th>
                  <th>Loại</th>
                  <th>Ngày nhận</th>
                  <th>Ngày trả</th>
                  <th>Trạng thái</th>
                  <th>Hóa đơn</th>
                  <th>Tiền phòng</th>
                  <th>Thực thu lượt thuê</th>
                  <th>Tổng hóa đơn</th>
                </tr>
              </thead>
              <tbody>
                {history.items.length === 0 ? (
                  <tr>
                    <td colSpan={13} className="text-center muted">
                      {history.loading
                        ? "Đang tải lịch sử…"
                        : searchError
                          ? "Kiểm tra lại điều kiện tra cứu."
                          : missing
                            ? "Không tìm thấy khách hàng"
                            : "Không có lượt lưu trú phù hợp."}
                    </td>
                  </tr>
                ) : (
                  history.items.map((h, i) => (
                    <tr key={`${h.stayId}-${h.customerId}`}>
                      <td>{(history.page - 1) * history.pageSize + i + 1}</td>
                      <td>{h.stayCode}</td>
                      <td>
                        {h.customerName} ({h.customerCode})
                      </td>
                      <td>{h.document}</td>
                      <td>{h.roomNumber}</td>
                      <td>Loại {h.roomType}</td>
                      <td>{dateLabel(h.startDate)}</td>
                      <td>
                        {h.checkoutDate
                          ? dateLabel(h.checkoutDate)
                          : h.expectedEndDate
                            ? dateLabel(h.expectedEndDate) + " (dự kiến)"
                            : "—"}
                      </td>
                      <td>{h.stayStatus}</td>
                      <td>
                        {h.invoiceId ? `HD${h.invoiceId}` : h.invoiceStatus}
                      </td>
                      <td>
                        {h.roomTotal != null ? money.format(h.roomTotal) : "—"}
                      </td>
                      <td>
                        {h.stayTotal != null ? money.format(h.stayTotal) : "—"}
                      </td>{" "}
                      <td>
                        {h.invoiceTotal != null
                          ? money.format(h.invoiceTotal)
                          : "—"}
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
          <div className="mt-3 flex items-center justify-between">
            <small className="muted">
              Trang {historyPage}/{historyTotalPages} · Tổng {history.total}{" "}
              lượt
            </small>
            <div className="flex gap-2">
              <button
                className="btn"
                disabled={historyPage <= 1}
                onClick={() =>
                  setHistoryFilter((p) => ({ ...p, page: p.page - 1 }))
                }
              >
                Trước
              </button>
              <button
                className="btn"
                disabled={historyPage >= historyTotalPages}
                onClick={() =>
                  setHistoryFilter((p) => ({ ...p, page: p.page + 1 }))
                }
              >
                Sau
              </button>
            </div>
          </div>
        </>
      )}
    </section>
  );
}
