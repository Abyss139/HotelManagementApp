import { useEffect, useState } from "react";
import { Icon } from "./Icon";
import { request } from "./Access";
import { dateAt, dateLabel, money } from "./rooms";

export function RulesView({ onChanged }) {
  const [tab, setTab] = useState("rooms");
  const [data, setData] = useState(null);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [busy, setBusy] = useState(false);

  // Room type edit/create state
  const [roomForm, setRoomForm] = useState(null);
  // Guest type edit/create state
  const [guestForm, setGuestForm] = useState(null);
  // Max guests state
  const [maxInput, setMaxInput] = useState("");
  // Surcharge batch rows
  const [surchargeRows, setSurchargeRows] = useState([]);
  const editingSurcharge = surchargeRows[0]?.oldRate != null;
  function changeRows(rows) {
    setSurchargeRows(rows);
    setError("");
    setNotice("");
    setRowErrors([]);
  }
  const [rowErrors, setRowErrors] = useState([]);

  async function load() {
    try {
      const snap = await request("rules");
      setData(snap);
      setMaxInput(String(snap.maxGuestsPerRoom));
      setSurchargeRows((prev) =>
        prev.map((item) =>
          item.oldRate == null && item.guestOrder > snap.maxGuestsPerRoom
            ? { ...item, guestOrder: Math.max(2, snap.maxGuestsPerRoom) }
            : item,
        ),
      );
    } catch (e) {
      setError(e.message);
    }
  }

  useEffect(() => {
    load();
  }, []);

  async function saveRoomType(e) {
    e.preventDefault();
    setBusy(true);
    setError("");
    setNotice("");
    try {
      const payload = {
        name: roomForm.name,
        price: Number(roomForm.price),
        status: roomForm.status,
        nextPrice: roomForm.nextPrice ? Number(roomForm.nextPrice) : null,
        nextDate: roomForm.nextDate || null,
      };
      if (roomForm.id) {
        const updated = await request(
          `rules/room-types/${roomForm.id}`,
          "PUT",
          payload,
        );
        setNotice(
          !updated
            ? "Không có thay đổi."
            : `Đã cập nhật loại phòng ${roomForm.name}.`,
        );
      } else {
        await request("rules/room-types", "POST", payload);
        setNotice(`Đã thêm loại phòng ${roomForm.name}.`);
      }
      setRoomForm(null);
      await load();
      await onChanged?.();
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  async function saveGuestType(e) {
    e.preventDefault();
    setBusy(true);
    setError("");
    setNotice("");
    try {
      const payload = {
        name: guestForm.name,
        coefficient: Number(guestForm.coefficient),
        status: guestForm.status,
      };
      if (guestForm.id) {
        const updated = await request(
          `rules/guest-types/${guestForm.id}`,
          "PUT",
          payload,
        );
        setNotice(
          !updated
            ? "Không có thay đổi."
            : `Đã cập nhật loại khách ${guestForm.name}.`,
        );
      } else {
        await request("rules/guest-types", "POST", payload);
        setNotice(`Đã thêm loại khách ${guestForm.name}.`);
      }
      setGuestForm(null);
      await load();
      await onChanged?.();
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  async function saveMaxGuests(e) {
    e.preventDefault();
    setBusy(true);
    setError("");
    setNotice("");
    try {
      const res = await request("rules/max-guests", "PUT", {
        maxGuests: Number(maxInput),
      });
      setNotice(
        !res
          ? "Không có thay đổi."
          : `Đã cập nhật số khách tối đa thành ${res.maxGuestsPerRoom} khách/phòng.`,
      );
      await load();
      await onChanged?.();
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  async function saveSurcharges(e) {
    e.preventDefault();
    if (data.maxGuestsPerRoom < 2)
      return setError(
        "Cần cho phép ít nhất 2 khách mỗi phòng để thêm phụ thu.",
      );
    setBusy(true);
    setError("");
    setNotice("");
    setRowErrors([]);
    try {
      const payload = surchargeRows.map((r) => ({
        guestOrder: Number(r.guestOrder),
        ratePercent: Number(r.ratePercent),
        effectiveDate: r.effectiveDate,
      }));
      if (!editingSurcharge) {
        const duplicates = payload.flatMap((row, i) => {
          const existing = data.surcharges.find(
            (s) =>
              s.guestOrder === row.guestOrder &&
              s.effectiveDate === row.effectiveDate,
          );
          if (!existing) return [];
          return [
            {
              row: i + 1,
              field: "effectiveDate",
              message: existing.isEffective
                ? "Trùng mức phụ thu đã áp dụng. Hãy chọn ngày khác."
                : "Ngày này đã có mức phụ thu. Chọn Sửa ở dòng sắp áp dụng.",
            },
          ];
        });
        if (duplicates.length) {
          setRowErrors(duplicates);
          return;
        }
      }
      const changed = await request("rules/surcharges/batch", "POST", payload);
      if (!changed) return setNotice("Không có thay đổi.");
      const revised = changed.some((item) =>
        data.surcharges.some(
          (old) =>
            old.guestOrder === item.guestOrder &&
            old.effectiveDate === item.effectiveDate,
        ),
      );
      setNotice(
        "Đã lưu " +
          changed.length +
          (revised ? " mức phụ thu đã điều chỉnh." : " mức phụ thu mới."),
      );
      setSurchargeRows([]);
      await load();
    } catch (err) {
      setError(err.message);
      setRowErrors(err.errors ?? []);
    } finally {
      setBusy(false);
    }
  }

  function surchargeError(rowIdx, field) {
    return rowErrors
      .filter((e) => e.row === rowIdx + 1 && (!field || e.field === field))
      .map((e) => e.message)
      .join(" ");
  }

  if (!data)
    return (
      <p className="p-8 text-center" role={error ? "alert" : "status"}>
        {error || "Đang tải quy định…"}
      </p>
    );

  return (
    <section>
      <div className="pageTitle">
        <div>
          <h1>Thay đổi quy định</h1>
          <p>
            Quản lý loại phòng và lịch đổi giá, loại khách và hệ số, giới hạn
            khách tối đa và phụ thu theo thứ tự khách.
          </p>
        </div>
        <div className="switch rulesTabs">
          {[
            ["rooms", "Loại phòng & Giá"],
            ["guests", "Loại khách & Hệ số"],
            ["max", "Giới hạn khách"],
            ["surcharges", "Phụ thu"],
          ].map(([key, label]) => (
            <button
              key={key}
              aria-pressed={tab === key}
              onClick={() => {
                setTab(key);
                setError("");
                setNotice("");
              }}
            >
              {label}
            </button>
          ))}
        </div>
      </div>

      {notice && (
        <p role="status" className="bannerOk">
          {notice}
        </p>
      )}
      {error && (
        <p role="alert" className="bannerError">
          {error}
        </p>
      )}

      {tab === "rooms" && (
        <>
          <div className="mb-3 flex justify-end">
            <button
              className="btn primary"
              onClick={() => {
                setError("");
                setRoomForm({
                  id: null,
                  name: "",
                  oldPrice: null,
                  price: "",
                  status: "Đang áp dụng",
                  nextPrice: "",
                  nextDate: "",
                });
              }}
            >
              <Icon name="add" />
              Thêm loại phòng
            </button>
          </div>

          {roomForm && (
            <form onSubmit={saveRoomType} className="panelCard">
              <h3>
                {roomForm.id
                  ? `Cập nhật loại phòng ${roomForm.name}`
                  : "Thêm loại phòng mới"}
              </h3>
              {roomForm.oldPrice != null && (
                <p className="muted mb-3">
                  Đơn giá cũ: <strong>{money.format(roomForm.oldPrice)}</strong>
                  /ngày → Giá mới:{" "}
                  <strong>
                    {roomForm.price
                      ? money.format(Number(roomForm.price))
                      : "—"}
                  </strong>
                  /ngày
                </p>
              )}
              <div className="fields">
                <label>
                  Tên loại phòng <span className="required">*</span>
                  <input
                    aria-label="Tên loại phòng"
                    maxLength={50}
                    required
                    value={roomForm.name}
                    onChange={(e) =>
                      setRoomForm({ ...roomForm, name: e.target.value })
                    }
                  />
                </label>
                <label>
                  Đơn giá hiện tại (đ/ngày) <span className="required">*</span>
                  <input
                    aria-label="Đơn giá loại phòng"
                    type="number"
                    min="1"
                    required
                    value={roomForm.price}
                    onChange={(e) =>
                      setRoomForm({ ...roomForm, price: e.target.value })
                    }
                  />
                </label>
                <label>
                  Đơn giá hẹn đổi (đ/ngày)
                  <input
                    aria-label="Đơn giá kế tiếp"
                    type="number"
                    min="1"
                    placeholder="Để trống nếu không hẹn"
                    value={roomForm.nextPrice}
                    onChange={(e) =>
                      setRoomForm({ ...roomForm, nextPrice: e.target.value })
                    }
                  />
                </label>
                <label>
                  Ngày đổi giá kế tiếp
                  <input
                    aria-label="Ngày đổi giá kế tiếp"
                    type="date"
                    min={dateAt(1)}
                    value={roomForm.nextDate}
                    onChange={(e) =>
                      setRoomForm({ ...roomForm, nextDate: e.target.value })
                    }
                  />
                </label>
                {roomForm.id && (
                  <label>
                    Trạng thái
                    <select
                      aria-label="Trạng thái loại phòng"
                      value={roomForm.status}
                      onChange={(e) =>
                        setRoomForm({ ...roomForm, status: e.target.value })
                      }
                    >
                      <option value="Đang áp dụng">Đang áp dụng</option>
                      <option value="Ngừng áp dụng">Ngừng áp dụng</option>
                    </select>
                  </label>
                )}
              </div>
              <div className="mt-3 flex justify-end gap-2">
                <button
                  type="button"
                  className="btn"
                  onClick={() => setRoomForm(null)}
                >
                  Hủy
                </button>
                <button className="btn primary" disabled={busy}>
                  <Icon name="check" />
                  {busy ? "Đang lưu…" : "Xác nhận lưu"}
                </button>
              </div>
            </form>
          )}

          <div className="tableWrap">
            <table>
              <thead>
                <tr>
                  <th>STT</th>
                  <th>Loại phòng</th>
                  <th>Đơn giá hiện tại</th>
                  <th>Ngày áp dụng</th>
                  <th>Giá hẹn đổi</th>
                  <th>Ngày đổi giá</th>
                  <th>Trạng thái</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                {data.roomTypes.map((t, i) => (
                  <tr key={t.id}>
                    <td>{i + 1}</td>
                    <td>
                      <strong>Loại {t.name}</strong>
                    </td>
                    <td>{money.format(t.price)}/ngày</td>
                    <td>{dateLabel(t.effectiveDate)}</td>
                    <td>
                      {t.nextPrice ? `${money.format(t.nextPrice)}/ngày` : "—"}
                    </td>
                    <td>{t.nextDate ? dateLabel(t.nextDate) : "—"}</td>
                    <td>
                      <span
                        className={
                          "status " +
                          (t.status === "Đang áp dụng"
                            ? "available"
                            : "cleaning")
                        }
                      >
                        <i />
                        {t.status}
                      </span>
                    </td>
                    <td>
                      <button
                        className="link"
                        onClick={() => {
                          setError("");
                          setRoomForm({
                            id: t.id,
                            name: t.name,
                            oldPrice: t.price,
                            price: String(t.price),
                            status: t.status,
                            nextPrice: t.nextPrice ? String(t.nextPrice) : "",
                            nextDate: t.nextDate ?? "",
                          });
                        }}
                      >
                        <Icon name="edit" />
                        Sửa
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}

      {tab === "guests" && (
        <>
          <div className="mb-3 flex justify-end">
            <button
              className="btn primary"
              onClick={() => {
                setError("");
                setGuestForm({
                  id: null,
                  name: "",
                  oldCoefficient: null,
                  coefficient: "1",
                  status: "Đang nhận",
                });
              }}
            >
              <Icon name="add" />
              Thêm loại khách
            </button>
          </div>

          {guestForm && (
            <form onSubmit={saveGuestType} className="panelCard">
              <h3>
                {guestForm.id
                  ? `Cập nhật loại khách ${guestForm.name}`
                  : "Thêm loại khách mới"}
              </h3>
              {guestForm.oldCoefficient != null && (
                <p className="muted mb-3">
                  Hệ số cũ: <strong>×{guestForm.oldCoefficient}</strong> → Hệ số
                  mới: <strong>×{guestForm.coefficient || "—"}</strong>
                </p>
              )}
              <div className="fields">
                <label>
                  Tên loại khách <span className="required">*</span>
                  <input
                    aria-label="Tên loại khách"
                    maxLength={50}
                    required
                    value={guestForm.name}
                    onChange={(e) =>
                      setGuestForm({ ...guestForm, name: e.target.value })
                    }
                  />
                </label>
                <label>
                  Hệ số tính tiền (×) <span className="required">*</span>
                  <input
                    aria-label="Hệ số loại khách"
                    type="number"
                    step="0.01"
                    min="0.01"
                    max="10"
                    required
                    value={guestForm.coefficient}
                    onChange={(e) =>
                      setGuestForm({
                        ...guestForm,
                        coefficient: e.target.value,
                      })
                    }
                  />
                </label>
                {guestForm.id && (
                  <label>
                    Trạng thái
                    <select
                      aria-label="Trạng thái loại khách"
                      value={guestForm.status}
                      onChange={(e) =>
                        setGuestForm({ ...guestForm, status: e.target.value })
                      }
                    >
                      <option value="Đang nhận">Đang nhận</option>
                      <option value="Ngừng nhận">Ngừng nhận</option>
                    </select>
                  </label>
                )}
              </div>
              <div className="mt-3 flex justify-end gap-2">
                <button
                  type="button"
                  className="btn"
                  onClick={() => setGuestForm(null)}
                >
                  Hủy
                </button>
                <button className="btn primary" disabled={busy}>
                  <Icon name="check" />
                  {busy ? "Đang lưu…" : "Xác nhận lưu"}
                </button>
              </div>
            </form>
          )}

          <div className="tableWrap">
            <table>
              <thead>
                <tr>
                  <th>STT</th>
                  <th>Loại khách</th>
                  <th>Hệ số</th>
                  <th>Trạng thái</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                {data.guestTypes.map((g, i) => (
                  <tr key={g.id}>
                    <td>{i + 1}</td>
                    <td>
                      <strong>{g.name}</strong>
                    </td>
                    <td>×{g.coefficient}</td>
                    <td>
                      <span
                        className={
                          "status " +
                          (g.status === "Đang nhận" ? "available" : "cleaning")
                        }
                      >
                        <i />
                        {g.status}
                      </span>
                    </td>
                    <td>
                      <button
                        className="link"
                        onClick={() => {
                          setError("");
                          setGuestForm({
                            id: g.id,
                            name: g.name,
                            oldCoefficient: g.coefficient,
                            coefficient: String(g.coefficient),
                            status: g.status,
                          });
                        }}
                      >
                        <Icon name="edit" />
                        Sửa
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}

      {tab === "max" && (
        <form onSubmit={saveMaxGuests} className="panelCard">
          <h3>Giới hạn số khách tối đa mỗi phòng</h3>
          <p className="muted mb-3">
            Giá trị hiện tại: <strong>{data.maxGuestsPerRoom}</strong>{" "}
            khách/phòng → Giá trị mới: <strong>{maxInput || "—"}</strong>{" "}
            khách/phòng
          </p>
          <div className="fields">
            <label>
              Số khách tối đa (khách/phòng) <span className="required">*</span>
              <input
                aria-label="Số khách tối đa"
                type="number"
                min="1"
                max="20"
                required
                value={maxInput}
                onChange={(e) => setMaxInput(e.target.value)}
              />
            </label>
          </div>
          <div className="mt-3 flex justify-end">
            <button className="btn primary" disabled={busy}>
              <Icon name="check" />
              {busy ? "Đang lưu…" : "Xác nhận lưu"}
            </button>
          </div>
        </form>
      )}

      {tab === "surcharges" && (
        <>
          {[
            ["Mức đang áp dụng", data.surcharges.filter((s) => s.isCurrent)],
            ["Mức sắp áp dụng", data.surcharges.filter((s) => !s.isEffective)],
            [
              "Lịch sử phụ thu",
              data.surcharges.filter((s) => s.isEffective && !s.isCurrent),
            ],
          ].map(
            ([label, rows]) =>
              rows.length > 0 && (
                <section key={label}>
                  <h3>{label}</h3>
                  <div className="tableWrap mb-4">
                    <table aria-label={label}>
                      <thead>
                        <tr>
                          <th>STT</th>
                          <th>Khách thứ</th>
                          <th>Tỷ lệ phụ thu (%)</th>
                          <th>Ngày áp dụng</th>
                          <th>Trạng thái</th>
                          <th></th>
                        </tr>
                      </thead>
                      <tbody>
                        {rows.map((s, i) => (
                          <tr key={`${s.guestOrder}-${s.effectiveDate}`}>
                            <td>{i + 1}</td>
                            <td>Khách thứ {s.guestOrder}</td>
                            <td>
                              <strong>{s.ratePercent}%</strong>
                            </td>
                            <td>{dateLabel(s.effectiveDate)}</td>
                            <td>
                              <span
                                className={
                                  "status " +
                                  (s.isCurrent
                                    ? "occupied"
                                    : s.isEffective
                                      ? "cleaning"
                                      : "reserved")
                                }
                              >
                                <i />
                                {s.isCurrent
                                  ? "Đang áp dụng"
                                  : s.isEffective
                                    ? "Không áp dụng"
                                    : "Sắp áp dụng"}
                              </span>
                            </td>
                            <td>
                              {!s.isEffective && (
                                <button
                                  className="btn"
                                  disabled={busy}
                                  onClick={() => {
                                    changeRows([
                                      { ...s, oldRate: s.ratePercent },
                                    ]);
                                    requestAnimationFrame(() =>
                                      document
                                        .getElementById("edit-surcharge-rate")
                                        ?.focus(),
                                    );
                                  }}
                                >
                                  <Icon name="edit" /> Sửa
                                </button>
                              )}
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </section>
              ),
          )}

          {data.maxGuestsPerRoom < 2 ? (
            <p className="muted">
              Mỗi phòng chỉ nhận một khách nên không áp dụng phụ thu.
            </p>
          ) : (
            <form
              onSubmit={saveSurcharges}
              className="panelCard"
              onChange={() => {
                setError("");
                setNotice("");
                setRowErrors([]);
              }}
            >
              <div className="flex flex-wrap items-center justify-between gap-3 mb-3">
                <div>
                  <h3 className="m-0">
                    {editingSurcharge
                      ? "Điều chỉnh mức phụ thu sắp áp dụng"
                      : "Thêm mức phụ thu mới theo lô"}
                  </h3>
                  <p className="muted">
                    Khách thứ từ 2 đến {data.maxGuestsPerRoom}, tỷ lệ nguyên
                    0–100%, ngày áp dụng từ hôm nay trở đi.
                  </p>
                </div>
                {surchargeRows.length > 0 && (
                  <button
                    type="button"
                    className="btn"
                    disabled={busy}
                    onClick={() => changeRows([])}
                  >
                    {editingSurcharge ? "Hủy sửa" : "Hủy"}
                  </button>
                )}
                {!editingSurcharge && (
                  <button
                    type="button"
                    className="btn"
                    disabled={busy}
                    onClick={() =>
                      changeRows([
                        ...surchargeRows,
                        {
                          guestOrder: Math.min(3, data.maxGuestsPerRoom),
                          ratePercent: 25,
                          effectiveDate: dateAt(1),
                        },
                      ])
                    }
                  >
                    <Icon name="add" /> Thêm dòng
                  </button>
                )}
              </div>
              {surchargeRows.length > 0 && (
                <fieldset disabled={busy} className="min-w-0">
                  <div className="tableWrap">
                    <table>
                      <thead>
                        <tr>
                          <th>Dòng</th>
                          <th>Khách thứ *</th>
                          <th>Tỷ lệ (%) *</th>
                          <th>Ngày áp dụng *</th>
                          <th></th>
                        </tr>
                      </thead>
                      <tbody>
                        {surchargeRows.map((r, i) => {
                          const ordErr = surchargeError(i, "guestOrder");
                          const rateErr = surchargeError(i, "ratePercent");
                          const dateErr = surchargeError(i, "effectiveDate");
                          return (
                            <tr key={i}>
                              <td>{i + 1}</td>
                              <td>
                                <input
                                  aria-label={`Khách thứ dòng ${i + 1}`}
                                  type="number"
                                  min="2"
                                  required
                                  readOnly={r.oldRate != null}
                                  max={data.maxGuestsPerRoom}
                                  value={r.guestOrder}
                                  aria-invalid={!!ordErr}
                                  onChange={(e) =>
                                    setSurchargeRows(
                                      surchargeRows.map((x, idx) =>
                                        idx === i
                                          ? { ...x, guestOrder: e.target.value }
                                          : x,
                                      ),
                                    )
                                  }
                                />
                                {ordErr && (
                                  <small className="error">{ordErr}</small>
                                )}
                              </td>
                              <td>
                                <input
                                  id={
                                    editingSurcharge
                                      ? "edit-surcharge-rate"
                                      : undefined
                                  }
                                  aria-label={`Tỷ lệ dòng ${i + 1}`}
                                  type="number"
                                  min="0"
                                  max="100"
                                  step="1"
                                  required
                                  value={r.ratePercent}
                                  aria-invalid={!!rateErr}
                                  onChange={(e) =>
                                    setSurchargeRows(
                                      surchargeRows.map((x, idx) =>
                                        idx === i
                                          ? {
                                              ...x,
                                              ratePercent: e.target.value,
                                            }
                                          : x,
                                      ),
                                    )
                                  }
                                />
                                {r.oldRate != null &&
                                  r.ratePercent !== "" &&
                                  Number(r.ratePercent) !== r.oldRate && (
                                    <small className="mt-1 block whitespace-normal text-slate-500">
                                      {r.oldRate}% → {r.ratePercent}%
                                    </small>
                                  )}
                                {rateErr && (
                                  <small className="error">{rateErr}</small>
                                )}
                              </td>
                              <td>
                                <input
                                  aria-label={`Ngày áp dụng dòng ${i + 1}`}
                                  type="date"
                                  min={dateAt()}
                                  required
                                  readOnly={r.oldRate != null}
                                  value={r.effectiveDate}
                                  aria-invalid={!!dateErr}
                                  onChange={(e) =>
                                    setSurchargeRows(
                                      surchargeRows.map((x, idx) =>
                                        idx === i
                                          ? {
                                              ...x,
                                              effectiveDate: e.target.value,
                                            }
                                          : x,
                                      ),
                                    )
                                  }
                                />
                                {dateErr && (
                                  <small className="error">{dateErr}</small>
                                )}
                              </td>
                              <td>
                                {!editingSurcharge && (
                                  <button
                                    type="button"
                                    className="icon"
                                    aria-label={`Xóa dòng phụ thu ${i + 1}`}
                                    onClick={() =>
                                      changeRows(
                                        surchargeRows.filter(
                                          (_, idx) => idx !== i,
                                        ),
                                      )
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
                  <div className="mt-4 flex justify-end">
                    <button className="btn primary" disabled={busy}>
                      <Icon name="check" />
                      {busy ? "Đang lưu…" : "Xác nhận lưu phụ thu"}
                    </button>
                  </div>
                </fieldset>
              )}
            </form>
          )}
        </>
      )}
    </section>
  );
}
