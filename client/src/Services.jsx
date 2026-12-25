import { useDialog } from "./useDialog";
import { useEffect, useState } from "react";
import { Icon } from "./Icon";
import { request } from "./Access";
import { money } from "./rooms";

const emptyService = {
  id: null,
  code: "",
  name: "",
  unit: "",
  price: "",
  status: "Đang cung cấp",
};

function EditDialog({ children, close }) {
  const ref = useDialog();
  return (
    <dialog
      className="centerEditor"
      ref={ref}
      aria-label="Sửa dịch vụ"
      onCancel={close}
    >
      {children}
    </dialog>
  );
}
export function ServicesView() {
  const [items, setItems] = useState([]);
  const [editing, setEditing] = useState(null);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [busy, setBusy] = useState(false);

  async function load() {
    try {
      setItems(await request("services"));
    } catch (e) {
      setError(e.message);
    }
  }

  useEffect(() => {
    load();
  }, []);

  async function save(e) {
    e.preventDefault();
    if (!e.currentTarget.reportValidity()) return;
    setBusy(true);
    setError("");
    setNotice("");
    try {
      const payload = {
        name: editing.name,
        unit: editing.unit,
        price: Number(editing.price),
        status: editing.status,
      };
      if (editing.id) {
        const updated = await request(`services/${editing.id}`, "PUT", payload);
        setNotice(
          !updated
            ? "Không có thay đổi."
            : `Đã cập nhật dịch vụ ${updated.code} · ${updated.name}.`,
        );
      } else {
        const created = await request("services", "POST", payload);
        setNotice(`Đã thêm dịch vụ ${created.code} · ${created.name}.`);
      }
      setEditing(null);
      await load();
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  async function toggleStatus(item) {
    setError("");
    setNotice("");
    const nextStatus =
      item.status === "Đang cung cấp" ? "Ngừng cung cấp" : "Đang cung cấp";
    try {
      await request(`services/${item.id}`, "PUT", {
        name: item.name,
        unit: item.unit,
        price: item.price,
        status: nextStatus,
      });
      setNotice(`Đã chuyển ${item.name} sang "${nextStatus}".`);
      await load();
    } catch (err) {
      setError(err.message);
    }
  }

  const editor = editing && (
    <form onSubmit={save} noValidate className="panelCard">
      <h3>{editing.id ? `Sửa dịch vụ ${editing.code}` : "Thêm dịch vụ mới"}</h3>
      <div className="fields mt-3">
        <label>
          Tên dịch vụ <span className="required">*</span>
          <input
            aria-label="Tên dịch vụ"
            maxLength={100}
            required
            value={editing.name}
            onChange={(e) => setEditing({ ...editing, name: e.target.value })}
          />
        </label>
        <label>
          Đơn vị tính <span className="required">*</span>
          <input
            aria-label="Đơn vị tính"
            maxLength={20}
            required
            placeholder="VD: Chai, Lần, Suất"
            value={editing.unit}
            onChange={(e) => setEditing({ ...editing, unit: e.target.value })}
          />
        </label>
        <label>
          Đơn giá (đ) <span className="required">*</span>
          <input
            aria-label="Đơn giá dịch vụ"
            type="number"
            min="1"
            required
            value={editing.price}
            onChange={(e) => setEditing({ ...editing, price: e.target.value })}
          />
        </label>
        {editing.id && (
          <label>
            Trạng thái
            <select
              aria-label="Trạng thái dịch vụ"
              value={editing.status}
              onChange={(e) =>
                setEditing({ ...editing, status: e.target.value })
              }
            >
              <option value="Đang cung cấp">Đang cung cấp</option>
              <option value="Ngừng cung cấp">Ngừng cung cấp</option>
            </select>
          </label>
        )}
      </div>
      <div className="mt-3 flex justify-end gap-2">
        <button type="button" className="btn" onClick={() => setEditing(null)}>
          Hủy
        </button>
        <button className="btn primary" disabled={busy}>
          {busy ? "Đang lưu…" : "Lưu dịch vụ"}
        </button>
      </div>
    </form>
  );
  return (
    <section>
      <div className="pageTitle">
        <div>
          <h1>Danh mục dịch vụ</h1>
          <p>
            Thêm, sửa hoặc ngừng cung cấp dịch vụ. Chỉ dịch vụ đang cung cấp mới
            hiển thị khi ghi nhận phát sinh cho phòng.
          </p>
        </div>
        <button
          type="button"
          className="btn primary"
          onClick={() => {
            setError("");
            setEditing({ ...emptyService });
          }}
        >
          <Icon name="add" />
          Thêm dịch vụ
        </button>
      </div>

      {notice && (
        <p role="status" className="bannerOk">
          {notice}
        </p>
      )}
      {error && !editing?.id && (
        <p role="alert" className="bannerError">
          {error}
        </p>
      )}

      {editing?.id ? (
        <EditDialog close={() => setEditing(null)}>
          {error && <p role="alert">{error}</p>}
          {editor}
        </EditDialog>
      ) : (
        editor
      )}

      <div className="tableWrap">
        <table>
          <thead>
            <tr>
              <th>STT</th>
              <th>Mã DV</th>
              <th>Tên dịch vụ</th>
              <th>Đơn vị</th>
              <th>Đơn giá</th>
              <th>Trạng thái</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            {items.length === 0 ? (
              <tr>
                <td colSpan={7} className="text-center muted">
                  Chưa có dịch vụ nào. Nhấn “Thêm dịch vụ” để khởi tạo.
                </td>
              </tr>
            ) : (
              items.map((item, i) => (
                <tr key={item.id}>
                  <td>{i + 1}</td>
                  <td>{item.code}</td>
                  <td>{item.name}</td>
                  <td>{item.unit}</td>
                  <td>{money.format(item.price)}</td>
                  <td>
                    <span
                      className={
                        "status " +
                        (item.status === "Đang cung cấp"
                          ? "available"
                          : "cleaning")
                      }
                    >
                      <i />
                      {item.status}
                    </span>
                  </td>
                  <td className="flex gap-3">
                    <button
                      className="link"
                      onClick={() => {
                        setError("");
                        setEditing({ ...item });
                      }}
                    >
                      <Icon name="edit" />
                      Sửa
                    </button>
                    <button className="link" onClick={() => toggleStatus(item)}>
                      {item.status === "Đang cung cấp"
                        ? "Ngừng cung cấp"
                        : "Mở lại"}
                    </button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>
    </section>
  );
}
