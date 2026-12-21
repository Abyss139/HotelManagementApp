import { useEffect, useState } from "react";
import { Icon } from "./Icon";
import { request } from "./Access";
import { money } from "./rooms";

function emptyRow(typeId) {
  return { number: "", roomTypeId: typeId ?? "", note: "" };
}

export function RoomCatalog({ onSaved }) {
  const [types, setTypes] = useState([]);
  const [rows, setRows] = useState([emptyRow("")]);
  const [rowErrors, setRowErrors] = useState([]);
  const [message, setMessage] = useState("");
  const [notice, setNotice] = useState("");
  const [saved, setSaved] = useState([]);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    request("rooms/types")
      .then((list) => {
        const active = list.filter((t) => t.status === "Đang áp dụng");
        setTypes(active);
        if (active.length) {
          setRows((prev) =>
            prev.map((r) =>
              r.roomTypeId ? r : { ...r, roomTypeId: active[0].id },
            ),
          );
        }
      })
      .catch((e) => setMessage(e.message));
  }, []);

  function update(index, patch) {
    setRows(rows.map((r, i) => (i === index ? { ...r, ...patch } : r)));
  }

  function errorFor(rowIdx, field) {
    return rowErrors
      .filter((e) => e.row === rowIdx + 1 && (!field || e.field === field))
      .map((e) => e.message)
      .join(" ");
  }

  async function submit(e) {
    e.preventDefault();
    setBusy(true);
    setMessage("");
    setNotice("");
    setRowErrors([]);
    try {
      const payload = rows.map((r) => ({
        number: r.number,
        roomTypeId: Number(r.roomTypeId),
        note: r.note,
      }));
      const created = await request("rooms/batch", "POST", payload);
      setSaved(created);
      setNotice(`Đã lưu ${created.length} phòng mới vào danh mục.`);
      setRows([emptyRow(types[0]?.id ?? "")]);
      await onSaved?.();
    } catch (err) {
      setMessage(err.message);
      setRowErrors(err.errors ?? []);
    } finally {
      setBusy(false);
    }
  }

  return (
    <section>
      <div className="pageTitle">
        <div>
          <h1>Danh mục phòng</h1>
          <p>
            Thêm nhiều phòng theo lô. Nếu có dòng lỗi, toàn bộ lô sẽ được hoàn
            tác để đảm bảo toàn vẹn.
          </p>
        </div>
        <button
          type="button"
          className="btn"
          onClick={() => setRows([...rows, emptyRow(types[0]?.id ?? "")])}
        >
          <Icon name="add" />
          Thêm dòng
        </button>
      </div>

      {notice && (
        <p role="status" className="bannerOk">
          {notice}
        </p>
      )}
      {notice && saved.length > 0 && (
        <div className="tableWrap mb-4">
          <table aria-label="Danh sách phòng vừa lưu">
            <thead>
              <tr>
                <th>STT</th>
                <th>Số phòng</th>
                <th>Loại phòng</th>
                <th>Đơn giá/ngày</th>
                <th>Ghi chú</th>
              </tr>
            </thead>
            <tbody>
              {saved.map((room, i) => (
                <tr key={room.id}>
                  <td>{i + 1}</td>
                  <td>{room.number}</td>
                  <td>{room.type}</td>
                  <td>{money.format(room.price)}</td>
                  <td>{room.note || "—"}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {message && (
        <p role="alert" className="bannerError">
          {message}
        </p>
      )}

      <form onSubmit={submit} noValidate>
        <div className="tableWrap">
          <table>
            <thead>
              <tr>
                <th>Dòng</th>
                <th>Số phòng *</th>
                <th>Loại phòng *</th>
                <th>Đơn giá/ngày</th>
                <th>Ghi chú</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row, i) => {
                const selectedType = types.find(
                  (t) => t.id === Number(row.roomTypeId),
                );
                const numErr = errorFor(i, "number");
                const typeErr = errorFor(i, "roomTypeId");
                const noteErr = errorFor(i, "note");
                return (
                  <tr key={i}>
                    <td>{i + 1}</td>
                    <td>
                      <input
                        aria-label={`Số phòng dòng ${i + 1}`}
                        maxLength={20}
                        value={row.number}
                        aria-invalid={!!numErr}
                        placeholder="VD: 101"
                        onChange={(e) => update(i, { number: e.target.value })}
                      />
                      {numErr && (
                        <small className="error block">{numErr}</small>
                      )}
                    </td>
                    <td>
                      <select
                        aria-label={`Loại phòng dòng ${i + 1}`}
                        value={row.roomTypeId}
                        aria-invalid={!!typeErr}
                        onChange={(e) =>
                          update(i, { roomTypeId: e.target.value })
                        }
                      >
                        <option value="">Chọn loại</option>
                        {types.map((t) => (
                          <option key={t.id} value={t.id}>
                            Loại {t.name}
                          </option>
                        ))}
                      </select>
                      {typeErr && (
                        <small className="error block">{typeErr}</small>
                      )}
                    </td>
                    <td>
                      {selectedType ? money.format(selectedType.price) : "—"}
                    </td>
                    <td>
                      <input
                        aria-label={`Ghi chú dòng ${i + 1}`}
                        maxLength={255}
                        value={row.note}
                        aria-invalid={!!noteErr}
                        placeholder="Ghi chú tùy chọn"
                        onChange={(e) => update(i, { note: e.target.value })}
                      />
                      {noteErr && (
                        <small className="error block">{noteErr}</small>
                      )}
                    </td>
                    <td>
                      {rows.length > 1 && (
                        <button
                          type="button"
                          className="icon"
                          aria-label={`Xóa dòng ${i + 1}`}
                          onClick={() =>
                            setRows(rows.filter((_, idx) => idx !== i))
                          }
                        >
                          <Icon name="delete" />
                        </button>
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
        <div className="mt-4 flex justify-end gap-2">
          <button className="btn primary" disabled={busy}>
            <Icon name="check" />
            {busy ? "Đang lưu…" : "Lưu danh mục"}
          </button>
        </div>
      </form>
    </section>
  );
}
