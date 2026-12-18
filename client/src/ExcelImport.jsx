import { useState } from "react";
import { Download, Upload, Check } from "lucide-react";
import { dateLabel } from "./rooms";

async function uploadExcel(path, file) {
  const form = new FormData();
  form.append("file", file);
  const res = await fetch("/api/" + path, {
    method: "POST",
    headers: { "X-Hotel-Request": "1" },
    body: form,
  });
  const data = await res.json().catch(() => null);
  if (!res.ok) {
    const err = new Error(data?.message || "Không thể xử lý tệp Excel.");
    err.status = res.status;
    err.errors = data?.errors ?? [];
    throw err;
  }
  return data;
}

export function ExcelImportView({ onImported }) {
  const [file, setFile] = useState(null);
  const [preview, setPreview] = useState(null);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [busy, setBusy] = useState(false);

  async function handlePreview(e) {
    e.preventDefault();
    if (!file) {
      setError("Vui lòng chọn tệp Excel (.xlsx).");
      return;
    }
    setBusy(true);
    setError("");
    setNotice("");
    try {
      setPreview(await uploadExcel("stays/import/preview", file));
    } catch (err) {
      setError(err.message);
      setPreview(null);
    } finally {
      setBusy(false);
    }
  }

  async function handleCommit() {
    if (!file) return;
    setBusy(true);
    setError("");
    setNotice("");
    try {
      const created = await uploadExcel("stays/import/commit", file);
      setNotice(`Đã nhập thành công ${created.length} phiếu thuê từ Excel.`);
      setPreview(null);
      setFile(null);
      await onImported?.();
    } catch (err) {
      setError(err.message);
      if (err.errors?.length) {
        setPreview((prev) =>
          prev ? { ...prev, valid: false, errors: err.errors } : null,
        );
      }
    } finally {
      setBusy(false);
    }
  }

  return (
    <section>
      <div className="pageTitle">
        <div>
          <h1>Nhập phiếu thuê từ Excel (BM2)</h1>
          <p>
            Mỗi dòng tương ứng một khách. Hệ thống tự nhóm theo phòng và ngày,
            kiểm tra toàn bộ trước khi lưu trong một giao dịch.
          </p>
        </div>
        <a className="btn" href="/api/stays/import/template" download>
          <Download />
          Tải tệp mẫu (.xlsx)
        </a>
      </div>

      {notice && (
        <p
          role="status"
          className="mb-3 rounded bg-emerald-50 p-3 text-emerald-800"
        >
          {notice}
        </p>
      )}
      {error && (
        <p role="alert" className="error mb-3">
          {error}
        </p>
      )}

      <form onSubmit={handlePreview} className="tools">
        <div className="bar">
          <input
            type="file"
            accept=".xlsx"
            aria-label="Chọn tệp Excel BM2"
            onChange={(e) => {
              setFile(e.target.files?.[0] ?? null);
              setPreview(null);
              setError("");
              setNotice("");
            }}
          />
          <button className="btn primary" disabled={busy || !file}>
            <Upload />
            {busy ? "Đang kiểm tra…" : "Xem trước"}
          </button>
        </div>
      </form>

      {preview && (
        <div className="mt-4 space-y-4">
          {preview.errors.length > 0 && (
            <div>
              <h3 className="error">
                Danh sách dòng lỗi ({preview.errors.length})
              </h3>
              <div className="tableWrap mt-2">
                <table>
                  <thead>
                    <tr>
                      <th>Dòng Excel</th>
                      <th>Trường</th>
                      <th>Lý do</th>
                    </tr>
                  </thead>
                  <tbody>
                    {preview.errors.map((err, i) => (
                      <tr key={i}>
                        <td>Dòng {err.row}</td>
                        <td>{err.field}</td>
                        <td className="error">{err.message}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}

          <div>
            <h3>Xem trước nhóm phiếu thuê ({preview.groups.length} phòng)</h3>
            <div className="tableWrap mt-2">
              <table>
                <thead>
                  <tr>
                    <th>Phòng</th>
                    <th>Ngày bắt đầu</th>
                    <th>Ngày trả dự kiến</th>
                    <th>Số khách</th>
                    <th>Danh sách khách</th>
                    <th>Dòng gốc</th>
                  </tr>
                </thead>
                <tbody>
                  {preview.groups.map((g, i) => (
                    <tr key={i}>
                      <td>{g.roomNumber || "—"}</td>
                      <td>{g.startDate ? dateLabel(g.startDate) : "—"}</td>
                      <td>
                        {g.expectedEndDate ? dateLabel(g.expectedEndDate) : "—"}
                      </td>
                      <td>{g.guests.length}</td>
                      <td>
                        {g.guests
                          .map((guest) => `${guest.name} (${guest.document})`)
                          .join(", ")}
                      </td>
                      <td>{g.rowNumbers.join(", ")}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>

          <div className="flex justify-end">
            <button
              type="button"
              className="btn primary"
              disabled={!preview.valid || busy}
              onClick={handleCommit}
            >
              <Check />
              {busy ? "Đang nhập…" : "Xác nhận nhập lô"}
            </button>
          </div>
        </div>
      )}
    </section>
  );
}
