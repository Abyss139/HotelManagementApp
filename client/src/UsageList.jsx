import { useState } from "react";
import { request } from "./Access";
import { money } from "./rooms";
import { groupUsages } from "./usage";

export function UsageList({ rows, catalog, changed, editable = true }) {
  const [editing, setEditing] = useState(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  async function change(u, remove) {
    if (remove && !window.confirm("Bạn có chắc chắn muốn xóa dịch vụ này?"))
      return;
    setBusy(true);
    setError("");
    try {
      await request(
        "stays/" + u.stayId + "/services/" + u.id,
        remove ? "DELETE" : "PUT",
        remove
          ? undefined
          : {
              serviceId: Number(editing.serviceId),
              quantity: Number(editing.quantity),
            },
      );
      setEditing(null);
      await changed();
    } catch (e) {
      setError(e.message);
    } finally {
      setBusy(false);
    }
  }
  return (
    <div>
      {error && <p role="alert">{error}</p>}
      {groupUsages(rows).map((group) => (
        <details key={group.key} className="panelCard">
          <summary>
            {group.serviceName} × {group.quantity} {group.unit} ·{" "}
            {money.format(group.unitPrice)}/{group.unit} ·{" "}
            <strong>{money.format(group.amount)}</strong>
          </summary>
          {group.items.map((u) => (
            <div key={u.id} className="mt-2">
              {editing?.id === u.id ? (
                <form
                  className="bar"
                  onSubmit={(e) => {
                    e.preventDefault();
                    change(u, false);
                  }}
                >
                  <select
                    aria-label="Dịch vụ cần sửa"
                    value={editing.serviceId}
                    onChange={(e) =>
                      setEditing({ ...editing, serviceId: e.target.value })
                    }
                  >
                    {!catalog.some((s) => s.id === u.serviceId) && (
                      <option value={u.serviceId}>{u.serviceName}</option>
                    )}
                    {catalog.map((s) => (
                      <option key={s.id} value={s.id}>
                        {s.name}
                      </option>
                    ))}
                  </select>
                  <input
                    aria-label="Số lượng mới"
                    type="number"
                    required
                    min="1"
                    step="1"
                    value={editing.quantity}
                    onChange={(e) =>
                      setEditing({ ...editing, quantity: e.target.value })
                    }
                  />
                  <button className="btn" disabled={busy}>
                    Lưu
                  </button>
                  <button
                    type="button"
                    className="btn"
                    disabled={busy}
                    onClick={() => setEditing(null)}
                  >
                    Hủy
                  </button>
                </form>
              ) : (
                <>
                  #{u.id} · {u.quantity} {u.unit} · {money.format(u.amount)}{" "}
                  {editable && (
                    <>
                      <button
                        type="button"
                        className="link"
                        disabled={busy}
                        onClick={() => setEditing(u)}
                      >
                        Sửa
                      </button>
                      <button
                        type="button"
                        className="link"
                        disabled={busy}
                        onClick={() => change(u, true)}
                      >
                        Xóa
                      </button>
                    </>
                  )}
                </>
              )}
            </div>
          ))}
        </details>
      ))}
    </div>
  );
}

export function PreviewUsage({ stayId, changed }) {
  const [items, setItems] = useState(null);
  const [catalog, setCatalog] = useState([]);
  const [error, setError] = useState("");
  async function open() {
    if (items) {
      setItems(null);
      return;
    }
    setError("");
    try {
      const [rows, services] = await Promise.all([
        request("stays/" + stayId + "/services"),
        request("services?activeOnly=true"),
      ]);
      setItems(rows);
      setCatalog(services);
    } catch (e) {
      setError(e.message);
    }
  }
  return (
    <>
      <button
        className="link"
        type="button"
        aria-expanded={!!items}
        onClick={open}
      >
        {items ? "Đóng chi tiết" : "Xem chi tiết dịch vụ"}
      </button>
      {error && <p role="alert">{error}</p>}
      {items && <UsageList rows={items} catalog={catalog} changed={changed} />}
    </>
  );
}
